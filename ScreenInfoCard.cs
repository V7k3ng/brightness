using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Brightness
{
    public sealed class ScreenInfoCard : Control
    {
        private bool selected;
        private bool darkMode;
        private string brightnessText;

        public ScreenInfoCard(Screen screen, string screenName, Color accentColor)
        {
            Screen = screen;
            AccentColor = accentColor;
            ScreenName = screenName;
            Resolution = string.Format("{0} x {1}", screen.Bounds.Width, screen.Bounds.Height);
            brightnessText = "Brightness -- / --";
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.ListItem;
            AccessibleName = screenName;
            Size = new Size(340, 82);
        }

        public event EventHandler Selected;

        public Screen Screen { get; private set; }
        public Color AccentColor { get; private set; }
        public string ScreenName { get; private set; }
        public string Resolution { get; private set; }

        public bool IsSelected
        {
            get { return selected; }
            set
            {
                if (selected == value)
                    return;
                selected = value;
                Invalidate();
            }
        }

        public void SetTheme(bool useDarkMode)
        {
            darkMode = useDarkMode;
            BackColor = darkMode ? Color.FromArgb(38, 40, 45) : Color.White;
            ForeColor = darkMode ? Color.FromArgb(242, 243, 245) : Color.FromArgb(35, 38, 42);
            Invalidate();
        }

        public void SetBrightness(double? currentPercent, double? originalPercent)
        {
            brightnessText = currentPercent.HasValue && originalPercent.HasValue
                ? string.Format(
                    "Brightness {0:0.0}% / {1:0.0}%",
                    currentPercent.Value,
                    originalPercent.Value)
                : "Brightness -- / --";
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(1, 1, ClientSize.Width - 3, ClientSize.Height - 3);
            using (GraphicsPath path = CreateRoundedRectangle(bounds, 10))
            using (SolidBrush background = new SolidBrush(BackColor))
            using (Pen outline = new Pen(
                selected ? AccentColor : (darkMode ? Color.FromArgb(75, 78, 84) : Color.FromArgb(222, 225, 230)),
                selected ? 2f : 1f))
            using (SolidBrush accent = new SolidBrush(AccentColor))
            using (SolidBrush titleBrush = new SolidBrush(ForeColor))
            using (SolidBrush detailBrush = new SolidBrush(
                darkMode ? Color.FromArgb(190, 195, 202) : Color.FromArgb(100, 106, 115)))
            using (GraphicsPath accentPath = CreateRoundedRectangle(
                new Rectangle(2, 12, 4, ClientSize.Height - 24), 2))
            {
                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(outline, path);
                e.Graphics.FillPath(accent, accentPath);

                using (Font titleFont = new Font(Font, FontStyle.Bold))
                {
                    e.Graphics.DrawString(ScreenName, titleFont, titleBrush, 16, 12);
                }

                e.Graphics.DrawString(Resolution, Font, detailBrush, 16, 37);
                SizeF brightnessSize = e.Graphics.MeasureString(brightnessText, Font);
                e.Graphics.DrawString(
                    brightnessText,
                    Font,
                    detailBrush,
                    Math.Max(16, ClientSize.Width - brightnessSize.Width - 16),
                    37);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            EventHandler handler = Selected;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
