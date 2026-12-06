using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace VeriHash
{
    public sealed class GrpcAlertResult
    {
        public bool Success { get; init; }
        public int GrpcStatus { get; init; }
        public string GrpcMessage { get; init; } = string.Empty;
        public bool Accepted { get; init; }
        public string ServerMessage { get; init; } = string.Empty;
        public string Summary { get; init; } = string.Empty;
    }

    /// <summary>
    /// Native .NET 8 gRPC over HTTP/2 + Protobuf v3 client implementing Protos/verihash_alerts.proto
    /// with zero external NuGet dependencies. Supports both TLS (h2) and cleartext (h2c) endpoints.
    /// </summary>
    public static class GrpcAlertClient
    {
        public const string DefaultServiceName = "verihash.v1.AlertService";
        public const string DefaultMethodName = "SendFileAlert";
        public const string DefaultMethodPath = "/verihash.v1.AlertService/SendFileAlert";

        /// <summary>
        /// Splits a gRPC path like "/verihash.v1.AlertService/SendFileAlert" into service and method names.
        /// </summary>
        public static (string ServiceName, string MethodName) ParseMethodPath(string? methodPath)
        {
            if (string.IsNullOrWhiteSpace(methodPath))
                return (DefaultServiceName, DefaultMethodName);

            var parts = methodPath.Trim().Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                return (parts[0], parts[1]);
            if (parts.Length == 1)
                return (parts[0], DefaultMethodName);

            return (DefaultServiceName, DefaultMethodName);
        }

        public static string BuildMethodPath(string? serviceName, string? methodName)
        {
            string svc = string.IsNullOrWhiteSpace(serviceName) ? DefaultServiceName : serviceName.Trim().Trim('/');
            string mth = string.IsNullOrWhiteSpace(methodName) ? DefaultMethodName : methodName.Trim().Trim('/');
            return $"/{svc}/{mth}";
        }

        /// <summary>
        /// Generates a ready-to-use Protobuf v3 contract matching the configured service and RPC method names.
        /// </summary>
        public static string GenerateProtoDefinition(string? fullServiceName, string? methodName)
        {
            string svcFull = string.IsNullOrWhiteSpace(fullServiceName) ? DefaultServiceName : fullServiceName.Trim().Trim('/');
            string mth = string.IsNullOrWhiteSpace(methodName) ? DefaultMethodName : methodName.Trim().Trim('/');

            int lastDot = svcFull.LastIndexOf('.');
            string packageLine = lastDot > 0 ? $"package {svcFull[..lastDot]};\r\n\r\n" : string.Empty;
            string shortService = lastDot > 0 ? svcFull[(lastDot + 1)..] : svcFull;

            return
$@"syntax = ""proto3"";

{packageLine}service {shortService} {{
  rpc {mth} (FileAlertRequest) returns (FileAlertResponse);
}}

message RenamedFileEntry {{
  string from = 1;
  string to = 2;
}}

message FileAlertRequest {{
  string timestamp = 1;
  string directory = 2;
  string algorithm = 3;
  string alert_type = 4;
  repeated string added = 5;
  repeated string modified = 6;
  repeated RenamedFileEntry renamed = 7;
  repeated string deleted = 8;
  bool is_test = 9;
}}

message FileAlertResponse {{
  bool accepted = 1;
  string message = 2;
}}";
        }

        private static readonly HttpClient GrpcHttpClient = new(new SocketsHttpHandler
        {
            EnableMultipleHttp2Connections = true,
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            KeepAlivePingDelay = TimeSpan.FromSeconds(60),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
        })
        {
            Timeout = TimeSpan.FromSeconds(15),
            DefaultRequestVersion = HttpVersion.Version20,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact
        };

        public static async Task<GrpcAlertResult> SendAlertAsync(
            string endpointUrl,
            string? methodPath,
            string? bearerToken,
            string directory,
            string algorithm,
            IReadOnlyList<string> added,
            IReadOnlyList<string> modified,
            IReadOnlyList<RenamedFile> renamed,
            IReadOnlyList<string> deleted,
            bool isTest = false,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(endpointUrl) ||
                !Uri.TryCreate(endpointUrl.Trim(), UriKind.Absolute, out var baseUri) ||
                (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
            {
                return new GrpcAlertResult
                {
                    Success = false,
                    GrpcStatus = 3, // INVALID_ARGUMENT
                    Summary = "gRPC failed: invalid http:// or https:// endpoint URL."
                };
            }

            string normalizedMethod = string.IsNullOrWhiteSpace(methodPath)
                ? DefaultMethodPath
                : (methodPath.Trim().StartsWith('/') ? methodPath.Trim() : "/" + methodPath.Trim());

            var requestUri = new Uri(baseUri.ToString().TrimEnd('/') + normalizedMethod);

            string alertType = isTest
                ? "TestAlert"
                : deleted.Count > 0
                    ? "FileDeleted"
                    : renamed.Count > 0 && modified.Count == 0 && added.Count == 0
                        ? "FileRenamed"
                        : "FileChangeAlert";

            byte[] protoBytes = EncodeFileAlertRequest(
                timestamp: DateTime.UtcNow.ToString("o"),
                directory: directory,
                algorithm: algorithm,
                alertType: alertType,
                added: added,
                modified: modified,
                renamed: renamed,
                deleted: deleted,
                isTest: isTest
            );

            byte[] grpcFrame = WrapGrpcFrame(protoBytes);

            using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
            {
                Version = HttpVersion.Version20,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                Content = new ByteArrayContent(grpcFrame)
            };

            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
            request.Headers.TE.Add(new TransferCodingWithQualityHeaderValue("trailers"));
            request.Headers.Add("grpc-timeout", "15S");

            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken.Trim());
            }

            try
            {
                using var response = await GrpcHttpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
                byte[] responseBytes = await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);

                string? statusStr = GetGrpcHeader(response, "grpc-status");
                string grpcMsg = Uri.UnescapeDataString(GetGrpcHeader(response, "grpc-message") ?? string.Empty);

                if (!response.IsSuccessStatusCode)
                {
                    string err = $"gRPC HTTP {(int)response.StatusCode} {response.ReasonPhrase}" +
                        (string.IsNullOrEmpty(grpcMsg) ? string.Empty : $" ({grpcMsg})");
                    Globals.Log(err);
                    return new GrpcAlertResult
                    {
                        Success = false,
                        GrpcStatus = int.TryParse(statusStr, out var s) ? s : 2,
                        GrpcMessage = grpcMsg,
                        Summary = err
                    };
                }

                int grpcStatus = int.TryParse(statusStr, out var parsedStatus) ? parsedStatus : 0;
                bool ok = grpcStatus == 0;

                bool accepted = ok;
                string serverMessage = string.Empty;
                if (TryDecodeGrpcResponse(responseBytes, out bool decodedAccepted, out string decodedMessage))
                {
                    accepted = decodedAccepted;
                    serverMessage = decodedMessage;
                }

                string summary = ok
                    ? $"gRPC delivered (status=OK{(string.IsNullOrEmpty(serverMessage) ? string.Empty : $", \"{serverMessage}\"")})"
                    : $"gRPC failed (status={FormatGrpcStatus(grpcStatus)}{(string.IsNullOrEmpty(grpcMsg) ? string.Empty : $": {grpcMsg}")})";

                Globals.Log(summary);

                return new GrpcAlertResult
                {
                    Success = ok,
                    GrpcStatus = grpcStatus,
                    GrpcMessage = grpcMsg,
                    Accepted = accepted,
                    ServerMessage = serverMessage,
                    Summary = summary
                };
            }
            catch (Exception ex)
            {
                string err = $"gRPC error: {ex.Message}";
                Globals.Log(err);
                return new GrpcAlertResult
                {
                    Success = false,
                    GrpcStatus = 14, // UNAVAILABLE
                    GrpcMessage = ex.Message,
                    Summary = err
                };
            }
        }

        private static string? GetGrpcHeader(HttpResponseMessage response, string name)
        {
            if (response.TrailingHeaders.TryGetValues(name, out var trailerValues))
                return trailerValues.FirstOrDefault();
            if (response.Headers.TryGetValues(name, out var headerValues))
                return headerValues.FirstOrDefault();
            return null;
        }

        private static byte[] WrapGrpcFrame(byte[] payload)
        {
            var frame = new byte[5 + payload.Length];
            frame[0] = 0; // Compressed-Flag = 0 (uncompressed)
            BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(1, 4), (uint)payload.Length);
            Buffer.BlockCopy(payload, 0, frame, 5, payload.Length);
            return frame;
        }

        private static bool TryDecodeGrpcResponse(byte[] frame, out bool accepted, out string message)
        {
            accepted = false;
            message = string.Empty;
            if (!TryUnwrapGrpcFrame(frame, out var payload))
                return false;

            (accepted, message) = DecodeFileAlertResponse(payload);
            return true;
        }

        private static bool TryUnwrapGrpcFrame(byte[] frame, out ReadOnlySpan<byte> payload)
        {
            payload = ReadOnlySpan<byte>.Empty;
            if (frame.Length < 5 || frame[0] != 0)
                return false;

            uint length = BinaryPrimitives.ReadUInt32BigEndian(frame.AsSpan(1, 4));
            if (5 + length > frame.Length)
                return false;

            payload = frame.AsSpan(5, (int)length);
            return true;
        }

        private static byte[] EncodeFileAlertRequest(
            string timestamp,
            string directory,
            string algorithm,
            string alertType,
            IReadOnlyList<string> added,
            IReadOnlyList<string> modified,
            IReadOnlyList<RenamedFile> renamed,
            IReadOnlyList<string> deleted,
            bool isTest)
        {
            using var ms = new MemoryStream();
            WriteStringField(ms, 1, timestamp);
            WriteStringField(ms, 2, directory);
            WriteStringField(ms, 3, algorithm);
            WriteStringField(ms, 4, alertType);

            foreach (var item in added)
                WriteStringField(ms, 5, item);

            foreach (var item in modified)
                WriteStringField(ms, 6, item);

            foreach (var entry in renamed)
            {
                using var sub = new MemoryStream();
                WriteStringField(sub, 1, entry.From);
                WriteStringField(sub, 2, entry.To);
                WriteBytesField(ms, 7, sub.ToArray());
            }

            foreach (var item in deleted)
                WriteStringField(ms, 8, item);

            if (isTest)
            {
                WriteTag(ms, 9, wireType: 0);
                WriteVarint(ms, 1);
            }

            return ms.ToArray();
        }

        private static (bool Accepted, string Message) DecodeFileAlertResponse(ReadOnlySpan<byte> data)
        {
            bool accepted = false;
            string message = string.Empty;
            int pos = 0;

            while (pos < data.Length)
            {
                ulong tag = ReadVarint(data, ref pos);
                int fieldNumber = (int)(tag >> 3);
                int wireType = (int)(tag & 0x07);

                if (fieldNumber == 1 && wireType == 0)
                {
                    accepted = ReadVarint(data, ref pos) != 0;
                }
                else if (fieldNumber == 2 && wireType == 2)
                {
                    int len = (int)ReadVarint(data, ref pos);
                    if (len >= 0 && pos + len <= data.Length)
                    {
                        message = Encoding.UTF8.GetString(data.Slice(pos, len));
                        pos += len;
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    if (!SkipField(data, ref pos, wireType))
                        break;
                }
            }

            return (accepted, message);
        }

        private static void WriteTag(Stream s, int fieldNumber, int wireType) =>
            WriteVarint(s, (ulong)((fieldNumber << 3) | wireType));

        private static void WriteStringField(Stream s, int fieldNumber, string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            WriteBytesField(s, fieldNumber, Encoding.UTF8.GetBytes(value));
        }

        private static void WriteBytesField(Stream s, int fieldNumber, byte[] bytes)
        {
            WriteTag(s, fieldNumber, wireType: 2);
            WriteVarint(s, (ulong)bytes.Length);
            s.Write(bytes, 0, bytes.Length);
        }

        private static void WriteVarint(Stream s, ulong value)
        {
            while (value >= 0x80)
            {
                s.WriteByte((byte)((value & 0x7F) | 0x80));
                value >>= 7;
            }
            s.WriteByte((byte)value);
        }

        private static ulong ReadVarint(ReadOnlySpan<byte> data, ref int pos)
        {
            ulong result = 0;
            int shift = 0;
            while (pos < data.Length && shift < 64)
            {
                byte b = data[pos++];
                result |= (ulong)(b & 0x7F) << shift;
                if ((b & 0x80) == 0)
                    return result;
                shift += 7;
            }
            return result;
        }

        private static bool SkipField(ReadOnlySpan<byte> data, ref int pos, int wireType)
        {
            switch (wireType)
            {
                case 0:
                    ReadVarint(data, ref pos);
                    return true;
                case 1:
                    pos += 8;
                    return pos <= data.Length;
                case 2:
                    int len = (int)ReadVarint(data, ref pos);
                    pos += len;
                    return len >= 0 && pos <= data.Length;
                case 5:
                    pos += 4;
                    return pos <= data.Length;
                default:
                    return false;
            }
        }

        public static string FormatGrpcStatus(int status) => status switch
        {
            0 => "OK (0)",
            1 => "CANCELLED (1)",
            2 => "UNKNOWN (2)",
            3 => "INVALID_ARGUMENT (3)",
            4 => "DEADLINE_EXCEEDED (4)",
            5 => "NOT_FOUND (5)",
            7 => "PERMISSION_DENIED (7)",
            12 => "UNIMPLEMENTED (12)",
            13 => "INTERNAL (13)",
            14 => "UNAVAILABLE (14)",
            16 => "UNAUTHENTICATED (16)",
            _ => $"CODE ({status})"
        };
    }
}

