using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using NeatExeRemover.Core;

namespace NeatExeRemover.Sys
{
    /// <summary>
    /// Removes only what the scan found, and only after checking again that each item is still on the
    /// exact list and still looks the same.
    /// </summary>
    public sealed class Remover
    {
        private readonly Roots _roots;
        private readonly KnownReleases _releases;
        private readonly string _ownExe;

        public Func<string, bool> IsRunning = exe => Process.GetProcessesByName(exe).Length > 0;
        public Action<string> Recycle = RecycleBin.Send;
        public Func<string, bool> CanRecycle = RecycleBin.Available;

        public Remover(Roots roots, KnownReleases releases, string ownExe)
        {
            _roots = roots; _releases = releases; _ownExe = ownExe ?? "";
        }

        public List<RemoveOutcome> Remove(IEnumerable<Finding> items)
        {
            // Startup entries first, programs last, empty parent folders after their contents.
            var ordered = items.OrderBy(Order).ToList();
            var results = ordered.Select(i => new RemoveOutcome { Item = i, Status = RemoveOne(i) }).ToList();
            if (results.Any(r => r.Item.Kind == ItemKind.ScheduledTask && r.Status == RemoveStatus.Removed))
                Tasks.RemoveEmptyFolders(_roots.TaskFolder);
            if (results.Any(r => r.Item.Kind == ItemKind.DataFolder && r.Status == RemoveStatus.Removed))
                foreach (var name in Catalog.DataFolders.Select(d => d.Parent).Distinct())
                {
                    var parent = Scanner.Parent(_roots, name);
                    if (Directory.Exists(parent) && !Scanner.IsLink(parent) && Scanner.IsEmpty(parent) && CanRecycle(parent))
                        TryRecycle(parent);
                }
            return results;
        }

        private static int Order(Finding f)
        {
            switch (f.Kind)
            {
                case ItemKind.RunValue: return 0;
                case ItemKind.ScheduledTask: return 1;
                case ItemKind.SettingsFile: return 3;
                case ItemKind.Program: return 4;
                case ItemKind.EmptyParentFolder: return 5;
                default: return 2;
            }
        }

        private RemoveStatus RemoveOne(Finding f)
        {
            try
            {
                switch (f.Kind)
                {
                    case ItemKind.RunValue: return RemoveRunValue(f);
                    case ItemKind.ScheduledTask: return RemoveTask(f);
                    default: return RemovePath(f);
                }
            }
            catch (UnauthorizedAccessException) { return RemoveStatus.Failed; }
            catch (Exception ex) when (ex is IOException || ex is System.Security.SecurityException || ex is System.Runtime.InteropServices.COMException) { return RemoveStatus.Failed; }
        }

        private RemoveStatus RemoveRunValue(Finding f)
        {
            var command = Scanner.ReadRunValue(_roots.RunKey, f.Target);
            if (command == null) return RemoveStatus.Gone;
            var entry = Matchers.MatchRunValue(f.Target, command);
            if (entry == null || command != f.Evidence) return RemoveStatus.Changed;
            using (var key = Registry.CurrentUser.OpenSubKey(_roots.RunKey, true)) key?.DeleteValue(f.Target, false);
            return RemoveStatus.Removed;
        }

        private RemoveStatus RemoveTask(Finding f)
        {
            if (!Matchers.IsInTaskFolder(f.Target, _roots.TaskFolder)) return RemoveStatus.Changed;
            var leaf = f.Target.Substring(f.Target.LastIndexOf('\\') + 1);
            var xml = Tasks.Read(_roots.TaskFolder, leaf);
            if (xml == null) return RemoveStatus.Gone;
            if (Matchers.OwnedTaskEntryName(xml) == null || xml != f.Evidence) return RemoveStatus.Changed;
            try { Tasks.Delete(_roots.TaskFolder, leaf); }
            catch (UnauthorizedAccessException) { return RemoveStatus.NeedsAdmin; }
            return RemoveStatus.Removed;
        }

        private RemoveStatus RemovePath(Finding f)
        {
            var path = f.Target;
            var isFolder = f.Kind == ItemKind.DataFolder || f.Kind == ItemKind.TempFolder || f.Kind == ItemKind.EmptyParentFolder;
            if (isFolder ? !Directory.Exists(path) : !File.Exists(path)) return RemoveStatus.Gone;
            if (Scanner.IsLink(path) || Matchers.SamePath(path, _ownExe)) return RemoveStatus.Changed;

            string exe = null;
            switch (f.Kind)
            {
                case ItemKind.DataFolder:
                    var data = Catalog.DataFolders.FirstOrDefault(d => Matchers.SamePath(path, Path.Combine(Scanner.Parent(_roots, d.Parent), d.Name)));
                    if (data == null || Scanner.IsLink(Scanner.Parent(_roots, data.Parent))) return RemoveStatus.Changed;
                    exe = data.Exe;
                    break;
                case ItemKind.EmptyParentFolder:
                    if (!Catalog.DataFolders.Any(d => Matchers.SamePath(path, Scanner.Parent(_roots, d.Parent))) || !Scanner.IsEmpty(path)) return RemoveStatus.Changed;
                    break;
                case ItemKind.TempFile:
                case ItemKind.TempFolder:
                    var temp = Matchers.MatchTemp(Path.GetFileName(path), isFolder);
                    if (temp == null || !Matchers.SamePath(Path.GetDirectoryName(path), _roots.Temp)) return RemoveStatus.Changed;
                    exe = temp.Exe;
                    break;
                case ItemKind.Program:
                    var hash = KnownReleases.Hash(path);
                    var release = _releases.Find(hash);
                    if (release == null || hash != f.Evidence) return RemoveStatus.Changed;
                    exe = Path.GetFileNameWithoutExtension(path);
                    if (IsRunning(Path.GetFileNameWithoutExtension(release.File))) return RemoveStatus.Running;
                    break;
                case ItemKind.SettingsFile:
                    var name = Path.GetFileName(path);
                    if (!(string.Equals(name, Catalog.WifiSettings, StringComparison.OrdinalIgnoreCase) || string.Equals(name, Catalog.WifiSettings + ".tmp", StringComparison.OrdinalIgnoreCase))
                        || !Scanner.IsWifiSettings(path)) return RemoveStatus.Changed;
                    exe = "WiFiConnect";
                    break;
                default:
                    return RemoveStatus.Changed;
            }
            if (exe != null && IsRunning(exe)) return RemoveStatus.Running;
            if (!CanRecycle(path)) return RemoveStatus.NoRecycleBin;
            return TryRecycle(path);
        }

        private RemoveStatus TryRecycle(string path)
        {
            try { Recycle(path); }
            catch (OperationCanceledException) { return RemoveStatus.Cancelled; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return RemoveStatus.Failed; }
            return File.Exists(path) || Directory.Exists(path) ? RemoveStatus.Failed : RemoveStatus.Removed;
        }
    }
}
