using System.Drawing;
using System.Windows.Forms;

namespace WUH.Shared
{
    /// <summary>
    /// The primary ("File") button: filled, 4 px corners and a 10 px folded top-right corner.
    /// It stays a real Button, so Enter, Space, mnemonics and screen readers keep working.
    /// </summary>
    public sealed class FileButton : Button
    {
        private readonly Theme _theme;
        private bool _hover, _down;

        public FileButton(Theme theme)
        {
            _theme = theme;
            // Windows high-contrast mode: let the system draw the button.
            FlatStyle = SystemInformation.HighContrast ? FlatStyle.System : FlatStyle.Flat;
        }

        protected override void OnMouseEnter(System.EventArgs e) { _hover = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(System.EventArgs e) { _hover = _down = false; base.OnMouseLeave(e); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = e.Button == MouseButtons.Left; base.OnMouseDown(e); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; base.OnMouseUp(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var scale = g.DpiX / 96f * (Font.SizeInPoints / 9.75f);
            int r = (int)(4 * scale), f = (int)(10 * scale), w = Width, h = Height;
            var fill = BackColor;
            if (Enabled && fill == _theme.Primary) fill = _down ? _theme.PrimaryPressed : _hover ? _theme.PrimaryHover : fill;

            g.Clear(Parent?.BackColor ?? _theme.Background);
            var folded = Enabled && BackColor == _theme.Primary;
            var shape = new[]
            {
                new Point(r, 0), new Point(folded ? w - f : w - r, 0), new Point(w, folded ? f : r), new Point(w, h - r),
                new Point(w - r, h), new Point(r, h), new Point(0, h - r), new Point(0, r),
            };
            using (var brush = new SolidBrush(fill))
                g.FillPolygon(brush, shape);
            if (folded)
                using (var brush = new SolidBrush(_theme.Fold))
                    g.FillPolygon(brush, new[] { new Point(w - f, 0), new Point(w, f), new Point(w - f, f) });
            if (!Enabled)
                using (var pen = new Pen(_theme.Border))
                    g.DrawRectangle(pen, 0, 0, w - 1, h - 1);

            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, flags);
            if (Focused && ShowFocusCues)
                using (var pen = new Pen(_theme.OnPrimary, 2))
                    g.DrawRectangle(pen, 4, 4, w - 9, h - 9);
        }
    }
}
