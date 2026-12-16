using System;
using System.IO;
using System.Linq;
using System.Threading;
using HubeSoft.Design;
using static HubeSoft.Backup.Texte;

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

        private static int Main(string[] args)
        {
            // im Programm gewählte Sprache bzw. Windows-Sprache; /lang:de|en|es|fr hat Vorrang
            args = Sprache.Start(args, AppInfo.SavedLanguage());
            CliOptions o = CliOptions.Parse(args);
            if (o.Help)
            {
                Out(F("Con_Titel", AppInfo.Name, AppInfo.Version) + $" ({AppInfo.Website})");
                Out("");
                Console.Out.Write(Plain(CliOptions.Usage));
                return ExitOk;
            }
            if (o.Error != null)
            {
                Err(F("Fehler_Zeile", o.Error));
                Err(F("Con_Hilfe", "HS-Backup-cli.exe"));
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
                    Err(o.JobPath != null ? F("Con_LaeuftAuftrag", Path.GetFileName(o.JobPath)) : T("Con_LaeuftZiel"));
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
                Out(F("Con_Gespeichert", o.SavePath));
                Out(F("Con_AusfuehrenMit", $"HS-Backup-cli.exe \"{o.SavePath}\""));
                return ExitOk;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Err(F("Fehler_Zeile", F("Con_NichtSpeichern", ex.Message.Trim())));
                return ExitError;
            }
        }

        private static int Run(CliOptions o)
        {
            BackupJob job = o.Job;
            bool showProgress = !o.Quiet && !Console.IsOutputRedirected;

            if (!o.Quiet)
            {
                Out(F("Con_Titel", AppInfo.Name, AppInfo.Version));
                Out(F("Con_Auftrag", o.JobPath ?? T("Con_Parameter")));
                Out(F("Con_Ziel", job.TargetRoot));
                Out(F(job.Mode == CopyMode.Alle ? "Con_QuellenAlle" : "Con_QuellenGeaenderte", job.Sources.Count));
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

                string log = BackupLog.Write(o.JobPath, job, result, T("Log_Befehlszeile"));
                PrintResult(o, result, log);
                return result.ExitCode;
            }
        }

        private static void PrintResult(CliOptions o, BackupResult r, string log)
        {
            if (r.FatalError != null)
            {
                Err(F("Fehler_Zeile", r.FatalError));
            }
            else if (!o.Quiet)
            {
                foreach (SourceResult s in r.Sources)
                {
                    Out(s.Source.Path);
                    Out(s.Done || s.Checked > 0
                        ? "  " + F("Con_Quelle", N(s.Checked), N(s.Copied), BackupLog.FormatBytes(s.Bytes), N(s.Errors)) +
                          (s.Retried > 0 ? F("Con_Wiederholt", N(s.Retried)) : "")
                        : "  " + T("Log_NichtBearbeitet"));
                }
                Out("");
            }

            if (r.Errors.Count > 0)
            {
                Err(F("Log_Fehler", N(r.Errors.Count)) + ":");
                foreach (BackupError e in r.Errors.Take(MaxErrorsShown))
                {
                    Err("  " + e.Path);
                    Err("    " + e.Message.Trim());
                }
                if (r.Errors.Count > MaxErrorsShown)
                    Err("  " + F("Con_WeitereFehler", N(r.Errors.Count - MaxErrorsShown)));
                Err("");
            }

            Out(F("Con_Ergebnis", BackupLog.Summary(r)));
            if (log != null) Out(F("Con_Protokoll", log));
        }

        private static string N(long n) => BackupLog.N(n);

        private static void Out(string text) => Console.Out.WriteLine(Plain(text));

        private static void Err(string text) => Console.Error.WriteLine(Plain(text));

        /// <summary>
        /// Die Konsole nutzt meist Codepage 850: Umlaute gehen, typografische Zeichen nicht.
        /// Statt sie als „?“ auszugeben, werden sie durch einfache Zeichen ersetzt.
        /// </summary>
        internal static string Plain(string text) => text
            .Replace('„', '"').Replace('“', '"').Replace('”', '"').Replace('›', '>')
            .Replace('‚', '\'').Replace('‘', '\'').Replace('’', '\'')
            .Replace('–', '-').Replace('—', '-').Replace("…", "...").Replace('·', '-')
            .Replace('\u202F', ' ');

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
                    ? F("Con_Zaehlt", N(p.Total))
                    : p.Phase == BackupPhase.Ordnerzeit
                    ? F("Con_Ordnerzeit", N(p.FoldersDone), N(p.FoldersTotal))
                    : F("Con_Fortschritt", N(p.Checked), N(p.Total), N(p.Copied), N(p.Errors));
                Write(Plain(text));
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
