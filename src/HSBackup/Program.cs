using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace HubeSoft.Backup
{
    internal static class Program
    {
        /// <summary>Exitcodes: 0 = fehlerfrei, 1 = Fehler, 2 = abgebrochen, 3 = Auftrag fehlt/ungültig, 4 = läuft bereits.</summary>
        public const int ExitJobMissing = 3, ExitAlreadyRunning = 4;

        public const string HelpText =
            "Aufruf:  HS-Backup.exe [Auftrag.bu] [/auto]\n\n" +
            "ohne Parameter\tÖffnet den zuletzt verwendeten Auftrag zum Bearbeiten\n" +
            "\t\t(beim ersten Start den Standardauftrag default.bu).\n" +
            "cfg\t\twie ohne Parameter (Kompatibilität mit HS-Backup 1.x).\n" +
            "Auftrag.bu\tÖffnet den Auftrag und startet das Backup sofort.\n" +
            "Auftrag.bu /auto\tStartet das Backup und schließt das Fenster danach\n" +
            "\t\tohne Rückfrage – geeignet für die Windows-Aufgabenplanung.\n" +
            "?, /?, help\tzeigt diese Hilfe.\n\n" +
            "Exitcodes: 0 = fehlerfrei, 1 = mit Fehlern, 2 = abgebrochen,\n" +
            "3 = Auftrag nicht gefunden oder ungültig, 4 = Auftrag läuft bereits.\n\n" +
            "Ohne Fenster mit Ausgabe in der Konsole – auch ganz ohne .bu-Datei:\n" +
            "HS-Backup-cli.exe /quelle C:\\Daten /ziel E:\\ (Hilfe: HS-Backup-cli.exe /?)\n\n" +
            "Protokolle: %LOCALAPPDATA%\\HubeSoft\\HS-Backup\\Protokolle";

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool auto = args.Any(a => IsSwitch(a, "auto"));
            string[] rest = args.Where(a => !IsSwitch(a, "auto")).ToArray();
            string first = rest.FirstOrDefault()?.Trim() ?? "";

            if (first == "?" || IsSwitch(first, "?") || IsSwitch(first, "h") || first.Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(HelpText, AppInfo.Name + " – Hilfe", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            // „cfg“ und „nosys“ stammen aus HS-Backup 1.x; ohne Auftrag wird der zuletzt verwendete geöffnet
            bool openOnly = first.Length == 0 || first.Equals("cfg", StringComparison.OrdinalIgnoreCase)
                            || first.Equals("nosys", StringComparison.OrdinalIgnoreCase);
            string jobPath = openOnly ? Settings.LoadLastJob() ?? AppInfo.DefaultJobPath : JobFiles.Resolve(first);

            if (jobPath == null)
            {
                if (!auto)
                    MessageBox.Show($"Der Auftrag „{first}“ wurde nicht gefunden.\n\n{HelpText}", AppInfo.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return ExitJobMissing;
            }

            // Ein Auftrag darf nicht doppelt gleichzeitig laufen (z. B. Aufgabenplanung + Hand)
            using (var mutex = new Mutex(false, JobFiles.MutexName(jobPath)))
            {
                bool owned;
                try { owned = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { owned = true; }
                if (!owned)
                {
                    if (!auto)
                        MessageBox.Show($"Der Auftrag „{Path.GetFileName(jobPath)}“ ist bereits in einem anderen Fenster geöffnet.",
                            AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return ExitAlreadyRunning;
                }
                try
                {
                    var form = new MainForm(jobPath, startNow: !openOnly, auto: auto && !openOnly);
                    Application.Run(form);
                    return form.ExitCode;
                }
                finally { mutex.ReleaseMutex(); }
            }
        }

        private static bool IsSwitch(string arg, string name) =>
            arg != null && (arg.StartsWith("/") || arg.StartsWith("-")) &&
            arg.Substring(1).Equals(name, StringComparison.OrdinalIgnoreCase);
    }
}
