using System;
using System.IO;
using Microsoft.VisualBasic.FileIO;

namespace NeatExeRemover.Sys
{
    /// <summary>Moves files and folders to the Recycle Bin (SHFileOperation with undo). There is no permanent-delete path.</summary>
    public static class RecycleBin
    {
        /// <summary>Network and removable drives have no Recycle Bin, so deleting there could not be undone.</summary>
        public static bool Available(string path)
        {
            try
            {
                var root = Path.GetPathRoot(Path.GetFullPath(path));
                return root != null && !root.StartsWith(@"\\", StringComparison.Ordinal) && new DriveInfo(root).DriveType == DriveType.Fixed;
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is NotSupportedException || ex is UnauthorizedAccessException) { return false; }
        }

        public static void Send(string path)
        {
            if (Directory.Exists(path))
                FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
            else
                FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
        }
    }
}
