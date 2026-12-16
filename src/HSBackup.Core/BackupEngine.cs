using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using static HubeSoft.Backup.Texte;

namespace HubeSoft.Backup
{
    public enum BackupPhase { Zaehlen, Kopieren, Ordnerzeit, Fertig }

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
        /// <summary>Phase Ordnerzeit: erledigte und alle Ordner, deren Datum übernommen wird.</summary>
        public int FoldersDone { get; set; }
        public int FoldersTotal { get; set; }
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
        public string FatalError => FatalSource?.Invoke();
        /// <summary>Als Funktion, damit die Meldung einem Sprachwechsel folgt.</summary>
        internal Func<string> FatalSource { get; set; }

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
    /// Auf Geschwindigkeit ausgelegt:
    /// <list type="bullet">
    /// <item>Jeder Quell- und Zielordner wird genau einmal aufgelistet; ob eine Datei kopiert werden muss,
    /// ergibt sich aus diesen Listen ohne weitere Abfragen je Datei (wichtig bei Netzlaufwerken).</item>
    /// <item>Bis zu <see cref="BackupJob.Parallel"/> Dateien werden gleichzeitig kopiert.</item>
    /// <item>Gezählt wird (für den Fortschritt) nebenher – das Kopieren beginnt sofort.</item>
    /// </list>
    /// Fehler einzelner Dateien werden gesammelt; abgebrochen wird erst, wenn mehr Fehler als die
    /// Fehlergrenze auftreten.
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
        private readonly object sync = new object();   // schützt result, state und Zähler je Quelle
        private readonly BackupProgress state = new BackupProgress();
        private CancellationTokenSource stopSource;     // Abbruch durch Benutzer oder Fehlergrenze
        private CancellationToken stop;
        private volatile bool limitReached;
        private long total;
        private string targetRoot;
        private long lastReport;

