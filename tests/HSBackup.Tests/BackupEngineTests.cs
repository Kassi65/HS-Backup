using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HubeSoft.Design;
using Xunit;

namespace HubeSoft.Backup.Tests
{
    /// <summary>Kopiertests mit echten Dateien in einem temporären Ordner.</summary>
    public sealed class BackupEngineTests : IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "hsbu_test_" + Guid.NewGuid().ToString("N"));
        private readonly string src, dst;

        public BackupEngineTests()
        {
            Sprache.Setzen("de");   // die Prüfungen erwarten deutsche Meldungen
            src = Path.Combine(root, "quelle");
            dst = Path.Combine(root, "ziel");
            Directory.CreateDirectory(src);
            BackupEngine.RetryDelay = TimeSpan.FromMilliseconds(50);   // Tests nicht unnötig warten lassen
        }

        public void Dispose()
        {
            // Junctions zuerst entfernen (nur der Verweis wird gelöscht, nicht das Ziel)
            foreach (string d in Directory.GetDirectories(src))
                if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) Directory.Delete(d);
            // Schreibschutz entfernen, sonst lässt sich der Testordner nicht löschen
            foreach (string f in Directory.EnumerateFiles(LongPath.Of(root), "*", SearchOption.AllDirectories))
                File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(LongPath.Of(root), true);
        }

        private string Write(string rel, string content)
        {
            string p = Path.Combine(src, rel);
            Directory.CreateDirectory(LongPath.Of(Path.GetDirectoryName(p)));
            File.WriteAllText(LongPath.Of(p), content);
            return p;
        }

        private BackupJob Job(CopyMode mode = CopyMode.NurGeaenderte)
        {
            var job = new BackupJob { Target = dst, Mode = mode };
            job.Sources.Add(new BackupSource(src, true));
            return job;
        }

        private string Mapped(BackupJob job, string rel) => job.MapToTarget(Path.Combine(src, rel));

        private static BackupResult Run(BackupJob job, CancellationToken token = default(CancellationToken)) =>
            BackupEngine.Run(job, null, token);

        [Fact]
        public void Kopiert_Ordnerbaum_mit_Umlauten_und_zaehlt()
        {
            Write("a.txt", "A");
            Write(@"Unterordner\Größe ä.txt", "B");
            Directory.CreateDirectory(Path.Combine(src, "leer"));
            BackupJob job = Job();

            BackupResult r = Run(job);

            Assert.True(r.Success, string.Join("; ", r.Errors.Select(e => e.Message)));
            Assert.Equal(2, r.Checked);
            Assert.Equal(2, r.Copied);
            Assert.Equal("B", File.ReadAllText(Mapped(job, @"Unterordner\Größe ä.txt")));
            Assert.True(Directory.Exists(Mapped(job, "leer")));
            Assert.Empty(Directory.GetFiles(dst, "*" + BackupEngine.PartSuffix, SearchOption.AllDirectories));
        }

        [Fact]
        public void Zweiter_Lauf_kopiert_nur_Geaendertes()
        {
            string a = Write("a.txt", "A");
            Write("b.txt", "B");
            BackupJob job = Job();
            Assert.Equal(2, Run(job).Copied);

            Assert.Equal(0, Run(job).Copied);

            File.WriteAllText(a, "A geändert und länger");
            BackupResult r = Run(job);
            Assert.Equal(1, r.Copied);
            Assert.Equal("A geändert und länger", File.ReadAllText(Mapped(job, "a.txt")));
        }

        [Fact]
        public void Modus_alle_kopiert_immer()
        {
            Write("a.txt", "A");
            BackupJob job = Job(CopyMode.Alle);
            Run(job);
            Assert.Equal(1, Run(job).Copied);
        }

        [Fact]
        public void Erhaelt_Aenderungszeit()
        {
            string a = Write("a.txt", "A");
            var time = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(a, time);
            BackupJob job = Job();
            Run(job);
            Assert.Equal(time, File.GetLastWriteTimeUtc(Mapped(job, "a.txt")));
        }

        [Fact]
        public void Erhaelt_Erstellzeit_Attribute_und_Zusatzdatenstroeme()
        {
            string a = Write("b.txt", "B");
            var created = new DateTime(1998, 7, 6, 5, 4, 3, DateTimeKind.Utc);
            File.SetCreationTimeUtc(a, created);
            File.WriteAllText(LongPath.Of(a) + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3");   // Herkunftsmarkierung
            File.SetAttributes(a, FileAttributes.Hidden | FileAttributes.Archive);
            BackupJob job = Job();
            Assert.True(Run(job).Success);

            string z = Mapped(job, "b.txt");
            Assert.Equal(created, File.GetCreationTimeUtc(z));
            Assert.True((File.GetAttributes(z) & FileAttributes.Hidden) != 0);
            Assert.Contains("ZoneId=3", File.ReadAllText(LongPath.Of(z) + ":Zone.Identifier"));
            Assert.Equal("B", File.ReadAllText(z));
        }

        [Fact]
        public void Ueberschreibt_schreibgeschuetzte_Zieldatei()
        {
            string a = Write("a.txt", "neu");
            BackupJob job = Job(CopyMode.Alle);
            string target = Mapped(job, "a.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.WriteAllText(target, "alt");
            File.SetAttributes(target, FileAttributes.ReadOnly);

            BackupResult r = Run(job);

            Assert.True(r.Success, string.Join("; ", r.Errors.Select(e => e.Message)));
            Assert.Equal("neu", File.ReadAllText(target));
        }

        [Fact]
        public void Archivbit_wird_ausgewertet_und_zurueckgesetzt()
        {
            string a = Write("a.txt", "A");
            BackupJob job = Job();
            job.UseArchiveBit = true;
            Run(job);
            Assert.Equal(0, (int)(File.GetAttributes(a) & FileAttributes.Archive));

            // unverändert, aber Archivbit wieder gesetzt → wird erneut kopiert
            File.SetAttributes(a, File.GetAttributes(a) | FileAttributes.Archive);
            Assert.Equal(1, Run(job).Copied);
            Assert.Equal(0, Run(job).Copied);
        }

        [Fact]
        public void Einzeldatei_und_fehlende_Quelle()
        {
            string a = Write("einzeln.txt", "E");
            var job = new BackupJob { Target = dst };
            job.Sources.Add(new BackupSource(a, false));
            job.Sources.Add(new BackupSource(Path.Combine(src, "gibtsnicht.txt"), false));

            BackupResult r = Run(job);

            Assert.Equal(1, r.Copied);
            Assert.Single(r.Errors);
            Assert.Equal(1, r.ExitCode);
            Assert.True(File.Exists(job.MapToTarget(a)));
        }

        [Fact]
        public void Ueberspringt_Junctions()
        {
            Write(@"echt\a.txt", "A");
            string link = Path.Combine(src, "verweis");
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{Path.Combine(src, "echt")}\"")
            { CreateNoWindow = true, UseShellExecute = false }).WaitForExit();
            Assert.True(Directory.Exists(link));

            BackupJob job = Job();
            BackupResult r = Run(job);

            Assert.Equal(1, r.Copied);
            Assert.False(Directory.Exists(Mapped(job, "verweis")));
        }

        [Fact]
        public void Ziel_innerhalb_der_Quelle_wird_nicht_mitgesichert()
        {
            Write("a.txt", "A");
            var job = new BackupJob { Target = Path.Combine(src, "Sicherung") };
            job.Sources.Add(new BackupSource(src, true));

            BackupResult r1 = Run(job);
            BackupResult r2 = Run(job);

            Assert.Equal(1, r1.Checked);
            Assert.Equal(1, r2.Checked);
        }

        [Fact]
        public void Lange_Pfade_ueber_260_Zeichen()
        {
            string deep = string.Join("\\", Enumerable.Repeat("Ordner_mit_langem_Namen_0123456789", 9));
            string file = Write(Path.Combine(deep, "datei.txt"), "lang");
            Assert.True(file.Length > 260);
            BackupJob job = Job();

            BackupResult r = Run(job);

            Assert.True(r.Success, string.Join("; ", r.Errors.Select(e => e.Message)));
            Assert.Equal("lang", File.ReadAllText(LongPath.Of(Mapped(job, Path.Combine(deep, "datei.txt")))));
        }

        [Fact]
        public void Fehlergrenze_bricht_ab()
        {
            var locks = new List<FileStream>();
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    string f = Write($"gesperrt{i}.txt", "x");
                    locks.Add(new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None));
                }
                BackupJob job = Job();
                job.ErrorLimit = 1;
                job.Retries = 0;

                BackupResult r = Run(job);

                Assert.True(r.LimitReached);
                Assert.Equal(2, r.ErrorCount);
                Assert.Equal(1, r.ExitCode);
            }
            finally { locks.ForEach(l => l.Dispose()); }
        }

        [Fact]
        public async Task Gesperrte_Datei_wird_nach_Freigabe_beim_erneuten_Versuch_kopiert()
        {
            string f = Write("gesperrt.txt", "inhalt");
            BackupJob job = Job();
            job.Retries = BackupJob.MaxRetries;   // 100 × 50 ms – reicht, bis die Sperre aufgehoben ist
            BackupResult r;
            using (var lockStream = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Task<BackupResult> run = Task.Run(() => Run(job));
                await Task.Delay(500);
                lockStream.Dispose();
                r = await run;
            }

            Assert.True(r.Success, string.Join("; ", r.Errors.Select(e => e.Message)));
            Assert.Equal(1, r.Copied);
            Assert.Equal(1, r.Retried);
            Assert.Equal("inhalt", File.ReadAllText(Mapped(job, "gesperrt.txt")));
            Assert.Contains("nach Wiederholung", BackupLog.Summary(r));
        }

        [Fact]
        public void Dauerhaft_gesperrte_Datei_ergibt_einen_Fehler_nach_allen_Versuchen()
        {
            string f = Write("gesperrt.txt", "x");
            Write("frei.txt", "y");
            BackupJob job = Job();
            job.Retries = 2;
            using (new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                BackupResult r = Run(job);

                BackupError e = Assert.Single(r.Errors);
                Assert.Contains("nach 3 Versuchen", e.Message);
                Assert.Equal(1, r.Copied);
                Assert.Equal(1, r.ExitCode);
            }
            Assert.Empty(Directory.GetFiles(dst, "*" + BackupEngine.PartSuffix, SearchOption.AllDirectories));
        }

        [Fact]
        public void Ohne_Wiederholung_zaehlt_der_erste_Fehler()
        {
            string f = Write("gesperrt.txt", "x");
            BackupJob job = Job();
            job.Retries = 0;
            using (new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                BackupError e = Assert.Single(Run(job).Errors);
                Assert.DoesNotContain("Versuchen", e.Message);
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Datum_der_Ordner_wird_auf_Wunsch_uebernommen(bool keep)
        {
            Write(@"Alt\Unter\a.txt", "A");
            var alt = (C: new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc), M: new DateTime(2001, 3, 3, 4, 5, 6, DateTimeKind.Utc));
            var unter = (C: new DateTime(2005, 6, 7, 8, 9, 10, DateTimeKind.Utc), M: new DateTime(2006, 6, 7, 8, 9, 10, DateTimeKind.Utc));
            var quelle = (C: new DateTime(1999, 1, 2, 3, 4, 5, DateTimeKind.Utc), M: new DateTime(1999, 5, 2, 3, 4, 5, DateTimeKind.Utc));
            void Setze(string dir, (DateTime C, DateTime M) t)
            {
                Directory.SetCreationTimeUtc(dir, t.C);
                Directory.SetLastWriteTimeUtc(dir, t.M);
            }
            Setze(Path.Combine(src, "Alt"), alt);
            Setze(Path.Combine(src, @"Alt\Unter"), unter);
            Setze(src, quelle);

            // Quelle ist der Unterordner „Alt“: „quelle“ darüber wird im Ziel mit angelegt.
            // In „Unter“ wird eine Datei kopiert – das darf die Änderungszeit am Ende nicht verfälschen.
            var job = new BackupJob { Target = dst, KeepFolderTimes = keep };
            job.Sources.Add(new BackupSource(Path.Combine(src, "Alt"), true));
            Assert.True(Run(job).Success);

            (DateTime C, DateTime M) Ziel(string dir)
            {
                string d = job.MapToTarget(dir);
                return (Directory.GetCreationTimeUtc(d), Directory.GetLastWriteTimeUtc(d));
            }
            if (keep)
            {
                Assert.Equal(alt, Ziel(Path.Combine(src, "Alt")));
                Assert.Equal(unter, Ziel(Path.Combine(src, @"Alt\Unter")));
                Assert.Equal(quelle, Ziel(src));
            }
            else
            {
                Assert.NotEqual(alt.C, Ziel(Path.Combine(src, "Alt")).C);
                Assert.NotEqual(unter.M, Ziel(Path.Combine(src, @"Alt\Unter")).M);
            }
        }

        [Fact]
        public void Datum_wird_bei_vorhandenem_Zielordner_und_Einzeldatei_gesetzt()
        {
            string f = Write(@"Ordner\b.txt", "B");
            var c = new DateTime(2010, 10, 10, 10, 10, 10, DateTimeKind.Utc);
            var m = new DateTime(2011, 11, 11, 11, 11, 11, DateTimeKind.Utc);
            Directory.SetCreationTimeUtc(Path.Combine(src, "Ordner"), c);
            Directory.SetLastWriteTimeUtc(Path.Combine(src, "Ordner"), m);
            var job = new BackupJob { Target = dst };
            job.Sources.Add(new BackupSource(f, false));
            string ziel = job.MapToTarget(Path.Combine(src, "Ordner"));
            Directory.CreateDirectory(ziel);   // schon von früher vorhanden

            Assert.True(Run(job).Success);
            Assert.Equal(c, Directory.GetCreationTimeUtc(ziel));
            Assert.Equal(m, Directory.GetLastWriteTimeUtc(ziel));
        }

        [Fact]
        public void Aenderungsdatum_wird_nach_erneutem_Kopieren_wiederhergestellt()
        {
            Write(@"Ordner\a.txt", "A");
            BackupJob job = Job();
            Assert.True(Run(job).Success);

            // neue Datei im Quellordner – danach dessen Datum wieder auf alt setzen
            Write(@"Ordner\neu.txt", "N");
            var m = new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Directory.SetLastWriteTimeUtc(Path.Combine(src, "Ordner"), m);

            BackupResult r = Run(job);
            Assert.Equal(1, r.Copied);
            Assert.Equal(m, Directory.GetLastWriteTimeUtc(Mapped(job, "Ordner")));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(8)]
        public void Datum_vieler_Ordner_wird_parallel_uebernommen_und_gemeldet(int parallel)
        {
            var zeiten = new Dictionary<string, (DateTime C, DateTime M)>();
            for (int d = 0; d < 6; d++)
                for (int u = 0; u < 5; u++)
                {
                    string rel = $@"Ordner{d}\Unter{u}";
                    Write(rel + @"\a.txt", "A");
                    zeiten[rel] = (new DateTime(2000 + d, 1 + u, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2010 + d, 1 + u, 1, 0, 0, 0, DateTimeKind.Utc));
                }
            for (int d = 0; d < 6; d++)
                zeiten[$"Ordner{d}"] = (new DateTime(1990 + d, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(1995 + d, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            foreach (var z in zeiten)
            {
                Directory.SetCreationTimeUtc(Path.Combine(src, z.Key), z.Value.C);
                Directory.SetLastWriteTimeUtc(Path.Combine(src, z.Key), z.Value.M);
            }
            BackupJob job = Job();
            job.Parallel = parallel;

            int gemeldet = 0, ordner = 0;
            BackupResult r = BackupEngine.Run(job, new SyncProgress(p =>
            {
                if (p.Phase != BackupPhase.Ordnerzeit) return;
                gemeldet++;
                ordner = p.FoldersTotal;
            }), CancellationToken.None);
            Assert.True(r.Success);
            Assert.True(gemeldet > 0);
            Assert.True(ordner >= zeiten.Count);
            foreach (var z in zeiten)
            {
                string d = Mapped(job, z.Key);
                Assert.Equal(z.Value, (Directory.GetCreationTimeUtc(d), Directory.GetLastWriteTimeUtc(d)));
            }

            // Zweiter Lauf ohne Kopien: ein abweichendes Datum im Ziel wird trotzdem korrigiert
            string ziel = Mapped(job, @"Ordner2\Unter3");
            Directory.SetCreationTimeUtc(ziel, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            Directory.SetLastWriteTimeUtc(ziel, new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            BackupResult r2 = Run(job);
            Assert.Equal(0, r2.Copied);
            Assert.Equal(zeiten[@"Ordner2\Unter3"], (Directory.GetCreationTimeUtc(ziel), Directory.GetLastWriteTimeUtc(ziel)));
        }

        [Fact]
        public void Abbruch_ueberspringt_das_Datum_der_Ordner()
        {
            Write(@"Ordner\a.txt", "A");
            var m = new DateTime(2003, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Directory.SetLastWriteTimeUtc(Path.Combine(src, "Ordner"), m);
            BackupJob job = Job();
            using (var cts = new CancellationTokenSource())
            {
                bool ordnerzeit = false;
                BackupResult r = BackupEngine.Run(job, new SyncProgress(p =>
                {
                    if (p.Phase == BackupPhase.Kopieren && p.Checked > 0) cts.Cancel();
                    if (p.Phase == BackupPhase.Ordnerzeit) ordnerzeit = true;
                }), cts.Token);
                Assert.True(r.Canceled);
                Assert.False(ordnerzeit);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(16)]
        public void Paralleles_Kopieren_ergibt_dasselbe_Ergebnis(int parallel)
        {
            for (int d = 0; d < 10; d++)
                for (int i = 0; i < 30; i++)
                    Write($@"Ordner{d}\Datei{i}.txt", new string('x', d * 100 + i));
            BackupJob job = Job();
            job.Parallel = parallel;

            BackupResult r = Run(job);
            Assert.True(r.Success, string.Join("; ", r.Errors.Select(e => e.Message)));
            Assert.Equal(300, r.Checked);
            Assert.Equal(300, r.Copied);
            Assert.Equal(new string('x', 905), File.ReadAllText(Mapped(job, @"Ordner9\Datei5.txt")));
            Assert.Empty(Directory.GetFiles(dst, "*" + BackupEngine.PartSuffix, SearchOption.AllDirectories));

            Write(@"Ordner3\Datei7.txt", "geändert!");
            BackupResult r2 = Run(job);
            Assert.Equal(300, r2.Checked);
            Assert.Equal(1, r2.Copied);
        }

        [Fact]
        public void Fehlergrenze_gilt_auch_parallel_genau()
        {
            var locks = new List<FileStream>();
            try
            {
                for (int i = 0; i < 12; i++)
                    locks.Add(new FileStream(Write($"gesperrt{i:00}.txt", "x"), FileMode.Open, FileAccess.ReadWrite, FileShare.None));
                BackupJob job = Job();
                job.ErrorLimit = 3;
                job.Retries = 0;
                job.Parallel = 8;

                BackupResult r = Run(job);
                Assert.True(r.LimitReached);
                Assert.Equal(4, r.ErrorCount);
            }
            finally { locks.ForEach(l => l.Dispose()); }
        }

        [Fact]
        public void Abbruch_waehrend_paralleler_Kopie_hinterlaesst_keine_Hilfsdateien()
        {
            var big = new string('y', 2 * 1024 * 1024);
            for (int i = 0; i < 40; i++) Write($"gross{i:00}.bin", big);
            BackupJob job = Job();
            job.Parallel = 8;
            using (var cts = new CancellationTokenSource())
            {
                var progress = new SyncProgress(p => { if (p.Phase == BackupPhase.Kopieren) cts.Cancel(); });   // erste Meldung kommt nach der ersten Datei
                BackupResult r = BackupEngine.Run(job, progress, cts.Token);
                Assert.True(r.Canceled);
                Assert.True(r.Copied < 40);
            }
            Assert.Empty(Directory.GetFiles(dst, "*" + BackupEngine.PartSuffix, SearchOption.AllDirectories));
        }

        /// <summary>Meldet Fortschritt sofort im Kopier-Thread (Progress&lt;T&gt; würde verzögert posten).</summary>
        private sealed class SyncProgress : IProgress<BackupProgress>
        {
            private readonly Action<BackupProgress> action;
            public SyncProgress(Action<BackupProgress> action) { this.action = action; }
            public void Report(BackupProgress value) => action(value);
        }

        [Fact]
        public void Abbruch_wird_gemeldet()
        {
            Write("a.txt", "A");
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                BackupResult r = Run(Job(), cts.Token);
                Assert.True(r.Canceled);
                Assert.Equal(2, r.ExitCode);
            }
        }

        [Fact]
        public void Fehlendes_Ziellaufwerk_ist_schwerer_Fehler()
        {
            Write("a.txt", "A");
            string missing = Enumerable.Range('D', 23).Select(c => (char)c + ":\\")
                .First(d => !Directory.Exists(d));
            var job = Job();
            job.Target = missing + "Sicherung";

            BackupResult r = Run(job);

            Assert.NotNull(r.FatalError);
            Assert.Equal(0, r.Copied);
        }

        [Fact]
        public void Protokoll_wird_geschrieben_und_aufgeraeumt()
        {
            Write("a.txt", "A");
            BackupJob job = Job();
            BackupResult r = Run(job);
            string logs = Path.Combine(root, "logs");
            string jobFile = Path.Combine(root, "test.bu");

            for (int i = 0; i < BackupLog.Keep + 3; i++)
            {
                r.Started = r.Started.AddSeconds(1);
                Assert.NotNull(BackupLog.Write(logs, jobFile, job, r));
            }

            string[] files = Directory.GetFiles(logs, "test_*.log");
            Assert.Equal(BackupLog.Keep, files.Length);
            Assert.Contains("1 von 1 Dateien kopiert", File.ReadAllText(files[0]));
        }
    }
}
