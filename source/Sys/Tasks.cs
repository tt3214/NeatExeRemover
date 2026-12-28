using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace NeatExeRemover.Sys
{
    /// <summary>Task Scheduler through its COM interface. Only ever asked about the one folder it is given.</summary>
    public static class Tasks
    {
        private static dynamic Connect()
        {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            service.Connect();
            return service;
        }

        private static bool IsSchedulerError(Exception ex) =>
            ex is COMException || ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException ||
            ex is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException;

        /// <summary>Task path and definition of every task directly in the folder. Empty when there is no such folder.</summary>
        public static List<KeyValuePair<string, string>> List(string folderPath)
        {
            var list = new List<KeyValuePair<string, string>>();
            try
            {
                dynamic folder = Connect().GetFolder(folderPath);
                foreach (dynamic task in folder.GetTasks(1)) // 1 = include hidden tasks
                    list.Add(new KeyValuePair<string, string>((string)task.Path, (string)task.Xml));
            }
            catch (Exception ex) when (IsSchedulerError(ex)) { }
            return list;
        }

        /// <summary>The definition of one task, or null when it is not there.</summary>
        public static string Read(string folderPath, string leaf)
        {
            try { return (string)Connect().GetFolder(folderPath).GetTask(leaf).Xml; }
            catch (Exception ex) when (IsSchedulerError(ex)) { return null; }
        }

        /// <summary>Throws UnauthorizedAccessException when administrator rights are needed.</summary>
        public static void Delete(string folderPath, string leaf) => Connect().GetFolder(folderPath).DeleteTask(leaf, 0);

        /// <summary>Removes the folder and then its parents, only while they are completely empty.</summary>
        public static void RemoveEmptyFolders(string folderPath)
        {
            try
            {
                var service = Connect();
                var path = folderPath.TrimEnd('\\');
                while (path.Length > 1)
                {
                    dynamic folder = service.GetFolder(path);
                    if (folder.GetTasks(1).Count != 0 || folder.GetFolders(0).Count != 0) return;
                    var cut = path.LastIndexOf('\\');
                    var parent = cut == 0 ? @"\" : path.Substring(0, cut);
                    service.GetFolder(parent).DeleteFolder(path.Substring(cut + 1), 0);
                    path = cut == 0 ? "" : parent;
                }
            }
            catch (Exception ex) when (IsSchedulerError(ex)) { }
        }
    }
}
