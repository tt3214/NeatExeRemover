using System;
using NeatExeRemover.UI;
using WUH.Shared;

namespace NeatExeRemover
{
    internal static class Program
    {
        [STAThread]
        private static void Main() => UtilityForm.RunApp("NeatExe Remover", () => new MainForm());
    }
}
