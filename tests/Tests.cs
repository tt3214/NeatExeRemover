using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using NeatExeRemover.Core;
using NeatExeRemover.Sys;

namespace NeatExeRemover.Tests
{
    internal static class Tests
    {
        private static int _passed, _failed;

        private static void Check(bool ok, string name)
        {
            if (ok) _passed++;
            else { _failed++; Console.WriteLine("FAIL: " + name); }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            var releases = KnownReleases.FromResources(Assembly.GetExecutingAssembly());
            RunValues();
            TempNames();
            TaskFolders();
            Sizes();
            Releases(releases);
            FakeTree();
            if (args.Contains("--live")) Live(releases);
            Console.WriteLine(_passed + " passed, " + _failed + " failed");
            return _failed == 0 ? 0 : 1;
        }

        private static void RunValues()
        {
            const string name = "WindowsUtilityHub.DownloadFolderWatcher";
            const string good = "\"C:\\Apps\\DownloadFolderWatcher.exe\" --minimized";
            Check(Matchers.MatchRunValue(name, good) != null, "exact value matches");
            Check(Matchers.MatchRunValue(name, "\"\\\\server\\share\\DownloadFolderWatcher.exe\" --minimized") != null, "network path matches");
            Check(Matchers.MatchRunValue(name.ToUpperInvariant(), good) != null, "value name ignores case like the registry");
            foreach (var bad in new[]
            {
                "\"C:\\Apps\\DownloadFolderWatcher.exe\"", "C:\\Apps\\DownloadFolderWatcher.exe --minimized",
                "\"C:\\Apps\\EvilDownloadFolderWatcher.exe\" --minimized", "\"C:\\Apps\\DownloadFolderWatcher.exe.exe\" --minimized",
                "\"C:\\Apps\\DownloadFolderWatcher.exe\" --minimized --x", "\"C:\\Apps\\DownloadFolderWatcher.exe\" --minimized\n",
                "\"C:\\Apps\\DownloadFolderWatcher.exe\" --minimized & \"C:\\x.exe\" --minimized", "cmd /c \"C:\\Apps\\DownloadFolderWatcher.exe\" --minimized",
                "\"DownloadFolderWatcher.exe\" --minimized", "\"C:\\Apps\\Other.exe\" --minimized", "",
            })
                Check(Matchers.MatchRunValue(name, bad) == null, "rejects command " + bad);
            Check(Matchers.MatchRunValue(name + "2", good) == null, "rejects look-alike name");
            Check(Matchers.MatchRunValue("DownloadFolderWatcher", good) == null, "rejects short name");
            Check(Matchers.MatchRunValue(name, null) == null, "rejects missing command");
        }

        private static void TempNames()
        {
            var g = new string('a', 32);
            Check(Matchers.MatchTemp("WUH-BatteryHealth-" + g, true) != null, "battery folder");
            Check(Matchers.MatchTemp("WUH-BatteryHealth-" + g, false) == null, "battery folder name on a file");
            Check(Matchers.MatchTemp("WUH-battery-report.html", false) != null, "battery report");
            Check(Matchers.MatchTemp("WUH_StartupDelay_" + g + ".xml", false) != null, "startup delay xml");
            Check(Matchers.MatchTemp("WUH_GitBackup_" + g, true) != null, "git temp folder");
            Check(Matchers.MatchTemp("WUH_GitBackup_notes", true) == null, "rejects non-guid");
            Check(Matchers.MatchTemp("WUH_GitBackup_" + g + "x", true) == null, "rejects longer name");
            Check(Matchers.MatchTemp("WUH_TEST_something", true) == null, "rejects other WUH names");
        }

        private static void TaskFolders()
        {
            const string f = @"\WindowsUtilityHub\StartupDelay";
            Check(Matchers.IsInTaskFolder(f + @"\App", f), "task in folder");
            Check(!Matchers.IsInTaskFolder(f + @"\Sub\App", f), "not a sub-folder");
            Check(!Matchers.IsInTaskFolder(f + @"Extra\App", f), "not a look-alike folder");
            Check(!Matchers.IsInTaskFolder(@"\WindowsUtilityHub\App", f), "not the parent");
            Check(!Matchers.IsInTaskFolder(f + @"\..", f), "not dot-dot");
            Check(!Matchers.IsInTaskFolder(f, f), "not the folder itself");
            Check(Matchers.OwnedTaskEntryName(TaskXml("x\n" + Catalog.TaskMarker + "\nvalue=My%20App")) == "My App", "marker and name");
            Check(Matchers.OwnedTaskEntryName(TaskXml("value=My%20App")) == null, "no marker");
            Check(Matchers.OwnedTaskEntryName(TaskXml(Catalog.TaskMarker + "0")) == null, "look-alike marker");
            Check(Matchers.OwnedTaskEntryName("not xml") == null, "bad xml");
        }

