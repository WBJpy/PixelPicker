using System;
using System.Drawing;
using System.Windows.Forms;

namespace PixelPicker
{
    public class TitleIconButton : Control
    {
        public enum IconKind
        {
            Minimize,
            Close
        }

        private readonly IconKind _kind;
        private bool _hover;
        private bool _pressed;

        public TitleIconButton(IconKind kind)
        {
            _kind = kind;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
            Size = new Size(26, 26);
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Color bg = _pressed ? Color.FromArgb(38, 42, 48)
                      : _hover ? Color.FromArgb(45, 49, 56)
                      : Color.FromArgb(35, 38, 44);
            using (SolidBrush brush = new SolidBrush(bg))
                g.FillRectangle(brush, ClientRectangle);

            using (Pen pen = new Pen(Color.FromArgb(205, 226, 229, 233), 1.6f))
            {
                if (_kind == IconKind.Minimize)
                {
                    g.DrawLine(pen, Width / 2 - 5, Height / 2, Width / 2 + 5, Height / 2);
                }
                else
                {
                    g.DrawLine(pen, Width / 2 - 5, Height / 2 - 5, Width / 2 + 5, Height / 2 + 5);
                    g.DrawLine(pen, Width / 2 - 5, Height / 2 + 5, Width / 2 + 5, Height / 2 - 5);
                }
            }
        }
    }
}
