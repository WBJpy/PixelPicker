using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PixelPicker
{
    public class GradientSlider : Control
    {
        private int _value;
        private int _minimum;
        private int _maximum;
        private Color _startColor;
        private Color _endColor;
        private Color _thumbColor;

        public event EventHandler ValueChanged;

        public GradientSlider()
        {
            _minimum = 0;
            _maximum = 255;
            _startColor = Color.Black;
            _endColor = Color.White;
            _thumbColor = Color.White;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 24;
            Cursor = Cursors.Hand;
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value != v)
                {
                    _value = v;
                    Invalidate();
                    if (ValueChanged != null)
                        ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public int Minimum
        {
            get { return _minimum; }
            set { _minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return _maximum; }
            set { _maximum = value; Invalidate(); }
        }

        public Color StartColor
        {
            get { return _startColor; }
            set { _startColor = value; Invalidate(); }
        }

        public Color EndColor
        {
            get { return _endColor; }
            set { _endColor = value; Invalidate(); }
        }

        public Color ThumbColor
        {
            get { return _thumbColor; }
            set { _thumbColor = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int thumbR = 7;
            int trackTop = Height / 2 - 3;
            Rectangle track = new Rectangle(thumbR + 3, trackTop, Width - 2 * (thumbR + 3) - 2, 6);
            if (track.Width <= 0)
                return;

            using (LinearGradientBrush brush = new LinearGradientBrush(track, _startColor, _endColor, LinearGradientMode.Horizontal))
                g.FillRectangle(brush, track);

            using (Pen pen = new Pen(Color.FromArgb(70, 74, 82)))
                g.DrawRectangle(pen, track);

            int span = _maximum - _minimum;
            int x = track.X + (span == 0 ? 0 : (int)((double)(_value - _minimum) / span * (track.Width - 1)));
            RectangleF thumb = new RectangleF(x - thumbR, Height / 2f - thumbR, thumbR * 2f, thumbR * 2f);

            using (SolidBrush fill = new SolidBrush(_thumbColor))
                g.FillEllipse(fill, thumb);
            using (Pen pen = new Pen(Color.White, 2f))
                g.DrawEllipse(pen, thumb);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                SetFromX(e.X);
                Capture = true;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                SetFromX(e.X);
            base.OnMouseMove(e);
        }

        private void SetFromX(int x)
        {
            int trackLeft = 10;
            int trackWidth = Width - 20 - 2;
            if (trackWidth <= 0)
                return;

            double t = (double)(x - trackLeft) / (trackWidth - 1);
            t = Math.Max(0.0, Math.Min(1.0, t));
            Value = _minimum + (int)Math.Round(t * (_maximum - _minimum));
        }
    }
}
