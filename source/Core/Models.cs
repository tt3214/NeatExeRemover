using System.Collections.Generic;

namespace NeatExeRemover.Core
{
    public enum ItemGroup { Data, Startup, Tasks, Programs }

    public enum ItemKind { DataFolder, EmptyParentFolder, TempFile, TempFolder, RunValue, ScheduledTask, Program, SettingsFile }

    /// <summary>One thing that was found. Only items of the kinds above can ever be removed.</summary>
    public sealed class Finding
    {
        public ItemKind Kind;
        public string Tool = "";
        /// <summary>Full path for files and folders, value name for Run values, task path for tasks.</summary>
        public string Target = "";
        /// <summary>Run value command, task definition or program SHA-256, as seen by the scan.</summary>
        public string Evidence = "";
        public string What = "";
        public long Size = -1;
        public bool CheckedByDefault;

        public ItemGroup Group =>
            Kind == ItemKind.RunValue ? ItemGroup.Startup :
            Kind == ItemKind.ScheduledTask ? ItemGroup.Tasks :
            Kind == ItemKind.Program || Kind == ItemKind.SettingsFile ? ItemGroup.Programs : ItemGroup.Data;
    }

    public sealed class ScanResult
    {
        public List<Finding> Items = new List<Finding>();
        /// <summary>NeatExe tools that are running right now.</summary>
        public List<string> Running = new List<string>();
        public int UnreadableFolders;
        public bool SearchedForPrograms;
    }

    /// <summary>Every place the scan and the remover look at. Tests point all of them at throw-away locations.</summary>
    public sealed class Roots
    {
        public string LocalAppData;
        public string Temp;
        /// <summary>Below HKEY_CURRENT_USER.</summary>
        public string RunKey;
        public string TaskFolder;
        public List<string> ProgramFolders = new List<string>();
    }

    public enum RemoveStatus { Removed, Gone, Changed, Running, NoRecycleBin, NeedsAdmin, Cancelled, Failed }

    public sealed class RemoveOutcome
    {
        public Finding Item;
        public RemoveStatus Status;
    }
}
