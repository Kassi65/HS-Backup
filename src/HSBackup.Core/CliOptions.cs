using System;
using System.Collections.Generic;
using System.IO;

namespace HubeSoft.Backup
{
    /// <summary>
    /// Befehlszeile von HS-Backup-cli.exe auswerten (ohne Konsolenzugriff, damit testbar):
    /// <code>
    /// HS-Backup-cli.exe Auftrag.bu [Optionen]
    /// HS-Backup-cli.exe /quelle Pfad [/quelle Pfad …] /ziel Ordner [Optionen]
    /// </code>
    /// Parameter ergänzen bzw. überschreiben die Werte einer angegebenen .bu-Datei.
    /// </summary>
    public sealed class CliOptions
    {
        public const string Usage =
            "Aufruf:\r\n" +
            "  HS-Backup-cli.exe Auftrag.bu [Optionen]\r\n" +
            "  HS-Backup-cli.exe /quelle <Pfad> [/quelle <Pfad> ...] /ziel <Ordner> [Optionen]\r\n" +
            "\r\n" +
            "  Auftrag.bu            Backup-Auftrag (wie in HS-Backup gespeichert); ohne Pfad\r\n" +
            "                        wird er auch im Datenordner und neben der exe gesucht.\r\n" +
            "  /quelle <Pfad>        Ordner (samt Unterordnern) oder Datei; mehrfach möglich.\r\n" +
            "  /ziel <Ordner>        Zielordner (Laufwerk, Ordner oder \\\\Server\\Freigabe).\r\n" +
            "\r\n" +
            "Optionen (ergänzen bzw. überschreiben die Angaben im Auftrag):\r\n" +
            "  /ordner <Name>        Sicherungsordner im Ziel.\r\n" +
            "  /alle                 alle Dateien kopieren (Standard: nur geänderte und neue).\r\n" +
            "  /geaendert            nur geänderte und neue Dateien kopieren.\r\n" +
            "  /laufwerksordner      im Ziel je Laufwerk ein Ordner (Disk_C ...).\r\n" +
            "  /archivbit            Archivbit auswerten und danach zurücksetzen.\r\n" +
            "  /ordnerzeit           Datum der Ordner (erstellt, geändert) aus der Quelle\r\n" +
            "                        übernehmen (Standard).\r\n" +
            "  /keineordnerzeit      Datum der Ordner nicht übernehmen.\r\n" +
            "  /fehlergrenze <n>     Abbruch nach mehr als n Fehlern (Standard 1000).\r\n" +
            "  /wiederholungen <n>   erneute Versuche je Datei nach einem Fehler, 0-100\r\n" +
            "                        (Standard 1).\r\n" +
            "  /parallel <n>         so viele Dateien gleichzeitig kopieren, 1-32 (Standard 4;\r\n" +
            "                        1 für eine klassische Festplatte).\r\n" +
            "  /speichern <Datei.bu> Auftrag als .bu-Datei speichern, ohne das Backup zu starten.\r\n" +
            "  /ruhig                keine Fortschrittsanzeige, nur das Ergebnis.\r\n" +
            "  /?                    diese Hilfe.\r\n" +
            "\r\n" +
            "Schalter dürfen mit / oder - beginnen. Pfade mit Leerzeichen in \"...\" setzen.\r\n" +
            "Ein Ordner wird erkannt, wenn er existiert oder der Pfad auf \\ endet.\r\n" +
            "\r\n" +
            "Exitcodes: 0 = fehlerfrei, 1 = mit Fehlern, 2 = abgebrochen (Strg+C),\r\n" +
            "           3 = Auftrag oder Parameter ungültig, 4 = Auftrag läuft bereits.\r\n" +
            "\r\n" +
            "Beispiel:\r\n" +
            "  HS-Backup-cli.exe /quelle \"C:\\Daten\" /quelle C:\\Mail\\post.pst /ziel E:\\ /ordner Sicherung\r\n";

