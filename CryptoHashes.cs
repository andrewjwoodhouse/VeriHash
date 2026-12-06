using System;
using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;

namespace VeriHash
{
    /// <summary>
    /// Factory and zero-dependency managed implementations for modern cryptographic hash algorithms
    /// (SHA3-256, SHA3-512, and BLAKE3) so VeriHash works identically across all Windows 10 and 11 builds.
    /// </summary>
    public static class CryptoHashes
    {
        public static HashAlgorithm CreateSha3_256()
        {
            if (SHA3_256.IsSupported)
                return SHA3_256.Create();
            return new ManagedSha3HashAlgorithm(outputBytes: 32);
        }

        public static HashAlgorithm CreateSha3_512()
        {
            if (SHA3_512.IsSupported)
                return SHA3_512.Create();
            return new ManagedSha3HashAlgorithm(outputBytes: 64);
        }

        public static HashAlgorithm CreateBlake3() => new Blake3HashAlgorithm();
    }

    /// <summary>
    /// Managed NIST FIPS 202 SHA-3 (Keccak-f[1600]) HashAlgorithm implementation supporting SHA3-256 and SHA3-512.
    /// Used automatically as a fallback on Windows versions where OS CNG SHA-3 support is unavailable.
    /// </summary>
    public sealed class ManagedSha3HashAlgorithm : HashAlgorithm
    {
        private static readonly ulong[] RoundConstants =
        {
            0x0000000000000001UL, 0x0000000000008082UL, 0x800000000000808AUL, 0x8000000080008000UL,
            0x000000000000808BUL, 0x0000000080000001UL, 0x8000000080008081UL, 0x8000000000008009UL,
            0x000000000000008AUL, 0x0000000000000088UL, 0x0000000080008009UL, 0x000000008000000AUL,
            0x000000008000808BUL, 0x800000000000008BUL, 0x8000000000008089UL, 0x8000000000008003UL,
            0x8000000000008002UL, 0x8000000000000080UL, 0x000000000000800AUL, 0x800000008000000AUL,
            0x8000000080008081UL, 0x8000000000008080UL, 0x0000000080000001UL, 0x8000000080008008UL
        };

        // Rotation offsets indexed by lane index (x + 5*y)
        private static readonly int[] RhoOffsets =
        {
             0,  1, 62, 28, 27,
            36, 44,  6, 55, 20,
             3, 10, 43, 25, 39,
            41, 45, 15, 21,  8,
            18,  2, 61, 56, 14
        };

        private readonly int _outputBytes;
        private readonly int _rateBytes;
        private readonly ulong[] _state = new ulong[25];
        private readonly byte[] _buffer;
        private int _bufferPos;

        public ManagedSha3HashAlgorithm(int outputBytes)
        {
            if (outputBytes != 32 && outputBytes != 48 && outputBytes != 64)
                throw new ArgumentOutOfRangeException(nameof(outputBytes), "SHA-3 output size must be 32, 48, or 64 bytes.");

            _outputBytes = outputBytes;
            _rateBytes = 200 - (2 * outputBytes); // 1600-bit state = 200 bytes; capacity = 2 * outputBytes
            _buffer = new byte[_rateBytes];
            HashSizeValue = outputBytes * 8;
        }

        public override void Initialize()
        {
            Array.Clear(_state, 0, _state.Length);
            Array.Clear(_buffer, 0, _buffer.Length);
            _bufferPos = 0;
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            int offset = ibStart;
            int remaining = cbSize;

            while (remaining > 0)
            {
                int toCopy = Math.Min(remaining, _rateBytes - _bufferPos);
                Buffer.BlockCopy(array, offset, _buffer, _bufferPos, toCopy);
                _bufferPos += toCopy;
                offset += toCopy;
                remaining -= toCopy;

                if (_bufferPos == _rateBytes)
                {
                    AbsorbBlock(_buffer);
                    _bufferPos = 0;
                }
            }
        }

