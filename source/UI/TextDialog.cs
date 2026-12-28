using System;
using System.Drawing;
using System.Windows.Forms;
using WUH.Shared;

namespace NeatExeRemover.UI
{
    /// <summary>A themed window with scrolling text: the confirmation list, the summary and the manual steps.</summary>
    internal sealed class TextDialog : Form
    {
        private readonly Theme _theme;

        public TextDialog(Theme theme, float scale, string title, string heading, string body, string accept, string close)
        {
            _theme = theme;
            int S(int px) => (int)Math.Round(px * scale);
            Text = title;
            Font = new Font("Segoe UI", 9.75f);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = theme.Background;
            ForeColor = theme.Text;
            ClientSize = new Size(S(640), S(460));

            var label = new Label { Text = heading, Location = new Point(S(20), S(16)), Size = new Size(S(600), S(44)), UseMnemonic = false };
            var box = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = true, Text = body,
                Location = new Point(S(20), S(64)), Size = new Size(S(600), S(332)),
                BackColor = theme.InputBackground, ForeColor = theme.Text, BorderStyle = BorderStyle.FixedSingle,
                AccessibleName = title,
            };
            var cancel = Make(close, new Point(S(510), S(410)), new Size(S(110), S(34)), false);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.AddRange(new Control[] { label, box, cancel });
            CancelButton = cancel;
            if (accept != null)
            {
                var ok = Make(accept, new Point(S(322), S(410)), new Size(S(180), S(34)), true);
                ok.DialogResult = DialogResult.OK;
                Controls.Add(ok);
            }
            ActiveControl = cancel;
        }

        private Button Make(string text, Point at, Size size, bool primary)
        {
            var b = new Button
            {
                Text = text, Location = at, Size = size, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false,
                BackColor = primary ? _theme.Primary : _theme.Surface, ForeColor = primary ? _theme.OnPrimary : _theme.Text,
            };
            b.FlatAppearance.BorderColor = primary ? _theme.Primary : _theme.Border;
            return b;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _theme.ApplyTitleBar(Handle);
        }
    }
}
