using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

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
        /// <param name="unsavedName">Name für Läufe ohne Auftragsdatei (z. B. „Befehlszeile“).</param>
        public static string Write(string jobPath, BackupJob job, BackupResult r, string unsavedName = null) =>
            Write(AppInfo.LogFolder, jobPath, job, r, unsavedName);

        internal static string Write(string folder, string jobPath, BackupJob job, BackupResult r, string unsavedName = null)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string name = SafeName(jobPath != null ? Path.GetFileNameWithoutExtension(jobPath) : unsavedName ?? "Auftrag");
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
            CultureInfo de = CultureInfo.GetCultureInfo("de-DE");
            var sb = new StringBuilder();
            sb.AppendLine($"{AppInfo.Name} {AppInfo.Version} – Protokoll des Backup-Laufs");
            sb.AppendLine(new string('=', 60));
            sb.AppendLine($"Gestartet:   {r.Started.ToString("dddd, dd.MM.yyyy HH:mm:ss", de)}");
            sb.AppendLine($"Dauer:       {FormatDuration(r.Duration)}");
            sb.AppendLine($"Auftrag:     {jobPath ?? (unsavedName != null ? $"({unsavedName})" : "(nicht gespeichert)")}");
            sb.AppendLine($"Ziel:        {job.TargetRoot}");
            sb.AppendLine($"Kopieren:    {(job.Mode == CopyMode.Alle ? "alle Dateien" : "nur geänderte Dateien")}");
            sb.AppendLine($"Ordnerzeit:  {(job.KeepFolderTimes ? "Datum (erstellt, geändert) aus der Quelle übernommen" : "nicht übernommen")}");
            sb.AppendLine($"Wiederholen: {(job.Retries == 0 ? "nein" : job.Retries == 1 ? "1-mal je Datei nach einem Fehler" : $"bis zu {job.Retries}-mal je Datei nach einem Fehler")}");
            sb.AppendLine($"Ergebnis:    {Summary(r)}");
            sb.AppendLine();

            if (r.FatalError != null)
            {
                sb.AppendLine("Der Lauf konnte nicht beginnen:");
                sb.AppendLine("  " + r.FatalError);
                sb.AppendLine();
            }

            sb.AppendLine("Quellen");
            sb.AppendLine(new string('-', 60));
            foreach (SourceResult s in r.Sources)
            {
                sb.AppendLine(s.Source.ToLine());
                sb.AppendLine(s.Done || s.Checked > 0
                    ? $"  {s.Checked.ToString("N0", de)} geprüft, {s.Copied.ToString("N0", de)} kopiert ({FormatBytes(s.Bytes)}), {s.Errors} Fehler" +
                      (s.Retried > 0 ? $", {s.Retried.ToString("N0", de)} erst nach Wiederholung kopiert" : "")
                    : "  nicht bearbeitet");
            }
            sb.AppendLine();

            if (r.Errors.Count > 0)
            {
                sb.AppendLine($"Fehler ({r.Errors.Count})");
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
            CultureInfo de = CultureInfo.GetCultureInfo("de-DE");
            if (r.FatalError != null) return "nicht ausgeführt – " + r.FatalError;
            string state = r.Canceled ? "Abgebrochen" : r.LimitReached ? "Abgebrochen (Fehlergrenze überschritten)" : "Fertig";
            return $"{state}: {r.Copied.ToString("N0", de)} von {r.Checked.ToString("N0", de)} Dateien kopiert " +
                   $"({FormatBytes(r.Bytes)}), " +
                   (r.Retried > 0 ? $"davon {r.Retried.ToString("N0", de)} nach Wiederholung, " : "") +
                   $"{r.ErrorCount.ToString("N0", de)} Fehler, Dauer {FormatDuration(r.Duration)}.";
        }

        public static string FormatBytes(long bytes)
        {
            CultureInfo de = CultureInfo.GetCultureInfo("de-DE");
            string[] units = { "Byte", "KB", "MB", "GB", "TB" };
            double v = bytes;
            int u = 0;
            while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
            return u == 0 ? $"{bytes} Byte" : v.ToString(v < 10 ? "0.0" : "0", de) + " " + units[u];
        }

        public static string FormatDuration(TimeSpan t) =>
            t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes} min"
            : t.TotalMinutes >= 1 ? $"{t.Minutes} min {t.Seconds} s"
            : $"{t.TotalSeconds.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))} s";

        private static string SafeName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Length == 0 ? "Auftrag" : name;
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
