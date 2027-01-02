using System.Drawing;
using System.Windows.Forms;

namespace WUH.Shared
{
    /// <summary>
    /// The shared status message component: a tinted box with a coloured accent bar,
    /// a message, an optional technical detail line and a progress bar for long operations.
    /// </summary>
    public sealed class StatusPanel : TableLayoutPanel
    {
        private readonly Theme _theme;
        private readonly int _accentWidth;
        private readonly Label _message;
        private readonly Label _detail;
        private readonly ProgressBar _progress;
        private StatusKind _kind = StatusKind.Info;

        /// <param name="scale">Factor applied to layout sizes (1 when the window autoscales).</param>
        /// <param name="paintScale">Factor for custom painting; defaults to <paramref name="scale"/>.</param>
        public StatusPanel(Theme theme, int width, float scale, float paintScale = 0)
        {
            _theme = theme;
            _accentWidth = (int)(4 * (paintScale > 0 ? paintScale : scale));
            int S(int px) => (int)(px * scale);

            ColumnCount = 1;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Width = width;
            MinimumSize = new Size(width, 0);
            MaximumSize = new Size(width, 0);
            Padding = new Padding(S(14), S(10), S(12), S(10));
            DoubleBuffered = true;

            var textWidth = width - Padding.Horizontal - S(2);
            _message = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(textWidth, 0),
                Margin = Padding.Empty,
                Font = new Font("Segoe UI Semibold", 12f),
                UseMnemonic = false, // network names may contain '&'
            };
            _detail = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(textWidth, 0),
                Margin = new Padding(0, S(4), 0, 0),
                Font = new Font("Segoe UI", 9f),
                UseMnemonic = false,
                ForeColor = theme.MutedText,
                Visible = false,
            };
            _progress = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Height = S(4),
                Width = textWidth,
                Margin = new Padding(0, S(8), 0, 0),
                Visible = false,
            };
            Controls.Add(_message);
            Controls.Add(_detail);
            Controls.Add(_progress);

            // Screen readers announce changes to this region.
            AccessibleRole = AccessibleRole.StatusBar;
            AccessibleName = "Status";
        }

        public void Show(StatusKind kind, string message, string detail = null)
        {
            _kind = kind;
            BackColor = _theme.StatusBackground(kind);
            _message.ForeColor = _theme.Text;
            _message.Text = Prefix(kind) + message;
            _detail.Text = detail ?? "";
            _detail.Visible = !string.IsNullOrEmpty(detail);
            _progress.Visible = kind == StatusKind.Progress;
            AccessibleDescription = message;
            Invalidate();
            if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
        }

        /// <summary>Changes only the small detail line (for example a countdown).</summary>
        public void UpdateDetail(string detail)
        {
            _detail.Text = detail ?? "";
            _detail.Visible = !string.IsNullOrEmpty(detail);
        }

        /// <summary>Lets the panel follow the width of a resizable window.</summary>
        public void Stretch()
        {
            MinimumSize = new Size(Width, 0);
            MaximumSize = Size.Empty;
            Anchor = AnchorStyles.Left | AnchorStyles.Right;
        }

        private static string Prefix(StatusKind kind)
        {
            // Text prefixes make the state clear without relying on colour alone.
            switch (kind)
            {
                case StatusKind.Success: return "✓  ";
                case StatusKind.Error: return "✕  ";
                case StatusKind.Warning: return "!  ";
                default: return "";
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var accent = new SolidBrush(_theme.StatusForeground(_kind)))
                e.Graphics.FillRectangle(accent, 0, 0, _accentWidth, Height);
        }
    }
}
