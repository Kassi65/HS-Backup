using System;
using System.IO;
using System.Reflection;

namespace HubeSoft.Backup
{
    /// <summary>Programmangaben aus den Assembly-Attributen (gepflegt in src\Directory.Build.props) und Datenordner.</summary>
    public static class AppInfo
    {
        public const string Name = "HS-Backup";

        /// <summary>Webseite des Herstellers (auch im Installer als AppPublisherURL eingetragen).</summary>
        public const string Website = "https://hubesoft.de";

        private static readonly Assembly Core = typeof(AppInfo).Assembly;

        /// <summary>InformationalVersion, z. B. „2.1.0“ – gilt für Oberfläche und Befehlszeile gleichermaßen.</summary>
        public static string Version =>
            Core.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? Core.GetName().Version.ToString(3);

        public static string Copyright =>
            Core.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";

        /// <summary>%APPDATA%\HubeSoft\HS-Backup – Einstellungen und Standardauftrag.</summary>
        public static string DataFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HubeSoft", Name);

        /// <summary>Kurzbeschreibung in der aktiven Sprache.</summary>
        public static string Description => Texte.T("App_Beschreibung");

        /// <summary>Einstellungsdatei der Oberfläche (je Zeile „Schlüssel=Wert“).</summary>
        public static string SettingsFile => Path.Combine(DataFolder, "einstellungen.ini");

        /// <summary>Im Programm gewählte Sprache – gilt auch für die Befehlszeile; sonst „wie Windows“.</summary>
        public static string SavedLanguage()
        {
            try
            {
                if (File.Exists(SettingsFile))
                    foreach (string line in File.ReadAllLines(SettingsFile))
                        if (line.StartsWith("Sprache=", StringComparison.OrdinalIgnoreCase))
                            return line.Substring("Sprache=".Length).Trim();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return HubeSoft.Design.Sprache.System;
        }

        /// <summary>Auftrag, der ohne Kommandozeilenparameter geladen wird, wenn noch kein Auftrag zuletzt geöffnet war.</summary>
        public static string DefaultJobPath => Path.Combine(DataFolder, "default.bu");

        /// <summary>%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle – ein Protokoll je Lauf.</summary>
        public static string LogFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HubeSoft", Name, "Protokolle");
    }
}
