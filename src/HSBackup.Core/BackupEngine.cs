using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace HubeSoft.Backup
{
    public enum BackupPhase { Zaehlen, Kopieren, Fertig }

    /// <summary>Zwischenstand für die Oberfläche (wird gedrosselt gemeldet).</summary>
    public sealed class BackupProgress
    {
        public BackupPhase Phase { get; set; }
        public int SourceIndex { get; set; }
        public string CurrentFile { get; set; } = "";
        public long Total { get; set; }        // gezählte Dateien (0, solange unbekannt)
        public long Checked { get; set; }
        public long Copied { get; set; }
        public int Errors { get; set; }
    }

    public sealed class BackupError
    {
        public BackupError(string path, string message) { Path = path; Message = message; }
        public string Path { get; }
        public string Message { get; }
    }

    /// <summary>Ergebnis je Quelle (für die Spalte „Ergebnis“ und das Protokoll).</summary>
    public sealed class SourceResult
    {
        public SourceResult(BackupSource source) { Source = source; }
        public BackupSource Source { get; }
        public long Checked { get; set; }
        public long Copied { get; set; }
        public long Bytes { get; set; }
        public int Errors { get; set; }
        /// <summary>Dateien, die erst nach mindestens einer Wiederholung kopiert werden konnten.</summary>
        public long Retried { get; set; }
        public bool Done { get; set; }
    }

    public sealed class BackupResult
    {
        public DateTime Started { get; set; }
        public TimeSpan Duration { get; set; }
        public List<SourceResult> Sources { get; } = new List<SourceResult>();
        public List<BackupError> Errors { get; } = new List<BackupError>();
        public bool Canceled { get; set; }
        public bool LimitReached { get; set; }
        /// <summary>Lauf konnte gar nicht beginnen (z. B. Ziellaufwerk fehlt).</summary>
        public string FatalError { get; set; }

        public long Checked => Sources.Sum(s => s.Checked);
        public long Copied => Sources.Sum(s => s.Copied);
        public long Bytes => Sources.Sum(s => s.Bytes);
        public long Retried => Sources.Sum(s => s.Retried);
        public int ErrorCount => Errors.Count;
        public bool Success => FatalError == null && !Canceled && !LimitReached && Errors.Count == 0;

        /// <summary>Exitcode für /auto: 0 = fehlerfrei, 1 = Fehler, 2 = abgebrochen.</summary>
        public int ExitCode => Canceled ? 2 : (Success ? 0 : 1);
    }

    /// <summary>
    /// Führt einen Backup-Auftrag aus (synchron – die Oberfläche ruft ihn per Task.Run auf).
    /// Erst werden die Dateien gezählt (für den Fortschritt), dann kopiert. Fehler einzelner Dateien
    /// werden gesammelt; abgebrochen wird erst, wenn mehr Fehler als die Fehlergrenze auftreten.
    /// </summary>
    public sealed class BackupEngine
    {
        public const string PartSuffix = ".hsbu-part";

        /// <summary>Ordner, die nie gesichert werden (Papierkorb, Systemwiederherstellung).</summary>
        private static readonly HashSet<string> SkipFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "$RECYCLE.BIN", "RECYCLED", "RECYCLER", "System Volume Information",
        };

        /// <summary>FAT/exFAT speichern Zeiten nur auf 2 s genau.</summary>
        private static readonly TimeSpan TimeTolerance = TimeSpan.FromSeconds(2);

        /// <summary>Wartezeit vor einer Wiederholung nach einem Fehler (in Tests verkürzt).</summary>
        internal static TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

        private static readonly long ReportInterval = Stopwatch.Frequency / 8;   // höchstens 8 Meldungen je Sekunde

        private readonly BackupJob job;
        private readonly IProgress<BackupProgress> progress;
        private readonly CancellationToken token;
        private readonly BackupResult result = new BackupResult();
        private readonly BackupProgress state = new BackupProgress();
        private string targetRoot;
        private long lastReport;

        private BackupEngine(BackupJob job, IProgress<BackupProgress> progress, CancellationToken token)
        {
            this.job = job;
            this.progress = progress;
            this.token = token;
        }

        public static BackupResult Run(BackupJob job, IProgress<BackupProgress> progress, CancellationToken token)
        {
            var engine = new BackupEngine(job.Clone(), progress, token);
            return engine.Execute();
        }

        private BackupResult Execute()
        {
            var watch = Stopwatch.StartNew();
            result.Started = DateTime.Now;
            foreach (BackupSource s in job.Sources) result.Sources.Add(new SourceResult(s));
            try
            {
                if (!Prepare()) return result;

                state.Phase = BackupPhase.Zaehlen;
                foreach (BackupSource s in job.Sources) Count(s);
                Report(true);

                state.Phase = BackupPhase.Kopieren;
                for (int i = 0; i < result.Sources.Count; i++)
                {
                    state.SourceIndex = i;
                    Process(result.Sources[i]);
                    result.Sources[i].Done = true;
                }
            }
            catch (OperationCanceledException)
            {
                result.Canceled = true;
            }
            catch (ErrorLimitException)
            {
                result.LimitReached = true;
            }
            finally
            {
                watch.Stop();
                result.Duration = watch.Elapsed;
                state.Phase = BackupPhase.Fertig;
                Report(true);
            }
            return result;
        }

        /// <summary>Prüft den Auftrag und legt den Zielordner an.</summary>
        private bool Prepare()
        {
            if (job.Target.Trim().Length == 0) { result.FatalError = "Es ist kein Zielordner angegeben."; return false; }
            if (job.Sources.Count == 0) { result.FatalError = "Der Auftrag enthält keine Quellen."; return false; }
            try
            {
                targetRoot = Path.GetFullPath(job.TargetRoot);
                string drive = Path.GetPathRoot(targetRoot);
                if (string.IsNullOrEmpty(drive) || !Directory.Exists(LongPath.Of(drive)))
                {
                    result.FatalError = $"Das Ziel „{drive}“ ist nicht erreichbar (Laufwerk nicht vorhanden oder Netzwerk getrennt).";
                    return false;
                }
                Directory.CreateDirectory(LongPath.Of(targetRoot));
                return true;
            }
            catch (Exception ex) when (IsIoError(ex))
            {
                result.FatalError = $"Der Zielordner „{job.TargetRoot}“ kann nicht angelegt werden: {ex.Message}";
                return false;
            }
        }

        // ------------------------------------------------------------------ Zählen

        /// <summary>Zählt die Dateien einer Quelle und addiert sie zu state.Total (Fehler meldet erst der Kopierlauf).</summary>
        private void Count(BackupSource source)
        {
            if (!source.IsFolder) { state.Total++; return; }
            string root;
            try { root = Path.GetFullPath(source.Path); }
            catch (Exception ex) when (IsIoError(ex)) { return; }
            if (!Directory.Exists(LongPath.Of(root))) return;
            foreach (string dir in WalkFolders(root, null))
            {
                try { state.Total += new DirectoryInfo(LongPath.Of(dir)).EnumerateFiles().LongCount(); }
                catch (Exception ex) when (IsIoError(ex)) { }
                Report(false);
            }
        }

        // ------------------------------------------------------------------ Kopieren

        private void Process(SourceResult sr)
        {
            // Quellordner, deren Zeitstempel im Ziel übernommen werden – erst am Ende, denn jedes
            // Kopieren in einen Ordner setzt dessen Änderungszeit neu.
            var folders = new List<string>();
            try { ProcessSource(sr, folders); }
            finally { ApplyFolderTimes(folders); }
        }

        private void ProcessSource(SourceResult sr, List<string> folders)
        {
            BackupSource source = sr.Source;
            string srcPath;
            try { srcPath = Path.GetFullPath(source.Path); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                AddError(sr, source.Path, "Ungültiger Pfad: " + ex.Message);
                return;
            }

            if (!source.IsFolder)
            {
                var fi = new FileInfo(LongPath.Of(srcPath));
                if (!fi.Exists) { AddError(sr, srcPath, "Datei nicht gefunden."); return; }
                string dstDir = Path.GetDirectoryName(job.MapToTarget(srcPath));
                try { Directory.CreateDirectory(LongPath.Of(dstDir)); }
                catch (Exception ex) when (IsIoError(ex)) { AddError(sr, dstDir, "Zielordner kann nicht angelegt werden: " + ex.Message); return; }
                AddFolderAndParents(folders, Path.GetDirectoryName(srcPath));
                CopyIfNeeded(sr, fi, srcPath, Path.Combine(dstDir, fi.Name));
                return;
            }

            if (!Directory.Exists(LongPath.Of(srcPath))) { AddError(sr, srcPath, "Ordner nicht gefunden."); return; }
            bool first = true;

            foreach (string dir in WalkFolders(srcPath, (path, ex) => AddError(sr, path, ex.Message)))
            {
                string dstDir = job.MapToTarget(dir);
                try { Directory.CreateDirectory(LongPath.Of(dstDir)); }
                catch (Exception ex) when (IsIoError(ex))
                {
                    AddError(sr, dstDir, "Zielordner kann nicht angelegt werden: " + ex.Message);
                    continue;
                }
                if (first) { AddFolderAndParents(folders, Path.GetDirectoryName(dir)); first = false; }
                folders.Add(dir);

                List<FileInfo> files;
                try { files = new DirectoryInfo(LongPath.Of(dir)).EnumerateFiles().ToList(); }
                catch (Exception ex) when (IsIoError(ex)) { AddError(sr, dir, ex.Message); continue; }

                foreach (FileInfo fi in files)
                {
                    if (fi.Name.EndsWith(PartSuffix, StringComparison.OrdinalIgnoreCase)) continue;
                    CopyIfNeeded(sr, fi, Path.Combine(dir, fi.Name), Path.Combine(dstDir, fi.Name));
                }
            }
        }

        /// <summary>
        /// Liefert den Ordner und alle Unterordner (Tiefensuche, ohne Rekursion). Übersprungen werden
        /// Verknüpfungen/Junctions (sonst Endlosschleifen), Papierkorb und Systemordner sowie das
        /// Sicherungsziel selbst, falls es innerhalb der Quelle liegt.
        /// </summary>
        private IEnumerable<string> WalkFolders(string root, Action<string, Exception> onError)
        {
            var stack = new Stack<string>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                string dir = stack.Pop();
                yield return dir;

                List<DirectoryInfo> subs;
                try { subs = new DirectoryInfo(LongPath.Of(dir)).EnumerateDirectories().ToList(); }
                catch (Exception ex) when (IsIoError(ex)) { onError?.Invoke(dir, ex); continue; }

                // umgekehrt auf den Stapel, damit alphabetisch abgearbeitet wird
                foreach (DirectoryInfo d in subs.OrderByDescending(x => x.Name, StringComparer.OrdinalIgnoreCase))
                {
                    if ((d.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    if (SkipFolders.Contains(d.Name)) continue;
                    string path = Path.Combine(dir, d.Name);
                    if (IsSameOrInside(path, targetRoot)) continue;
                    stack.Push(path);
                }
            }
        }

        /// <summary>
        /// Übernimmt Erstell- und Änderungszeit der Quellordner für ihre Zielordner (Option
        /// „Zeitstempel der Ordner übernehmen“). Laufwerks- und Freigabewurzeln bleiben unberührt; Fehler
        /// sind kein Backup-Fehler. Manche Ziele (z. B. NAS mit Samba) speichern keine Erstellzeit und
        /// zeigen stattdessen die Änderungszeit an – deshalb wird die Änderungszeit zuletzt gesetzt.
        /// </summary>
        private void ApplyFolderTimes(List<string> folders)
        {
            if (!job.KeepFolderTimes) return;
            for (int i = folders.Count - 1; i >= 0; i--)
            {
                string srcDir = folders[i];
                try
                {
                    if (string.Equals(Path.GetPathRoot(srcDir)?.TrimEnd('\\'), srcDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                    var src = new DirectoryInfo(LongPath.Of(srcDir));
                    var dst = new DirectoryInfo(LongPath.Of(job.MapToTarget(srcDir)));
                    if (!src.Exists || !dst.Exists) continue;
                    if (dst.CreationTimeUtc != src.CreationTimeUtc) dst.CreationTimeUtc = src.CreationTimeUtc;
                    if (dst.LastWriteTimeUtc != src.LastWriteTimeUtc) dst.LastWriteTimeUtc = src.LastWriteTimeUtc;
                }
                catch (Exception ex) when (IsIoError(ex)) { }
            }
        }

        /// <summary>
        /// Die übergeordneten Ordner einer Quelle werden im Ziel mit angelegt – auch sie erhalten ihre
        /// Zeitstempel (<paramref name="dir"/> selbst und alle darüber bis unterhalb der Wurzel).
        /// </summary>
        private static void AddFolderAndParents(List<string> folders, string dir)
        {
            while (!string.IsNullOrEmpty(dir) && Path.GetDirectoryName(dir) != null)
            {
                folders.Add(dir);
                dir = Path.GetDirectoryName(dir);
            }
        }

        private static bool IsSameOrInside(string path, string root)
        {
            if (string.IsNullOrEmpty(root)) return false;
            string p = path.TrimEnd('\\') + "\\";
            string r = root.TrimEnd('\\') + "\\";
            return p.StartsWith(r, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Kopiert eine Datei, falls nötig. Schlägt das fehl (z. B. Datei gesperrt, Netzwerk kurz weg),
        /// wird bis zu <see cref="BackupJob.Retries"/>-mal nach kurzer Wartezeit erneut versucht;
        /// erst danach zählt der Fehler. Eine verschwundene Quelldatei wird nicht wiederholt.
        /// </summary>
        private void CopyIfNeeded(SourceResult sr, FileInfo src, string srcPath, string dstPath)
        {
            token.ThrowIfCancellationRequested();
            sr.Checked++;
            state.Checked++;
            state.CurrentFile = srcPath;

            bool copied = false;
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    if (!copied)
                    {
                        if (attempt > 0) src.Refresh();
                        bool archive = job.UseArchiveBit && (src.Attributes & FileAttributes.Archive) != 0;
                        if (!NeedsCopy(src, dstPath) && !archive) break;
                        CopyFile(srcPath, dstPath, src);
                        copied = true;
                        sr.Copied++;
                        sr.Bytes += src.Length;
                        state.Copied++;
                        if (attempt > 0) sr.Retried++;
                    }
                    if (job.UseArchiveBit)
                        File.SetAttributes(LongPath.Of(srcPath), File.GetAttributes(LongPath.Of(srcPath)) & ~FileAttributes.Archive);
                    break;
                }
                catch (Exception ex) when (IsIoError(ex))
                {
                    DeletePart(dstPath);
                    if (attempt < job.Retries && File.Exists(LongPath.Of(srcPath)))
                    {
                        Report(false);
                        if (token.WaitHandle.WaitOne(RetryDelay)) token.ThrowIfCancellationRequested();
                        continue;
                    }
                    AddError(sr, srcPath, attempt > 0 ? $"{ex.Message.Trim()} (nach {attempt + 1} Versuchen)" : ex.Message);
                    break;
                }
            }
            Report(false);
        }

        /// <summary>Entfernt eine halb geschriebene Hilfsdatei nach einem Fehler.</summary>
        private static void DeletePart(string dstPath)
        {
            try
            {
                string part = LongPath.Of(dstPath + PartSuffix);
                if (!File.Exists(part)) return;
                ClearReadOnly(part);
                File.Delete(part);
            }
            catch (Exception ex) when (IsIoError(ex)) { }
        }

        private bool NeedsCopy(FileInfo src, string dstPath)
        {
            if (job.Mode == CopyMode.Alle) return true;
            var dst = new FileInfo(LongPath.Of(dstPath));
            if (!dst.Exists) return true;
            return src.Length != dst.Length || src.LastWriteTimeUtc - dst.LastWriteTimeUtc > TimeTolerance;
        }

        /// <summary>
        /// Kopiert erst nach „ziel.hsbu-part“ und benennt danach um – ein abgebrochener Lauf hinterlässt
        /// keine halbe Datei unter dem richtigen Namen. Schreibschutz im Ziel wird aufgehoben.
        /// Änderungszeit (File.Copy) und Erstellzeit bleiben erhalten.
        /// </summary>
        internal static void CopyFile(string srcPath, string dstPath, FileInfo src)
        {
            string part = LongPath.Of(dstPath + PartSuffix);
            string dst = LongPath.Of(dstPath);
            ClearReadOnly(part);
            File.Copy(LongPath.Of(srcPath), part, true);
            try { File.SetCreationTimeUtc(part, src.CreationTimeUtc); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (File.Exists(dst))
            {
                ClearReadOnly(dst);
                File.Delete(dst);
            }
            File.Move(part, dst);
        }

        private static void ClearReadOnly(string path)
        {
            if (!File.Exists(path)) return;
            FileAttributes a = File.GetAttributes(path);
            if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(path, a & ~FileAttributes.ReadOnly);
        }

        // ------------------------------------------------------------------ Hilfen

        private void AddError(SourceResult sr, string path, string message)
        {
            result.Errors.Add(new BackupError(path, message));
            sr.Errors++;
            state.Errors++;
            Report(false);
            if (result.Errors.Count > job.ErrorLimit) throw new ErrorLimitException();
        }

        private void Report(bool force)
        {
            if (progress == null) return;
            long now = Stopwatch.GetTimestamp();
            if (!force && now - lastReport < ReportInterval) return;
            lastReport = now;
            progress.Report(new BackupProgress
            {
                Phase = state.Phase,
                SourceIndex = state.SourceIndex,
                CurrentFile = state.CurrentFile,
                Total = state.Total,
                Checked = state.Checked,
                Copied = state.Copied,
                Errors = state.Errors,
            });
        }

        private static bool IsIoError(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException ||
            ex is ArgumentException || ex is NotSupportedException;

        private sealed class ErrorLimitException : Exception { }
    }

    /// <summary>
    /// Lange Pfade (über 260 Zeichen) funktionieren unabhängig von der Windows-Einstellung
    /// „LongPathsEnabled“ nur mit dem Präfix \\?\ – es wird hier für alle Dateizugriffe gesetzt.
    /// </summary>
    public static class LongPath
    {
        public static string Of(string path)
        {
            if (string.IsNullOrEmpty(path) || path.StartsWith(@"\\?\")) return path;
            if (path.StartsWith(@"\\")) return @"\\?\UNC\" + path.Substring(2);
            return @"\\?\" + path;
        }
    }
}
