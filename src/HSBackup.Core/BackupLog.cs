using System;
using System.IO;
using System.Linq;
using System.Text;
using HubeSoft.Design;
using static HubeSoft.Backup.Texte;

namespace HubeSoft.Backup
{
    /// <summary>
    /// Schreibt ein Protokoll je Lauf nach %LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle
    /// (Name: Auftrag_JJJJ-MM-TT_HH-mm-ss.log). Die neuesten <see cref="Keep"/> Protokolle bleiben erhalten.
    /// </summary>
    public static class BackupLog
    {
        public const int Keep = 30;

        /// <summary>Schreibt das Protokoll und gibt seinen Pfad zurück (null, wenn es nicht geschrieben werden konnte).</summary>
        /// <param name="unsavedName">Name für Läufe ohne Auftragsdatei (z. B. „Befehlszeile“ in der aktiven Sprache).</param>
        public static string Write(string jobPath, BackupJob job, BackupResult r, string unsavedName = null) =>
            Write(AppInfo.LogFolder, jobPath, job, r, unsavedName);

        internal static string Write(string folder, string jobPath, BackupJob job, BackupResult r, string unsavedName = null)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string name = SafeName(jobPath != null ? Path.GetFileNameWithoutExtension(jobPath) : unsavedName ?? T("Log_NameAuftrag"));
                string file = Path.Combine(folder, $"{name}_{r.Started:yyyy-MM-dd_HH-mm-ss}.log");
                File.WriteAllText(file, Format(jobPath, job, r, unsavedName), new UTF8Encoding(true));
                Cleanup(folder, name);
                return file;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static string Format(string jobPath, BackupJob job, BackupResult r, string unsavedName = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine(F("Log_Titel", AppInfo.Name, AppInfo.Version));
            sb.AppendLine(new string('=', 60));

            // Kopf: Bezeichnungen je Sprache verschieden lang, daher gemeinsam ausgerichtet
            var head = new[]
            {
                Tuple.Create(T("Log_Gestartet"), r.Started.ToString("F", Sprache.Kultur)),
                Tuple.Create(T("Log_Dauer"), FormatDuration(r.Duration)),
                Tuple.Create(T("Log_Auftrag"), jobPath ?? (unsavedName != null ? $"({unsavedName})" : T("Log_NichtGespeichert"))),
                Tuple.Create(T("Log_Ziel"), job.TargetRoot),
                Tuple.Create(T("Log_Kopieren"), T(job.Mode == CopyMode.Alle ? "Log_Alle" : "Log_Geaenderte")),
                Tuple.Create(T("Log_Ordnerzeit"), T(job.KeepFolderTimes ? "Log_OrdnerzeitJa" : "Log_OrdnerzeitNein")),
                Tuple.Create(T("Log_Wiederholen"), job.Retries == 0 ? T("Log_WiederholenNein")
                    : job.Retries == 1 ? T("Log_WiederholenEinmal") : F("Log_WiederholenBis", job.Retries)),
                Tuple.Create(T("Log_Ergebnis"), Summary(r)),
            };
            int width = head.Max(h => h.Item1.Length) + 2;
            foreach (var h in head) sb.AppendLine((h.Item1 + ":").PadRight(width) + h.Item2);
            sb.AppendLine();

            if (r.FatalError != null)
            {
                sb.AppendLine(T("Log_NichtBegonnen"));
                sb.AppendLine("  " + r.FatalError);
                sb.AppendLine();
            }

            sb.AppendLine(T("Log_Quellen"));
            sb.AppendLine(new string('-', 60));
            foreach (SourceResult s in r.Sources)
            {
                sb.AppendLine(s.Source.ToLine());
                sb.AppendLine(s.Done || s.Checked > 0
                    ? "  " + F("Log_Quelle", N(s.Checked), N(s.Copied), FormatBytes(s.Bytes), s.Errors) +
                      (s.Retried > 0 ? F("Log_Wiederholt", N(s.Retried)) : "")
                    : "  " + T("Log_NichtBearbeitet"));
            }
            sb.AppendLine();

            if (r.Errors.Count > 0)
            {
                sb.AppendLine(F("Log_Fehler", r.Errors.Count));
                sb.AppendLine(new string('-', 60));
                foreach (BackupError e in r.Errors)
                {
                    sb.AppendLine(e.Path);
                    sb.AppendLine("  " + e.Message.Trim());
                }
            }
            return sb.ToString();
        }

        /// <summary>Kurze Zusammenfassung für Statuszeile, Screenreader und Protokoll.</summary>
        public static string Summary(BackupResult r)
        {
            if (r.FatalError != null) return F("Sum_NichtAusgefuehrt", r.FatalError);
            string state = T(r.Canceled ? "Sum_Abgebrochen" : r.LimitReached ? "Sum_Fehlergrenze" : "Sum_Fertig");
            return F("Sum_Kopiert", state, N(r.Copied), N(r.Checked), FormatBytes(r.Bytes)) +
                   (r.Retried > 0 ? F("Sum_Wiederholt", N(r.Retried)) : "") +
                   F("Sum_Ende", N(r.ErrorCount), FormatDuration(r.Duration));
        }

        /// <summary>Ganze Zahl mit Tausendertrennzeichen der aktiven Sprache.</summary>
        public static string N(long n) => n.ToString("N0", Sprache.Kultur);

        public static string FormatBytes(long bytes)
        {
            string[] units = T("Einheiten").Split('|');
            double v = bytes;
            int u = 0;
            while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
            return u == 0 ? $"{bytes} {units[0]}" : v.ToString(v < 10 ? "0.0" : "0", Sprache.Kultur) + " " + units[u];
        }

        public static string FormatDuration(TimeSpan t) =>
            t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes} min"
            : t.TotalMinutes >= 1 ? $"{t.Minutes} min {t.Seconds} s"
            : $"{t.TotalSeconds.ToString("0.0", Sprache.Kultur)} s";

        private static string SafeName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Length == 0 ? T("Log_NameAuftrag") : name;
        }

        private static void Cleanup(string folder, string name)
        {
            foreach (FileInfo old in new DirectoryInfo(folder).GetFiles(name + "_*.log")
                         .OrderByDescending(f => f.Name, StringComparer.OrdinalIgnoreCase).Skip(Keep))
            {
                try { old.Delete(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
