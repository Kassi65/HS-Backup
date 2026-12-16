using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HubeSoft.Design;

namespace HubeSoft.Backup
{
    /// <summary>
    /// Benutzereinstellungen in %APPDATA%\HubeSoft\HS-Backup\einstellungen.ini
    /// (nicht neben der exe, da dort evtl. keine Schreibrechte bestehen). Je Zeile „Schlüssel=Wert“.
    /// </summary>
    internal static class Settings
    {
        private static readonly string FilePath = AppInfo.SettingsFile;

        private const string ThemeKey = "Darstellung";
        private const string LastJobKey = "LetzterAuftrag";
        private const string LanguageKey = "Sprache";

        /// <summary>Gewählte Sprache; Standard: wie Windows.</summary>
        public static string LoadLanguage() => Get(LanguageKey) ?? Sprache.System;

        public static void SaveLanguage(string code) => Set(LanguageKey, code);

        public static ThemeMode LoadTheme() =>
            Enum.TryParse(Get(ThemeKey), true, out ThemeMode mode) ? mode : ThemeMode.System;

        public static void SaveTheme(ThemeMode mode) => Set(ThemeKey, mode.ToString());

        /// <summary>Zuletzt geöffneter oder gespeicherter Auftrag; null, wenn keiner bekannt ist oder er nicht mehr existiert.</summary>
        public static string LoadLastJob()
        {
            string path = Get(LastJobKey);
            try { return !string.IsNullOrWhiteSpace(path) && File.Exists(path) ? path : null; }
            catch { return null; }
        }

        public static void SaveLastJob(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { path = Path.GetFullPath(path); } catch { return; }
            if (!string.Equals(Get(LastJobKey), path, StringComparison.OrdinalIgnoreCase)) Set(LastJobKey, path);
        }

        // ------------------------------------------------------------------ ini lesen/schreiben

        private static List<KeyValuePair<string, string>> ReadAll()
        {
            var list = new List<KeyValuePair<string, string>>();
            try
            {
                if (!File.Exists(FilePath)) return list;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) list.Add(new KeyValuePair<string, string>(line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim()));
                }
            }
            catch { /* unlesbar → Standardwerte */ }
            return list;
        }

        private static string Get(string key) =>
            ReadAll().FirstOrDefault(kv => string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)).Value;

        private static void Set(string key, string value)
        {
            try
            {
                var list = ReadAll().Where(kv => !string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)).ToList();
                list.Add(new KeyValuePair<string, string>(key, value));
                Directory.CreateDirectory(AppInfo.DataFolder);
                File.WriteAllLines(FilePath, list.Select(kv => kv.Key + "=" + kv.Value));
            }
            catch { /* Einstellungen sind nicht kritisch */ }
        }
    }
}
