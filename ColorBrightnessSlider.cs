using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Brightness
{
    public sealed class ColorBrightnessSlider : Control
    {
        private const int MaximumValue = 1000;
        private const int ThumbRadius = 8;
        private int value = 500;
        private bool isDragging;

        private static readonly ColorBlend Rainbow = new ColorBlend
        {
            Colors = new[]
            {
                Color.FromArgb(0, 90, 255),
                Color.Cyan,
                Color.Lime,
                Color.Yellow,
                Color.FromArgb(255, 145, 0),
                Color.Red
            },
            Positions = new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f }
        };

        public ColorBrightnessSlider()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);
            TabStop = true;
            AccessibleRole = AccessibleRole.Slider;
            AccessibleName = "Color brightness";
            MinimumSize = new Size(80, 48);
            Size = new Size(320, 48);
        }

        public event EventHandler ValueChanged;

        public int Value
        {
            get { return value; }
            set
            {
                int newValue = Math.Max(0, Math.Min(MaximumValue, value));
                if (this.value == newValue)
                    return;

                this.value = newValue;
                Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            const int trackHeight = 16;
            int trackLeft = ThumbRadius;
            int trackWidth = Math.Max(1, ClientSize.Width - ThumbRadius * 2);
            int trackTop = 6;
            var trackBounds = new Rectangle(trackLeft, trackTop, trackWidth, trackHeight);

            using (var trackPath = CreateRoundedRectangle(trackBounds, trackHeight / 2))
            using (var gradient = new LinearGradientBrush(
                trackBounds, Color.Blue, Color.Red, LinearGradientMode.Horizontal))
            using (var darkOverlay = new SolidBrush(Color.FromArgb(165, Color.Black)))
            {
                gradient.InterpolationColors = Rainbow;
                e.Graphics.FillPath(gradient, trackPath);

                int thumbX = GetThumbX(trackLeft, trackWidth);
                var unselected = new Rectangle(
                    thumbX, trackTop, trackBounds.Right - thumbX, trackHeight);
                if (unselected.Width > 0)
                {
                    GraphicsState state = e.Graphics.Save();
                    e.Graphics.SetClip(trackPath);
                    e.Graphics.FillRectangle(darkOverlay, unselected);
                    e.Graphics.Restore(state);
                }

                using (var thumbBrush = new SolidBrush(Color.White))
                using (var thumbOutline = new Pen(Color.FromArgb(90, 0, 0, 0), 1))
                {
                    var thumb = new Rectangle(
                        thumbX - ThumbRadius, trackTop - 3, ThumbRadius * 2, trackHeight + 6);
                    e.Graphics.FillEllipse(thumbBrush, thumb);
                    e.Graphics.DrawEllipse(thumbOutline, thumb);
                }

                if (isDragging)
                {
                    string percentage = (value / 10.0).ToString("0.0") + "%";
                    SizeF textSize = e.Graphics.MeasureString(percentage, Font);
                    float bubbleX = Math.Max(0, Math.Min(
                        ClientSize.Width - textSize.Width - 12,
                        thumbX - textSize.Width / 2 - 6));
                    var bubble = new RectangleF(bubbleX, 27, textSize.Width + 12, 20);
                    using (var bubbleBrush = new SolidBrush(ForeColor))
                    using (var textBrush = new SolidBrush(BackColor))
                    using (var bubblePath = CreateRoundedRectangle(
                        Rectangle.Round(bubble), 6))
                    {
                        e.Graphics.FillPath(bubbleBrush, bubblePath);
                        e.Graphics.DrawString(
                            percentage, Font, textBrush, bubble.X + 6, bubble.Y + 2);
                    }
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled)
                return;

            Focus();
            isDragging = true;
            Capture = true;
            SetValueFromMouse(e.X);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (isDragging)
                SetValueFromMouse(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !isDragging)
                return;

            SetValueFromMouse(e.X);
            isDragging = false;
            Capture = false;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Down:
                    Value--;
                    e.Handled = true;
                    break;
                case Keys.Right:
                case Keys.Up:
                    Value++;
                    e.Handled = true;
                    break;
                case Keys.PageDown:
                    Value -= 10;
                    e.Handled = true;
                    break;
                case Keys.PageUp:
                    Value += 10;
                    e.Handled = true;
                    break;
                case Keys.Home:
                    Value = 0;
                    e.Handled = true;
                    break;
                case Keys.End:
                    Value = MaximumValue;
                    e.Handled = true;
                    break;
            }

            base.OnKeyDown(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            if (isDragging)
            {
                isDragging = false;
                Capture = false;
                Invalidate();
            }
        }

        private int GetThumbX(int trackLeft, int trackWidth)
        {
            return trackLeft + (int)Math.Round(trackWidth * value / (double)MaximumValue);
        }

        private void SetValueFromMouse(int x)
        {
            int trackWidth = Math.Max(1, ClientSize.Width - ThumbRadius * 2);
            int position = Math.Max(0, Math.Min(trackWidth, x - ThumbRadius));
            Value = (int)Math.Round(position * MaximumValue / (double)trackWidth);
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
