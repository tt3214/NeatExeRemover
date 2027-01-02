using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace WUH.Shared
{
    /// <summary>
    /// Base window for NeatExe tools (docs/design/apps/APP_DESIGN.md): header with icon, title and
    /// subtitle, a single content column, design-system buttons and a footer. Follows the Windows
    /// light/dark setting. Each tool embeds its icon as the resource "App.ico".
    /// Source is shared at compile time; every tool still builds to one standalone .exe.
    /// </summary>
    public class UtilityForm : Form
    {
        protected readonly Theme Theme;
        protected readonly float UiScale;
        protected readonly int ContentWidth;
        protected readonly TableLayoutPanel Root;
        protected readonly Label Subtitle;

        // New layout: sizes are written at 96 DPI and WinForms scales them (AutoScaleMode.Dpi).
        // Tools not yet migrated keep the older behaviour: no autoscaling, sizes multiplied by S().
        private readonly bool _autoScale;
        private readonly bool _resizable;
        private readonly float _testScale; // screenshot/test only, see TestScale()

        private readonly List<KeyValuePair<UpDownBase, Padding>> _spinners = new List<KeyValuePair<UpDownBase, Padding>>();

        public UtilityForm(string title, string subtitle, int contentWidth = 420)
            : this(title, subtitle, contentWidth, false, false)
        {
        }

        /// <summary>
        /// With <paramref name="autoScale"/> the constructor of the tool writes every size at 96 DPI
        /// and must end with <see cref="FinishLayout"/>. Use <see cref="Px"/> only for things WinForms
        /// does not scale (list column widths, image list sizes, custom painting).
        /// </summary>
        protected UtilityForm(string title, string subtitle, int contentWidth, bool autoScale, bool resizable)
        {
            Theme = Theme.FromWindowsSetting();
            _autoScale = autoScale;
            _resizable = autoScale && resizable;
            _testScale = autoScale ? TestScale() : 0;
            UiScale = _testScale > 0 ? _testScale : DeviceDpi / 96f;
            if (_autoScale) SuspendLayout();
            ContentWidth = S(contentWidth);

            Text = title + (Elevation.IsElevated ? " (Administrator)" : "");
            Icon = LoadAppIcon();
            Font = new Font("Segoe UI", 9.75f);
            if (_autoScale)
            {
                var dpi = _testScale > 0 ? DeviceDpi / _testScale : 96f;
                AutoScaleDimensions = new SizeF(dpi, dpi);
                AutoScaleMode = AutoScaleMode.Dpi;
            }
            else
                AutoScaleMode = AutoScaleMode.None; // fonts are in points; pixel sizes go through S()
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;

            Root = new TableLayoutPanel
            {
                ColumnCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(S(20), S(20), S(20), S(14)),
            };
            Root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ContentWidth));

            var header = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 0, 0, S(12)) };
            header.Controls.Add(new PictureBox
            {
                Image = LoadAppIconBitmap(Px(40)),
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(S(40), S(40)),
                Margin = new Padding(0, 0, S(12), 0),
            }, 0, 0);
            var titles = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            titles.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Margin = Padding.Empty, UseMnemonic = false });
            Subtitle = new Label
            {
                Text = subtitle,
                AutoSize = true,
                MaximumSize = new Size(ContentWidth - S(52), 0),
                ForeColor = Theme.MutedText,
                Margin = Padding.Empty,
                UseMnemonic = false,
            };
            titles.Controls.Add(Subtitle);
            header.Controls.Add(titles, 1, 0);
            Root.Controls.Add(header);
            Controls.Add(Root);
        }

        protected int S(int px) => _autoScale ? px : (int)Math.Round(px * UiScale);

        /// <summary>96 DPI value to device pixels, for things autoscaling does not reach.</summary>
        protected int Px(int px) => (int)Math.Round(px * UiScale);

        private static float TestScale()
        {
            if (Environment.GetEnvironmentVariable("WUH_SAMPLE") == null) return 0;
            return float.TryParse(Environment.GetEnvironmentVariable("WUH_SCALE"), NumberStyles.Float, CultureInfo.InvariantCulture, out var s)
                && s >= 1f && s <= 2f ? s : 0;
        }

        /// <summary>
        /// Ends construction of an auto-scaled window. In a resizable window, <paramref name="fill"/>
        /// is the control (a direct child of Root) that takes the extra height. A TableLayoutPanel
        /// passed as <paramref name="fill"/> gives its tallest row the extra height. With
        /// <paramref name="scaleLists"/>, list and grid column widths written at 96 DPI are scaled here.
        /// </summary>
        protected void FinishLayout(Control fill = null, bool scaleLists = false)
        {
            if (!_autoScale) return;
            Arrange(fill, scaleLists);
            foreach (var s in _spinners)
                s.Key.Margin = new Padding(Px(s.Value.Left), Px(s.Value.Top), Px(s.Value.Right), Px(s.Value.Bottom));
        }

        private void Arrange(Control fill, bool scaleLists)
        {
            ResumeLayout(false);
            PerformLayout();
            if (_testScale > 0)
            {
                // Stands in for a higher system DPI in screenshots. After the layout pass: a font
                // change during it makes WinForms scale some controls more than once.
                ScaleFonts(_testScale);
                PerformLayout();
            }
            if (scaleLists) ScaleColumns(this);
            if (!_resizable) return;

            var size = Root.GetPreferredSize(Size.Empty);
            var columnWidth = (int)Root.ColumnStyles[0].Width;
            StretchFullWidth(columnWidth);
            if (fill is TableLayoutPanel grid) StretchGrid(grid);
            Root.SuspendLayout();
            Root.RowStyles.Clear();
            // Explicit cells: a hidden control would otherwise give up its row and shift the fill row.
            Root.RowCount = Root.Controls.Count;
            for (var i = 0; i < Root.Controls.Count; i++)
            {
                var c = Root.Controls[i];
                Root.SetCellPosition(c, new TableLayoutPanelCellPosition(0, i));
                Root.RowStyles.Add(c == fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            }
            Root.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 100);
            Root.AutoSize = false;
            Root.Dock = DockStyle.Fill;
            if (fill != null) fill.Dock = DockStyle.Fill;
            foreach (Control c in Root.Controls)
            {
                if (c.Name != "Footer") continue; // wraps to the window width once resizing starts
                c.MaximumSize = Size.Empty;
                c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            }
            AutoSize = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            // Never taller than the screen. The fill row gives up the difference; if that would
            // leave it too small to use, the window scrolls instead.
            var frame = Size.Height - ClientSize.Height;
            var available = Screen.PrimaryScreen.WorkingArea.Height - (frame > 0 ? frame : Px(32));
            if (size.Height > available)
            {
                var floor = size.Height - (fill == null ? 0 : Math.Max(0, fill.Height - Px(140)));
                if (floor > available)
                {
                    AutoScroll = true;
                    Root.MinimumSize = new Size(0, floor);
                    size.Width += SystemInformation.VerticalScrollBarWidth;
                }
                size.Height = available;
            }
            ClientSize = size;
            MinimumSize = Size;
            Root.ResumeLayout(true);
        }

        // Rows and inputs that span the column follow the window when it is resized.
        private void StretchFullWidth(int columnWidth)
        {
            foreach (Control c in Root.Controls)
            {
                if (c is Label || (c is FlowLayoutPanel flow && flow.WrapContents) || Math.Max(c.Width, c.MinimumSize.Width) < columnWidth - Px(4)) continue;
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            }
        }

        private static void StretchGrid(TableLayoutPanel grid)
        {
            var widths = grid.GetColumnWidths();
            var heights = grid.GetRowHeights();
            var tallest = Array.IndexOf(heights, System.Linq.Enumerable.Max(heights));
            var total = 0;
            foreach (var w in widths) total += w;
            grid.SuspendLayout();
            grid.AutoSize = false;
            grid.ColumnStyles.Clear();
            foreach (var w in widths) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f * w / total));
            grid.RowStyles.Clear();
            for (var i = 0; i < heights.Length; i++)
                grid.RowStyles.Add(i == tallest ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            foreach (Control c in grid.Controls)
                if (grid.GetPositionFromControl(c).Row == tallest) c.Dock = DockStyle.Fill;
            grid.ResumeLayout(false);
        }

        private void ScaleColumns(Control parent)
        {
            if (parent is ListView list)
                foreach (ColumnHeader column in list.Columns) column.Width = Px(column.Width);
            if (parent is DataGridView table)
            {
                table.ColumnHeadersHeight = Px(table.ColumnHeadersHeight);
                table.RowTemplate.Height = Px(table.RowTemplate.Height);
                foreach (DataGridViewColumn column in table.Columns)
                {
                    column.MinimumWidth = Px(column.MinimumWidth);
                    if (column.AutoSizeMode == DataGridViewAutoSizeColumnMode.None) column.Width = Px(column.Width);
                }
            }
            foreach (Control child in parent.Controls) ScaleColumns(child);
        }

        private void ScaleFonts(float factor)
        {
            var fonts = new List<KeyValuePair<Control, Font>>();
            void Collect(Control c)
            {
                fonts.Add(new KeyValuePair<Control, Font>(c, c.Font));
                if (c is UpDownBase) return; // its inner edit box and buttons follow its own font
                foreach (Control child in c.Controls) Collect(child);
            }
            Collect(this);
            foreach (var f in fonts)
                f.Key.Font = new Font(f.Value.FontFamily, f.Value.Size * factor, f.Value.Style, f.Value.Unit);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(Handle);
        }

        protected override void OnLoad(EventArgs e)
        {
            DarkControls.Apply(this, Theme);
            base.OnLoad(e);
        }

        // ── building blocks ──

        /// <summary>
        /// Wrap every NumericUpDown of an auto-scaled window in this, before adding it. It is a
        /// container that autoscales itself again on inherited font changes, multiplying its margin.
        /// </summary>
        protected NumericUpDown Spinner(NumericUpDown box)
        {
            if (!_autoScale) return box;
            _spinners.Add(new KeyValuePair<UpDownBase, Padding>(box, box.Margin));
            box.AutoScaleMode = AutoScaleMode.None;
            return box;
        }

        protected Label FieldLabel(string text) => new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 9.75f),
            ForeColor = Theme.Text,
            Margin = new Padding(0, S(6), 0, S(4)),
            UseMnemonic = false,
        };

        protected Label HintLabel(string text) => new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(ContentWidth, 0),
            ForeColor = Theme.MutedText,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, S(4), 0, S(6)),
            UseMnemonic = false,
        };

        protected CheckBox Option(string text) => new CheckBox
        {
            Text = text,
            AutoSize = true,
            ForeColor = Theme.Text,
            Margin = new Padding(0, S(2), 0, S(2)),
        };

        /// <summary>The one "File" button of a window: teal with a folded corner. <paramref name="width"/> is a minimum.</summary>
        protected Button PrimaryButton(string text, int width = 112)
        {
            var b = new FileButton(Theme)
            {
                Text = text,
                BackColor = Theme.Primary,
                ForeColor = Theme.OnPrimary,
                Font = new Font("Segoe UI Semibold", 9.75f),
            };
            Shape(b, width);
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Theme.PrimaryHover;
            b.FlatAppearance.MouseDownBackColor = Theme.PrimaryPressed;
            // Disabled: drop the accent colour so it clearly looks unavailable in both themes.
            b.EnabledChanged += (s, e) =>
            {
                b.BackColor = b.Enabled ? Theme.Primary : Theme.Surface;
                b.ForeColor = b.Enabled ? Theme.OnPrimary : Theme.MutedText;
                b.FlatAppearance.BorderSize = b.Enabled ? 0 : 1;
                b.FlatAppearance.BorderColor = Theme.Border;
                b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
            };
            return b;
        }

        protected Button SecondaryButton(string text, int width = 96)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = SystemInformation.HighContrast ? FlatStyle.System : FlatStyle.Flat,
                BackColor = Theme.Background,
                ForeColor = Theme.Text,
            };
            Shape(b, width);
            b.FlatAppearance.BorderColor = Theme.ControlBorder;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Theme.Soft;
            b.MouseEnter += (s, e) => { if (b.FlatAppearance.BorderColor == Theme.ControlBorder) b.FlatAppearance.BorderColor = Theme.Link; };
            b.MouseLeave += (s, e) => { if (b.FlatAppearance.BorderColor == Theme.Link) b.FlatAppearance.BorderColor = Theme.ControlBorder; };
            // Windows draws disabled flat-button text from the background colour, unreadable in dark mode.
            b.Paint += (s, e) =>
            {
                if (b.Enabled || b.FlatStyle != FlatStyle.Flat) return;
                var inside = Rectangle.Inflate(b.ClientRectangle, -2, -2);
                using (var fill = new SolidBrush(b.BackColor))
                    e.Graphics.FillRectangle(fill, inside);
                TextRenderer.DrawText(e.Graphics, b.Text, b.Font, inside, Theme.MutedText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            };
            // Disabled: flat surface, faint border, so it clearly looks unavailable in both themes.
            b.EnabledChanged += (s, e) =>
            {
                b.BackColor = b.Enabled ? Theme.Background : Theme.Surface;
                b.FlatAppearance.BorderColor = b.Enabled ? Theme.ControlBorder : Theme.Border;
            };
            return b;
        }

        /// <summary>For delete, end process, remove, reset. Always confirm with Cancel as the default.</summary>
        protected Button DangerButton(string text, int width = 96)
        {
            var b = SecondaryButton(text, width);
            b.ForeColor = Theme.Error;
            b.FlatAppearance.BorderColor = Theme.Error;
            b.EnabledChanged += (s, e) =>
            {
                b.ForeColor = b.Enabled ? Theme.Error : Theme.MutedText;
                b.FlatAppearance.BorderColor = b.Enabled ? Theme.Error : Theme.Border;
            };
            return b;
        }

        // Buttons grow to fit their label; they never clip it.
        private void Shape(Button b, int width)
        {
            b.Size = new Size(S(width), S(32));
            if (_autoScale) b.MinimumSize = new Size(S(Math.Max(96, width)), S(32));
            b.Padding = new Padding(S(8), 0, S(8), 0);
            b.AutoSize = true;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }

        /// <summary>A right-aligned row of buttons; the first button is placed right-most.</summary>
        protected FlowLayoutPanel ButtonRow(params Button[] rightToLeft)
        {
            var row = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                Margin = Padding.Empty,
                MinimumSize = new Size(ContentWidth, 0),
            };
            for (var i = 0; i < rightToLeft.Length; i++)
            {
                // Right-to-left flow: the gap belongs on the right of every button after the first.
                rightToLeft[i].Margin = new Padding(0, 0, i == 0 ? 0 : S(8), 0);
                row.Controls.Add(rightToLeft[i]);
            }
            return row;
        }

        /// <summary>
        /// Utility actions on the left (left to right); primary and Close on the right
        /// (<paramref name="rightToLeft"/>, Close first). Tab order follows reading order.
        /// </summary>
        protected TableLayoutPanel ActionRow(Button[] left, params Button[] rightToLeft)
        {
            var row = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                MinimumSize = new Size(ContentWidth, 0),
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var leftGroup = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, TabIndex = 0 };
            foreach (var b in left)
            {
                b.Margin = new Padding(0, 0, S(8), 0);
                leftGroup.Controls.Add(b);
            }
            var rightGroup = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, TabIndex = 1 };
            for (var i = rightToLeft.Length - 1; i >= 0; i--)
            {
                rightToLeft[i].Margin = new Padding(i == rightToLeft.Length - 1 ? 0 : S(8), 0, 0, 0);
                rightGroup.Controls.Add(rightToLeft[i]);
            }
            row.Controls.Add(leftGroup, 0, 0);
            row.Controls.Add(rightGroup, 1, 0);
            return row;
        }

        protected StatusPanel NewStatusPanel() =>
            new StatusPanel(Theme, ContentWidth, _autoScale ? 1f : UiScale, UiScale) { Margin = new Padding(0, S(12), 0, S(12)) };

        /// <summary>The last line of a window: a 1 px rule, then version and privacy or safety sentence.</summary>
        protected Label FooterLabel(string text)
        {
            var label = new Label
            {
                Name = "Footer",
                Text = text,
                AutoSize = true,
                MinimumSize = new Size(ContentWidth, 0),
                MaximumSize = new Size(ContentWidth, 0),
                ForeColor = Theme.MutedText,
                Font = new Font("Segoe UI", 8.25f),
                Padding = new Padding(0, S(9), 0, 0),
                Margin = new Padding(0, S(14), 0, 0),
                UseMnemonic = false,
            };
            label.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, 0, 0, label.Width, 0);
            };
            return label;
        }

        public static string Version
        {
            get
            {
                var v = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);
                return v.Major + "." + v.Minor + "." + v.Build;
            }
        }

        public static Icon LoadAppIcon()
        {
            using (var s = AppIconStream())
                return s == null ? SystemIcons.Application : new Icon(s);
        }

        public static Bitmap LoadAppIconBitmap(int size)
        {
            using (var s = AppIconStream())
            {
                if (s == null) return SystemIcons.Application.ToBitmap();
                using (var icon = new Icon(s, new Size(size, size)))
                    return icon.ToBitmap();
            }
        }

        private static Stream AppIconStream() =>
            (Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()).GetManifestResourceStream("App.ico");

        /// <summary>Standard start-up: visual styles and a crash dialog that never shows exception messages.</summary>
        public static void RunApp(string appName, Func<Form> createForm)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            void Crash(Exception ex)
            {
                MessageBox.Show(
                    appName + " ran into an unexpected problem and needs to close.\n\nDetails: " +
                    (ex?.GetType().Name ?? "Unknown error") + "\n\nPlease report this on the project's GitHub page.",
                    appName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
            }
            Application.ThreadException += (s, e) => Crash(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Crash(e.ExceptionObject as Exception);
            Application.Run(createForm());
        }
    }
}
