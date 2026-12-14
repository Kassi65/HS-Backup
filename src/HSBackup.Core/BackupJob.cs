using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HubeSoft.Backup
{
    /// <summary>Was kopiert wird: nur geänderte Dateien (Standard) oder immer alle.</summary>
    public enum CopyMode { Alle = 0, NurGeaenderte = 1 }

    /// <summary>Eine Quelle: ganzer Ordner samt Unterordnern oder eine einzelne Datei.</summary>
    public sealed class BackupSource : IEquatable<BackupSource>
    {
        public BackupSource(string path, bool isFolder)
        {
            Path = NormalizeFolder(path, isFolder);
            IsFolder = isFolder;
        }

        public string Path { get; }
        public bool IsFolder { get; }

        /// <summary>Zeile in der .bu-Datei: Ordner enden auf \*.* (Format seit HS-Backup 1.x).</summary>
        public string ToLine() => IsFolder ? (Path.EndsWith("\\") ? Path : Path + "\\") + "*.*" : Path;

        /// <summary>Liest eine Quellzeile; null bei Leerzeilen.</summary>
        public static BackupSource FromLine(string line)
        {
            string s = line.Trim();
            if (s.Length == 0) return null;
            if (s.EndsWith("*.*"))
                return new BackupSource(s.Substring(0, s.Length - 3), true);
            return new BackupSource(s, false);
        }

        /// <summary>Ordner ohne abschließenden \ (außer Laufwerkswurzel „C:\“).</summary>
        private static string NormalizeFolder(string path, bool isFolder)
        {
            string p = path.Trim();
            if (!isFolder) return p;
            p = p.TrimEnd('\\', '/');
            if (p.Length == 2 && p[1] == ':') p += "\\";
            return p;
        }

        public bool Equals(BackupSource other) =>
            other != null && IsFolder == other.IsFolder && string.Equals(Path, other.Path, StringComparison.OrdinalIgnoreCase);

        public override bool Equals(object obj) => Equals(obj as BackupSource);

        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Path) ^ (IsFolder ? 1 : 0);

        public override string ToString() => ToLine();
    }

    /// <summary>
    /// Ein Backup-Auftrag (.bu-Datei). Aufbau:
    /// <code>
    /// #Ziel = D:\Sicherung
    /// #BackupPfadName = \HSBackup\
    /// #Option = 1            (0 = alle Dateien, 1 = nur geänderte)
    /// #LW-Bezeichner = 1     (Unterordner Disk_C usw. im Ziel)
    /// #ArchivBit = 0         (Archivbit auswerten und zurücksetzen)
    /// #Fehlergrenze = 1000   (neu in 2.0)
    /// #Wiederholungen = 1    (erneute Versuche je Datei nach einem Fehler, 0–100; neu in 2.1)
    /// #Parallel = 4          (gleichzeitig kopierte Dateien, 1–32; neu in 2.3)
    /// #OrdnerErstellzeit = 1 (Erstell- und Änderungszeit der Ordner aus der Quelle übernehmen; neu in 2.2)
    /// C:\Daten\*.*           (Ordner samt Unterordnern)
    /// C:\Pfad\datei.txt      (einzelne Datei)
    /// </code>
    /// Gelesen wird auch das ältere Format ohne „#“ (z. B. „Ziel = d:“).
    /// </summary>
    public sealed class BackupJob
    {
        public const int DefaultErrorLimit = 1000;
        public const int DefaultRetries = 1, MaxRetries = 100;
        public const int DefaultParallel = 4, MaxParallel = 32;

        private static readonly string[] HeaderKeys =
            { "Ziel", "BackupPfadName", "Option", "LW-Bezeichner", "ArchivBit", "Fehlergrenze", "Wiederholungen", "OrdnerErstellzeit", "Parallel" };

        public string Target { get; set; } = "";
        public string SubFolder { get; set; } = "";
        public CopyMode Mode { get; set; } = CopyMode.NurGeaenderte;
        public bool DriveFolders { get; set; }
        public bool UseArchiveBit { get; set; }
        /// <summary>Ordner im Ziel erhalten Erstell- und Änderungszeit des Quellordners (Standard: ein; Schlüssel „OrdnerErstellzeit“ aus 2.2.0 beibehalten).</summary>
        public bool KeepFolderTimes { get; set; } = true;
        public int ErrorLimit { get; set; } = DefaultErrorLimit;

        private int retries = DefaultRetries;
        private int parallel = DefaultParallel;

        /// <summary>
        /// So viele Dateien werden gleichzeitig kopiert (1–32). Mehr hilft vor allem bei Netzlaufwerken
        /// und SSDs; für eine einzelne klassische Festplatte ist 1 oft am schnellsten.
        /// </summary>
        public int Parallel
        {
            get => parallel;
            set => parallel = Math.Max(1, Math.Min(MaxParallel, value));
        }

        /// <summary>So oft wird eine Datei nach einem Fehler erneut versucht (0–100, Standard 1).</summary>
        public int Retries
        {
            get => retries;
            set => retries = Math.Max(0, Math.Min(MaxRetries, value));
        }

        public List<BackupSource> Sources { get; } = new List<BackupSource>();

        // ------------------------------------------------------------------ Lesen

        public static BackupJob Load(string path) => Parse(DecodeText(File.ReadAllBytes(path)));

        /// <summary>UTF-8 (mit oder ohne BOM); ist der Text kein gültiges UTF-8, dann Windows-1252 (Dateien aus 1.x).</summary>
        public static string DecodeText(byte[] data)
        {
            int start = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF ? 3 : 0;
            try
            {
                return new UTF8Encoding(false, true).GetString(data, start, data.Length - start);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.GetEncoding(1252).GetString(data);
            }
        }

        public static BackupJob Parse(string text)
        {
            var job = new BackupJob();
            foreach (string raw in text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;

                bool marked = line.StartsWith("#");
                string body = marked ? line.Substring(1).Trim() : line;
                if (TrySplitHeader(body, out string key, out string value))
                {
                    job.ApplyHeader(key, value);
                    continue;
                }
                if (marked) continue;   // unbekannte Kopfzeile oder Kommentar

                BackupSource src = BackupSource.FromLine(line);
                if (src != null && !job.Sources.Contains(src)) job.Sources.Add(src);
            }
            return job;
        }

        /// <summary>„Schlüssel = Wert“ mit bekanntem Schlüssel (Leerzeichen um „=“ beliebig).</summary>
        private static bool TrySplitHeader(string body, out string key, out string value)
        {
            key = value = null;
            int eq = body.IndexOf('=');
            if (eq <= 0) return false;
            string k = body.Substring(0, eq).Trim();
            key = HeaderKeys.FirstOrDefault(h => string.Equals(h, k, StringComparison.OrdinalIgnoreCase));
            if (key == null) return false;
            value = body.Substring(eq + 1).Trim();
            return true;
        }

        private void ApplyHeader(string key, string value)
        {
            switch (key)
            {
                case "Ziel":
                    Target = value;
                    break;
                case "BackupPfadName":
                    SubFolder = value.Trim('\\', '/', ' ');
                    break;
                case "Option":
                    Mode = value == "0" ? CopyMode.Alle : CopyMode.NurGeaenderte;
                    break;
                case "LW-Bezeichner":
                    DriveFolders = ParseBool(value);
                    break;
                case "ArchivBit":
                    UseArchiveBit = ParseBool(value);
                    break;
                case "Fehlergrenze":
                    if (int.TryParse(value, out int limit) && limit > 0) ErrorLimit = limit;
                    break;
                case "OrdnerErstellzeit":
                    KeepFolderTimes = ParseBool(value);
                    break;
                case "Parallel":
                    if (int.TryParse(value, out int par)) Parallel = par;
                    break;
                case "Wiederholungen":
                    if (int.TryParse(value, out int retry)) Retries = retry;
                    break;
            }
        }

        /// <summary>1, -1 (VB-True), true/wahr/ja gelten als „ein“.</summary>
        private static bool ParseBool(string value)
        {
            string v = value.Trim().ToLowerInvariant();
            return v == "1" || v == "-1" || v == "true" || v == "wahr" || v == "ja";
        }

        // ------------------------------------------------------------------ Schreiben

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("#Ziel = ").Append(Target.Trim()).Append("\r\n");
            sb.Append("#BackupPfadName = ").Append(SubFolder.Length > 0 ? "\\" + SubFolder + "\\" : "").Append("\r\n");
            sb.Append("#Option = ").Append((int)Mode).Append("\r\n");
            sb.Append("#LW-Bezeichner = ").Append(DriveFolders ? 1 : 0).Append("\r\n");
            sb.Append("#ArchivBit = ").Append(UseArchiveBit ? 1 : 0).Append("\r\n");
            sb.Append("#Fehlergrenze = ").Append(ErrorLimit).Append("\r\n");
            sb.Append("#Wiederholungen = ").Append(Retries).Append("\r\n");
            sb.Append("#Parallel = ").Append(Parallel).Append("\r\n");
            sb.Append("#OrdnerErstellzeit = ").Append(KeepFolderTimes ? 1 : 0).Append("\r\n");
            foreach (BackupSource s in Sources) sb.Append(s.ToLine()).Append("\r\n");
            return sb.ToString();
        }

        /// <summary>Speichert als UTF-8 mit BOM; erst in eine Hilfsdatei, damit nie ein halber Auftrag entsteht.</summary>
        public void Save(string path)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, Serialize(), new UTF8Encoding(true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public BackupJob Clone() => Parse(Serialize());

        // ------------------------------------------------------------------ Zielpfade

        /// <summary>Wurzel der Sicherung: Ziel + optionaler Unterordner.</summary>
        public string TargetRoot
        {
            get
            {
                string t = Target.Trim();
                if (t.Length == 2 && t[1] == ':') t += "\\";
                return SubFolder.Length > 0 ? Path.Combine(t, SubFolder) : t;
            }
        }

        /// <summary>
        /// Zielpfad für eine Quelldatei oder einen Quellordner:
        /// Ziel\Unterordner\[Disk_C\]Pfad ohne Laufwerk. Netzwerkpfade (\\server\freigabe\…)
        /// landen immer unter UNC_server\freigabe\…, damit sich gleichnamige Pfade nicht überschneiden.
        /// </summary>
        public string MapToTarget(string sourcePath)
        {
            string full = Path.GetFullPath(sourcePath);
            string rel;
            if (full.StartsWith(@"\\"))
            {
                rel = "UNC_" + full.Substring(2).TrimEnd('\\');
            }
            else
            {
                string drive = full.Substring(0, 1).ToUpperInvariant();
                string rest = full.Length > 3 ? full.Substring(3).TrimEnd('\\') : "";
                rel = DriveFolders ? Path.Combine("Disk_" + drive, rest) : rest;
            }
            return rel.Length == 0 ? TargetRoot : Path.Combine(TargetRoot, rel);
        }
    }
}
