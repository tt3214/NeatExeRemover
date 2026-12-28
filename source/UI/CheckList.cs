using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using WUH.Shared;

namespace NeatExeRemover.UI
{
    /// <summary>A themed details list with check boxes and heading rows (the shared list has neither).</summary>
    internal sealed class CheckList : ListView
    {
        private readonly Theme _theme;
        private readonly Font _bold;

        public CheckList(Theme theme, Font font)
        {
            _theme = theme;
            Font = font;
            _bold = new Font(font, FontStyle.Bold);
            View = View.Details;
            CheckBoxes = true;
            FullRowSelect = true;
            HideSelection = false;
            MultiSelect = false;
            BorderStyle = BorderStyle.FixedSingle;
            HeaderStyle = ColumnHeaderStyle.Nonclickable;
            BackColor = theme.InputBackground;
            ForeColor = theme.Text;
            OwnerDraw = true;
            DoubleBuffered = true;
            ShowItemToolTips = true;
        }

        /// <summary>A heading row is one whose Tag is not a finding; ticking it ticks everything below it.</summary>
        public static bool IsHeading(ListViewItem item) => item.Tag is string;

        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            using (var bg = new SolidBrush(_theme.Surface)) e.Graphics.FillRectangle(bg, e.Bounds);
            using (var line = new Pen(_theme.Border)) e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, _bold, Rectangle.Inflate(e.Bounds, -6, 0), _theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnDrawItem(DrawListViewItemEventArgs e) { }

        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            var heading = IsHeading(e.Item);
            var selected = e.Item.Selected;
            var back = selected ? _theme.Primary : heading ? _theme.Surface : _theme.InputBackground;
            var fore = selected ? _theme.OnPrimary : e.ColumnIndex == 0 ? _theme.Text : _theme.MutedText;
            var bounds = e.Bounds;
            if (e.ColumnIndex == 0) bounds.Width = Columns[0].Width; // Windows reports the whole row for column 0
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, bounds);
            var text = Rectangle.Inflate(bounds, -6, 0);
            if (e.ColumnIndex == 0)
            {
                var state = e.Item.Checked ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal;
                var glyph = CheckBoxRenderer.GetGlyphSize(e.Graphics, state);
                CheckBoxRenderer.DrawCheckBox(e.Graphics, new Point(bounds.Left + 4, bounds.Top + (bounds.Height - glyph.Height) / 2), state);
                var indent = glyph.Width + (heading ? 10 : 22);
                text = new Rectangle(bounds.Left + indent, bounds.Top, Math.Max(0, bounds.Width - indent - 4), bounds.Height);
            }
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, heading ? _bold : Font, text, fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnItemChecked(ItemCheckedEventArgs e)
        {
            base.OnItemChecked(e);
            if (IsHandleCreated && e.Item.Index >= 0) Invalidate(e.Item.Bounds);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _bold.Dispose();
            base.Dispose(disposing);
        }
    }
}
