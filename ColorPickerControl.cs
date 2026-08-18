using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PixelPicker
{
    public class ColorPickerControl : Control
    {
        private const int HueBarWidth = 14;
        private const int Gap = 10;
        private const int Pad = 6;

        private double _hue = 210.0;
        private double _sat = 0.5;
        private double _val = 1.0;
        private int _svWidth;
        private int _svHeight;
        private Bitmap _svBitmap;
        private Bitmap _hueBitmap;

        public event EventHandler ColorChanged;

        public ColorPickerControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Cursor = Cursors.Cross;
            TabStop = true;
        }

        public Color GetColor()
        {
            int r, g, b;
            ColorMath.HsvToRgb(_hue, _sat, _val, out r, out g, out b);
            return Color.FromArgb(255, r, g, b);
        }

        public void SetHsv(double h, double s, double v)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            s = Math.Max(0.0, Math.Min(1.0, s));
            v = Math.Max(0.0, Math.Min(1.0, v));

            bool hueChanged = Math.Abs(h - _hue) > 0.001;
            _hue = h;
            _sat = s;
            _val = v;

            if (hueChanged && _svBitmap != null)
                FillSv();

            Invalidate();
            if (ColorChanged != null)
                ColorChanged(this, EventArgs.Empty);
        }

        private Rectangle SvRect
        {
            get { return new Rectangle(Pad, Pad, _svWidth, _svHeight); }
        }

        private Rectangle HueRect
        {
            get { return new Rectangle(Pad + _svWidth + Gap, Pad, HueBarWidth, _svHeight); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RebuildBitmaps();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle sr = SvRect;
            Rectangle hr = HueRect;
            if (_svBitmap == null || _hueBitmap == null || sr.Width <= 0 || sr.Height <= 0)
                return;

            g.DrawImage(_svBitmap, sr);
            g.DrawImage(_hueBitmap, hr);

            int mx = sr.X + (int)(_sat * (sr.Width - 1));
            int my = sr.Y + (int)((1.0 - _val) * (sr.Height - 1));

            using (Pen white = new Pen(Color.White, 2f))
                g.DrawEllipse(white, mx - 6, my - 6, 12, 12);
            using (Pen dark = new Pen(Color.FromArgb(30, 32, 38), 1f))
                g.DrawEllipse(dark, mx - 7, my - 7, 14, 14);

            int hy = hr.Y + (int)(_hue / 360.0 * (hr.Height - 1));
            Point[] tri =
            {
                new Point(hr.X - 5, hy - 4),
                new Point(hr.X - 5, hy + 4),
                new Point(hr.X + 2, hy)
            };
            using (SolidBrush fill = new SolidBrush(Color.White))
                g.FillPolygon(fill, tri);
            using (Pen dark = new Pen(Color.FromArgb(30, 32, 38), 1f))
                g.DrawPolygon(dark, tri);

            using (Pen border = new Pen(Color.FromArgb(55, 59, 66), 1f))
            {
                g.DrawRectangle(border, sr.X, sr.Y, sr.Width - 1, sr.Height - 1);
                g.DrawRectangle(border, hr.X, hr.Y, hr.Width - 1, hr.Height - 1);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                UpdateFromPoint(e.Location);
                Capture = true;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                UpdateFromPoint(e.Location);
            base.OnMouseMove(e);
        }

        private void UpdateFromPoint(Point p)
        {
            Rectangle sr = SvRect;
            Rectangle hr = HueRect;

            if (sr.Contains(p))
            {
                double s = (double)(p.X - sr.X) / Math.Max(1, sr.Width - 1);
                double v = 1.0 - (double)(p.Y - sr.Y) / Math.Max(1, sr.Height - 1);
                s = Math.Max(0.0, Math.Min(1.0, s));
                v = Math.Max(0.0, Math.Min(1.0, v));
                if (Math.Abs(s - _sat) > 0.0005 || Math.Abs(v - _val) > 0.0005)
                    SetHsv(_hue, s, v);
            }
            else if (hr.Contains(p))
            {
                double h = (double)(p.Y - hr.Y) / Math.Max(1, hr.Height - 1) * 360.0;
                h = ((h % 360.0) + 360.0) % 360.0;
                if (Math.Abs(h - _hue) > 0.05)
                    SetHsv(h, _sat, _val);
            }
        }

        private void RebuildBitmaps()
        {
            _svWidth = Math.Max(40, Width - 2 * Pad - HueBarWidth - Gap);
            _svHeight = Math.Max(40, Height - 2 * Pad);

            if (_svBitmap != null) _svBitmap.Dispose();
            if (_hueBitmap != null) _hueBitmap.Dispose();

            _svBitmap = new Bitmap(_svWidth, _svHeight, PixelFormat.Format32bppArgb);
            _hueBitmap = new Bitmap(HueBarWidth, _svHeight, PixelFormat.Format32bppArgb);

            FillSv();
            FillHue();
            Invalidate();
        }

        private void FillSv()
        {
            if (_svBitmap == null || _svWidth <= 0 || _svHeight <= 0)
                return;

            BitmapData data = _svBitmap.LockBits(new Rectangle(0, 0, _svWidth, _svHeight),
                ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] buffer = new byte[stride * _svHeight];

                for (int y = 0; y < _svHeight; y++)
                {
                    double v = 1.0 - (double)y / (_svHeight - 1);
                    int row = y * stride;
                    for (int x = 0; x < _svWidth; x++)
                    {
                        double s = (double)x / (_svWidth - 1);
                        int r, g, b;
                        ColorMath.HsvToRgb(_hue, s, v, out r, out g, out b);
                        int p = row + x * 4;
                        buffer[p] = (byte)b;
                        buffer[p + 1] = (byte)g;
                        buffer[p + 2] = (byte)r;
                        buffer[p + 3] = 255;
                    }
                }

                Marshal.Copy(buffer, 0, data.Scan0, buffer.Length);
            }
            finally
            {
                _svBitmap.UnlockBits(data);
            }
        }

        private void FillHue()
        {
            if (_hueBitmap == null || _svHeight <= 0)
                return;

            BitmapData data = _hueBitmap.LockBits(new Rectangle(0, 0, HueBarWidth, _svHeight),
                ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] buffer = new byte[stride * _svHeight];

                for (int y = 0; y < _svHeight; y++)
                {
                    double h = (double)y / (_svHeight - 1) * 360.0;
                    int r, g, b;
                    ColorMath.HsvToRgb(h, 1.0, 1.0, out r, out g, out b);
                    int row = y * stride;
                    for (int x = 0; x < HueBarWidth; x++)
                    {
                        int p = row + x * 4;
                        buffer[p] = (byte)b;
                        buffer[p + 1] = (byte)g;
                        buffer[p + 2] = (byte)r;
                        buffer[p + 3] = 255;
                    }
                }

                Marshal.Copy(buffer, 0, data.Scan0, buffer.Length);
            }
            finally
            {
                _hueBitmap.UnlockBits(data);
            }
        }
    }
}
