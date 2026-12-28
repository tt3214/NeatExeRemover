using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace NeatExeRemover.Core
{
    /// <summary>The strict rules that decide whether something belongs to a NeatExe tool.</summary>
    public static class Matchers
    {
        /// <summary>Name and command must both be exactly what the tool writes: "full\path\Tool.exe" --argument</summary>
        public static RunEntry MatchRunValue(string valueName, string command)
        {
            if (valueName == null || command == null) return null;
            foreach (var e in Catalog.RunEntries)
            {
                if (!string.Equals(valueName, e.ValueName, StringComparison.OrdinalIgnoreCase)) continue;
                var pattern = "^\"[A-Za-z]:\\\\(?:[^\"\\\\/]+\\\\)*" + Regex.Escape(e.Exe) + "\\.exe\" " + Regex.Escape(e.Arguments) + "\\z";
                // Network paths are written the same way, starting with \\server\share.
                var unc = "^\"\\\\\\\\(?:[^\"\\\\/]+\\\\)+" + Regex.Escape(e.Exe) + "\\.exe\" " + Regex.Escape(e.Arguments) + "\\z";
                if (Regex.IsMatch(command, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ||
                    Regex.IsMatch(command, unc, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                    return e;
            }
            return null;
        }

        public static TempEntry MatchTemp(string name, bool isFolder)
        {
            foreach (var e in Catalog.TempEntries)
            {
                if (e.IsFolder != isFolder) continue;
                if (!e.HasGuid)
                {
                    if (string.Equals(name, e.Prefix, StringComparison.OrdinalIgnoreCase)) return e;
                    continue;
                }
                if (name.Length != e.Prefix.Length + 32 + e.Suffix.Length) continue;
                if (!name.StartsWith(e.Prefix, StringComparison.OrdinalIgnoreCase) || !name.EndsWith(e.Suffix, StringComparison.OrdinalIgnoreCase)) continue;
                if (name.Substring(e.Prefix.Length, 32).All(Uri.IsHexDigit)) return e;
            }
            return null;
        }

        /// <summary>True only for a task directly inside the given folder (never a sub-folder or a look-alike name).</summary>
        public static bool IsInTaskFolder(string taskPath, string folder)
        {
            if (string.IsNullOrEmpty(taskPath) || string.IsNullOrEmpty(folder)) return false;
            var prefix = folder.TrimEnd('\\') + "\\";
            if (!taskPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            var leaf = taskPath.Substring(prefix.Length);
            return leaf.Length > 0 && leaf != "." && leaf != ".." && leaf.IndexOfAny(new[] { '\\', '/' }) < 0;
        }

        /// <summary>
        /// Reads a task definition. Null unless it carries Startup Delay Manager's marker line.
        /// Returns the name of the startup entry that the task replaced.
        /// </summary>
        public static string OwnedTaskEntryName(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml)) return null;
            var doc = new XmlDocument { XmlResolver = null };
            try { doc.LoadXml(xml); } catch (XmlException) { return null; }
            var node = doc.SelectSingleNode("/*[local-name()='Task']/*[local-name()='RegistrationInfo']/*[local-name()='Description']");
            if (node == null) return null;
            var lines = node.InnerText.Replace("\r", "").Split('\n');
            if (!lines.Contains(Catalog.TaskMarker)) return null;
            var value = lines.FirstOrDefault(l => l.StartsWith("value=", StringComparison.Ordinal));
            return value == null ? "" : Uri.UnescapeDataString(value.Substring(6));
        }

        public static bool SamePath(string a, string b) =>
            a != null && b != null && string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

        /// <summary>A drive or share root must never be searched: the tool does not scan whole disks.</summary>
        public static bool IsDriveRoot(string folder)
        {
            try
            {
                var full = Path.GetFullPath(folder);
                return SamePath(full, Path.GetPathRoot(full));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) { return true; }
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 0) return "";
            if (bytes < 1024) return bytes.ToString(CultureInfo.CurrentCulture) + " B";
            double v = bytes / 1024.0;
            if (v < 1024) return v.ToString("0.#", CultureInfo.CurrentCulture) + " KB";
            v /= 1024;
            if (v < 1024) return v.ToString("0.#", CultureInfo.CurrentCulture) + " MB";
            return (v / 1024).ToString("0.##", CultureInfo.CurrentCulture) + " GB";
        }
    }
}