        private static string TaskXml(string description) =>
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?><Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
            "<RegistrationInfo><Description>" + description.Replace("\n", "&#xA;") + "</Description></RegistrationInfo>" +
            "<Triggers/><Settings><Enabled>false</Enabled></Settings><Actions><Exec><Command>cmd.exe</Command><Arguments>/c exit</Arguments></Exec></Actions></Task>";

        private static void Sizes()
        {
            var c = System.Globalization.CultureInfo.CurrentCulture;
            Check(Matchers.FormatSize(-1) == "", "unknown size");
            Check(Matchers.FormatSize(0) == "0 B", "zero");
            Check(Matchers.FormatSize(1023) == "1023 B", "bytes");
            Check(Matchers.FormatSize(1536) == 1.5.ToString(c) + " KB", "KB");
            Check(Matchers.FormatSize(5 * 1024 * 1024) == "5 MB", "MB");
            Check(Matchers.FormatSize(3L << 30) == "3 GB", "GB");
            Check(Matchers.IsDriveRoot(@"C:\"), "drive root");
            Check(!Matchers.IsDriveRoot(@"C:\Users"), "folder is not a root");
        }

        private static void Releases(KnownReleases releases)
        {
            var r = KnownReleases.Parse("\uFEFF{ \"utility\": \"dns-switcher\", \"file\": \"DnsSwitcher.exe\", \"sizeBytes\": 12, \"sha256\": \"ab\" }");
            var list = new KnownReleases(new[] { r });
            Check(list.Find("AB") == r && list.Find("cd") == null && list.Find(null) == null, "hash lookup");
            Check(list.HasSize(12) && !list.HasSize(13), "size filter");
            Check(r.Tool == "DNS Switcher" && KnownReleases.ToolName("wifi-connect") == "Wi-Fi Connect", "tool names");
            Check(releases.Count >= 50, "release list is embedded (" + releases.Count + ")");
            Check(releases.All.All(x => x.Sha256.Length == 64 && x.Size > 0 && x.File.EndsWith(".exe")), "release entries are complete");
            Check(releases.All.All(x => x.Id != "neatexe-remover"), "own releases are left out");
            Check(releases.All.Count(x => x.Id == "disk-health") >= 2 && releases.Find("1b5011f7c839319c19a965860c7ad94c2a4a8dbf070bdf64748f66f7e147d218") != null, "earlier releases are still recognised");

            // Every released exe on disk must be recognised, so a stale release.json fails the build.
            var dir = AppDomain.CurrentDomain.BaseDirectory;
            while (dir != null && !Directory.Exists(Path.Combine(dir, "releases"))) dir = Path.GetDirectoryName(dir.TrimEnd('\\'));
            if (dir == null) { Console.WriteLine("(releases folder not found: exe check skipped)"); return; }
            var exes = Directory.GetFiles(Path.Combine(dir, "releases"), "*.exe", SearchOption.AllDirectories)
                .Where(p => p.IndexOf("neatexe-remover", StringComparison.OrdinalIgnoreCase) < 0).ToList();
            var unknown = exes.Where(p => releases.Find(KnownReleases.Hash(p)) == null).ToList();
            foreach (var p in unknown) Console.WriteLine("  not recognised: " + p);
            Check(exes.Count >= 50 && unknown.Count == 0, "all " + exes.Count + " released exes are recognised");
        }

        private static void FakeTree()
        {
            var id = Guid.NewGuid().ToString("N");
            var root = Path.Combine(Path.GetTempPath(), "WUH_TEST_Remover_" + id);
            const string key = @"Software\WUH_TEST_Remover";
            const string taskRoot = @"\WUH_TEST_Remover";
            var taskFolder = taskRoot + @"\StartupDelay";
            var roots = new Roots
            {
                LocalAppData = Path.Combine(root, "local"), Temp = Path.Combine(root, "temp"),
                RunKey = key + @"\Run", TaskFolder = taskFolder,
            };
            var programs = Path.Combine(root, "downloads");
            roots.ProgramFolders.Add(programs);
            var registered = false;
            try
            {
                string Write(string path, string text)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path, text);
                    return path;
                }
                var hub = Path.Combine(roots.LocalAppData, Catalog.Hub);
                Write(Path.Combine(hub, "DnsSwitcher", "previous-test.txt"), "12345");
                Write(Path.Combine(hub, "FileOrganizer", "rules.txt"), "1234567");
                Write(Path.Combine(hub, "SomethingElse", "keep.txt"), "keep");
                Write(Path.Combine(roots.LocalAppData, Catalog.Neat, "ClipboardManager", "settings.txt"), "a=1");
                Write(Path.Combine(roots.Temp, "WUH-battery-report.html"), "<p>");
                Write(Path.Combine(roots.Temp, "WUH_GitBackup_" + id, "x.patch"), "x");
                Write(Path.Combine(roots.Temp, "WUH_GitBackup_mine", "keep.txt"), "keep");

                var wifiExe = Write(Path.Combine(programs, "sub", "WiFiConnect (1).exe"), "fake wifi exe " + id);
                var wifiSettings = Write(Path.Combine(programs, "sub", Catalog.WifiSettings), Catalog.WifiSettingsHeader + "\r\nformat=1\r\n");
                var tool = Write(Path.Combine(programs, "HashChecker.exe"), "fake hash checker " + id);
                var lookalike = Write(Path.Combine(programs, "DnsSwitcher.exe"), "not ours");
                var sameSize = Write(Path.Combine(programs, "Same.exe"), "FAKE hash checker " + id);
                var self = Write(Path.Combine(programs, "Self.exe"), "fake hash checker " + id);
                var otherSettings = Write(Path.Combine(programs, Catalog.WifiSettings), Catalog.WifiSettingsHeader + "\r\n");
                var releases = new KnownReleases(new[]
                {
                    new Release { Id = "wifi-connect", File = "WiFiConnect.exe", Sha256 = KnownReleases.Hash(wifiExe), Size = new FileInfo(wifiExe).Length },
                    new Release { Id = "hash-checker", File = "HashChecker.exe", Sha256 = KnownReleases.Hash(tool), Size = new FileInfo(tool).Length },
                });

                using (var run = Registry.CurrentUser.CreateSubKey(roots.RunKey))
                {
                    run.SetValue("WindowsUtilityHub.DownloadFolderWatcher", "\"C:\\Test\\DownloadFolderWatcher.exe\" --minimized");
                    run.SetValue("Unrelated", "\"C:\\Test\\DownloadFolderWatcher.exe\" --minimized");
                }

                dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                service.Connect();
                dynamic folder = service.GetFolder(@"\").CreateFolder("WUH_TEST_Remover").CreateFolder("StartupDelay");
                registered = true;
                // 2 = create only, 3 = run only when this user is signed in. Disabled and without triggers: it never runs.
                folder.RegisterTask("WUH_TEST_Ours", TaskXml(Catalog.TaskMarker + "\nvalue=TestApp"), 2, null, null, 3, null);
                folder.RegisterTask("WUH_TEST_NotOurs", TaskXml("someone else"), 2, null, null, 3, null);

                var scanner = new Scanner(roots, releases, self) { IsRunning = e => false };
                var scan = scanner.Scan(true, CancellationToken.None);
                Finding Get(string suffix) => scan.Items.FirstOrDefault(i => i.Target.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
                var expected = new[]
                {
                    @"\DnsSwitcher", @"\FileOrganizer", @"\ClipboardManager", "WUH-battery-report.html", "WUH_GitBackup_" + id,
                    "WindowsUtilityHub.DownloadFolderWatcher", @"\WUH_TEST_Ours", "WiFiConnect (1).exe", @"sub\" + Catalog.WifiSettings, @"\HashChecker.exe",
                };
                foreach (var e in expected) Check(Get(e) != null, "scan finds " + e);
                Check(scan.Items.Count == expected.Length, "scan finds nothing else (" + string.Join(" | ", scan.Items.Select(i => i.Target)) + ")");
                Check(Get(@"\DnsSwitcher")?.Size == 5, "folder size");
                Check(!Get(@"\WUH_TEST_Ours").CheckedByDefault && !Get(@"\HashChecker.exe").CheckedByDefault && Get(@"\DnsSwitcher").CheckedByDefault, "default ticks");
                Check(scanner.Scan(false, CancellationToken.None).Items.All(i => i.Group != ItemGroup.Programs), "programs are optional");

                var remover = new Remover(roots, releases, self) { IsRunning = e => e == "FileOrganizer" };

                // Forged or changed items are refused.
                var forged = new[]
                {
                    new Finding { Kind = ItemKind.DataFolder, Target = Path.Combine(hub, "SomethingElse") },
                    new Finding { Kind = ItemKind.TempFolder, Target = Path.Combine(roots.Temp, "WUH_GitBackup_mine") },
                    new Finding { Kind = ItemKind.Program, Target = lookalike, Evidence = KnownReleases.Hash(lookalike) },
                    new Finding { Kind = ItemKind.SettingsFile, Target = sameSize },
                    new Finding { Kind = ItemKind.Program, Target = self, Evidence = KnownReleases.Hash(self) },
                    new Finding { Kind = ItemKind.ScheduledTask, Target = taskFolder + @"\WUH_TEST_NotOurs" },
                    new Finding { Kind = ItemKind.ScheduledTask, Target = @"\Microsoft\Windows\Defrag\ScheduledDefrag" },
                    new Finding { Kind = ItemKind.RunValue, Target = "Unrelated", Evidence = "\"C:\\Test\\DownloadFolderWatcher.exe\" --minimized" },
                };
                Check(remover.Remove(forged).All(r => r.Status == RemoveStatus.Changed), "refuses everything not on the exact list");

                var changed = Get("WindowsUtilityHub.DownloadFolderWatcher");
                var command = changed.Evidence;
                using (var run = Registry.CurrentUser.OpenSubKey(roots.RunKey, true)) run.SetValue(changed.Target, "\"C:\\Else\\DownloadFolderWatcher.exe\" --minimized");
                Check(remover.Remove(new[] { changed }).Single().Status == RemoveStatus.Changed, "changed Run value is kept");
                using (var run = Registry.CurrentUser.OpenSubKey(roots.RunKey, true)) run.SetValue(changed.Target, command);
                Check(remover.Remove(new[] { new Finding { Kind = ItemKind.DataFolder, Target = Path.Combine(hub, "IpSwitcher") } }).Single().Status == RemoveStatus.Gone, "missing folder");

                var noBin = new Remover(roots, releases, self) { IsRunning = e => false, CanRecycle = p => false };
                Check(noBin.Remove(new[] { Get(@"\DnsSwitcher") }).Single().Status == RemoveStatus.NoRecycleBin && Directory.Exists(Get(@"\DnsSwitcher").Target), "no Recycle Bin: kept");

                var results = remover.Remove(scan.Items);
                RemoveStatus Status(string suffix) => results.Single(r => r.Item.Target.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)).Status;
                foreach (var e in expected)
                    Check(Status(e) == (e == @"\FileOrganizer" ? RemoveStatus.Running : RemoveStatus.Removed), "remove " + e + " -> " + Status(e));
                Check(Directory.Exists(Path.Combine(hub, "FileOrganizer")), "running tool's data kept");
                Check(File.Exists(Path.Combine(hub, "SomethingElse", "keep.txt")), "unknown folder kept, parent kept");
                Check(!Directory.Exists(Path.Combine(roots.LocalAppData, Catalog.Neat)), "empty parent removed");
                Check(File.Exists(lookalike) && File.Exists(sameSize) && File.Exists(self) && File.Exists(otherSettings), "unmatched files kept");
                Check(!File.Exists(tool) && !File.Exists(wifiExe) && !File.Exists(wifiSettings), "matched files gone");
                using (var run = Registry.CurrentUser.OpenSubKey(roots.RunKey))
                    Check(run.GetValueNames().SequenceEqual(new[] { "Unrelated" }), "only our Run value deleted");
                var left = Tasks.List(taskFolder);
                Check(left.Count == 1 && left[0].Key.EndsWith("WUH_TEST_NotOurs"), "only our task deleted");

                Tasks.Delete(taskFolder, "WUH_TEST_NotOurs");
                Tasks.RemoveEmptyFolders(taskFolder);
                bool gone;
                try { service.GetFolder(taskRoot); gone = false; }
                catch (IOException) { gone = true; }
                Check(gone, "empty task folders removed");
                registered = !gone;
            }
            catch (Exception ex)
            {
                Check(false, "fake tree threw " + ex);
            }
            finally
            {
                if (registered)
                {
                    foreach (var t in Tasks.List(taskFolder)) Tasks.Delete(taskFolder, t.Key.Substring(t.Key.LastIndexOf('\\') + 1));
                    Tasks.RemoveEmptyFolders(taskFolder);
                }
                Registry.CurrentUser.DeleteSubKeyTree(key, false);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        private static void Live(KnownReleases releases)
        {
            var roots = Scanner.RealRoots();
            roots.ProgramFolders = Scanner.DefaultProgramFolders();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var scan = new Scanner(roots, releases, "").Scan(true, CancellationToken.None);
            // Counts only: real paths are never printed.
            Console.WriteLine("LIVE scan (nothing removed) in " + clock.ElapsedMilliseconds + " ms: " +
                string.Join(", ", scan.Items.GroupBy(i => i.Kind).Select(g => g.Key + "=" + g.Count())) +
                "; running=" + scan.Running.Count + "; unreadable folders=" + scan.UnreadableFolders);
            Check(true, "live scan");
        }
    }
}