        /// <summary>Ein Quellordner mit seinen Dateien (null, wenn er nicht gelesen werden konnte).</summary>
        private sealed class Folder
        {
            public Folder(string path, List<FileInfo> files) { Path = path; Files = files; }
            public string Path { get; }
            public List<FileInfo> Files { get; }
        }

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
            Task counting = null;
            using (stopSource = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                stop = stopSource.Token;
                try
                {
                    if (!Prepare()) return result;

                    state.Phase = BackupPhase.Kopieren;
                    counting = Task.Run(() => CountAll());
                    for (int i = 0; i < result.Sources.Count; i++)
                    {
                        lock (sync) state.SourceIndex = i;
                        Process(result.Sources[i]);
                        result.Sources[i].Done = true;
                    }
                    stop.ThrowIfCancellationRequested();
                }
                catch (OperationCanceledException)
                {
                    if (limitReached) result.LimitReached = true;
                    else result.Canceled = true;
                }
                finally
                {
                    if (result.Canceled || result.LimitReached) stopSource.Cancel();
                    try { counting?.Wait(); } catch (AggregateException) { }
                    watch.Stop();
                    result.Duration = watch.Elapsed;
                    state.Phase = BackupPhase.Fertig;
                    Report(true);
                }
            }
            return result;
        }

        /// <summary>Prüft den Auftrag und legt den Zielordner an.</summary>
        private bool Prepare()
        {
            if (job.Target.Trim().Length == 0) { result.FatalSource = () => T("Err_KeinZiel"); return false; }
            if (job.Sources.Count == 0) { result.FatalSource = () => T("Err_KeineQuellen"); return false; }
            try
            {
                targetRoot = Path.GetFullPath(job.TargetRoot);
                string drive = Path.GetPathRoot(targetRoot);
                if (string.IsNullOrEmpty(drive) || !Directory.Exists(LongPath.Of(drive)))
                {
                    result.FatalSource = () => F("Err_ZielFehlt", drive);
                    return false;
                }
                Directory.CreateDirectory(LongPath.Of(targetRoot));
                return true;
            }
            catch (Exception ex) when (IsIoError(ex))
            {
                string root = job.TargetRoot, message = ex.Message;
                result.FatalSource = () => F("Err_ZielAnlegen", root, message);
                return false;
            }
        }

        // ------------------------------------------------------------------ Zählen (nebenher)

        /// <summary>Zählt alle Dateien für die Fortschrittsanzeige (Fehler meldet erst der Kopierlauf).</summary>
        private void CountAll()
        {
            try
            {
                foreach (BackupSource source in job.Sources)
                {
                    if (!source.IsFolder) { Interlocked.Increment(ref total); continue; }
                    string root;
                    try { root = Path.GetFullPath(source.Path); }
                    catch (Exception ex) when (IsIoError(ex)) { continue; }
                    if (!Directory.Exists(LongPath.Of(root))) continue;
                    foreach (Folder f in WalkFolders(root, null))
                        if (f.Files != null) Interlocked.Add(ref total, f.Files.Count);
                }
            }
            catch (OperationCanceledException) { }
        }

        // ------------------------------------------------------------------ Kopieren

        private void Process(SourceResult sr)
        {
            // Quellordner, deren Zeitstempel im Ziel übernommen werden – erst am Ende, denn jedes
            // Kopieren in einen Ordner setzt dessen Änderungszeit neu.
            var folders = new List<string>();
            var pool = new WorkPool(job.Parallel, stop);
            try
            {
                ProcessSource(sr, folders, pool);
                pool.Finish();
            }
            finally
            {
                pool.Dispose();
                ApplyFolderTimes(folders);
                lock (sync) state.Phase = BackupPhase.Kopieren;
            }
            stop.ThrowIfCancellationRequested();
        }

        private void ProcessSource(SourceResult sr, List<string> folders, WorkPool pool)
        {
            BackupSource source = sr.Source;
            string srcPath;
            try { srcPath = Path.GetFullPath(source.Path); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                AddError(sr, source.Path, F("Err_Pfad", ex.Message));
                return;
            }

            if (!source.IsFolder)
            {
                var fi = new FileInfo(LongPath.Of(srcPath));
                if (!fi.Exists) { AddError(sr, srcPath, T("Err_DateiFehlt")); return; }
                string dstDir = Path.GetDirectoryName(job.MapToTarget(srcPath));
                Dictionary<string, FileInfo> existing;
                try { existing = OpenTargetFolder(dstDir); }
                catch (Exception ex) when (IsIoError(ex)) { AddError(sr, dstDir, F("Err_Ordner", ex.Message)); return; }
                AddFolderAndParents(folders, Path.GetDirectoryName(srcPath));
                pool.Run(CopyJob(sr, fi, srcPath, Path.Combine(dstDir, fi.Name), existing));
                return;
            }

            if (!Directory.Exists(LongPath.Of(srcPath))) { AddError(sr, srcPath, T("Err_OrdnerFehlt")); return; }
            bool first = true;

            foreach (Folder folder in WalkFolders(srcPath, (path, ex) => AddError(sr, path, ex.Message)))
            {
                string dstDir = job.MapToTarget(folder.Path);
                Dictionary<string, FileInfo> existing;
                try { existing = OpenTargetFolder(dstDir); }
                catch (Exception ex) when (IsIoError(ex))
                {
                    AddError(sr, dstDir, F("Err_Ordner", ex.Message));
                    continue;
                }
                if (first) { AddFolderAndParents(folders, Path.GetDirectoryName(folder.Path)); first = false; }
                folders.Add(folder.Path);
                if (folder.Files == null) continue;

                // Pakete je Ordner: So arbeiten die Threads meist in verschiedenen Ordnern. Mehrere Threads im
                // selben Ordner bremsen sich gegenseitig aus (NTFS ändert Ordnereinträge nacheinander).
                var batch = new List<Action>();
                long batchBytes = 0;
                foreach (FileInfo fi in folder.Files)
                {
                    if (fi.Name.EndsWith(PartSuffix, StringComparison.OrdinalIgnoreCase)) continue;
                    batch.Add(CopyJob(sr, fi, Path.Combine(folder.Path, fi.Name), Path.Combine(dstDir, fi.Name), existing));
                    batchBytes += fi.Length;
                    if (batch.Count >= BatchFiles || batchBytes >= BatchBytes)
                    {
                        RunBatch(pool, batch);
                        batch = new List<Action>();
                        batchBytes = 0;
                    }
                }
                RunBatch(pool, batch);
            }
        }

        /// <summary>Höchstens so viele Dateien bzw. Bytes bilden ein Arbeitspaket für einen Thread.</summary>
        private const int BatchFiles = 64;
        private const long BatchBytes = 32L * 1024 * 1024;

        private static void RunBatch(WorkPool pool, List<Action> batch)
        {
            if (batch.Count == 0) return;
            if (batch.Count == 1) { pool.Run(batch[0]); return; }
            pool.Run(() => { foreach (Action a in batch) a(); });
        }

        /// <summary>
        /// Legt den Zielordner an bzw. liest ihn – einmal je Ordner – ein. Liefert die vorhandenen Dateien
        /// nach Namen (null für einen neu angelegten, also leeren Ordner).
        /// </summary>
        private static Dictionary<string, FileInfo> OpenTargetFolder(string dstDir)
        {
            var dir = new DirectoryInfo(LongPath.Of(dstDir));
            if (!dir.Exists)
            {
                dir.Create();
                return null;
            }
            var files = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (FileInfo f in dir.EnumerateFiles()) files[f.Name] = f;
            return files;
        }

        /// <summary>Arbeitsschritt für eine Datei (vorhandene Zieldatei aus der Ordnerliste).</summary>
        private Action CopyJob(SourceResult sr, FileInfo src, string srcPath, string dstPath, Dictionary<string, FileInfo> existing)
        {
            FileInfo dst = null;
            bool partExists = false;
            if (existing != null)
            {
                existing.TryGetValue(src.Name, out dst);
                partExists = existing.ContainsKey(src.Name + PartSuffix);
            }
            return () => CopyIfNeeded(sr, src, srcPath, dstPath, dst, partExists);
        }

        /// <summary>
        /// Liefert den Ordner und alle Unterordner samt ihrer Dateien (Tiefensuche, ohne Rekursion; je Ordner
        /// eine einzige Auflistung). Übersprungen werden Verknüpfungen/Junctions (sonst Endlosschleifen),
        /// Papierkorb und Systemordner sowie das Sicherungsziel selbst, falls es innerhalb der Quelle liegt.
        /// </summary>
        private IEnumerable<Folder> WalkFolders(string root, Action<string, Exception> onError)
        {
            var stack = new Stack<string>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                stop.ThrowIfCancellationRequested();
                string dir = stack.Pop();

                List<FileSystemInfo> entries = null;
                try { entries = new DirectoryInfo(LongPath.Of(dir)).EnumerateFileSystemInfos().ToList(); }
                catch (Exception ex) when (IsIoError(ex)) { onError?.Invoke(dir, ex); }
                if (entries == null)
                {
                    yield return new Folder(dir, null);
                    continue;
                }

                var files = new List<FileInfo>();
                var subs = new List<DirectoryInfo>();
                foreach (FileSystemInfo e in entries)
                {
                    if (e is FileInfo f) files.Add(f);
                    else if (e is DirectoryInfo d) subs.Add(d);
                }
                yield return new Folder(dir, files);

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
        /// „Datum der Ordner übernehmen“). Auf Geschwindigkeit ausgelegt, weil jeder Zugriff auf einem
        /// Netzlaufwerk eine eigene Anfrage ist: Die Ordner werden parallel bearbeitet (wie die Dateien),
        /// geschrieben wird nur, wenn ein Datum abweicht, und dann beide Zeiten mit einem einzigen Zugriff.
        /// Manche Ziele (z. B. NAS mit Samba) speichern keine Erstellzeit und melden stattdessen die
        /// Änderungszeit – stimmt diese, gilt der Ordner als erledigt (sonst würde er bei jedem Lauf neu
        /// geschrieben). Laufwerks- und Freigabewurzeln bleiben unberührt; Fehler sind kein Backup-Fehler.
        /// Bei Abbruch durch den Benutzer wird nicht weitergemacht.
        /// </summary>
        private void ApplyFolderTimes(List<string> folders)
        {
            if (!job.KeepFolderTimes || folders.Count == 0 || token.IsCancellationRequested) return;
            int done = 0;
            lock (sync)
            {
                state.Phase = BackupPhase.Ordnerzeit;
                state.FoldersDone = 0;
                state.FoldersTotal = folders.Count;
            }
            Report(true);
            var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, job.Parallel) };
            try
            {
                Parallel.ForEach(folders.Distinct(StringComparer.OrdinalIgnoreCase), options, (srcDir, loop) =>
                {
                    if (token.IsCancellationRequested) { loop.Stop(); return; }
                    SetFolderTimes(srcDir);
                    int n = Interlocked.Increment(ref done);
                    lock (sync)
                    {
                        state.FoldersDone = n;
                        state.CurrentFile = srcDir;
                    }
                    Report(false);
                });
            }
            catch (AggregateException) { }   // unerwartete Fehler einzelner Ordner: Datum ist kein Backup-Fehler
        }

        /// <summary>Überträgt das Datum eines Ordners, falls nötig (true, wenn geschrieben wurde).</summary>
        internal bool SetFolderTimes(string srcDir)
        {
            try
            {
                if (string.Equals(Path.GetPathRoot(srcDir)?.TrimEnd('\\'), srcDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return false;
                var src = new DirectoryInfo(LongPath.Of(srcDir));
                var dst = new DirectoryInfo(LongPath.Of(job.MapToTarget(srcDir)));
                if (!src.Exists || !dst.Exists) return false;
                DateTime created = src.CreationTimeUtc, written = src.LastWriteTimeUtc;
                bool writtenOk = dst.LastWriteTimeUtc == written;
                bool createdOk = dst.CreationTimeUtc == created || dst.CreationTimeUtc == written;  // Samba: keine Erstellzeit
                if (writtenOk && createdOk) return false;
                return NativeMethods.SetFolderTimes(dst.FullName, created.ToFileTimeUtc(), written.ToFileTimeUtc());
            }
            catch (Exception ex) when (IsIoError(ex)) { return false; }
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
        /// Kopiert eine Datei, falls nötig (läuft ggf. parallel in einem Arbeits-Thread). Schlägt das fehl
        /// (z. B. Datei gesperrt, Netzwerk kurz weg), wird bis zu <see cref="BackupJob.Retries"/>-mal nach
        /// kurzer Wartezeit erneut versucht; erst danach zählt der Fehler. Eine verschwundene Quelldatei
        /// wird nicht wiederholt. <paramref name="dst"/> ist die vorhandene Zieldatei aus der Ordnerliste.
        /// </summary>
        private void CopyIfNeeded(SourceResult sr, FileInfo src, string srcPath, string dstPath, FileInfo dst, bool partExists)
        {
            stop.ThrowIfCancellationRequested();
            lock (sync)
            {
                sr.Checked++;
                state.Checked++;
                state.CurrentFile = srcPath;
            }

            bool copied = false;
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    if (!copied)
                    {
                        if (attempt > 0)
                        {
                            // nach einem Fehler den aktuellen Stand neu lesen
                            src.Refresh();
                            var d = new FileInfo(LongPath.Of(dstPath));
                            dst = d.Exists ? d : null;
                            partExists = true;
                        }
                        bool archive = job.UseArchiveBit && (src.Attributes & FileAttributes.Archive) != 0;
                        if (!NeedsCopy(src, dst) && !archive) break;
                        CopyFile(srcPath, dstPath, src, dst, partExists, stop);
                        copied = true;
                        lock (sync)
                        {
                            sr.Copied++;
                            sr.Bytes += src.Length;
                            state.Copied++;
                            if (attempt > 0) sr.Retried++;
                        }
                    }
                    if (job.UseArchiveBit && (src.Attributes & FileAttributes.Archive) != 0)
                        File.SetAttributes(LongPath.Of(srcPath), src.Attributes & ~FileAttributes.Archive);
                    break;
                }
                catch (Exception ex) when (IsIoError(ex))
                {
                    DeletePart(dstPath);
                    if (attempt < job.Retries && File.Exists(LongPath.Of(srcPath)))
                    {
                        Report(false);
                        if (stop.WaitHandle.WaitOne(RetryDelay)) stop.ThrowIfCancellationRequested();
                        continue;
                    }
                    AddError(sr, srcPath, attempt > 0 ? F("Err_Versuche", ex.Message.Trim(), attempt + 1) : ex.Message);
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

        private bool NeedsCopy(FileInfo src, FileInfo dst)
        {
            if (job.Mode == CopyMode.Alle || dst == null) return true;
            return src.Length != dst.Length || src.LastWriteTimeUtc - dst.LastWriteTimeUtc > TimeTolerance;
        }

        /// <summary>
        /// Kopiert eine Datei mit CopyFile2 (wie Explorer und CopyFile: Daten, Attribute, Zusatzdatenströme,
        /// Änderungszeit); die Erstellzeit wird noch am offenen Ziel-Handle gesetzt. Nie bleibt eine halbe
        /// Datei zurück, die beim nächsten Lauf als fertig gelten würde:
        /// <list type="bullet">
        /// <item>Existiert die Zieldatei schon, wird erst nach „ziel.hsbu-part“ kopiert und dann in einem
        /// Schritt ersetzt (MoveFileEx) – die alte Sicherung bleibt bis zuletzt erhalten.</item>
        /// <item>Neue Dateien werden direkt geschrieben (spart das Umbenennen) und tragen bis zum Ende das
        /// Datum 1.1.1980; erst CopyFile2 setzt zum Schluss die echte Änderungszeit. Bei Abbruch oder Fehler
        /// löscht CopyFile2 die Datei; nach einem Absturz gilt sie wegen des alten Datums als veraltet.</item>
        /// </list>
        /// Schreibschutz im Ziel wird aufgehoben. <paramref name="dst"/> (vorhandene Zieldatei oder null) und
        /// <paramref name="partExists"/> stammen aus der Ordnerliste – so sind keine Abfragen je Datei nötig.
        /// </summary>
        internal static void CopyFile(string srcPath, string dstPath, FileInfo src, FileInfo dst, bool partExists, CancellationToken stop = default(CancellationToken))
        {
            string target = LongPath.Of(dstPath);
            bool direct = dst == null;
            string part = direct ? target : LongPath.Of(dstPath + PartSuffix);
            if (partExists && !direct) ClearReadOnly(part);

            var context = new CopyContext { CreationTime = src.CreationTimeUtc.ToFileTimeUtc(), MarkUnfinished = direct, Stop = stop };
            GCHandle handle = GCHandle.Alloc(context);
            int hr;
            try
            {
                var parameters = new NativeMethods.CopyFile2Parameters
                {
                    Size = (uint)Marshal.SizeOf(typeof(NativeMethods.CopyFile2Parameters)),
                    // Große Dateien am Schreibcache vorbei: sonst stauen sie sich hinter vielen kleinen Dateien
                    CopyFlags = src.Length >= UnbufferedFrom ? NativeMethods.CopyFileNoBuffering : 0,
                    ProgressRoutine = NativeMethods.Progress,
                    CallbackContext = GCHandle.ToIntPtr(handle),
                };
                hr = NativeMethods.CopyFile2(LongPath.Of(srcPath), part, ref parameters);
            }
            finally { handle.Free(); }
            if (hr != 0)
            {
                stop.ThrowIfCancellationRequested();   // CopyFile2 hat die halbe Datei bereits entfernt
                Exception ex = Marshal.GetExceptionForHR(hr);
                if (!IsIoError(ex)) ex = new IOException(ex.Message.Trim(), hr);
                throw ex;
            }
            if (direct) return;

            if ((dst.Attributes & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(target, dst.Attributes & ~FileAttributes.ReadOnly);
            if (!NativeMethods.MoveFileEx(part, target, NativeMethods.MoveFileReplaceExisting))
            {
                int err = Marshal.GetLastWin32Error();
                throw new IOException(new Win32Exception(err).Message, Marshal.GetHRForLastWin32Error());
            }
        }

        /// <summary>Ab dieser Größe wird ungepuffert kopiert (Empfehlung von Microsoft für große Dateien).</summary>
        internal static long UnbufferedFrom = 4L * 1024 * 1024;

        /// <summary>Daten für den CopyFile2-Rückruf einer Datei.</summary>
        private sealed class CopyContext
        {
            public long CreationTime;
            public bool MarkUnfinished;
            public CancellationToken Stop;
        }

        private static void ClearReadOnly(string path)
        {
            if (!File.Exists(path)) return;
            FileAttributes a = File.GetAttributes(path);
            if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(path, a & ~FileAttributes.ReadOnly);
        }

        // ------------------------------------------------------------------ Hilfen

        /// <summary>
        /// Merkt sich einen Fehler. Wird die Fehlergrenze überschritten, stoppt der Lauf
        /// (OperationCanceledException; Execute meldet dann „Fehlergrenze überschritten“).
        /// </summary>
        private void AddError(SourceResult sr, string path, string message)
        {
            bool over;
            lock (sync)
            {
                if (limitReached) throw new OperationCanceledException(stop);
                result.Errors.Add(new BackupError(path, message));
                sr.Errors++;
                state.Errors++;
                over = result.Errors.Count > job.ErrorLimit;
                if (over) limitReached = true;
            }
            Report(false);
            if (over)
            {
                stopSource.Cancel();
                throw new OperationCanceledException(stop);
            }
        }

        private void Report(bool force)
        {
            if (progress == null) return;
            lock (sync)
            {
                long now = Stopwatch.GetTimestamp();
                if (!force && now - lastReport < ReportInterval) return;
                lastReport = now;
                progress.Report(new BackupProgress
                {
                    Phase = state.Phase,
                    SourceIndex = state.SourceIndex,
                    CurrentFile = state.CurrentFile,
                    Total = Math.Max(Interlocked.Read(ref total), state.Checked),
                    Checked = state.Checked,
                    Copied = state.Copied,
                    Errors = state.Errors,
                    FoldersDone = state.FoldersDone,
                    FoldersTotal = state.FoldersTotal,
                });
            }
        }

        private static bool IsIoError(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException ||
            ex is ArgumentException || ex is NotSupportedException;

        /// <summary>
        /// Kleine Arbeitswarteschlange mit festen Threads für das parallele Kopieren. Bei einem Grad von 1
        /// wird direkt im aufrufenden Thread gearbeitet (wie früher). Unerwartete Fehler eines Arbeits-
        /// Threads werden in <see cref="Finish"/> weitergereicht.
        /// </summary>
        private sealed class WorkPool : IDisposable
        {
            private readonly BlockingCollection<Action> queue;
            private readonly Thread[] threads;
            private readonly CancellationToken stop;
            private ExceptionDispatchInfo failure;
            private bool finished;

            public WorkPool(int degree, CancellationToken stop)
            {
                this.stop = stop;
                if (degree <= 1) return;
                queue = new BlockingCollection<Action>(degree * 32);
                threads = new Thread[degree];
                for (int i = 0; i < degree; i++)
                {
                    threads[i] = new Thread(Work) { IsBackground = true, Name = "HS-Backup Kopieren " + (i + 1) };
                    threads[i].Start();
                }
            }

            public void Run(Action action)
            {
                if (threads == null) { action(); return; }
                queue.Add(action, stop);
            }

            private void Work()
            {
                foreach (Action action in queue.GetConsumingEnumerable())
                {
                    try { action(); }
                    catch (OperationCanceledException) { }
                    catch (Exception ex) { Interlocked.CompareExchange(ref failure, ExceptionDispatchInfo.Capture(ex), null); }
                }
            }

            /// <summary>Wartet, bis alle Aufträge erledigt sind.</summary>
            public void Finish()
            {
                Dispose();
                failure?.Throw();
            }

            public void Dispose()
            {
                if (threads == null || finished) return;
                finished = true;
                queue.CompleteAdding();
                foreach (Thread t in threads) t.Join();
                queue.Dispose();
            }
        }

        private static class NativeMethods
        {
            public const int MoveFileReplaceExisting = 0x1;
            public const uint CopyFileNoBuffering = 0x00001000;   // COPY_FILE_NO_BUFFERING

            private const int CallbackStreamStarted = 3;       // COPYFILE2_CALLBACK_STREAM_STARTED
            private const int CallbackStreamFinished = 4;      // COPYFILE2_CALLBACK_STREAM_FINISHED
            private static readonly long Unfinished = new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc).ToFileTimeUtc();
            private const int ProgressContinue = 0, ProgressCancel = 1;

            [UnmanagedFunctionPointer(CallingConvention.Winapi)]
            public delegate int ProgressRoutineDelegate(IntPtr message, IntPtr context);

            /// <summary>COPYFILE2_EXTENDED_PARAMETERS</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct CopyFile2Parameters
            {
                public uint Size;
                public uint CopyFlags;
                public IntPtr Cancel;
                public ProgressRoutineDelegate ProgressRoutine;
                public IntPtr CallbackContext;
            }

            /// <summary>
            /// Rückruf von CopyFile2 (COPYFILE2_MESSAGE: Typ bei 0, StreamNumber bei 8, hDestinationFile bei 24):
            /// Zu Beginn des Hauptdatenstroms (Nummer 1) wird eine direkt geschriebene Datei als unfertig
            /// markiert (Änderungszeit 1980), an seinem Ende die Erstellzeit gesetzt. Die echte Änderungszeit
            /// setzt CopyFile2 selbst zum Schluss. Bei Abbruch wird das Kopieren sofort beendet.
            /// </summary>
            public static readonly ProgressRoutineDelegate Progress = (message, context) =>
            {
                var c = (CopyContext)GCHandle.FromIntPtr(context).Target;
                if (c.Stop.IsCancellationRequested) return ProgressCancel;
                int type = Marshal.ReadInt32(message);
                if (Marshal.ReadInt32(message, 8) != 1) return ProgressContinue;
                if (type == CallbackStreamStarted && c.MarkUnfinished)
                {
                    long unfinished = Unfinished;
                    SetLastWriteTime(Marshal.ReadIntPtr(message, 24), IntPtr.Zero, IntPtr.Zero, ref unfinished);
                }
                else if (type == CallbackStreamFinished)
                {
                    long creation = c.CreationTime;
                    SetFileTime(Marshal.ReadIntPtr(message, 24), ref creation, IntPtr.Zero, IntPtr.Zero);
                }
                return ProgressContinue;
            };

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
            public static extern int CopyFile2(string existingFileName, string newFileName, ref CopyFile2Parameters parameters);

            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern bool SetFileTime(IntPtr file, ref long creationTime, IntPtr lastAccessTime, IntPtr lastWriteTime);

            [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "SetFileTime")]
            private static extern bool SetLastWriteTime(IntPtr file, IntPtr creationTime, IntPtr lastAccessTime, ref long lastWriteTime);

            private const uint FileWriteAttributes = 0x100;                          // FILE_WRITE_ATTRIBUTES
            private const uint FileShareAll = 0x7;                                   // READ | WRITE | DELETE
            private const uint OpenExisting = 3;
            private const uint FileFlagBackupSemantics = 0x02000000;                 // nötig für Ordner

            /// <summary>Setzt Erstell- und Änderungszeit eines Ordners mit einem einzigen Öffnen.</summary>
            public static bool SetFolderTimes(string path, long creationTime, long lastWriteTime)
            {
                using (Microsoft.Win32.SafeHandles.SafeFileHandle h = CreateFile(path, FileWriteAttributes, FileShareAll,
                    IntPtr.Zero, OpenExisting, FileFlagBackupSemantics, IntPtr.Zero))
                {
                    if (h.IsInvalid) return false;
                    return SetFileTimes(h, ref creationTime, IntPtr.Zero, ref lastWriteTime);
                }
            }

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
            private static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string fileName, uint access,
                uint share, IntPtr security, uint creationDisposition, uint flags, IntPtr template);

            [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "SetFileTime")]
            private static extern bool SetFileTimes(Microsoft.Win32.SafeHandles.SafeFileHandle file, ref long creationTime,
                IntPtr lastAccessTime, ref long lastWriteTime);

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern bool MoveFileEx(string existingFileName, string newFileName, int flags);
        }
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
