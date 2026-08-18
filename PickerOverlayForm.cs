using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PixelPicker
{
    public class PickerOverlayForm : Form
    {
        private const int LoupeSize = 128;
        private const int Zoom = 8;

        private readonly Bitmap _screen;
        private readonly Point _origin;
        private Point _cursor;
        private bool _cancelled = true;
        private Color _pickedColor;

        public bool Cancelled
        {
            get { return _cancelled; }
        }

        public Color PickedColor
        {
            get { return _pickedColor; }
        }

        public PickerOverlayForm(Bitmap screen, Point origin)
        {
            _screen = screen;
            _origin = origin;

            Rectangle vs = SystemInformation.VirtualScreen;
            SetBounds(vs.X, vs.Y, vs.Width, vs.Height);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            StartPosition = FormStartPosition.Manual;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _cursor = Cursor.Position;
            Activate();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _cursor = PointToScreen(e.Location);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButtons.Left)
            {
                Point p = PointToScreen(e.Location);
                int x = Math.Max(0, Math.Min(_screen.Width - 1, p.X - _origin.X));
                int y = Math.Max(0, Math.Min(_screen.Height - 1, p.Y - _origin.Y));
                _pickedColor = _screen.GetPixel(x, y);
                _cancelled = false;
                DialogResult = DialogResult.OK;
            }
            else
            {
                _cancelled = true;
                DialogResult = DialogResult.Cancel;
            }

            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                _cancelled = true;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_screen == null || ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            g.DrawImage(_screen, 0, 0);
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(130, 12, 14, 18)))
                g.FillRectangle(dim, ClientRectangle);

            int cx = _cursor.X - Left;
            int cy = _cursor.Y - Top;

            using (Pen cross = new Pen(Color.FromArgb(140, 255, 255, 255), 1f))
            {
                g.DrawLine(cross, 0, cy, ClientSize.Width, cy);
                g.DrawLine(cross, cx, 0, cx, ClientSize.Height);
            }

            int bx = _cursor.X - _origin.X;
            int by = _cursor.Y - _origin.Y;
            bx = Math.Max(0, Math.Min(_screen.Width - 1, bx));
            by = Math.Max(0, Math.Min(_screen.Height - 1, by));

            int srcSize = LoupeSize / Zoom;
            int sx0 = Math.Max(0, Math.Min(_screen.Width - srcSize, bx - srcSize / 2));
            int sy0 = Math.Max(0, Math.Min(_screen.Height - srcSize, by - srcSize / 2));
            Rectangle src = new Rectangle(sx0, sy0, srcSize, srcSize);

            int lx = cx + 16;
            int ly = cy + 16;
            if (lx + LoupeSize > ClientSize.Width) lx = cx - LoupeSize - 16;
            if (ly + LoupeSize > ClientSize.Height) ly = cy - LoupeSize - 16;
            Rectangle loupe = new Rectangle(lx, ly, LoupeSize, LoupeSize);

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(_screen, loupe, src, GraphicsUnit.Pixel);

            using (Pen grid = new Pen(Color.FromArgb(60, 255, 255, 255), 1f))
            {
                for (int i = 1; i < Zoom; i++)
                {
                    int gx = loupe.Left + i * (LoupeSize / Zoom);
                    int gy = loupe.Top + i * (LoupeSize / Zoom);
                    g.DrawLine(grid, gx, loupe.Top, gx, loupe.Bottom);
                    g.DrawLine(grid, loupe.Left, gy, loupe.Right, gy);
                }
            }

            Rectangle centerPixel = new Rectangle(
                loupe.Left + LoupeSize / 2 - srcSize / 2,
                loupe.Top + LoupeSize / 2 - srcSize / 2,
                srcSize, srcSize);
            using (Pen accent = new Pen(Color.FromArgb(80, 180, 255), 2f))
                g.DrawRectangle(accent, centerPixel);

            using (Pen border = new Pen(Color.White, 1f))
                g.DrawRectangle(border, loupe);
            using (Pen outer = new Pen(Color.FromArgb(20, 22, 26), 1f))
                g.DrawRectangle(outer, loupe.X - 1, loupe.Y - 1, loupe.Width + 1, loupe.Height + 1);

            Color c = _screen.GetPixel(bx, by);
            string line1 = "RGB(" + c.R + ", " + c.G + ", " + c.B + ")";
            string line2 = ColorMath.ToHex(c);
            using (Font font = new Font("Consolas", 11f, FontStyle.Bold))
            {
                SizeF size1 = g.MeasureString(line1, font);
                SizeF size2 = g.MeasureString(line2, font);
                float w = Math.Max(size1.Width, size2.Width) + 24;
                float h = size1.Height + size2.Height + 22;
                float ix = loupe.Left;
                float iy = ly > 20 ? ly - h - 8 : ly + LoupeSize + 8;
                if (ix + w > ClientSize.Width) ix = ClientSize.Width - w - 4;

                RectangleF info = new RectangleF(ix, iy, w, h);
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(215, 24, 26, 30)))
                    g.FillRectangle(bg, info.X, info.Y, info.Width, info.Height);
                using (Pen border = new Pen(Color.FromArgb(80, 90, 100), 1f))
                    g.DrawRectangle(border, info.X, info.Y, info.Width, info.Height);

                using (SolidBrush text = new SolidBrush(Color.White))
                {
                    g.DrawString(line1, font, text, info.X + 12, info.Y + 8);
                    g.DrawString(line2, font, text, info.X + 12, info.Y + 8 + size1.Height + 2);
                }
            }

            string hint = "左键取色    右键 / Esc 取消";
            using (Font hintFont = new Font("Microsoft YaHei UI", 10f))
            {
                SizeF hs = g.MeasureString(hint, hintFont);
                float hx = (ClientSize.Width - hs.Width) / 2f;
                float hy = ClientSize.Height - hs.Height - 14;
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(180, 20, 22, 26)))
                    g.FillRectangle(bg, hx - 14, hy - 6, hs.Width + 28, hs.Height + 12);
                using (SolidBrush text = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                    g.DrawString(hint, hintFont, text, hx, hy);
            }
        }
    }
}
