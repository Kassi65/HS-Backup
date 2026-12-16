using System.Linq;
using System.Text;
using Xunit;

namespace HubeSoft.Backup.Tests
{
    public class BackupJobTests
    {
        [Fact]
        public void Liest_aktuelles_Format_von_Version_1()
        {
            // So schrieb HS-Backup 1.x (VB6 „Print #“ setzt Leerzeichen um Zahlen)
            string text = "#Ziel = D:\r\n#BackupPfadName = \\HSBackup\\\r\n#Option = 1\r\n#LW-Bezeichner =  1 \r\n#ArchivBit =  0 \r\n" +
                          "C:\\Daten\\*.*\r\nC:\\WINDOWS\\WIN.INI\r\n";
            BackupJob job = BackupJob.Parse(text);

            Assert.Equal("D:", job.Target);
            Assert.Equal("HSBackup", job.SubFolder);
            Assert.Equal(CopyMode.NurGeaenderte, job.Mode);
            Assert.True(job.DriveFolders);
            Assert.False(job.UseArchiveBit);
            Assert.Equal(2, job.Sources.Count);
            Assert.True(job.Sources[0].IsFolder);
            Assert.Equal(@"C:\Daten", job.Sources[0].Path);
            Assert.False(job.Sources[1].IsFolder);
            Assert.Equal(@"C:\WINDOWS\WIN.INI", job.Sources[1].Path);
        }

