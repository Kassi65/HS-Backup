using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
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
            "ohne Parameter\tÖffnet den Standardauftrag (default.bu) zum Bearbeiten.\n" +
            "cfg\t\twie ohne Parameter (Kompatibilität mit HS-Backup 1.x).\n" +
            "Auftrag.bu\tÖffnet den Auftrag und startet das Backup sofort.\n" +
            "Auftrag.bu /auto\tStartet das Backup und schließt das Fenster danach\n" +
            "\t\tohne Rückfrage – geeignet für die Windows-Aufgabenplanung.\n" +
            "?, /?, help\tzeigt diese Hilfe.\n\n" +
            "Exitcodes: 0 = fehlerfrei, 1 = mit Fehlern, 2 = abgebrochen,\n" +
            "3 = Auftrag nicht gefunden oder ungültig, 4 = Auftrag läuft bereits.\n\n" +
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

            // „cfg“ und „nosys“ stammen aus HS-Backup 1.x und öffnen einfach den Standardauftrag
            bool openOnly = first.Length == 0 || first.Equals("cfg", StringComparison.OrdinalIgnoreCase)
                            || first.Equals("nosys", StringComparison.OrdinalIgnoreCase);
            string jobPath = openOnly ? AppInfo.DefaultJobPath : ResolveJob(first);

            if (jobPath == null)
            {
                if (!auto)
                    MessageBox.Show($"Der Auftrag „{first}“ wurde nicht gefunden.\n\n{HelpText}", AppInfo.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return ExitJobMissing;
            }

            // Ein Auftrag darf nicht doppelt gleichzeitig laufen (z. B. Aufgabenplanung + Hand)
            using (var mutex = new Mutex(false, MutexName(jobPath)))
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

        /// <summary>Auftrag suchen: wie angegeben, sonst im Datenordner, sonst neben der exe (wie in 1.x).</summary>
        private static string ResolveJob(string arg)
        {
            string name = arg.Trim('"');
            if (Path.GetExtension(name).Length == 0) name += ".bu";
            try
            {
                if (File.Exists(name)) return Path.GetFullPath(name);
                if (!Path.IsPathRooted(name))
                {
                    foreach (string dir in new[] { AppInfo.DataFolder, AppDomain.CurrentDomain.BaseDirectory })
                    {
                        string p = Path.Combine(dir, name);
                        if (File.Exists(p)) return Path.GetFullPath(p);
                    }
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException) { }
            return null;
        }

        private static string MutexName(string jobPath)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(jobPath).ToUpperInvariant()));
                return @"Local\HubeSoft.HS-Backup." + BitConverter.ToString(hash, 0, 12).Replace("-", "");
            }
        }
    }
}
