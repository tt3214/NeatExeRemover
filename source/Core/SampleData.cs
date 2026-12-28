namespace NeatExeRemover.Core
{
    /// <summary>Made-up findings for screenshots (WUH_SAMPLE). Nothing on the PC is read or changed.</summary>
    public static class SampleData
    {
        public static ScanResult Result()
        {
            const string local = @"C:\Users\Example\AppData\Local\";
            const string down = @"C:\Users\Example\Downloads\";
            var r = new ScanResult { SearchedForPrograms = true };
            void Add(ItemKind kind, string tool, string target, string what, long size, bool check) =>
                r.Items.Add(new Finding { Kind = kind, Tool = tool, Target = target, What = what, Size = size, CheckedByDefault = check });

            Add(ItemKind.DataFolder, "API Request Tester", local + @"WindowsUtilityHub\ApiRequestTester", Catalog.DataFolders[0].What, 48213, true);
            Add(ItemKind.DataFolder, "Clipboard Manager", local + @"NeatExe\ClipboardManager", Catalog.DataFolders[8].What, 1284096, true);
            Add(ItemKind.TempFile, "Battery Health", local + @"Temp\WUH-battery-report.html", Catalog.TempEntries[1].What, 96510, true);
            Add(ItemKind.RunValue, "Download Folder Watcher", "WindowsUtilityHub.DownloadFolderWatcher", "Starts Download Folder Watcher when you sign in.", -1, true);
            Add(ItemKind.ScheduledTask, "Startup Delay Manager", @"\WindowsUtilityHub\StartupDelay\ExampleChat", "Starts ExampleChat late. If removed, turn ExampleChat on again in Task Manager > Startup apps.", -1, false);
            Add(ItemKind.Program, "Hash Checker", down + "HashChecker.exe", "The Hash Checker program (content matches a NeatExe release).", 75264, false);
            Add(ItemKind.Program, "Wi-Fi Connect", down + @"laptops\WiFiConnect.exe", "The Wi-Fi Connect program (content matches a NeatExe release).", 98304, false);
            Add(ItemKind.SettingsFile, "Wi-Fi Connect", down + @"laptops\WiFiConnect.settings", "Saved Wi-Fi name and password (scrambled).", 312, false);
            return r;
        }
    }
}
