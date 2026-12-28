using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace NeatExeRemover.Core
{
    public sealed class Release
    {
        public string Id, File, Sha256;
        public long Size;
        public string Tool => KnownReleases.ToolName(Id);
    }

    /// <summary>The released NeatExe programs, recognised by their exact content (SHA-256), not by name.</summary>
    public sealed class KnownReleases
    {
        private readonly Dictionary<string, Release> _byHash = new Dictionary<string, Release>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<long> _sizes = new HashSet<long>();

        public KnownReleases(IEnumerable<Release> releases)
        {
            foreach (var r in releases) { _byHash[r.Sha256] = r; _sizes.Add(r.Size); }
        }

        public IEnumerable<Release> All => _byHash.Values;
        public int Count => _byHash.Count;

        /// <summary>Cheap first test, so only files of a matching size are ever read.</summary>
        public bool HasSize(long size) => _sizes.Contains(size);

        public Release Find(string sha256) => sha256 != null && _byHash.TryGetValue(sha256, out var r) ? r : null;

        public static Release Parse(string json)
        {
            var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json.TrimStart('\uFEFF'));
            return new Release
            {
                Id = (string)d["utility"], File = (string)d["file"], Sha256 = (string)d["sha256"],
                Size = Convert.ToInt64(d["sizeBytes"]),
            };
        }

        public static KnownReleases FromResources(Assembly assembly)
        {
            var list = new List<Release>();
            foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("release/", StringComparison.Ordinal)))
                using (var reader = new StreamReader(assembly.GetManifestResourceStream(name)))
                    list.Add(Parse(reader.ReadToEnd()));
            return new KnownReleases(list);
        }

        public static string Hash(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            { "api", "API" }, { "bsod", "BSOD" }, { "dns", "DNS" }, { "ip", "IP" }, { "json", "JSON" }, { "jwt", "JWT" },
            { "qr", "QR" }, { "usb", "USB" }, { "uuid", "UUID" }, { "wifi", "Wi-Fi" },
        };

        public static string ToolName(string id) =>
            string.Join(" ", (id ?? "").Split('-').Where(w => w.Length > 0)
                .Select(w => Words.TryGetValue(w, out var s) ? s : char.ToUpperInvariant(w[0]) + w.Substring(1)));
    }
}
