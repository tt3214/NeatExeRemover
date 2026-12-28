using System.Collections.Generic;

namespace NeatExeRemover.Core
{
    public sealed class DataFolder
    {
        public string Parent, Name, Exe, Tool, What;
        public DataFolder(string parent, string name, string exe, string tool, string what)
        {
            Parent = parent; Name = name; Exe = exe; Tool = tool; What = what;
        }
    }

    public sealed class TempEntry
    {
        public string Prefix, Suffix, Exe, Tool, What;
        public bool IsFolder, HasGuid;
    }

    public sealed class RunEntry
    {
        public string ValueName, Exe, Arguments, Tool;
    }

    /// <summary>
    /// The exact, complete list of what NeatExe tools write outside their own exe.
    /// Every line here is documented with its source file in docs/LEFTOVERS.md.
    /// </summary>
    public static class Catalog
    {
        public const string Hub = "WindowsUtilityHub";
        public const string Neat = "NeatExe";

        public static readonly IReadOnlyList<DataFolder> DataFolders = new[]
        {
            new DataFolder(Hub, "ApiRequestTester", "ApiRequestTester", "API Request Tester", "Request history and saved requests (they can contain tokens or passwords)."),
            new DataFolder(Hub, "DnsSwitcher", "DnsSwitcher", "DNS Switcher", "The DNS settings saved for Restore previous. Restore first if you still need them."),
            new DataFolder(Hub, "DownloadFolderWatcher", "DownloadFolderWatcher", "Download Folder Watcher", "Settings and the list of moved files used by Undo."),
            new DataFolder(Hub, "EnvVarManager", "EnvVarManager", "Environment Variable Manager", "Backups of variables you changed, used by Undo."),
            new DataFolder(Hub, "FileOrganizer", "FileOrganizer", "File Organizer", "Your sorting rules and the undo list of the last run."),
            new DataFolder(Hub, "GitBackup", "GitBackupTool", "Git Backup Tool", "Settings and backup log. The backups themselves are elsewhere and are not touched."),
            new DataFolder(Hub, "IpSwitcher", "IpSwitcher", "IP Switcher", "Saved IP profiles and the settings used by Undo."),
            new DataFolder(Hub, "WindowLayoutSaver", "WindowLayoutSaver", "Window Layout Saver", "Saved window layouts and settings."),
            new DataFolder(Neat, "ClipboardManager", "ClipboardManager", "Clipboard Manager", "Settings and, if you turned it on, the encrypted clipboard history."),
        };

        public static readonly IReadOnlyList<TempEntry> TempEntries = new[]
        {
            new TempEntry { Prefix = "WUH-BatteryHealth-", Suffix = "", IsFolder = true, HasGuid = true, Exe = "BatteryHealth", Tool = "Battery Health", What = "Temporary battery report folder left by an interrupted run." },
            new TempEntry { Prefix = "WUH-battery-report.html", Suffix = "", Exe = "BatteryHealth", Tool = "Battery Health", What = "The full battery report you opened in the browser." },
            new TempEntry { Prefix = "WUH_StartupDelay_", Suffix = ".xml", HasGuid = true, Exe = "StartupDelayManager", Tool = "Startup Delay Manager", What = "Temporary task file left by an interrupted run." },
            new TempEntry { Prefix = "WUH_GitBackup_", Suffix = "", IsFolder = true, HasGuid = true, Exe = "GitBackupTool", Tool = "Git Backup Tool", What = "Temporary folder left by an interrupted backup." },
        };

        public static readonly IReadOnlyList<RunEntry> RunEntries = new[]
        {
            new RunEntry { ValueName = "WindowsUtilityHub.DownloadFolderWatcher", Exe = "DownloadFolderWatcher", Arguments = "--minimized", Tool = "Download Folder Watcher" },
        };

        public const string DefaultRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string DefaultTaskFolder = @"\WindowsUtilityHub\StartupDelay";
        public const string TaskMarker = "WUH-StartupDelay=1";

        public const string WifiExe = "WiFiConnect.exe";
        public const string WifiSettings = "WiFiConnect.settings";
        public const string WifiSettingsHeader = "# WiFiConnect-Settings";
    }
}
