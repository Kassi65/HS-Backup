using System;
using System.Collections.Generic;
using System.IO;
using static HubeSoft.Backup.Texte;

namespace HubeSoft.Backup
{
    /// <summary>
    /// Befehlszeile von HS-Backup-cli.exe auswerten (ohne Konsolenzugriff, damit testbar):
    /// <code>
    /// HS-Backup-cli.exe Auftrag.bu [Optionen]
    /// HS-Backup-cli.exe /source Pfad [/source Pfad …] /target Ordner [Optionen]
    /// </code>
    /// Parameter ergänzen bzw. überschreiben die Werte einer angegebenen .bu-Datei.
    /// </summary>
    public sealed class CliOptions
    {
        /// <summary>Hilfetext von HS-Backup-cli.exe /? in der aktiven Sprache.</summary>
        public static string Usage => T("Cli_Hilfe").Replace("\r\n", "\n").TrimEnd().Replace("\n", "\r\n") + "\r\n";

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
                        throw new CliException(F("Cli_Unerwartet", a));
                    jobArg = a;
                    continue;
                }

                string name = a.Substring(1).ToLowerInvariant();
                switch (name)
                {
                    // englische Schalter; die deutschen Namen früherer Versionen gelten weiter
                    case "?": case "h": case "help": case "hilfe":
                        Help = true; break;
                    case "source": case "quelle": case "q":
                        sources.Add(Value(args, ref i, a)); break;
                    case "target": case "ziel": case "z":
                        target = Value(args, ref i, a); break;
                    case "folder": case "ordner":
                        folder = Value(args, ref i, a); break;
                    case "all": case "alle":
                        mode = CopyMode.Alle; break;
                    case "changed": case "geaendert": case "geändert":
                        mode = CopyMode.NurGeaenderte; break;
                    case "drivefolders": case "laufwerksordner":
                        driveFolders = true; break;
                    case "archivebit": case "archivbit":
                        archiveBit = true; break;
                    case "foldertime": case "ordnerzeit":
                        folderTime = true; break;
                    case "nofoldertime": case "keineordnerzeit":
                        folderTime = false; break;
                    case "errorlimit": case "fehlergrenze":
                        errorLimit = Number(Value(args, ref i, a), a, 1, int.MaxValue); break;
                    case "retries": case "retry": case "wiederholungen":
                        retries = Number(Value(args, ref i, a), a, 0, BackupJob.MaxRetries); break;
                    case "parallel":
                        parallel = Number(Value(args, ref i, a), a, 1, BackupJob.MaxParallel); break;
                    case "save": case "speichern":
                        save = Value(args, ref i, a); break;
                    case "silent": case "ruhig": case "quiet":
                        Quiet = true; break;
                    default:
                        throw new CliException(F("Cli_Unbekannt", a));
                }
            }
            if (Help) return;

            if (jobArg != null)
            {
                JobPath = resolveJob(jobArg);
                if (JobPath == null) throw new CliException(F("Cli_NichtGefunden", jobArg));
                try { Job = BackupJob.Load(JobPath); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    throw new CliException(F("Cli_NichtLesbar", JobPath, ex.Message));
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
                SavePath = FullPath(p, "/save");
            }

            if (Job.Sources.Count == 0)
                throw new CliException(T(jobArg == null ? "Cli_WederNoch" : "Cli_KeineQuellen"));
            if (Job.Target.Trim().Length == 0)
                throw new CliException(T("Cli_KeinZiel"));
        }

        /// <summary>Ordner, wenn der Pfad auf \ bzw. \*.* endet, ein Laufwerk ist oder als Ordner existiert.</summary>
        private static BackupSource ToSource(string arg, Func<string, bool> isDirectory)
        {
            string s = arg.Trim().Trim('"');
            bool folder = false;
            if (s.EndsWith("*.*")) { s = s.Substring(0, s.Length - 3); folder = true; }
            if (s.EndsWith("\\") || s.EndsWith("/")) folder = true;
            if (s.Length == 2 && s[1] == ':') { s += "\\"; folder = true; }
            string full = FullPath(s, "/source");
            if (!folder) folder = isDirectory(full);
            return new BackupSource(full, folder);
        }

        /// <summary>Laufwerk „E:“ bleibt Laufwerkswurzel, relative Ordner werden zum aktuellen Ordner aufgelöst.</summary>
        private static string NormalizeTarget(string arg)
        {
            string t = arg.Trim().Trim('"');
            if (t.Length == 2 && t[1] == ':') return t + "\\";
            return FullPath(t, "/target");
        }

        private static string FullPath(string path, string sw)
        {
            if (path.Length == 0) throw new CliException(F("Cli_PfadFehlt", sw));
            try { return Path.GetFullPath(path); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                throw new CliException(F("Cli_PfadUngueltig", sw, path, ex.Message.Trim()));
            }
        }

        private static bool IsSwitch(string a) =>
            a.Length > 1 && (a[0] == '/' || a[0] == '-');

        private static string Value(IList<string> args, ref int i, string sw)
        {
            if (i + 1 >= args.Count || string.IsNullOrWhiteSpace(args[i + 1]))
                throw new CliException(F("Cli_WertFehlt", sw));
            return args[++i].Trim();
        }

        private static int Number(string value, string sw, int min, int max)
        {
            if (!int.TryParse(value, out int n) || n < min || n > max)
                throw new CliException(max == int.MaxValue
                    ? F("Cli_ZahlAb", sw, min, value)
                    : F("Cli_ZahlVonBis", sw, min, max, value));
            return n;
        }

        private sealed class CliException : Exception
        {
            public CliException(string message) : base(message) { }
        }
    }
}
