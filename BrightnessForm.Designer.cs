namespace Brightness
{
    partial class BrightnessForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TrackBar trackBar1;
        private System.Windows.Forms.ComboBox screenComboBox;
        private System.Windows.Forms.Label percentLabel;
        private System.Windows.Forms.Label statusLabel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.trackBar1 = new System.Windows.Forms.TrackBar();
            this.screenComboBox = new System.Windows.Forms.ComboBox();
            this.percentLabel = new System.Windows.Forms.Label();
            this.statusLabel = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar1)).BeginInit();
            this.SuspendLayout();
            this.screenComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.screenComboBox.FormattingEnabled = true;
            this.screenComboBox.Location = new System.Drawing.Point(16, 16);
            this.screenComboBox.Name = "screenComboBox";
            this.screenComboBox.Size = new System.Drawing.Size(368, 21);
            this.screenComboBox.TabIndex = 0;
            this.screenComboBox.SelectedIndexChanged += new System.EventHandler(this.screenComboBox_SelectedIndexChanged);
            this.trackBar1.Location = new System.Drawing.Point(16, 48);
            this.trackBar1.Maximum = 1000;
            this.trackBar1.TickFrequency = 100;
            this.trackBar1.SmallChange = 1;
            this.trackBar1.LargeChange = 10;
            this.trackBar1.Name = "trackBar1";
            this.trackBar1.Size = new System.Drawing.Size(320, 45);
            this.trackBar1.TabIndex = 1;
            this.trackBar1.Scroll += new System.EventHandler(this.trackBar1_Scroll);
            this.percentLabel.Location = new System.Drawing.Point(340, 55);
            this.percentLabel.Name = "percentLabel";
            this.percentLabel.Size = new System.Drawing.Size(50, 23);
            this.percentLabel.TabIndex = 2;
            this.percentLabel.Text = "0%";
            this.statusLabel.Location = new System.Drawing.Point(16, 96);
            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new System.Drawing.Size(368, 36);
            this.statusLabel.TabIndex = 3;
            this.statusLabel.AutoEllipsis = true;
            this.Controls.Add(this.trackBar1);
            this.Controls.Add(this.screenComboBox);
            this.Controls.Add(this.percentLabel);
            this.Controls.Add(this.statusLabel);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(400, 145);
            this.Name = "BrightnessForm";
            this.Text = "Brightness";
            ((System.ComponentModel.ISupportInitialize)(this.trackBar1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}