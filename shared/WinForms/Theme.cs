using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WUH.Shared
{
    public enum StatusKind
    {
        Info,
        Progress,
        Success,
        Warning,
        Error,
    }

    /// <summary>
    /// Colour tokens of the NeatExe "Verified" design (docs/design/apps/APP_DESIGN.md).
    /// The same values are used by the website so the apps and the site look like one family.
    /// </summary>
    public sealed class Theme
    {
        public bool IsDark { get; private set; }
        public Color Background { get; private set; }
        public Color Surface { get; private set; }
        public Color Text { get; private set; }
        public Color MutedText { get; private set; }
        public Color Border { get; private set; }
        public Color InputBackground { get; private set; }
        public Color Primary { get; private set; }
        public Color PrimaryHover { get; private set; }
        public Color OnPrimary { get; private set; }
        public Color ControlBorder { get; private set; }     // inputs and secondary buttons (3:1)
        public Color PrimaryPressed { get; private set; }
        public Color Fold { get; private set; }              // folded corner on the primary button only
        public Color Link { get; private set; }              // links and focus ring
        public Color Soft { get; private set; }              // hover fill for secondary buttons and rows

        public Color Success { get; private set; }
        public Color Warning { get; private set; }
        public Color Error { get; private set; }
        public Color Info { get; private set; }
        public Color SuccessBackground { get; private set; }
        public Color WarningBackground { get; private set; }
        public Color ErrorBackground { get; private set; }
        public Color InfoBackground { get; private set; }

        public static readonly Theme Light = new Theme
        {
            IsDark = false,
            Background = Hex("#FFFFFF"),
            Surface = Hex("#F4F7F7"),
            Text = Hex("#112022"),
            MutedText = Hex("#48585B"),
            Border = Hex("#DAE2E3"),
            ControlBorder = Hex("#7F8E91"),
            InputBackground = Hex("#FFFFFF"),
            Primary = Hex("#0B6670"),
            PrimaryHover = Hex("#09555E"),
            PrimaryPressed = Hex("#07464D"),
            OnPrimary = Hex("#FFFFFF"),
            Fold = Hex("#8FDCD3"),
            Link = Hex("#0A5F69"),
            Soft = Hex("#E3F1F1"),
            Success = Hex("#2F6D1A"),
            Warning = Hex("#8A4308"),
            Error = Hex("#B3261E"),
            Info = Hex("#0A5F69"),
            SuccessBackground = Hex("#EEF6EA"),
            WarningBackground = Hex("#FFF7E6"),
            ErrorBackground = Hex("#FDEFEE"),
            InfoBackground = Hex("#E3F1F1"),
        };

        public static readonly Theme Dark = new Theme
        {
            IsDark = true,
            Background = Hex("#171E20"),
            Surface = Hex("#101516"),
            Text = Hex("#E9F0F0"),
            MutedText = Hex("#A3B1B3"),
            Border = Hex("#2A3436"),
            ControlBorder = Hex("#6B7A7D"),
            InputBackground = Hex("#101516"),
            Primary = Hex("#72D0CA"),
            PrimaryHover = Hex("#92DDD8"),
            PrimaryPressed = Hex("#5BBDB7"),
            OnPrimary = Hex("#052A2D"),
            Fold = Hex("#1C767C"),
            Link = Hex("#72D0CA"),
            Soft = Hex("#10292C"),
            Success = Hex("#8FD66A"),
            Warning = Hex("#FBBF24"),
            Error = Hex("#F87171"),
            Info = Hex("#72D0CA"),
            SuccessBackground = Hex("#17260F"),
            WarningBackground = Hex("#2A2210"),
            ErrorBackground = Hex("#2C1516"),
            InfoBackground = Hex("#10292C"),
        };

        /// <summary>
        /// Follows the Windows "app mode" setting (Settings → Personalization → Colors).
        /// The WUH_THEME environment variable (light|dark) overrides it, for screenshots and testing.
        /// </summary>
        public static Theme FromWindowsSetting()
        {
            var forced = Environment.GetEnvironmentVariable("WUH_THEME");
            if (string.Equals(forced, "light", StringComparison.OrdinalIgnoreCase)) return Light;
            if (string.Equals(forced, "dark", StringComparison.OrdinalIgnoreCase)) return Dark;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key?.GetValue("AppsUseLightTheme") is int light && light == 0)
                        return Dark;
                }
            }
            catch
            {
                // Fall back to light if the setting cannot be read.
            }
            return Light;
        }

        public Color StatusForeground(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Success: return Success;
                case StatusKind.Warning: return Warning;
                case StatusKind.Error: return Error;
                case StatusKind.Progress:
                case StatusKind.Info:
                default: return Info;
            }
        }

        public Color StatusBackground(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Success: return SuccessBackground;
                case StatusKind.Warning: return WarningBackground;
                case StatusKind.Error: return ErrorBackground;
                default: return InfoBackground;
            }
        }

        /// <summary>Asks Windows to draw a dark title bar to match the dark theme (Windows 10 20H1+ / 11).</summary>
        public void ApplyTitleBar(IntPtr hwnd)
        {
            if (!IsDark) return;
            try
            {
                var on = 1;
                if (DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)) != 0)
                    DwmSetWindowAttribute(hwnd, 19, ref on, sizeof(int)); // pre-20H1 attribute id
            }
            catch
            {
                // Cosmetic only.
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private static Color Hex(string hex) => ColorTranslator.FromHtml(hex);
    }
}
