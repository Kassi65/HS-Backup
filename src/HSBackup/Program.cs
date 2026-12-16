using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using HubeSoft.Design;
using static HubeSoft.Backup.Texte;

namespace HubeSoft.Backup
{
    internal static class Program
    {
        /// <summary>Exitcodes: 0 = fehlerfrei, 1 = Fehler, 2 = abgebrochen, 3 = Auftrag fehlt/ungültig, 4 = läuft bereits.</summary>
        public const int ExitJobMissing = 3, ExitAlreadyRunning = 4;

        /// <summary>Hilfe zur Befehlszeile der Oberfläche in der aktiven Sprache.</summary>
        public static string HelpText => T("Hilfe_Text");

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // gespeicherte bzw. Windows-Sprache; /lang:de|en|es|fr hat Vorrang
            args = Sprache.Start(args, Settings.LoadLanguage());

            bool auto = args.Any(a => IsSwitch(a, "auto"));
            string[] rest = args.Where(a => !IsSwitch(a, "auto")).ToArray();
            string first = rest.FirstOrDefault()?.Trim() ?? "";

            if (first == "?" || IsSwitch(first, "?") || IsSwitch(first, "h") || first.Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(HelpText, F("Hilfe_Titel", AppInfo.Name), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            // „cfg“ und „nosys“ stammen aus HS-Backup 1.x; ohne Auftrag wird der zuletzt verwendete geöffnet
            bool openOnly = first.Length == 0 || first.Equals("cfg", StringComparison.OrdinalIgnoreCase)
                            || first.Equals("nosys", StringComparison.OrdinalIgnoreCase);
            string jobPath = openOnly ? Settings.LoadLastJob() ?? AppInfo.DefaultJobPath : JobFiles.Resolve(first);

            if (jobPath == null)
            {
                if (!auto)
                    MessageBox.Show(F("Auftrag_NichtGefunden", first) + "\n\n" + HelpText, AppInfo.Name,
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
                        MessageBox.Show(F("Auftrag_SchonOffen", Path.GetFileName(jobPath)),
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
