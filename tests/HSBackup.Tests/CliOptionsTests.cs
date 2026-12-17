using System;
using System.IO;
using HubeSoft.Design;
using Xunit;

namespace HubeSoft.Backup.Tests
{
    /// <summary>Auswertung der Befehlszeile von HS-Backup-cli.exe (ohne Dateizugriffe, außer beim Auftrag).</summary>
    public sealed class CliOptionsTests
    {
        // Die Prüfungen erwarten deutsche Meldungen – unabhängig von der Systemsprache (z. B. englischer Build-Server)
        public CliOptionsTests() => Sprache.Setzen("de");

        /// <summary>Als Ordner gelten in den Tests nur Pfade, die „Ordner“ enthalten.</summary>
        private static CliOptions Parse(params string[] args) =>
            CliOptions.Parse(args, resolveJob: _ => null, isDirectory: p => p.Contains("Ordner"));

        [Fact]
        public void Mehrere_Quellen_mit_Ordner_und_Datei_Erkennung()
        {
            CliOptions o = Parse("/quelle", @"C:\Ordner1", "-QUELLE", @"C:\Mail\post.pst",
                                 "/quelle", @"D:\Fotos\", "/quelle", @"E:\Alt\*.*", "/quelle", "F:", "/ziel", @"X:\Sicherung");

            Assert.Null(o.Error);
            Assert.Null(o.JobPath);
            Assert.Collection(o.Job.Sources,
                s => { Assert.Equal(@"C:\Ordner1", s.Path); Assert.True(s.IsFolder); },
                s => { Assert.Equal(@"C:\Mail\post.pst", s.Path); Assert.False(s.IsFolder); },
                s => { Assert.Equal(@"D:\Fotos", s.Path); Assert.True(s.IsFolder); },
                s => { Assert.Equal(@"E:\Alt", s.Path); Assert.True(s.IsFolder); },
                s => { Assert.Equal(@"F:\", s.Path); Assert.True(s.IsFolder); });
            Assert.Equal(@"X:\Sicherung", o.Job.Target);
        }

        [Fact]
        public void Alle_Schalter_werden_uebernommen()
        {
            CliOptions o = Parse("/quelle", @"C:\Ordner", "/ziel", "E:", "/ordner", @"\PC1\", "/alle", "/laufwerksordner",
                                 "/archivbit", "/fehlergrenze", "50", "/wiederholungen", "5", "/ruhig");

            Assert.Null(o.Error);
            Assert.Equal(@"E:\", o.Job.Target);
            Assert.Equal("PC1", o.Job.SubFolder);
            Assert.Equal(CopyMode.Alle, o.Job.Mode);
            Assert.True(o.Job.DriveFolders);
            Assert.True(o.Job.UseArchiveBit);
            Assert.Equal(50, o.Job.ErrorLimit);
            Assert.Equal(5, o.Job.Retries);
            Assert.True(o.Quiet);
            Assert.Null(o.SavePath);
        }

        [Fact]
        public void Standardwerte_ohne_Optionen()
        {
            CliOptions o = Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\");

            Assert.Null(o.Error);
            Assert.Equal(CopyMode.NurGeaenderte, o.Job.Mode);
            Assert.Equal(BackupJob.DefaultRetries, o.Job.Retries);
            Assert.Equal(BackupJob.DefaultErrorLimit, o.Job.ErrorLimit);
            Assert.False(o.Quiet);
        }

        [Fact]
        public void Ordnerzeit_ist_Standard_und_abschaltbar()
        {
            Assert.True(Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\").Job.KeepFolderTimes);
            Assert.False(Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\", "/keineordnerzeit").Job.KeepFolderTimes);
            Assert.True(Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\", "/keineordnerzeit", "/ordnerzeit").Job.KeepFolderTimes);
        }

        [Theory]
        [InlineData("0", 0)]
        [InlineData("100", 100)]
        public void Wiederholungen_im_gueltigen_Bereich(string value, int expected)
        {
            CliOptions o = Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\", "/wiederholungen", value);
            Assert.Null(o.Error);
            Assert.Equal(expected, o.Job.Retries);
        }

        [Fact]
        public void Parallel_wird_uebernommen()
        {
            Assert.Equal(BackupJob.DefaultParallel, Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\").Job.Parallel);
            Assert.Equal(12, Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\", "/parallel", "12").Job.Parallel);
        }

        [Theory]
        [InlineData("/parallel", "0")]
        [InlineData("/parallel", "33")]
        [InlineData("/wiederholungen", "101")]
        [InlineData("/wiederholungen", "-1")]
        [InlineData("/wiederholungen", "oft")]
        [InlineData("/fehlergrenze", "0")]
        public void Ungueltige_Zahlen_ergeben_Fehler(string sw, string value)
        {
            CliOptions o = Parse("/quelle", @"C:\Ordner", "/ziel", @"E:\", sw, value);
            Assert.NotNull(o.Error);
            Assert.Contains(sw, o.Error);
        }

        [Theory]
        [InlineData(new[] { "/quelle", @"C:\Ordner" }, "kein Zielordner")]
        [InlineData(new[] { "/ziel", @"E:\" }, "weder ein Auftrag noch eine Quelle")]
        [InlineData(new[] { "/quelle", @"C:\Ordner", "/ziel" }, "fehlt der Wert")]
        [InlineData(new[] { "/quelle", @"C:\Ordner", "/ziel", @"E:\", "/gibtsnicht" }, "Unbekannter Schalter")]
        [InlineData(new[] { "auftrag.bu" }, "nicht gefunden")]
        public void Fehlerhafte_Befehlszeilen(string[] args, string expected)
        {
            CliOptions o = Parse(args);
            Assert.NotNull(o.Error);
            Assert.Contains(expected, o.Error);
        }

        [Theory]
        [InlineData("/?")]
        [InlineData("-h")]
        [InlineData("?")]
        [InlineData("/hilfe")]
        public void Hilfe_braucht_keine_weiteren_Angaben(string arg)
        {
            CliOptions o = Parse(arg);
            Assert.True(o.Help);
            Assert.Null(o.Error);
        }

        [Fact]
        public void Auftrag_wird_geladen_und_durch_Parameter_ergaenzt()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hsbu_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string file = Path.Combine(dir, "auftrag.bu");
                File.WriteAllText(file, "#Ziel = E:\\Alt\r\n#Option = 1\r\n#Wiederholungen = 3\r\nC:\\Daten\\*.*\r\n");

                CliOptions o = CliOptions.Parse(new[] { "auftrag", "/ziel", @"F:\Neu", "/alle", "/quelle", @"C:\Ordner2" },
                    resolveJob: a => a == "auftrag" ? file : null, isDirectory: p => true);

                Assert.Null(o.Error);
                Assert.Equal(file, o.JobPath);
                Assert.Equal(@"F:\Neu", o.Job.Target);          // überschrieben
                Assert.Equal(CopyMode.Alle, o.Job.Mode);        // überschrieben
                Assert.Equal(3, o.Job.Retries);                 // aus dem Auftrag
                Assert.Equal(2, o.Job.Sources.Count);           // ergänzt
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void Speichern_ergibt_gueltigen_Auftrag()
        {
            CliOptions o = Parse("/quelle", @"C:\Ordner", "/quelle", @"C:\a.txt", "/ziel", @"E:\", "/wiederholungen", "4",
                                 "/speichern", @"C:\Auftraege\test");

            Assert.Null(o.Error);
            Assert.Equal(@"C:\Auftraege\test.bu", o.SavePath);
            BackupJob copy = BackupJob.Parse(o.Job.Serialize());
            Assert.Equal(2, copy.Sources.Count);
            Assert.True(copy.Sources[0].IsFolder);
            Assert.False(copy.Sources[1].IsFolder);
            Assert.Equal(4, copy.Retries);
            Assert.Equal(@"E:\", copy.Target);
        }

        [Fact]
        public void Relative_Pfade_werden_zum_aktuellen_Ordner_aufgeloest()
        {
            CliOptions o = Parse("/quelle", "Ordner", "/ziel", "Sicherung");
            Assert.Null(o.Error);
            Assert.Equal(Path.Combine(Environment.CurrentDirectory, "Ordner"), o.Job.Sources[0].Path);
            Assert.Equal(Path.Combine(Environment.CurrentDirectory, "Sicherung"), o.Job.Target);
        }
    }
}
