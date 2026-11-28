namespace Brightness
{
    partial class BrightnessForm
    {
        private System.ComponentModel.IContainer components = null;
        private ColorBrightnessSlider colorSlider;
        private System.Windows.Forms.FlowLayoutPanel screenListPanel;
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
            this.screenListPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.colorSlider = new ColorBrightnessSlider();
            this.percentLabel = new System.Windows.Forms.Label();
            this.statusLabel = new System.Windows.Forms.Label();
            this.SuspendLayout();
            this.screenListPanel.AutoScroll = true;
            this.screenListPanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.screenListPanel.Location = new System.Drawing.Point(12, 12);
            this.screenListPanel.Name = "screenListPanel";
            this.screenListPanel.Padding = new System.Windows.Forms.Padding(4);
            this.screenListPanel.Size = new System.Drawing.Size(376, 220);
            this.screenListPanel.TabIndex = 0;
            this.screenListPanel.WrapContents = false;
            this.screenListPanel.Anchor = System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;
            this.screenListPanel.Resize += new System.EventHandler(this.screenListPanel_Resize);
            this.colorSlider.Location = new System.Drawing.Point(16, 244);
            this.colorSlider.Name = "colorSlider";
            this.colorSlider.Size = new System.Drawing.Size(320, 48);
            this.colorSlider.TabIndex = 1;
            this.colorSlider.ValueChanged += new System.EventHandler(this.colorSlider_ValueChanged);
            this.colorSlider.Anchor = System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Left;
            this.percentLabel.Location = new System.Drawing.Point(340, 251);
            this.percentLabel.Name = "percentLabel";
            this.percentLabel.Size = new System.Drawing.Size(50, 23);
            this.percentLabel.TabIndex = 2;
            this.percentLabel.Text = "0.0%";
            this.percentLabel.Anchor = System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Right;
            this.statusLabel.Location = new System.Drawing.Point(16, 300);
            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new System.Drawing.Size(368, 36);
            this.statusLabel.TabIndex = 3;
            this.statusLabel.AutoEllipsis = true;
            this.statusLabel.Anchor = System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;
            this.Controls.Add(this.colorSlider);
            this.Controls.Add(this.screenListPanel);
            this.Controls.Add(this.percentLabel);
            this.Controls.Add(this.statusLabel);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(400, 350);
            this.MinimumSize = new System.Drawing.Size(300, 260);
            this.Name = "BrightnessForm";
            this.Text = "Brightness";
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
