using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;
using NeatExeRemover.Core;

namespace NeatExeRemover.Sys
{
    public sealed class Scanner
    {
        private readonly Roots _roots;
        private readonly KnownReleases _releases;
        private readonly string _ownExe;

        /// <summary>Tests replace this so no real process decides their outcome.</summary>
        public Func<string, bool> IsRunning = exe => Process.GetProcessesByName(exe).Length > 0;

        /// <summary>The folder being searched for programs, for the progress line.</summary>
        public volatile string Current = "";

        public Scanner(Roots roots, KnownReleases releases, string ownExe)
        {
            _roots = roots; _releases = releases; _ownExe = ownExe ?? "";
        }

        public static Roots RealRoots() => new Roots
        {
            LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Temp = Path.GetTempPath().TrimEnd('\\'),
            RunKey = Catalog.DefaultRunKey,
            TaskFolder = Catalog.DefaultTaskFolder,
        };

        public static List<string> DefaultProgramFolders() => new List<string>
        {
            DownloadsFolder(),
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };

        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

        public static string DownloadsFolder()
        {
            if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out var p) == 0)
            {
                var s = Marshal.PtrToStringUni(p);
                Marshal.FreeCoTaskMem(p);
                if (!string.IsNullOrEmpty(s)) return s;
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }

        public ScanResult Scan(bool programs, CancellationToken ct)
        {
            var result = new ScanResult { SearchedForPrograms = programs };
            ScanData(result, ct);
            ScanTemp(result, ct);
            ScanRunValues(result);
            ScanTasks(result);
            if (programs) ScanPrograms(result, ct);
            foreach (var exe in Catalog.DataFolders.Select(d => d.Exe).Concat(_releases.All.Select(r => Path.GetFileNameWithoutExtension(r.File))).Distinct(StringComparer.OrdinalIgnoreCase))
                if (IsRunning(exe)) result.Running.Add(exe);
            return result;
        }

        public static string Parent(Roots roots, string name) => Path.Combine(roots.LocalAppData, name);

