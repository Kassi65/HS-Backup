using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace HubeSoft.Backup.Cli
{
    /// <summary>
    /// HS-Backup-cli.exe: Backup ohne Fenster, mit Fortschritt und Ergebnis in der Konsole.
    /// Exitcodes wie bei HS-Backup.exe: 0 = fehlerfrei, 1 = Fehler, 2 = abgebrochen,
    /// 3 = Auftrag oder Parameter ungültig, 4 = Auftrag läuft bereits.
    /// </summary>
    internal static class Program
    {
        private const int ExitOk = 0, ExitError = 1, ExitInvalid = 3, ExitAlreadyRunning = 4;
        private const int MaxErrorsShown = 20;
        private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

        private static int Main(string[] args)
        {
            CliOptions o = CliOptions.Parse(args);
            if (o.Help)
            {
                Out($"{AppInfo.Name} {AppInfo.Version} - Befehlszeile ({AppInfo.Website})");
                Out("");
                Console.Out.Write(Plain(CliOptions.Usage));
                return ExitOk;
            }
            if (o.Error != null)
            {
                Err("Fehler: " + o.Error);
                Err("Hilfe:  HS-Backup-cli.exe /?");
                return ExitInvalid;
            }

            if (o.SavePath != null) return SaveJob(o);

            // Derselbe Auftrag (bzw. dasselbe Ziel) darf nicht doppelt gleichzeitig laufen – auch nicht parallel zur Oberfläche
            using (var mutex = new Mutex(false, JobFiles.MutexName(o.JobPath ?? o.Job.TargetRoot)))
            {
                bool owned;
                try { owned = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { owned = true; }
                if (!owned)
                {
                    Err($"Der Auftrag {(o.JobPath != null ? "\"" + Path.GetFileName(o.JobPath) + "\"" : "für dieses Ziel")} läuft bereits.");
                    return ExitAlreadyRunning;
                }
                try { return Run(o); }
                finally { mutex.ReleaseMutex(); }
            }
        }

        private static int SaveJob(CliOptions o)
        {
            try
            {
                o.Job.Save(o.SavePath);
                Out("Auftrag gespeichert: " + o.SavePath);
                Out($"Ausführen mit:       HS-Backup-cli.exe \"{o.SavePath}\"");
                return ExitOk;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Err($"Fehler: Der Auftrag kann nicht gespeichert werden: {ex.Message.Trim()}");
                return ExitError;
            }
        }

        private static int Run(CliOptions o)
        {
            BackupJob job = o.Job;
            bool showProgress = !o.Quiet && !Console.IsOutputRedirected;

            if (!o.Quiet)
            {
                Out($"{AppInfo.Name} {AppInfo.Version} - Befehlszeile");
                Out("Auftrag:  " + (o.JobPath ?? "(Parameter der Befehlszeile)"));
                Out("Ziel:     " + job.TargetRoot);
                Out($"Quellen:  {job.Sources.Count}, kopiert werden {(job.Mode == CopyMode.Alle ? "alle Dateien" : "nur geänderte und neue Dateien")}");
                Out("");
            }

            using (var cts = new CancellationTokenSource())
            {
                // Strg+C beendet das Programm nicht hart, sondern bricht den Lauf sauber ab (Exitcode 2)
                ConsoleCancelEventHandler onCancel = (s, e) =>
                {
                    e.Cancel = true;
                    if (!cts.IsCancellationRequested) cts.Cancel();
                };
                Console.CancelKeyPress += onCancel;
                var line = new ProgressLine(showProgress);
                BackupResult result;
                try
                {
                    result = BackupEngine.Run(job, line, cts.Token);
                }
                finally
                {
                    Console.CancelKeyPress -= onCancel;
                    line.Clear();
                }

                string log = BackupLog.Write(o.JobPath, job, result, "Befehlszeile");
                PrintResult(o, result, log);
                return result.ExitCode;
            }
        }

        private static void PrintResult(CliOptions o, BackupResult r, string log)
        {
            if (r.FatalError != null)
            {
                Err("Fehler: " + r.FatalError);
            }
            else if (!o.Quiet)
            {
                foreach (SourceResult s in r.Sources)
                {
                    Out(s.Source.Path);
                    Out(s.Done || s.Checked > 0
                        ? $"  {N(s.Checked)} geprüft, {N(s.Copied)} kopiert ({BackupLog.FormatBytes(s.Bytes)}), {N(s.Errors)} Fehler" +
                          (s.Retried > 0 ? $", {N(s.Retried)} erst nach Wiederholung" : "")
                        : "  nicht bearbeitet");
                }
                Out("");
            }

            if (r.Errors.Count > 0)
            {
                Err($"Fehler ({N(r.Errors.Count)}):");
                foreach (BackupError e in r.Errors.Take(MaxErrorsShown))
                {
                    Err("  " + e.Path);
                    Err("    " + e.Message.Trim());
                }
                if (r.Errors.Count > MaxErrorsShown)
                    Err($"  ... und {N(r.Errors.Count - MaxErrorsShown)} weitere, siehe Protokoll.");
                Err("");
            }

            Out("Ergebnis:  " + BackupLog.Summary(r));
            if (log != null) Out("Protokoll: " + log);
        }

        private static string N(long n) => n.ToString("N0", De);

        private static void Out(string text) => Console.Out.WriteLine(Plain(text));

        private static void Err(string text) => Console.Error.WriteLine(Plain(text));

        /// <summary>
        /// Die Konsole nutzt meist Codepage 850: Umlaute gehen, typografische Zeichen nicht.
        /// Statt sie als „?“ auszugeben, werden sie durch einfache Zeichen ersetzt.
        /// </summary>
        internal static string Plain(string text) => text
            .Replace('„', '"').Replace('“', '"').Replace('”', '"')
            .Replace('‚', '\'').Replace('‘', '\'').Replace('’', '\'')
            .Replace('–', '-').Replace('—', '-').Replace("…", "...").Replace('·', '-');

        /// <summary>
        /// Fortschritt in einer Zeile, die per \r überschrieben wird. Die Engine meldet gedrosselt
        /// und synchron aus ihrem Thread – daher kein Progress&lt;T&gt; (der würde Meldungen umsortieren).
        /// </summary>
        private sealed class ProgressLine : IProgress<BackupProgress>
        {
            private readonly bool enabled;
            private int lastLength;

            public ProgressLine(bool enabled) { this.enabled = enabled; }

            public void Report(BackupProgress p)
            {
                if (!enabled || p.Phase == BackupPhase.Fertig) return;
                string text = p.Phase == BackupPhase.Zaehlen
                    ? $"Zähle Dateien ... {N(p.Total)}"
                    : p.Phase == BackupPhase.Ordnerzeit
                    ? $"Datum der Ordner wird übernommen ... {N(p.FoldersDone)} von {N(p.FoldersTotal)}"
                    : $"{N(p.Checked)} von {N(p.Total)} geprüft, {N(p.Copied)} kopiert, {N(p.Errors)} Fehler";
                Write(text);
            }

            private void Write(string text)
            {
                int width;
                try { width = Math.Max(20, Console.WindowWidth - 1); } catch (IOException) { width = 79; }
                if (text.Length > width) text = text.Substring(0, width);
                Console.Out.Write("\r" + text.PadRight(Math.Max(lastLength, text.Length)));
                lastLength = text.Length;
            }

            public void Clear()
            {
                if (!enabled || lastLength == 0) return;
                Console.Out.Write("\r" + new string(' ', lastLength) + "\r");
                lastLength = 0;
            }
        }
    }
}
