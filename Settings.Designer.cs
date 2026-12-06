namespace VeriHash
{
    partial class Settings
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            bOK = new Button();
            bCancel = new Button();
            lbHashType = new ListBox();
            lbHashFrequency = new ListBox();
            label1 = new Label();
            label2 = new Label();
            label3 = new Label();
            lblScanDir = new Label();
            bSelectDir = new Button();
            label4 = new Label();
            lblHashOutputFile = new Label();
            bHashOutputFile = new Button();
            listBox1 = new ListBox();
            label5 = new Label();
            label6 = new Label();
            lblLogfile = new Label();
            bLogfile = new Button();
            cbTrayMin = new CheckBox();
            cbCloseToTray = new CheckBox();
            groupBox1 = new GroupBox();
            groupBox1.SuspendLayout();
            SuspendLayout();
            // 
            // bOK
            // 
            bOK.Location = new Point(665, 472);
            bOK.Name = "bOK";
            bOK.Size = new Size(75, 23);
            bOK.TabIndex = 0;
            bOK.Text = "OK";
            bOK.UseVisualStyleBackColor = true;
            bOK.Click += bOK_Click;
            // 
            // bCancel
            // 
            bCancel.Location = new Point(564, 472);
            bCancel.Name = "bCancel";
            bCancel.Size = new Size(75, 23);
            bCancel.TabIndex = 1;
            bCancel.Text = "Cancel";
            bCancel.UseVisualStyleBackColor = true;
            bCancel.Click += bCancel_Click;
            // 
            // lbHashType
            // 
            lbHashType.FormattingEnabled = true;
            lbHashType.ItemHeight = 15;
            lbHashType.Items.AddRange(new object[] { "SHA1", "SHA256", "SHA512" });
            lbHashType.Location = new Point(30, 67);
            lbHashType.Name = "lbHashType";
            lbHashType.Size = new Size(227, 94);
            lbHashType.TabIndex = 2;
            // 
            // lbHashFrequency
            // 
            lbHashFrequency.FormattingEnabled = true;
            lbHashFrequency.ItemHeight = 15;
            lbHashFrequency.Items.AddRange(new object[] { "10", "600", "43200", "86400" });
            lbHashFrequency.Location = new Point(30, 231);
            lbHashFrequency.Name = "lbHashFrequency";
            lbHashFrequency.Size = new Size(227, 94);
            lbHashFrequency.TabIndex = 3;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(30, 202);
            label1.Name = "label1";
            label1.Size = new Size(118, 15);
            label1.TabIndex = 4;
            label1.Text = "Scan Frequency (sec)";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(341, 41);
            label2.Name = "label2";
            label2.Size = new Size(83, 15);
            label2.TabIndex = 5;
            label2.Text = "Scan Directory";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(30, 41);
            label3.Name = "label3";
            label3.Size = new Size(91, 15);
            label3.TabIndex = 6;
            label3.Text = "Hash Algorithm";
            // 
            // lblScanDir
            // 
            lblScanDir.AutoSize = true;
            lblScanDir.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblScanDir.Location = new Point(455, 41);
            lblScanDir.Name = "lblScanDir";
            lblScanDir.Size = new Size(45, 13);
            lblScanDir.TabIndex = 7;
            lblScanDir.Text = "Not Set";
            // 
            // bSelectDir
            // 
            bSelectDir.Location = new Point(341, 59);
            bSelectDir.Name = "bSelectDir";
            bSelectDir.Size = new Size(75, 23);
            bSelectDir.TabIndex = 8;
            bSelectDir.Text = "Select";
            bSelectDir.UseVisualStyleBackColor = true;
            bSelectDir.Click += button1_Click;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(341, 108);
            label4.Name = "label4";
            label4.Size = new Size(96, 15);
            label4.TabIndex = 9;
            label4.Text = "Hash Output File";
            // 
            // lblHashOutputFile
            // 
            lblHashOutputFile.AutoSize = true;
            lblHashOutputFile.Location = new Point(454, 108);
            lblHashOutputFile.Name = "lblHashOutputFile";
            lblHashOutputFile.Size = new Size(46, 15);
            lblHashOutputFile.TabIndex = 10;
            lblHashOutputFile.Text = "Not Set";
            // 
            // bHashOutputFile
            // 
            bHashOutputFile.Location = new Point(341, 126);
            bHashOutputFile.Name = "bHashOutputFile";
            bHashOutputFile.Size = new Size(75, 23);
            bHashOutputFile.TabIndex = 11;
            bHashOutputFile.Text = "Select";
            bHashOutputFile.UseVisualStyleBackColor = true;
            bHashOutputFile.Click += bHashOutputFile_Click;
            // 
            // listBox1
            // 
            listBox1.FormattingEnabled = true;
            listBox1.ItemHeight = 15;
            listBox1.Items.AddRange(new object[] { "Plaintext", "CSV", "JSON" });
            listBox1.Location = new Point(341, 231);
            listBox1.Name = "listBox1";
            listBox1.Size = new Size(120, 94);
            listBox1.TabIndex = 12;
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new Point(341, 202);
            label5.Name = "label5";
            label5.Size = new Size(86, 15);
            label5.TabIndex = 13;
            label5.Text = "Output Format";
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new Point(30, 354);
            label6.Name = "label6";
            label6.Size = new Size(43, 15);
            label6.TabIndex = 14;
            label6.Text = "Logfile";
            // 
            // lblLogfile
            // 
            lblLogfile.AutoSize = true;
            lblLogfile.Location = new Point(109, 354);
            lblLogfile.Name = "lblLogfile";
            lblLogfile.Size = new Size(12, 15);
            lblLogfile.TabIndex = 15;
            lblLogfile.Text = "-";
            // 
            // bLogfile
            // 
            bLogfile.Location = new Point(30, 372);
            bLogfile.Name = "bLogfile";
            bLogfile.Size = new Size(58, 23);
            bLogfile.TabIndex = 16;
            bLogfile.Text = "Select";
            bLogfile.UseVisualStyleBackColor = true;
            bLogfile.Click += bLogfile_Click;
            // 
            // cbTrayMin
            // 
            cbTrayMin.AutoSize = true;
            cbTrayMin.Location = new Point(44, 22);
            cbTrayMin.Name = "cbTrayMin";
            cbTrayMin.Size = new Size(114, 19);
            cbTrayMin.TabIndex = 17;
            cbTrayMin.Text = "Minimize to Tray";
            cbTrayMin.UseVisualStyleBackColor = true;
            cbTrayMin.CheckedChanged += cbTrayMin_CheckedChanged_1;
            // 
            // cbCloseToTray
            // 
            cbCloseToTray.AutoSize = true;
            cbCloseToTray.Location = new Point(44, 47);
            cbCloseToTray.Name = "cbCloseToTray";
            cbCloseToTray.Size = new Size(94, 19);
            cbCloseToTray.TabIndex = 18;
            cbCloseToTray.Text = "Close to Tray";
            cbCloseToTray.UseVisualStyleBackColor = true;
            cbCloseToTray.CheckedChanged += cbCloseToTray_CheckedChanged;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(cbCloseToTray);
            groupBox1.Controls.Add(cbTrayMin);
            groupBox1.Location = new Point(30, 401);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(397, 76);
            groupBox1.TabIndex = 19;
            groupBox1.TabStop = false;
            groupBox1.Text = "Window Management";
            // 
            // Settings
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(779, 507);
            Controls.Add(bLogfile);
            Controls.Add(lblLogfile);
            Controls.Add(label6);
            Controls.Add(label5);
            Controls.Add(listBox1);
            Controls.Add(bHashOutputFile);
            Controls.Add(lblHashOutputFile);
            Controls.Add(label4);
            Controls.Add(bSelectDir);
            Controls.Add(lblScanDir);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(lbHashFrequency);
            Controls.Add(lbHashType);
            Controls.Add(bCancel);
            Controls.Add(bOK);
            Controls.Add(groupBox1);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            Name = "Settings";
            Text = "Settings";
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button bOK;
        private Button bCancel;
        private ListBox lbHashType;
        private ListBox lbHashFrequency;
        private Label label1;
        private Label label2;
        private Label label3;
        private Label lblScanDir;
        private Button bSelectDir;
        private Label label4;
        private Label lblHashOutputFile;
        private Button bHashOutputFile;
        private ListBox listBox1;
        private Label label5;
        private Label label6;
        private Label lblLogfile;
        private Button bLogfile;
        private CheckBox cbTrayMin;
        private CheckBox cbCloseToTray;
        private GroupBox groupBox1;
    }
}