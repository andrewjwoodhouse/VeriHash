namespace VeriHash
{
    partial class NotificationSettings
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
            cbUseNotifications = new CheckBox();
            grpWebhook = new GroupBox();
            label2 = new Label();
            txtWebhookResponse = new TextBox();
            bTestWebhook = new Button();
            txtWebhookJSON = new TextBox();
            label1 = new Label();
            lblWebhookURL = new Label();
            txtWebhookURL = new TextBox();
            cbWebhook = new CheckBox();
            bOK = new Button();
            bCancel = new Button();
            grpWebhook.SuspendLayout();
            SuspendLayout();
            // 
            // cbUseNotifications
            // 
            cbUseNotifications.AutoSize = true;
            cbUseNotifications.Location = new Point(44, 49);
            cbUseNotifications.Name = "cbUseNotifications";
            cbUseNotifications.Size = new Size(123, 19);
            cbUseNotifications.TabIndex = 1;
            cbUseNotifications.Text = "Send Notifications";
            cbUseNotifications.UseVisualStyleBackColor = true;
            // 
            // grpWebhook
            // 
            grpWebhook.Controls.Add(label2);
            grpWebhook.Controls.Add(txtWebhookResponse);
            grpWebhook.Controls.Add(bTestWebhook);
            grpWebhook.Controls.Add(txtWebhookJSON);
            grpWebhook.Controls.Add(label1);
            grpWebhook.Controls.Add(lblWebhookURL);
            grpWebhook.Controls.Add(txtWebhookURL);
            grpWebhook.Controls.Add(cbWebhook);
            grpWebhook.Location = new Point(44, 97);
            grpWebhook.Name = "grpWebhook";
            grpWebhook.Size = new Size(672, 407);
            grpWebhook.TabIndex = 2;
            grpWebhook.TabStop = false;
            grpWebhook.Text = "Webhook Settings";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(156, 214);
            label2.Name = "label2";
            label2.Size = new Size(57, 15);
            label2.TabIndex = 7;
            label2.Text = "Response";
            // 
            // txtWebhookResponse
            // 
            txtWebhookResponse.Font = new Font("Consolas", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtWebhookResponse.Location = new Point(219, 213);
            txtWebhookResponse.Multiline = true;
            txtWebhookResponse.Name = "txtWebhookResponse";
            txtWebhookResponse.Size = new Size(427, 155);
            txtWebhookResponse.TabIndex = 6;
            // 
            // bTestWebhook
            // 
            bTestWebhook.Location = new Point(571, 185);
            bTestWebhook.Name = "bTestWebhook";
            bTestWebhook.Size = new Size(75, 23);
            bTestWebhook.TabIndex = 5;
            bTestWebhook.Text = "Test";
            bTestWebhook.UseVisualStyleBackColor = true;
            // 
            // txtWebhookJSON
            // 
            txtWebhookJSON.Font = new Font("Consolas", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtWebhookJSON.Location = new Point(219, 66);
            txtWebhookJSON.Multiline = true;
            txtWebhookJSON.Name = "txtWebhookJSON";
            txtWebhookJSON.Size = new Size(427, 112);
            txtWebhookJSON.TabIndex = 4;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(133, 66);
            label1.Name = "label1";
            label1.Size = new Size(80, 15);
            label1.TabIndex = 3;
            label1.Text = "JSON Payload";
            // 
            // lblWebhookURL
            // 
            lblWebhookURL.AutoSize = true;
            lblWebhookURL.Location = new Point(131, 33);
            lblWebhookURL.Name = "lblWebhookURL";
            lblWebhookURL.Size = new Size(82, 15);
            lblWebhookURL.TabIndex = 2;
            lblWebhookURL.Text = "Webhook URL";
            // 
            // txtWebhookURL
            // 
            txtWebhookURL.Font = new Font("Consolas", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            txtWebhookURL.Location = new Point(219, 30);
            txtWebhookURL.Name = "txtWebhookURL";
            txtWebhookURL.Size = new Size(427, 20);
            txtWebhookURL.TabIndex = 1;
            // 
            // cbWebhook
            // 
            cbWebhook.AutoSize = true;
            cbWebhook.Location = new Point(16, 29);
            cbWebhook.Name = "cbWebhook";
            cbWebhook.Size = new Size(77, 19);
            cbWebhook.TabIndex = 0;
            cbWebhook.Text = "Webhook";
            cbWebhook.UseVisualStyleBackColor = true;
            // 
            // bOK
            // 
            bOK.Location = new Point(714, 527);
            bOK.Name = "bOK";
            bOK.Size = new Size(75, 23);
            bOK.TabIndex = 3;
            bOK.Text = "OK";
            bOK.UseVisualStyleBackColor = true;
            bOK.Click += bOK_Click;
            // 
            // bCancel
            // 
            bCancel.Location = new Point(604, 527);
            bCancel.Name = "bCancel";
            bCancel.Size = new Size(75, 23);
            bCancel.TabIndex = 4;
            bCancel.Text = "Cancel";
            bCancel.UseVisualStyleBackColor = true;
            bCancel.Click += bCancel_Click;
            // 
            // NotificationSettings
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(825, 562);
            Controls.Add(bCancel);
            Controls.Add(bOK);
            Controls.Add(grpWebhook);
            Controls.Add(cbUseNotifications);
            Name = "NotificationSettings";
            Text = "Notification Settings";
            grpWebhook.ResumeLayout(false);
            grpWebhook.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private CheckBox cbUseNotifications;
        private GroupBox grpWebhook;
        private TextBox txtWebhookJSON;
        private Label label1;
        private Label lblWebhookURL;
        private TextBox txtWebhookURL;
        private CheckBox cbWebhook;
        private Label label2;
        private TextBox txtWebhookResponse;
        private Button bTestWebhook;
        private Button bOK;
        private Button bCancel;
    }
}