using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace HubeSoft.Backup
{
    /// <summary>Programmangaben aus den Assembly-Attributen (gepflegt in HSBackup.csproj) und Datenordner.</summary>
    internal static class AppInfo
    {
        public const string Name = "HS-Backup";

        /// <summary>Webseite des Herstellers (auch im Installer als AppPublisherURL eingetragen).</summary>
        public const string Website = "https://hubesoft.de";

        public static string Version => Application.ProductVersion;   // InformationalVersion, z. B. "2.0.0"

        public static string Copyright =>
            Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";

        /// <summary>%APPDATA%\HubeSoft\HS-Backup – Einstellungen und Standardauftrag.</summary>
        public static string DataFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HubeSoft", Name);

        /// <summary>Auftrag, der ohne Kommandozeilenparameter geladen wird.</summary>
        public static string DefaultJobPath => Path.Combine(DataFolder, "default.bu");

        /// <summary>%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle – ein Protokoll je Lauf.</summary>
        public static string LogFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HubeSoft", Name, "Protokolle");
    }
}