        private CliOptions() { }

        /// <summary>Gefundene Auftragsdatei (voller Pfad) oder null bei reinen Parametern.</summary>
        public string JobPath { get; private set; }
        public BackupJob Job { get; private set; } = new BackupJob();
        /// <summary>Ziel von /speichern oder null.</summary>
        public string SavePath { get; private set; }
        public bool Quiet { get; private set; }
        public bool Help { get; private set; }
        /// <summary>Fehlermeldung, wenn die Befehlszeile ungültig ist (dann Exitcode 3).</summary>
        public string Error { get; private set; }

        /// <summary>
        /// Wertet die Argumente aus. <paramref name="resolveJob"/> sucht die Auftragsdatei
        /// (Standard <see cref="JobFiles.Resolve"/>), <paramref name="isDirectory"/> prüft, ob ein Pfad
        /// ein vorhandener Ordner ist (Standard Directory.Exists).
        /// </summary>
        public static CliOptions Parse(IList<string> args, Func<string, string> resolveJob = null, Func<string, bool> isDirectory = null)
        {
            resolveJob = resolveJob ?? JobFiles.Resolve;
            isDirectory = isDirectory ?? (p => Directory.Exists(LongPath.Of(p)));
            var o = new CliOptions();
            try
            {
                o.ParseCore(args, resolveJob, isDirectory);
            }
            catch (CliException ex)
            {
                o.Error = ex.Message;
            }
            return o;
        }

        private void ParseCore(IList<string> args, Func<string, string> resolveJob, Func<string, bool> isDirectory)
        {
            string jobArg = null;
            var sources = new List<string>();
            string target = null, folder = null, save = null;
            CopyMode? mode = null;
            bool driveFolders = false, archiveBit = false;
            bool? folderTime = null;
            int? errorLimit = null, retries = null, parallel = null;

            for (int i = 0; i < args.Count; i++)
            {
                string a = args[i]?.Trim() ?? "";
                if (a.Length == 0) continue;
                if (a == "?" || !IsSwitch(a))
                {
                    if (a == "?") { Help = true; continue; }
                    if (jobArg != null)
                        throw new CliException($"Unerwarteter Parameter \"{a}\" - es kann nur ein Auftrag angegeben werden (Quellen mit /quelle).");
                    jobArg = a;
                    continue;
                }

                string name = a.Substring(1).ToLowerInvariant();
                switch (name)
                {
                    case "?": case "h": case "hilfe": case "help":
                        Help = true; break;
                    case "quelle": case "q":
                        sources.Add(Value(args, ref i, a)); break;
                    case "ziel": case "z":
                        target = Value(args, ref i, a); break;
                    case "ordner":
                        folder = Value(args, ref i, a); break;
                    case "alle":
                        mode = CopyMode.Alle; break;
                    case "geaendert": case "geändert":
                        mode = CopyMode.NurGeaenderte; break;
                    case "laufwerksordner":
                        driveFolders = true; break;
                    case "archivbit":
                        archiveBit = true; break;
                    case "ordnerzeit":
                        folderTime = true; break;
                    case "keineordnerzeit":
                        folderTime = false; break;
                    case "fehlergrenze":
                        errorLimit = Number(Value(args, ref i, a), a, 1, int.MaxValue); break;
                    case "wiederholungen":
                        retries = Number(Value(args, ref i, a), a, 0, BackupJob.MaxRetries); break;
                    case "parallel":
                        parallel = Number(Value(args, ref i, a), a, 1, BackupJob.MaxParallel); break;
                    case "speichern":
                        save = Value(args, ref i, a); break;
                    case "ruhig": case "quiet":
                        Quiet = true; break;
                    default:
                        throw new CliException($"Unbekannter Schalter \"{a}\".");
                }
            }
            if (Help) return;

            if (jobArg != null)
            {
                JobPath = resolveJob(jobArg);
                if (JobPath == null) throw new CliException($"Der Auftrag \"{jobArg}\" wurde nicht gefunden.");
                try { Job = BackupJob.Load(JobPath); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    throw new CliException($"Der Auftrag \"{JobPath}\" kann nicht gelesen werden: {ex.Message}");
                }
            }

            foreach (string s in sources)
            {
                BackupSource src = ToSource(s, isDirectory);
                if (!Job.Sources.Contains(src)) Job.Sources.Add(src);
            }
            if (target != null) Job.Target = NormalizeTarget(target);
            if (folder != null) Job.SubFolder = folder.Trim().Trim('\\', '/', ' ');
            if (mode != null) Job.Mode = mode.Value;
            if (driveFolders) Job.DriveFolders = true;
            if (archiveBit) Job.UseArchiveBit = true;
            if (folderTime != null) Job.KeepFolderTimes = folderTime.Value;
            if (errorLimit != null) Job.ErrorLimit = errorLimit.Value;
            if (retries != null) Job.Retries = retries.Value;
            if (parallel != null) Job.Parallel = parallel.Value;

            if (save != null)
            {
                string p = save.Trim().Trim('"');
                if (Path.GetExtension(p).Length == 0) p += ".bu";
                SavePath = FullPath(p, "/speichern");
            }

            if (Job.Sources.Count == 0)
                throw new CliException(jobArg == null
                    ? "Es ist weder ein Auftrag noch eine Quelle (/quelle) angegeben."
                    : "Der Auftrag enthält keine Quellen.");
            if (Job.Target.Trim().Length == 0)
                throw new CliException("Es ist kein Zielordner (/ziel) angegeben.");
        }

