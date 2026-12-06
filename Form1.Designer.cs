namespace VeriHash
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            menuStrip1 = new MenuStrip();
            fileToolStripMenuItem = new ToolStripMenuItem();
            exitToolStripMenuItem = new ToolStripMenuItem();
            editToolStripMenuItem = new ToolStripMenuItem();
            settingsToolStripMenuItem = new ToolStripMenuItem();
            notificationsToolStripMenuItem = new ToolStripMenuItem();
            helpToolStripMenuItem = new ToolStripMenuItem();
            aboutToolStripMenuItem = new ToolStripMenuItem();
            bStart = new Button();
            bStop = new Button();
            groupBox1 = new GroupBox();
            label1 = new Label();
            label2 = new Label();
            txtAlert = new RichTextBox();
            label3 = new Label();
            txtMonFolder = new TextBox();
            txtOutputFile = new TextBox();
            label4 = new Label();
            lblScanFreq = new Label();
            label5 = new Label();
            txtLogfile = new TextBox();
            txtHashType = new Label();
            statusStrip1 = new StatusStrip();
            toolStripStatusLabel1 = new ToolStripStatusLabel();
            label6 = new Label();
            menuStrip1.SuspendLayout();
            groupBox1.SuspendLayout();
            statusStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // menuStrip1
            // 
            menuStrip1.Items.AddRange(new ToolStripItem[] { fileToolStripMenuItem, editToolStripMenuItem, helpToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Size = new Size(800, 24);
            menuStrip1.TabIndex = 0;
            menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            fileToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { exitToolStripMenuItem });
            fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            fileToolStripMenuItem.Size = new Size(37, 20);
            fileToolStripMenuItem.Text = "File";
            // 
            // exitToolStripMenuItem
            // 
            exitToolStripMenuItem.Name = "exitToolStripMenuItem";
            exitToolStripMenuItem.Size = new Size(92, 22);
            exitToolStripMenuItem.Text = "Exit";
            exitToolStripMenuItem.Click += exitToolStripMenuItem_Click;
            // 
            // editToolStripMenuItem
            // 
            editToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { settingsToolStripMenuItem, notificationsToolStripMenuItem });
            editToolStripMenuItem.Name = "editToolStripMenuItem";
            editToolStripMenuItem.Size = new Size(39, 20);
            editToolStripMenuItem.Text = "Edit";
            // 
            // settingsToolStripMenuItem
            // 
            settingsToolStripMenuItem.Name = "settingsToolStripMenuItem";
            settingsToolStripMenuItem.Size = new Size(142, 22);
            settingsToolStripMenuItem.Text = "Settings";
            settingsToolStripMenuItem.Click += settingsToolStripMenuItem_Click;
            // 
            // notificationsToolStripMenuItem
            // 
            notificationsToolStripMenuItem.Name = "notificationsToolStripMenuItem";
            notificationsToolStripMenuItem.Size = new Size(142, 22);
            notificationsToolStripMenuItem.Text = "Notifications";
            notificationsToolStripMenuItem.Click += notificationsToolStripMenuItem_Click;
            // 
            // helpToolStripMenuItem
            // 
            helpToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { aboutToolStripMenuItem });
            helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            helpToolStripMenuItem.Size = new Size(44, 20);
            helpToolStripMenuItem.Text = "Help";
            // 
            // aboutToolStripMenuItem
            // 
            aboutToolStripMenuItem.Name = "aboutToolStripMenuItem";
            aboutToolStripMenuItem.Size = new Size(107, 22);
            aboutToolStripMenuItem.Text = "About";
            aboutToolStripMenuItem.Click += aboutToolStripMenuItem_Click;
            // 
            // bStart
            // 
            bStart.Location = new Point(28, 38);
            bStart.Name = "bStart";
            bStart.Size = new Size(77, 62);
            bStart.TabIndex = 1;
            bStart.Text = "Start";
            bStart.UseVisualStyleBackColor = true;
            bStart.Click += bStart_Click;
            // 
            // bStop
            // 
            bStop.Location = new Point(148, 38);
            bStop.Name = "bStop";
            bStop.Size = new Size(80, 62);
            bStop.TabIndex = 2;
            bStop.Text = "Stop";
            bStop.UseVisualStyleBackColor = true;
            bStop.Click += bStop_Click_1;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(bStop);
            groupBox1.Controls.Add(bStart);
            groupBox1.Location = new Point(22, 54);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(279, 125);
            groupBox1.TabIndex = 3;
            groupBox1.TabStop = false;
            groupBox1.Text = "Run Control";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(360, 54);
            label1.Name = "label1";
            label1.Size = new Size(100, 15);
            label1.TabIndex = 4;
            label1.Text = "Monitored folder:";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(391, 103);
            label2.Name = "label2";
            label2.Size = new Size(69, 15);
            label2.TabIndex = 6;
            label2.Text = "Output File:";
            // 
            // txtAlert
            // 
            txtAlert.BackColor = Color.Black;
            txtAlert.Font = new Font("Consolas", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtAlert.ForeColor = Color.LimeGreen;
            txtAlert.Location = new Point(22, 277);
            txtAlert.Name = "txtAlert";
            txtAlert.Size = new Size(708, 113);
            txtAlert.TabIndex = 8;
            txtAlert.Text = "";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(22, 249);
            label3.Name = "label3";
            label3.Size = new Size(58, 15);
            label3.TabIndex = 9;
            label3.Text = "Messages";
            // 
            // txtMonFolder
            // 
            txtMonFolder.BackColor = SystemColors.Control;
            txtMonFolder.BorderStyle = BorderStyle.None;
            txtMonFolder.Enabled = false;
            txtMonFolder.Font = new Font("Consolas", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtMonFolder.Location = new Point(466, 46);
            txtMonFolder.Multiline = true;
            txtMonFolder.Name = "txtMonFolder";
            txtMonFolder.Size = new Size(258, 55);
            txtMonFolder.TabIndex = 10;
            // 
            // txtOutputFile
            // 
            txtOutputFile.BackColor = SystemColors.Control;
            txtOutputFile.BorderStyle = BorderStyle.None;
            txtOutputFile.Enabled = false;
            txtOutputFile.Font = new Font("Consolas", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtOutputFile.Location = new Point(466, 107);
            txtOutputFile.Multiline = true;
            txtOutputFile.Name = "txtOutputFile";
            txtOutputFile.Size = new Size(258, 51);
            txtOutputFile.TabIndex = 11;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(22, 198);
            label4.Name = "label4";
            label4.Size = new Size(87, 15);
            label4.TabIndex = 12;
            label4.Text = "Scan freq (sec):";
            // 
            // lblScanFreq
            // 
            lblScanFreq.AutoSize = true;
            lblScanFreq.Location = new Point(120, 198);
            lblScanFreq.Name = "lblScanFreq";
            lblScanFreq.Size = new Size(38, 15);
            lblScanFreq.TabIndex = 13;
            lblScanFreq.Text = "label5";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new Point(411, 164);
            label5.Name = "label5";
            label5.Size = new Size(49, 15);
            label5.TabIndex = 14;
            label5.Text = "Log file:";
            // 
            // txtLogfile
            // 
            txtLogfile.BackColor = SystemColors.Control;
            txtLogfile.BorderStyle = BorderStyle.None;
            txtLogfile.Enabled = false;
            txtLogfile.Font = new Font("Consolas", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtLogfile.Location = new Point(466, 164);
            txtLogfile.Multiline = true;
            txtLogfile.Name = "txtLogfile";
            txtLogfile.Size = new Size(258, 51);
            txtLogfile.TabIndex = 15;
            // 
            // txtHashType
            // 
            txtHashType.AutoSize = true;
            txtHashType.Location = new Point(267, 198);
            txtHashType.Name = "txtHashType";
            txtHashType.Size = new Size(12, 15);
            txtHashType.TabIndex = 16;
            txtHashType.Text = "-";
            // 
            // statusStrip1
            // 
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripStatusLabel1 });
            statusStrip1.Location = new Point(0, 428);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(800, 22);
            statusStrip1.TabIndex = 17;
            statusStrip1.Text = "status";
            // 
            // toolStripStatusLabel1
            // 
            toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            toolStripStatusLabel1.Size = new Size(26, 17);
            toolStripStatusLabel1.Text = "Idle";
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new Point(213, 198);
            label6.Name = "label6";
            label6.Size = new Size(37, 15);
            label6.TabIndex = 18;
            label6.Text = "Hash:";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(label6);
            Controls.Add(statusStrip1);
            Controls.Add(txtHashType);
            Controls.Add(txtLogfile);
            Controls.Add(label5);
            Controls.Add(lblScanFreq);
            Controls.Add(label4);
            Controls.Add(txtOutputFile);
            Controls.Add(txtMonFolder);
            Controls.Add(label3);
            Controls.Add(txtAlert);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(menuStrip1);
            Controls.Add(groupBox1);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MainMenuStrip = menuStrip1;
            MaximizeBox = false;
            Name = "Form1";
            SizeGripStyle = SizeGripStyle.Hide;
            Text = "VeriHash";
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            groupBox1.ResumeLayout(false);
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private MenuStrip menuStrip1;
        private ToolStripMenuItem fileToolStripMenuItem;
        private ToolStripMenuItem exitToolStripMenuItem;
        private ToolStripMenuItem editToolStripMenuItem;
        private ToolStripMenuItem settingsToolStripMenuItem;
        private Button bStart;
        private Button bStop;
        private GroupBox groupBox1;
        private Label label1;
        private Label label2;
        private RichTextBox txtAlert;
        private Label label3;
        private ToolStripMenuItem helpToolStripMenuItem;
        private ToolStripMenuItem aboutToolStripMenuItem;
        private TextBox txtMonFolder;
        private TextBox txtOutputFile;
        private Label label4;
        private Label lblScanFreq;
        private ToolStripMenuItem notificationsToolStripMenuItem;
        private Label label5;
        private TextBox txtLogfile;
        private Label txtHashType;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel toolStripStatusLabel1;
        private Label label6;
    }
}
