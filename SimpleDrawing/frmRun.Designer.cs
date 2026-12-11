namespace SimpleDrawing
{
    partial class frmRun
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
            this.components = new System.ComponentModel.Container();
            this.tbStart = new System.Windows.Forms.TextBox();
            this.tbStop = new System.Windows.Forms.TextBox();
            this.tbStep = new System.Windows.Forms.TextBox();
            this.cbMethod = new System.Windows.Forms.ComboBox();
            this.lblStart = new System.Windows.Forms.Label();
            this.lblStop = new System.Windows.Forms.Label();
            this.lblSteps = new System.Windows.Forms.Label();
            this.lblMethod = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            this.btnOk = new System.Windows.Forms.Button();
            this.btnCansel = new System.Windows.Forms.Button();
            this.errorProvider = new System.Windows.Forms.ErrorProvider(this.components);
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
            this.SuspendLayout();
            //
            // lblStart
            //
            this.lblStart.Location = new System.Drawing.Point(12, 15);
            this.lblStart.Name = "lblStart";
            this.lblStart.Size = new System.Drawing.Size(130, 17);
            this.lblStart.Text = "Start time:";
            //
            // tbStart
            //
            this.tbStart.Location = new System.Drawing.Point(150, 12);
            this.tbStart.Name = "tbStart";
            this.tbStart.Size = new System.Drawing.Size(220, 24);
            this.tbStart.TabIndex = 0;
            this.tbStart.Text = "0";
            //
            // lblStop
            //
            this.lblStop.Location = new System.Drawing.Point(12, 45);
            this.lblStop.Name = "lblStop";
            this.lblStop.Size = new System.Drawing.Size(130, 17);
            this.lblStop.Text = "Stop time:";
            //
            // tbStop
            //
            this.tbStop.Location = new System.Drawing.Point(150, 42);
            this.tbStop.Name = "tbStop";
            this.tbStop.Size = new System.Drawing.Size(220, 24);
            this.tbStop.TabIndex = 1;
            this.tbStop.Text = "12";
            //
            // lblSteps
            //
            this.lblSteps.Location = new System.Drawing.Point(12, 75);
            this.lblSteps.Name = "lblSteps";
            this.lblSteps.Size = new System.Drawing.Size(130, 17);
            this.lblSteps.Text = "DT (time step):";
            //
            // tbStep
            //
            this.tbStep.Location = new System.Drawing.Point(150, 72);
            this.tbStep.Name = "tbStep";
            this.tbStep.Size = new System.Drawing.Size(220, 24);
            this.tbStep.TabIndex = 2;
            this.tbStep.Text = "1";
            //
            // lblMethod
            //
            this.lblMethod.Location = new System.Drawing.Point(12, 105);
            this.lblMethod.Name = "lblMethod";
            this.lblMethod.Size = new System.Drawing.Size(130, 17);
            this.lblMethod.Text = "Integration method:";
            //
            // cbMethod
            //
            this.cbMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbMethod.Items.AddRange(new object[] {
            "Euler",
            "Runge-Kutta 4"});
            this.cbMethod.Location = new System.Drawing.Point(150, 102);
            this.cbMethod.Name = "cbMethod";
            this.cbMethod.Size = new System.Drawing.Size(220, 24);
            this.cbMethod.TabIndex = 3;
            //
            // panel1
            //
            this.panel1.BackColor = System.Drawing.Color.White;
            this.panel1.Controls.Add(this.btnOk);
            this.panel1.Controls.Add(this.btnCansel);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel1.Location = new System.Drawing.Point(0, 140);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(396, 47);
            this.panel1.TabIndex = 4;
            //
            // btnOk
            //
            this.btnOk.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnOk.Location = new System.Drawing.Point(228, 12);
            this.btnOk.Name = "btnOk";
            this.btnOk.Size = new System.Drawing.Size(75, 23);
            this.btnOk.TabIndex = 5;
            this.btnOk.Text = "Run";
            this.btnOk.UseVisualStyleBackColor = true;
            this.btnOk.Click += new System.EventHandler(this.btnOk_Click);
            //
            // btnCansel
            //
            this.btnCansel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnCansel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCansel.Location = new System.Drawing.Point(309, 12);
            this.btnCansel.Name = "btnCansel";
            this.btnCansel.Size = new System.Drawing.Size(75, 23);
            this.btnCansel.TabIndex = 6;
            this.btnCansel.Text = "Cancel";
            this.btnCansel.UseVisualStyleBackColor = true;
            //
            // errorProvider
            //
            this.errorProvider.ContainerControl = this;
            //
            // frmRun
            //
            this.AcceptButton = this.btnOk;
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnCansel;
            this.ClientSize = new System.Drawing.Size(396, 187);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.cbMethod);
            this.Controls.Add(this.lblMethod);
            this.Controls.Add(this.tbStep);
            this.Controls.Add(this.lblSteps);
            this.Controls.Add(this.tbStop);
            this.Controls.Add(this.lblStop);
            this.Controls.Add(this.tbStart);
            this.Controls.Add(this.lblStart);
            this.Font = new System.Drawing.Font("Tahoma", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "frmRun";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Run Specs";
            this.panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox tbStart;
        private System.Windows.Forms.TextBox tbStop;
        private System.Windows.Forms.TextBox tbStep;
        private System.Windows.Forms.ComboBox cbMethod;
        private System.Windows.Forms.Label lblStart;
        private System.Windows.Forms.Label lblStop;
        private System.Windows.Forms.Label lblSteps;
        private System.Windows.Forms.Label lblMethod;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Button btnOk;
        private System.Windows.Forms.Button btnCansel;
        private System.Windows.Forms.ErrorProvider errorProvider;
    }
}