        /// <summary>Ordner, wenn der Pfad auf \ bzw. \*.* endet, ein Laufwerk ist oder als Ordner existiert.</summary>
        private static BackupSource ToSource(string arg, Func<string, bool> isDirectory)
        {
            string s = arg.Trim().Trim('"');
            bool folder = false;
            if (s.EndsWith("*.*")) { s = s.Substring(0, s.Length - 3); folder = true; }
            if (s.EndsWith("\\") || s.EndsWith("/")) folder = true;
            if (s.Length == 2 && s[1] == ':') { s += "\\"; folder = true; }
            string full = FullPath(s, "/quelle");
            if (!folder) folder = isDirectory(full);
            return new BackupSource(full, folder);
        }

        /// <summary>Laufwerk „E:“ bleibt Laufwerkswurzel, relative Ordner werden zum aktuellen Ordner aufgelöst.</summary>
        private static string NormalizeTarget(string arg)
        {
            string t = arg.Trim().Trim('"');
            if (t.Length == 2 && t[1] == ':') return t + "\\";
            return FullPath(t, "/ziel");
        }

        private static string FullPath(string path, string sw)
        {
            if (path.Length == 0) throw new CliException($"Bei {sw} fehlt der Pfad.");
            try { return Path.GetFullPath(path); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                throw new CliException($"Ungültiger Pfad bei {sw}: \"{path}\" ({ex.Message.Trim()})");
            }
        }

        private static bool IsSwitch(string a) =>
            a.Length > 1 && (a[0] == '/' || a[0] == '-');

        private static string Value(IList<string> args, ref int i, string sw)
        {
            if (i + 1 >= args.Count || string.IsNullOrWhiteSpace(args[i + 1]))
                throw new CliException($"Nach {sw} fehlt der Wert.");
            return args[++i].Trim();
        }

        private static int Number(string value, string sw, int min, int max)
        {
            if (!int.TryParse(value, out int n) || n < min || n > max)
                throw new CliException(max == int.MaxValue
                    ? $"{sw} erwartet eine ganze Zahl ab {min} (angegeben: \"{value}\")."
                    : $"{sw} erwartet eine ganze Zahl von {min} bis {max} (angegeben: \"{value}\").");
            return n;
        }

        private sealed class CliException : Exception
        {
            public CliException(string message) : base(message) { }
        }
    }
}
