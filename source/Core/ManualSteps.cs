namespace NeatExeRemover.Core
{
    /// <summary>Changes made with NeatExe tools that removing files cannot undo, with how to undo them by hand.</summary>
    public static class ManualSteps
    {
        public static readonly string[,] Items =
        {
            { "DNS Switcher", "DNS servers stay as you set them. In the tool choose Restore previous before removing its data, or open Settings > Network & internet > your connection > DNS server assignment > Edit > Automatic (DHCP)." },
            { "IP Switcher", "The IP address setup stays. In the tool choose Undo before removing its data, or open Settings > Network & internet > your connection > IP assignment > Edit > Automatic (DHCP)." },
            { "Startup Manager", "Startup items you turned off stay off. Turn them on in Task Manager > Startup apps." },
            { "Startup Delay Manager", "A delayed program has its original startup entry turned off. Use Undo delay in that tool before removing, or turn the entry on again in Task Manager > Startup apps." },
            { "Environment Variable Manager", "Edited variables keep their new values. Use Undo in the tool before removing its backups, or edit them: Start > Edit the system environment variables > Environment Variables." },
            { "Wi-Fi Connect and Wi-Fi Profile Manager", "Networks they saved stay saved. Remove them in Settings > Network & internet > Wi-Fi > Manage known networks." },
            { "Network Reset Tool", "A network reset cannot be taken back. Set up any custom network settings again by hand." },
            { "System Restore Manager", "Restore points it created stay. Manage them in System Properties > System Protection > Configure." },
            { "File Extension Changer, Bulk Renamer", "Renamed files keep their new names. Use Undo or the saved undo log in the tool while it is still open, or rename them back in File Explorer." },
            { "File Organizer, Screenshot Organizer, Download Folder Watcher", "Moved files stay where they were moved. Use Undo in the tool before removing its data, or move them back in File Explorer." },
            { "Metadata Cleaner", "Removed details cannot be put back into a cleaned file. If you kept the originals, use those." },
            { "Duplicate Finder, Empty Folder Finder", "Removed files and folders are in the Recycle Bin. Restore them from there." },
            { "Git Backup Tool", "Backup files stay in your backup folder. If you made your own Task Scheduler task that runs GitBackupTool.exe --run, delete it in Task Scheduler." },
            { "Reports, exports, recordings and images you saved", "Files you saved with Save or Export are your own files and stay where you saved them." },
            { "Windows' own records", "Windows keeps its own notes about programs you ran (for example recent apps, Prefetch and .NET usage logs). They are harmless and are not touched." },
        };

        public static string Text()
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < Items.GetLength(0); i++) sb.Append(Items[i, 0]).Append("\r\n").Append(Items[i, 1]).Append("\r\n\r\n");
            return sb.ToString().TrimEnd();
        }
    }
}