        [Fact]
        public void Liest_altes_Format_ohne_Raute()
        {
            BackupJob job = BackupJob.Parse("Ziel = e:\r\nOption = 0\r\nc:\\AUTOEXEC.BAT\r\nE:\\*.*\r\n");
            Assert.Equal("e:", job.Target);
            Assert.Equal(CopyMode.Alle, job.Mode);
            Assert.Equal(2, job.Sources.Count);
            Assert.Equal(@"E:\", job.Sources[1].Path);   // Laufwerkswurzel behält den \
            Assert.True(job.Sources[1].IsFolder);
        }

        [Fact]
        public void Erkennt_Windows1252_Umlaute()
        {
            byte[] data = Encoding.GetEncoding(1252).GetBytes("#Ziel = D:\\Sicherung\r\nC:\\Eigene Dateien\\Übersicht.txt\r\n");
            BackupJob job = BackupJob.Parse(BackupJob.DecodeText(data));
            Assert.Equal(@"C:\Eigene Dateien\Übersicht.txt", job.Sources.Single().Path);
        }

        [Fact]
        public void Erkennt_UTF8_mit_BOM()
        {
            byte[] data = new UTF8Encoding(true).GetPreamble()
                .Concat(Encoding.UTF8.GetBytes("#Ziel = D:\\Größe\r\n")).ToArray();
            Assert.Equal(@"D:\Größe", BackupJob.Parse(BackupJob.DecodeText(data)).Target);
        }

        [Fact]
        public void Schreiben_und_Lesen_ergibt_denselben_Auftrag()
        {
            var job = new BackupJob
            {
                Target = @"\\nas\backup",
                SubFolder = @"PC1\HSBackup",
                Mode = CopyMode.Alle,
                DriveFolders = true,
                UseArchiveBit = true,
                ErrorLimit = 42,
                Retries = 7,
            };
            job.Sources.Add(new BackupSource(@"C:\Daten\", true));
            job.Sources.Add(new BackupSource(@"C:\boot.ini", false));

            BackupJob copy = BackupJob.Parse(job.Serialize());
            Assert.Equal(job.Serialize(), copy.Serialize());
            Assert.Equal(42, copy.ErrorLimit);
            Assert.Equal(7, copy.Retries);
            Assert.Contains("#Retries = 7\r\n", job.Serialize());
            Assert.Equal(@"C:\Daten", copy.Sources[0].Path);
            Assert.Contains("C:\\Daten\\*.*\r\n", job.Serialize());
        }

        [Theory]
        [InlineData("#Ziel = E:\\\r\nC:\\a.txt", 1)]          // ältere Aufträge ohne Schlüssel: Standard 1
        [InlineData("#Wiederholungen = 0", 0)]
        [InlineData("#Wiederholungen = 100", 100)]
        [InlineData("#Wiederholungen = 250", 100)]                // auf 0–100 begrenzt
        [InlineData("#Wiederholungen = -3", 0)]
        [InlineData("#Wiederholungen = viele", 1)]
        public void Wiederholungen_werden_gelesen_und_begrenzt(string text, int expected)
        {
            Assert.Equal(expected, BackupJob.Parse(text).Retries);
        }

        [Theory]
        [InlineData("#Ziel = E:\\", true)]                 // ältere Aufträge: Standard ein
        [InlineData("#OrdnerErstellzeit = 0", false)]
        [InlineData("#OrdnerErstellzeit = 1", true)]
        public void Ordner_Erstellzeit_wird_gelesen_und_geschrieben(string text, bool expected)
        {
            BackupJob job = BackupJob.Parse(text);
            Assert.Equal(expected, job.KeepFolderTimes);
            Assert.Equal(expected, BackupJob.Parse(job.Serialize()).KeepFolderTimes);
            Assert.Contains($"#FolderTime = {(expected ? 1 : 0)}\r\n", job.Serialize());
        }

        [Theory]
        [InlineData("#Ziel = E:\\", 4)]
        [InlineData("#Parallel = 1", 1)]
        [InlineData("#Parallel = 16", 16)]
        [InlineData("#Parallel = 99", 32)]
        [InlineData("#Parallel = 0", 1)]
        public void Parallel_wird_gelesen_und_begrenzt(string text, int expected)
        {
            BackupJob job = BackupJob.Parse(text);
            Assert.Equal(expected, job.Parallel);
            Assert.Equal(expected, BackupJob.Parse(job.Serialize()).Parallel);
        }

        [Fact]
        public void Deutsche_und_englische_Schluessel_ergeben_denselben_Auftrag()
        {
            BackupJob german = BackupJob.Parse("#Ziel = E:\\\r\n#BackupPfadName = \\PC1\\\r\n#Option = 0\r\n#LW-Bezeichner = 1\r\n" +
                "#ArchivBit = 1\r\n#Fehlergrenze = 7\r\n#Wiederholungen = 3\r\n#Parallel = 8\r\n#OrdnerErstellzeit = 0\r\nC:\\a.txt\r\n");
            BackupJob english = BackupJob.Parse("#Target = E:\\\r\n#Folder = \\PC1\\\r\n#ChangedOnly = 0\r\n#DriveFolders = 1\r\n" +
                "#ArchiveBit = 1\r\n#ErrorLimit = 7\r\n#Retries = 3\r\n#Parallel = 8\r\n#FolderTime = 0\r\nC:\\a.txt\r\n");

            Assert.Equal(english.Serialize(), german.Serialize());
            Assert.Equal(CopyMode.Alle, german.Mode);
            Assert.Equal("PC1", german.SubFolder);
            Assert.True(german.DriveFolders && german.UseArchiveBit);
            Assert.False(german.KeepFolderTimes);
        }

        [Fact]
        public void Geschrieben_wird_nur_englisch()
        {
            string text = BackupJob.Parse("#Ziel = E:\\\r\nC:\\a.txt\r\n").Serialize();
            string[] keys = text.Split('\n').Where(l => l.StartsWith("#"))
                .Select(l => l.Substring(1, l.IndexOf('=') - 1).Trim()).ToArray();
            Assert.Equal(new[] { "Target", "Folder", "ChangedOnly", "DriveFolders", "ArchiveBit",
                "ErrorLimit", "Retries", "Parallel", "FolderTime" }, keys);
        }

        [Fact]
        public void Doppelte_Quellen_werden_ignoriert()
        {
            BackupJob job = BackupJob.Parse("C:\\Daten\\*.*\r\nc:\\daten\\*.*\r\n");
            Assert.Single(job.Sources);
        }

        [Theory]
        [InlineData(@"D:", "", false, @"C:\Daten\Brief.txt", @"D:\Daten\Brief.txt")]
        [InlineData(@"D:\Sicherung", "HSBackup", false, @"C:\Daten", @"D:\Sicherung\HSBackup\Daten")]
        [InlineData(@"D:\Sicherung", "", true, @"C:\Daten\Brief.txt", @"D:\Sicherung\Disk_C\Daten\Brief.txt")]
        [InlineData(@"D:\Sicherung", "", true, @"e:\", @"D:\Sicherung\Disk_E")]
        [InlineData(@"D:\Sicherung", "", false, @"\\server\freigabe\Ordner", @"D:\Sicherung\UNC_server\freigabe\Ordner")]
        [InlineData(@"\\nas\backup", "PC1", false, @"C:\Daten", @"\\nas\backup\PC1\Daten")]
        public void Zielpfad_wird_richtig_gebildet(string target, string sub, bool drives, string source, string expected)
        {
            var job = new BackupJob { Target = target, SubFolder = sub, DriveFolders = drives };
            Assert.Equal(expected, job.MapToTarget(source));
        }
    }
}
