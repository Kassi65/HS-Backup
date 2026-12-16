using System;
using System.IO;
using System.Linq;
using System.Threading;
using HubeSoft.Design;
using Xunit;

// Die Sprache gilt programmweit – Tests nacheinander, damit sie sich nicht gegenseitig umstellen
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace HubeSoft.Backup.Tests
{
    /// <summary>Texte in mehreren Sprachen: Befehlszeile, Meldungen, Protokoll und Sprachschalter.</summary>
    public sealed class SprachTests : IDisposable
    {
        public void Dispose() => Sprache.Setzen("de");

        private static CliOptions Parse(params string[] args) =>
            CliOptions.Parse(args, resolveJob: _ => null, isDirectory: p => p.Contains("Ordner"));

        [Fact]
        public void Englisch_Hilfe_Fehler_Zusammenfassung_und_Protokoll()
        {
            Sprache.Setzen("en");
            Assert.StartsWith("Usage:", CliOptions.Usage);
            Assert.Contains("/source", CliOptions.Usage);
            Assert.Contains("/nope", Parse("/nope").Error);
            Assert.Contains("/target", Parse("/source", @"C:\Ordner").Error);

            string missing = Path.Combine(Path.GetTempPath(), "hsbu_test_fehlt_" + Guid.NewGuid().ToString("N"));
            var job = new BackupJob { Target = Path.Combine(missing, "ziel") };
            job.Sources.Add(new BackupSource(Path.Combine(missing, "a.txt"), false));
            BackupResult r = BackupEngine.Run(job, null, CancellationToken.None);

            string english = BackupLog.Summary(r);
            Assert.DoesNotContain("Fehler", english);
            Assert.Contains("Target", BackupLog.Format(null, job, r));

            // ein vorhandenes Ergebnis folgt einem Sprachwechsel
            Sprache.Setzen("de");
            Assert.NotEqual(english, BackupLog.Summary(r));
            Assert.Contains("Ziel", BackupLog.Format(null, job, r));
        }

        [Fact]
        public void Zahlen_und_Groessen_folgen_der_Sprache()
        {
            Sprache.Setzen("en");
            Assert.Equal("1,234", BackupLog.N(1234));
            Assert.Equal("1.5 KB", BackupLog.FormatBytes(1536));
            Sprache.Setzen("de");
            Assert.Equal("1.234", BackupLog.N(1234));
            Assert.Equal("1,5 KB", BackupLog.FormatBytes(1536));
            Sprache.Setzen("fr");
            Assert.EndsWith(" Ko", BackupLog.FormatBytes(1536));
        }

        [Theory]
        [InlineData("de", "Aufruf:")]
        [InlineData("en", "Usage:")]
        [InlineData("es", "Uso:")]
        [InlineData("fr", "Syntaxe")]
        public void Hilfe_je_Sprache(string code, string anfang)
        {
            Sprache.Setzen(code);
            Assert.StartsWith(anfang, CliOptions.Usage);
            foreach (string schalter in new[] { "/source", "/target", "/nofoldertime", "/errorlimit", "/silent", "/lang:" })
                Assert.Contains(schalter, CliOptions.Usage);
        }

        [Fact]
        public void Englische_und_deutsche_Schalter_bedeuten_dasselbe()
        {
            string[] englisch = { "/source", @"C:\Ordner", "/target", "E:", "/folder", "PC1", "/all", "/drivefolders",
                                  "/archivebit", "/nofoldertime", "/errorlimit", "50", "/retries", "5", "/parallel", "2", "/silent" };
            string[] deutsch = { "/quelle", @"C:\Ordner", "/ziel", "E:", "/ordner", "PC1", "/alle", "/laufwerksordner",
                                 "/archivbit", "/keineordnerzeit", "/fehlergrenze", "50", "/wiederholungen", "5", "/parallel", "2", "/ruhig" };
            CliOptions a = Parse(englisch), b = Parse(deutsch);

            Assert.Null(a.Error);
            Assert.Null(b.Error);
            Assert.Equal(a.Job.Serialize(), b.Job.Serialize());
            Assert.Equal(a.Job.Sources.Select(s => s.Path), b.Job.Sources.Select(s => s.Path));
            Assert.True(a.Quiet && b.Quiet);
        }

        [Fact]
        public void Schalter_lang_hat_Vorrang_und_wird_entfernt()
        {
            string[] rest = Sprache.Start(new[] { "/lang:fr", "/source", @"C:\Ordner" }, "es");
            Assert.Equal("fr", Sprache.Aktiv);
            Assert.Equal(new[] { "/source", @"C:\Ordner" }, rest);

            Sprache.Start(new string[0], "es");
            Assert.Equal("es", Sprache.Aktiv);
        }
    }
}
