using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace HubeSoft.Backup
{
    /// <summary>Gemeinsame Hilfen von Oberfläche und Befehlszeile rund um Auftragsdateien.</summary>
    public static class JobFiles
    {
        /// <summary>
        /// Auftrag suchen: wie angegeben, sonst im Datenordner, sonst neben der exe (wie in 1.x).
        /// Ohne Endung wird „.bu“ ergänzt. null, wenn nichts gefunden wurde.
        /// </summary>
        public static string Resolve(string arg)
        {
            if (arg == null) return null;
            string name = arg.Trim().Trim('"');
            if (name.Length == 0) return null;
            if (Path.GetExtension(name).Length == 0) name += ".bu";
            try
            {
                if (File.Exists(name)) return Path.GetFullPath(name);
                if (!Path.IsPathRooted(name))
                {
                    foreach (string dir in new[] { AppInfo.DataFolder, AppDomain.CurrentDomain.BaseDirectory })
                    {
                        string p = Path.Combine(dir, name);
                        if (File.Exists(p)) return Path.GetFullPath(p);
                    }
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException) { }
            return null;
        }

        /// <summary>
        /// Name der systemweiten Sperre für einen Auftrag (bzw. ein Sicherungsziel), damit derselbe
        /// Auftrag nicht doppelt gleichzeitig läuft – gleich für Oberfläche und Befehlszeile.
        /// </summary>
        public static string MutexName(string key)
        {
            string full;
            try { full = Path.GetFullPath(key); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException) { full = key; }
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(full.TrimEnd('\\').ToUpperInvariant()));
                return @"Local\HubeSoft.HS-Backup." + BitConverter.ToString(hash, 0, 12).Replace("-", "");
            }
        }
    }
}
