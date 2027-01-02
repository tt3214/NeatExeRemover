using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace WUH.Shared
{
    /// <summary>
    /// Windows draws combo boxes, check boxes, radio buttons and list headers light even in a dark window.
    /// These touch-ups run in dark mode only. The controls stay native, so keyboard use and screen readers
    /// are unchanged. High-contrast mode is left to Windows.
    /// </summary>
    internal static class DarkControls
    {
        public static void Apply(Control root, Theme theme)
        {
            if (!theme.IsDark || SystemInformation.HighContrast) return;
            Visit(root, theme);
        }

        private static void Visit(Control control, Theme theme)
        {
            if (control is ComboBox combo) Combo(combo);
            else if (control is CheckBox check && check.Appearance == Appearance.Normal) Glyph(check, theme, false);
            else if (control is RadioButton radio && radio.Appearance == Appearance.Normal) Glyph(radio, theme, true);
            else if (control is ListView list)
            {
                Header(list, theme);
                ScrollBars(list);
                WhenCreated(list, () => new EmptyArea(list, theme).AssignHandle(list.Handle));
            }
            else if (control is TextBoxBase text && text.Multiline) ScrollBars(text);
            else if (control is NumericUpDown number)
            {
                number.BackColor = theme.InputBackground;
                number.ForeColor = theme.Text;
                Spinner(number, theme);
            }
            else if (control is ListBox || control is TreeView || control is ScrollableControl panel && panel.AutoScroll) ScrollBars(control);
            control.ControlAdded += (s, e) => Visit(e.Control, theme);
            foreach (Control child in control.Controls) Visit(child, theme);
        }

        private static void Combo(ComboBox combo)
        {
            combo.FlatStyle = FlatStyle.Standard; // the Flat style paints a white drop-down button itself
            WhenCreated(combo, () =>
            {
                SetWindowTheme(combo.Handle, "DarkMode_CFD", null);
                var info = new ComboBoxInfo { Size = Marshal.SizeOf(typeof(ComboBoxInfo)) };
                if (GetComboBoxInfo(combo.Handle, ref info) && info.List != IntPtr.Zero)
                    SetWindowTheme(info.List, "DarkMode_Explorer", null); // scroll bar of the open list
            });
        }

        // Paints over the native box; the label and focus rectangle stay as Windows draws them.
        private static void Glyph(ButtonBase button, Theme theme, bool round)
        {
            button.Paint += (s, e) =>
            {
                var size = round
                    ? RadioButtonRenderer.GetGlyphSize(e.Graphics, RadioButtonState.UncheckedNormal)
                    : CheckBoxRenderer.GetGlyphSize(e.Graphics, CheckBoxState.UncheckedNormal);
                var box = new Rectangle(0, (button.Height - size.Height) / 2, size.Width, size.Height);
                var on = round ? ((RadioButton)button).Checked : ((CheckBox)button).CheckState == CheckState.Checked;
                var mixed = !round && ((CheckBox)button).CheckState == CheckState.Indeterminate;
                var accent = button.Enabled ? theme.Primary : theme.MutedText;
                var g = e.Graphics;
                using (var back = new SolidBrush(button.BackColor))
                    g.FillRectangle(back, box);
                var inner = new Rectangle(box.X, box.Y, box.Width - 1, box.Height - 1);
                var smoothing = g.SmoothingMode;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var fill = new SolidBrush(on && !round ? accent : theme.InputBackground))
                using (var border = new Pen(on || mixed ? accent : button.Enabled ? theme.ControlBorder : theme.Border))
                {
                    if (round)
                    {
                        g.FillEllipse(fill, inner);
                        g.DrawEllipse(border, inner);
                        if (on)
                            using (var dot = new SolidBrush(accent))
                                g.FillEllipse(dot, Rectangle.Inflate(inner, -inner.Width / 4, -inner.Height / 4));
                    }
                    else
                    {
                        g.FillRectangle(fill, inner);
                        g.DrawRectangle(border, inner);
                        if (on)
                            using (var tick = new Pen(theme.OnPrimary, Math.Max(1.6f, box.Width / 8f)))
                                g.DrawLines(tick, new[]
                                {
                                    new PointF(box.X + box.Width * .22f, box.Y + box.Height * .50f),
                                    new PointF(box.X + box.Width * .42f, box.Y + box.Height * .70f),
                                    new PointF(box.X + box.Width * .76f, box.Y + box.Height * .28f),
                                });
                        else if (mixed)
                            using (var dash = new SolidBrush(accent))
                                g.FillRectangle(dash, Rectangle.Inflate(inner, -inner.Width / 4, -inner.Height / 4));
                    }
                }
                g.SmoothingMode = smoothing;
            };
        }

        private static void ScrollBars(Control control) =>
            WhenCreated(control, () => SetWindowTheme(control.Handle, "DarkMode_Explorer", null));

        // The up/down arrows of a number box are painted light by WinForms, so paint over them.
        private static void Spinner(NumericUpDown number, Theme theme)
        {
            var arrows = number.Controls[0];
            arrows.Paint += (s, e) =>
            {
                var g = e.Graphics;
                var area = arrows.ClientRectangle;
                var half = area.Height / 2;
                using (var back = new SolidBrush(theme.InputBackground))
                    g.FillRectangle(back, area);
                using (var line = new Pen(theme.Border))
                {
                    g.DrawLine(line, 0, 0, 0, area.Height);
                    g.DrawLine(line, 0, half, area.Width, half);
                }
                var x = area.Width / 2;
                var w = Math.Max(3, area.Width / 5);
                using (var ink = new SolidBrush(number.Enabled ? theme.Text : theme.MutedText))
                {
                    var up = half / 2;
                    var down = half + (area.Height - half) / 2;
                    g.FillPolygon(ink, new[] { new Point(x - w, up + w / 2), new Point(x + w + 1, up + w / 2), new Point(x, up - w / 2 - 1) });
                    g.FillPolygon(ink, new[] { new Point(x - w + 1, down - w / 2), new Point(x + w, down - w / 2), new Point(x, down + w / 2) });
                }
            };
        }

        private static void Header(ListView list, Theme theme) =>
            WhenCreated(list, () =>
            {
                var header = SendMessage(list.Handle, 0x101F, IntPtr.Zero, IntPtr.Zero); // LVM_GETHEADER
                if (header != IntPtr.Zero) new HeaderRest(theme).AssignHandle(header);
            });

        /// <summary>Fills the header area to the right of the last column, which Windows leaves white.</summary>
        private sealed class HeaderRest : NativeWindow
        {
            private readonly Theme _theme;
            public HeaderRest(Theme theme) { _theme = theme; }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg != 0x000F) return; // WM_PAINT
                var count = (int)SendMessage(Handle, 0x1200, IntPtr.Zero, IntPtr.Zero); // HDM_GETITEMCOUNT
                var right = 0;
                for (var i = 0; i < count; i++)
                {
                    var item = new Rect();
                    SendMessage(Handle, 0x1207, (IntPtr)i, ref item); // HDM_GETITEMRECT
                    right = Math.Max(right, item.Right);
                }
                GetClientRect(Handle, out var client);
                if (right >= client.Right) return;
                using (var g = Graphics.FromHwnd(Handle))
                using (var fill = new SolidBrush(_theme.Surface))
                using (var line = new Pen(_theme.Border))
                {
                    g.FillRectangle(fill, right, 0, client.Right - right, client.Bottom);
                    g.DrawLine(line, right, client.Bottom - 1, client.Right, client.Bottom - 1);
                }
            }
        }

        /// <summary>Paints over the light column lines Windows draws below the last row of a dark list.</summary>
        private sealed class EmptyArea : NativeWindow
        {
            private readonly ListView _list;
            private readonly Theme _theme;
            public EmptyArea(ListView list, Theme theme) { _list = list; _theme = theme; }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg != 0x000F || _list.View != View.Details) return; // WM_PAINT
                var count = _list.Items.Count;
                var header = SendMessage(_list.Handle, 0x101F, IntPtr.Zero, IntPtr.Zero); // LVM_GETHEADER
                GetClientRect(header, out var head);
                var top = head.Bottom;
                if (count > 0)
                {
                    if (_list.ShowGroups && _list.Groups.Count > 0)
                        foreach (ListViewItem item in _list.Items) top = Math.Max(top, item.Bounds.Bottom);
                    else
                        top = Math.Max(top, _list.Items[count - 1].Bounds.Bottom);
                }
                var client = _list.ClientRectangle;
                if (top >= client.Bottom) return;
                using (var g = Graphics.FromHwnd(_list.Handle))
                {
                    using (var fill = new SolidBrush(_list.BackColor))
                        g.FillRectangle(fill, 0, top, client.Width, client.Bottom - top);
                    if (count == 0 && _list is ThemedListView themed && !string.IsNullOrEmpty(themed.EmptyText))
                        TextRenderer.DrawText(g, themed.EmptyText, _list.Font, client, _theme.MutedText,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }
            }
        }

        private static void WhenCreated(Control control, Action action)
        {
            control.HandleCreated += (s, e) => action();
            if (control.IsHandleCreated) action();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct ComboBoxInfo
        {
            public int Size;
            public Rect Item, Button;
            public int ButtonState;
            public IntPtr Combo, Edit, List;
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr hwnd, ref ComboBoxInfo info);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hwnd, out Rect rect);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr w, ref Rect rect);
    }
}