        protected override byte[] HashFinal()
        {
            // FIPS 202 SHA-3 domain separation suffix (0x06) + pad10*1 (0x80 at end of rate block)
            Array.Clear(_buffer, _bufferPos, _rateBytes - _bufferPos);
            _buffer[_bufferPos] ^= 0x06;
            _buffer[_rateBytes - 1] ^= 0x80;

            AbsorbBlock(_buffer);

            byte[] output = new byte[_outputBytes];
            int lanes = _outputBytes / 8;
            for (int i = 0; i < lanes; i++)
            {
                BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(i * 8, 8), _state[i]);
            }

            return output;
        }

        private void AbsorbBlock(byte[] block)
        {
            int rateLanes = _rateBytes / 8;
            for (int i = 0; i < rateLanes; i++)
            {
                _state[i] ^= BinaryPrimitives.ReadUInt64LittleEndian(block.AsSpan(i * 8, 8));
            }
            KeccakF1600(_state);
        }

        private static void KeccakF1600(ulong[] a)
        {
            Span<ulong> c = stackalloc ulong[5];
            Span<ulong> d = stackalloc ulong[5];
            Span<ulong> b = stackalloc ulong[25];

            for (int round = 0; round < 24; round++)
            {
                // Theta
                for (int x = 0; x < 5; x++)
                    c[x] = a[x] ^ a[x + 5] ^ a[x + 10] ^ a[x + 15] ^ a[x + 20];

                for (int x = 0; x < 5; x++)
                    d[x] = c[(x + 4) % 5] ^ BitOperations.RotateLeft(c[(x + 1) % 5], 1);

                for (int y = 0; y < 25; y += 5)
                    for (int x = 0; x < 5; x++)
                        a[y + x] ^= d[x];

                // Rho and Pi
                for (int y = 0; y < 5; y++)
                {
                    for (int x = 0; x < 5; x++)
                    {
                        int srcIndex = x + (5 * y);
                        int dstX = y;
                        int dstY = ((2 * x) + (3 * y)) % 5;
                        b[dstX + (5 * dstY)] = BitOperations.RotateLeft(a[srcIndex], RhoOffsets[srcIndex]);
                    }
                }

                // Chi
                for (int y = 0; y < 25; y += 5)
                {
                    for (int x = 0; x < 5; x++)
                    {
                        a[y + x] = b[y + x] ^ ((~b[y + ((x + 1) % 5)]) & b[y + ((x + 2) % 5)]);
                    }
                }

                // Iota
                a[0] ^= RoundConstants[round];
            }
        }
    }

    /// <summary>
    /// Pure managed implementation of the BLAKE3 cryptographic hash function (256-bit default output)
    /// following the official BLAKE3 specification.
    /// </summary>
    public sealed class Blake3HashAlgorithm : HashAlgorithm
    {
        private const int OutLen = 32;
        private const int BlockLen = 64;
        private const int ChunkLen = 1024;

        private const uint FlagChunkStart = 1u << 0;
        private const uint FlagChunkEnd = 1u << 1;
        private const uint FlagParent = 1u << 2;
        private const uint FlagRoot = 1u << 3;

        private static readonly uint[] IV =
        {
            0x6A09E667u, 0xBB67AE85u, 0x3C6EF372u, 0xA54FF53Au,
            0x510E527Fu, 0x9B05688Cu, 0x1F83D9ABu, 0x5BE0CD19u
        };

        private static readonly int[] MsgPermutation =
        {
            2, 6, 3, 10, 7, 0, 4, 13, 1, 11, 12, 5, 9, 14, 15, 8
        };

        // ChunkState fields
        private readonly uint[] _chunkCv = new uint[8];
        private ulong _chunkCounter;
        private readonly byte[] _block = new byte[BlockLen];
        private int _blockLen;
        private byte _blocksCompressed;

        // Merkle tree CV stack (54 entries supports up to 2^54 chunks = 2^64 bytes)
        private readonly uint[] _cvStack = new uint[54 * 8];
        private int _cvStackLen;

        public Blake3HashAlgorithm()
        {
            HashSizeValue = OutLen * 8;
            Initialize();
        }

        public override void Initialize()
        {
            Array.Copy(IV, _chunkCv, 8);
            _chunkCounter = 0;
            Array.Clear(_block, 0, BlockLen);
            _blockLen = 0;
            _blocksCompressed = 0;
            _cvStackLen = 0;
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            ReadOnlySpan<byte> input = array.AsSpan(ibStart, cbSize);
            Span<uint> chunkCv = stackalloc uint[8];

            while (!input.IsEmpty)
            {
                // If the current chunk is full, finalize it and push onto the tree stack
                if (CurrentChunkLength == ChunkLen)
                {
                    GetCurrentChunkOutput().ComputeChainingValue(chunkCv);
                    ulong totalChunks = _chunkCounter + 1;
                    AddChunkChainingValue(chunkCv, totalChunks);
                    ResetChunkState(totalChunks);
                }

                int want = ChunkLen - CurrentChunkLength;
                int take = Math.Min(want, input.Length);
                UpdateCurrentChunk(input[..take]);
                input = input[take..];
            }
        }

        protected override byte[] HashFinal()
        {
            Output output = GetCurrentChunkOutput();
            Span<uint> rightCv = stackalloc uint[8];

            int parentNodesRemaining = _cvStackLen;
            while (parentNodesRemaining > 0)
            {
                parentNodesRemaining--;
                output.ComputeChainingValue(rightCv);
                ReadOnlySpan<uint> leftCv = _cvStack.AsSpan(parentNodesRemaining * 8, 8);
                output = CreateParentOutput(leftCv, rightCv);
            }

            byte[] result = new byte[OutLen];
            output.WriteRootBytes(result);
            return result;
        }

        private int CurrentChunkLength => (_blocksCompressed * BlockLen) + _blockLen;

        private void ResetChunkState(ulong chunkCounter)
        {
            Array.Copy(IV, _chunkCv, 8);
            _chunkCounter = chunkCounter;
            Array.Clear(_block, 0, BlockLen);
            _blockLen = 0;
            _blocksCompressed = 0;
        }

        private void UpdateCurrentChunk(ReadOnlySpan<byte> input)
        {
            Span<uint> blockWords = stackalloc uint[16];
            Span<uint> compressed = stackalloc uint[16];

            while (!input.IsEmpty)
            {
                if (_blockLen == BlockLen)
                {
                    ReadBlockWords(_block, blockWords);
                    uint flags = _blocksCompressed == 0 ? FlagChunkStart : 0u;
                    Compress(_chunkCv, blockWords, _chunkCounter, BlockLen, flags, compressed);
                    compressed[..8].CopyTo(_chunkCv);
                    _blocksCompressed++;
                    Array.Clear(_block, 0, BlockLen);
                    _blockLen = 0;
                }

                int want = BlockLen - _blockLen;
                int take = Math.Min(want, input.Length);
                input[..take].CopyTo(_block.AsSpan(_blockLen, take));
                _blockLen += take;
                input = input[take..];
            }
        }

        private Output GetCurrentChunkOutput()
        {
            uint[] blockWords = new uint[16];
            // Zero-pad remainder of partial block
            Array.Clear(_block, _blockLen, BlockLen - _blockLen);
            ReadBlockWords(_block, blockWords);

            uint flags = (_blocksCompressed == 0 ? FlagChunkStart : 0u) | FlagChunkEnd;
            uint[] inputCv = new uint[8];
            Array.Copy(_chunkCv, inputCv, 8);

            return new Output(inputCv, blockWords, _chunkCounter, (uint)_blockLen, flags);
        }

        private void AddChunkChainingValue(Span<uint> newCv, ulong totalChunks)
        {
            Span<uint> mergedCv = stackalloc uint[8];

            while ((totalChunks & 1UL) == 0UL)
            {
                _cvStackLen--;
                ReadOnlySpan<uint> leftCv = _cvStack.AsSpan(_cvStackLen * 8, 8);
                CreateParentOutput(leftCv, newCv).ComputeChainingValue(mergedCv);
                mergedCv.CopyTo(newCv);
                totalChunks >>= 1;
            }

            newCv.CopyTo(_cvStack.AsSpan(_cvStackLen * 8, 8));
            _cvStackLen++;
        }

        private static Output CreateParentOutput(ReadOnlySpan<uint> leftCv, ReadOnlySpan<uint> rightCv)
        {
            uint[] blockWords = new uint[16];
            leftCv.CopyTo(blockWords.AsSpan(0, 8));
            rightCv.CopyTo(blockWords.AsSpan(8, 8));

            uint[] rootIv = new uint[8];
            Array.Copy(IV, rootIv, 8);
            return new Output(rootIv, blockWords, 0UL, BlockLen, FlagParent);
        }

        private static void ReadBlockWords(ReadOnlySpan<byte> block, Span<uint> words)
        {
            for (int i = 0; i < 16; i++)
                words[i] = BinaryPrimitives.ReadUInt32LittleEndian(block.Slice(i * 4, 4));
        }

        private static void Compress(
            ReadOnlySpan<uint> chainingValue,
            ReadOnlySpan<uint> blockWords,
            ulong counter,
            uint blockLen,
            uint flags,
            Span<uint> outputWords)
        {
            Span<uint> state = stackalloc uint[16];
            chainingValue[..8].CopyTo(state[..8]);
            state[8] = IV[0];
            state[9] = IV[1];
            state[10] = IV[2];
            state[11] = IV[3];
            state[12] = (uint)counter;
            state[13] = (uint)(counter >> 32);
            state[14] = blockLen;
            state[15] = flags;

            Span<uint> m = stackalloc uint[16];
            Span<uint> permuted = stackalloc uint[16];
            blockWords[..16].CopyTo(m);

            for (int round = 0; round < 7; round++)
            {
                // Columns
                G(state, 0, 4, 8, 12, m[0], m[1]);
                G(state, 1, 5, 9, 13, m[2], m[3]);
                G(state, 2, 6, 10, 14, m[4], m[5]);
                G(state, 3, 7, 11, 15, m[6], m[7]);

                // Diagonals
                G(state, 0, 5, 10, 15, m[8], m[9]);
                G(state, 1, 6, 11, 12, m[10], m[11]);
                G(state, 2, 7, 8, 13, m[12], m[13]);
                G(state, 3, 4, 9, 14, m[14], m[15]);

                if (round < 6)
                {
                    for (int i = 0; i < 16; i++)
                        permuted[i] = m[MsgPermutation[i]];
                    permuted.CopyTo(m);
                }
            }

            for (int i = 0; i < 8; i++)
            {
                state[i] ^= state[i + 8];
                state[i + 8] ^= chainingValue[i];
            }

            state.CopyTo(outputWords);
        }

        private static void G(Span<uint> state, int a, int b, int c, int d, uint mx, uint my)
        {
            state[a] = state[a] + state[b] + mx;
            state[d] = BitOperations.RotateRight(state[d] ^ state[a], 16);
            state[c] = state[c] + state[d];
            state[b] = BitOperations.RotateRight(state[b] ^ state[c], 12);
            state[a] = state[a] + state[b] + my;
            state[d] = BitOperations.RotateRight(state[d] ^ state[a], 8);
            state[c] = state[c] + state[d];
            state[b] = BitOperations.RotateRight(state[b] ^ state[c], 7);
        }

        private readonly struct Output
        {
            private readonly uint[] _inputCv;
            private readonly uint[] _blockWords;
            private readonly ulong _counter;
            private readonly uint _blockLen;
            private readonly uint _flags;

            public Output(uint[] inputCv, uint[] blockWords, ulong counter, uint blockLen, uint flags)
            {
                _inputCv = inputCv;
                _blockWords = blockWords;
                _counter = counter;
                _blockLen = blockLen;
                _flags = flags;
            }

            public void ComputeChainingValue(Span<uint> destination)
            {
                Span<uint> words = stackalloc uint[16];
                Compress(_inputCv, _blockWords, _counter, _blockLen, _flags, words);
                words[..8].CopyTo(destination);
            }

            public void WriteRootBytes(Span<byte> destination)
            {
                Span<uint> words = stackalloc uint[16];
                Compress(_inputCv, _blockWords, 0UL, _blockLen, _flags | FlagRoot, words);
                for (int i = 0; i < 8; i++)
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(i * 4, 4), words[i]);
                }
            }
        }
    }
}