        public static bool IsLink(string path)
        {
            try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return true; }
        }

        private void ScanData(ScanResult result, CancellationToken ct)
        {
            foreach (var parentName in Catalog.DataFolders.Select(d => d.Parent).Distinct())
            {
                var parent = Parent(_roots, parentName);
                if (!Directory.Exists(parent) || IsLink(parent)) continue;
                var found = 0;
                foreach (var d in Catalog.DataFolders.Where(x => x.Parent == parentName))
                {
                    var path = Path.Combine(parent, d.Name);
                    if (!Directory.Exists(path) || IsLink(path)) continue;
                    found++;
                    result.Items.Add(new Finding
                    {
                        Kind = ItemKind.DataFolder, Tool = d.Tool, Target = path, What = d.What,
                        Size = FolderSize(path, ct), CheckedByDefault = true,
                    });
                }
                if (found == 0 && IsEmpty(parent))
                    result.Items.Add(new Finding
                    {
                        Kind = ItemKind.EmptyParentFolder, Tool = "NeatExe", Target = parent,
                        What = "An empty folder that NeatExe tools used.", Size = 0, CheckedByDefault = true,
                    });
            }
        }

        public static bool IsEmpty(string folder)
        {
            try { return !Directory.EnumerateFileSystemEntries(folder).Any(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return false; }
        }

        private static long FolderSize(string folder, CancellationToken ct)
        {
            long total = 0;
            var pending = new Stack<string>();
            pending.Push(folder);
            while (pending.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    foreach (var info in new DirectoryInfo(pending.Pop()).EnumerateFileSystemInfos())
                    {
                        if ((info.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        if (info is FileInfo file) total += file.Length; else pending.Push(info.FullName);
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            }
            return total;
        }

        private void ScanTemp(ScanResult result, CancellationToken ct)
        {
            if (!Directory.Exists(_roots.Temp)) return;
            foreach (var pattern in new[] { "WUH-*", "WUH_*" })
            {
                try
                {
                    foreach (var info in new DirectoryInfo(_roots.Temp).EnumerateFileSystemInfos(pattern))
                    {
                        if ((info.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        var folder = info is DirectoryInfo;
                        var e = Matchers.MatchTemp(info.Name, folder);
                        if (e == null) continue;
                        result.Items.Add(new Finding
                        {
                            Kind = folder ? ItemKind.TempFolder : ItemKind.TempFile, Tool = e.Tool, Target = info.FullName, What = e.What,
                            Size = folder ? FolderSize(info.FullName, ct) : ((FileInfo)info).Length, CheckedByDefault = true,
                        });
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { result.UnreadableFolders++; }
            }
        }

        public static string ReadRunValue(string runKey, string name)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(runKey, false))
                return key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
        }

        private void ScanRunValues(ScanResult result)
        {
            foreach (var entry in Catalog.RunEntries)
            {
                var command = ReadRunValue(_roots.RunKey, entry.ValueName);
                if (Matchers.MatchRunValue(entry.ValueName, command) == null) continue;
                result.Items.Add(new Finding
                {
                    Kind = ItemKind.RunValue, Tool = entry.Tool, Target = entry.ValueName, Evidence = command,
                    What = "Starts " + entry.Tool + " when you sign in: " + command, CheckedByDefault = true,
                });
            }
        }

        private void ScanTasks(ScanResult result)
        {
            foreach (var task in Tasks.List(_roots.TaskFolder))
            {
                if (!Matchers.IsInTaskFolder(task.Key, _roots.TaskFolder)) continue;
                var name = Matchers.OwnedTaskEntryName(task.Value);
                if (name == null) continue;
                var shown = name.Length == 0 ? "the program" : name;
                result.Items.Add(new Finding
                {
                    Kind = ItemKind.ScheduledTask, Tool = "Startup Delay Manager", Target = task.Key, Evidence = task.Value,
                    What = "Starts " + shown + " late. If removed, " + shown + " no longer starts with Windows until you turn it on again in Task Manager > Startup apps.",
                });
            }
        }

        private void ScanPrograms(ScanResult result, CancellationToken ct)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pending = new Stack<string>();
            foreach (var folder in _roots.ProgramFolders)
                if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder) && !Matchers.IsDriveRoot(folder))
                    pending.Push(Path.GetFullPath(folder).TrimEnd('\\'));
            while (pending.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                var folder = pending.Pop();
                if (!seen.Add(folder)) continue;
                Current = folder;
                try
                {
                    foreach (var info in new DirectoryInfo(folder).EnumerateFileSystemInfos())
                    {
                        if (info is DirectoryInfo)
                        {
                            // Links are not followed, so the search stays inside the chosen folders.
                            if ((info.Attributes & FileAttributes.ReparsePoint) == 0) pending.Push(info.FullName);
                        }
                        else if (info.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) CheckProgram(result, (FileInfo)info);
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException) { result.UnreadableFolders++; }
            }
            Current = "";
        }

        // Offline, RecallOnOpen and RecallOnDataAccess: cloud files that reading would download.
        private const int CloudOnly = 0x1000 | 0x40000 | 0x400000;

        private void CheckProgram(ScanResult result, FileInfo file)
        {
            if (((int)file.Attributes & CloudOnly) != 0 || Matchers.SamePath(file.FullName, _ownExe)) return;
            Release release;
            string hash;
            try
            {
                if (!_releases.HasSize(file.Length)) return;
                hash = KnownReleases.Hash(file.FullName);
                release = _releases.Find(hash);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return; }
            if (release == null) return;
            result.Items.Add(new Finding
            {
                Kind = ItemKind.Program, Tool = release.Tool, Target = file.FullName, Evidence = hash, Size = file.Length,
                What = "The " + release.Tool + " program (content matches a NeatExe release).",
            });
            if (!string.Equals(release.File, Catalog.WifiExe, StringComparison.OrdinalIgnoreCase)) return;
            foreach (var name in new[] { Catalog.WifiSettings, Catalog.WifiSettings + ".tmp" })
            {
                var path = Path.Combine(file.DirectoryName, name);
                if (!IsWifiSettings(path) || result.Items.Any(i => Matchers.SamePath(i.Target, path))) continue;
                result.Items.Add(new Finding
                {
                    Kind = ItemKind.SettingsFile, Tool = release.Tool, Target = path, Size = new FileInfo(path).Length,
                    What = "Saved Wi-Fi name and password (scrambled) used by Wi-Fi Connect.",
                });
            }
        }

        public static bool IsWifiSettings(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 64 * 1024) return false;
                using (var reader = new StreamReader(path))
                    return reader.ReadLine()?.Trim() == Catalog.WifiSettingsHeader;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return false; }
        }
    }
}
