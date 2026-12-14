# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Überblick

HS-Backup (Hersteller: HubeSoft, https://hubesoft.de – steht als `AppInfo.Website` im Code, als `AppPublisherURL` im Installer sowie in ReadMe/README; MIT-Lizenz) sichert Ordner und Dateien anhand von Backup-Aufträgen (`*.bu`) in einen Zielordner. Version 2.x ist eine Neuentwicklung in C# der früheren VB6-Version 1.x. Aufbau, Design und Auslieferung folgen bewusst dem Schwesterprojekt HS-HEIC2JPG (`D:\Claude\HEIC2JPG`). Git-Repository (für ein öffentliches GitHub-Konto; Commits mit der GitHub-noreply-Adresse, nicht der privaten E-Mail).
- Alle Projekte: C# für **.NET Framework 4.8**, `PlatformTarget x64` (echtes 64-Bit-Programm, keine Laufzeit-Installation), SDK-Projektformat, `LangVersion latest`. Gemeinsame Angaben (Version, Hersteller, Copyright, Lizenz, Zielplattform) stehen in `src\Directory.Build.props`.
- `src\HSBackup.Core\` – Klassenbibliothek `HSBackup.Core.dll` ohne UI-Abhängigkeit, genutzt von Oberfläche, Befehlszeile und Tests (Typen `public`, `InternalsVisibleTo` für die Tests):
  - `BackupJob.cs` – Modell, Parser und Schreiber der `.bu`-Datei sowie `MapToTarget` (Zielpfad = Ziel\Unterordner\[Disk_X\]Pfad ohne Laufwerk; UNC → `UNC_server\freigabe\…`).
  - `BackupEngine.cs` – Kopierlauf (synchron, die Oberfläche ruft ihn per `Task.Run`). Erst zählen, dann kopieren; Fortschritt gedrosselt über `IProgress<BackupProgress>`; Ergebnis je Quelle in `BackupResult`. Enthält `LongPath.Of()` (Präfix `\\?\`).
  - `BackupLog.cs` – Protokoll je Lauf, Zusammenfassungstexte, Byte-/Dauerformatierung.
  - `JobFiles.cs` – Auftragssuche (`Resolve`: wie angegeben, Datenordner, neben der exe) und Mutex-Name je Auftrag/Ziel – gemeinsam für GUI und CLI.
  - `CliOptions.cs` – Parser und Hilfetext der Befehlszeile von `HS-Backup-cli.exe` (testbar, ohne Konsolenzugriff).
  - `AppInfo.cs` – Name/Version/Copyright aus den Attributen der Core-Assembly, Daten- und Protokollordner.
- `src\HSBackup\` – WinForms-Oberfläche `HS-Backup.exe`:
  - `Program.cs` – Kommandozeile (`cfg`, `Auftrag.bu`, `/auto`, `/?`), Exitcodes, Mutex je Auftragsdatei. Ohne Parameter wird der zuletzt verwendete Auftrag geöffnet (`Settings.LoadLastJob`), sonst `default.bu`.
  - `MainForm.cs` – komplette Oberfläche im Code (kein Designer): Menüzeile → `HeaderBanner` → Karte „Quellen“ (Werkzeugleiste + Liste bzw. `DropZone`) → Karte „Ziel und Optionen“ → Aktionsleiste.
  - `Theme.cs`, `UiControls.cs` – aus HS-HEIC2JPG übernommen (nur Namespace geändert): Paletten Hell/Dunkel/Kontrast, `ThemeHelper`, `ThemedMenuRenderer`, `CardPanel`/`CardTable`, `HeaderBanner`, `DropZone`, `SlimProgressBar`, `SmoothListView`. Verbesserungen sinnvollerweise in beiden Projekten nachziehen.
  - `Settings.cs` – `%APPDATA%\HubeSoft\HS-Backup\einstellungen.ini` (Zeilen `Schlüssel=Wert`: `Darstellung`, `LetzterAuftrag`). Der letzte Auftrag wird beim Laden/Speichern gemerkt, nicht bei `/auto`-Läufen.
- `src\HSBackup.Cli\` – Konsolenprogramm `HS-Backup-cli.exe` (nur `Program.cs`): Lauf ohne Fenster per `.bu` und/oder Parametern (`/quelle`, `/ziel`, … siehe `CliOptions.Usage`), Fortschrittszeile per `\r` (entfällt bei Umleitung oder `/ruhig`), Strg+C = sauberer Abbruch, Fehler auf stderr, gleiche Exitcodes und Protokolle wie die GUI (Name „Befehlszeile“ ohne `.bu`). Ausgaben laufen durch `Plain()`, weil die Konsole meist Codepage 850 nutzt (keine typografischen Anführungszeichen/Striche).
- `tests\HSBackup.Tests\` – xUnit (net48, x64), referenziert `HSBackup.Core`. Kopiertests arbeiten mit echten Dateien in `%TEMP%\hsbu_test_*` (inkl. Junction per `mklink /J`, Pfade > 260 Zeichen, gesperrte Dateien); `BackupEngine.RetryDelay` wird dort auf 50 ms verkürzt.
- `installer\HS-Backup.iss` – Inno-Setup-6-Skript wie bei HS-HEIC2JPG (pro Benutzer ohne Adminrechte, x64). Die `AppId`-GUID nie ändern.
- `tools\New-AppIcon.ps1` – erzeugt `src\HSBackup\app.ico` (Laufwerk mit orangem Pfeil auf blauem Verlauf); nur bei Änderung des Symbols ausführen.
- `legacy\vb6\` – bereinigter Quelltext der VB6-Version 1.3 (nur Archiv, wird nicht gebaut). Windows-1252 + CRLF, per `.gitattributes` von der Zeilenende-Umwandlung ausgenommen; nur mit Encoding 1252 bearbeiten.
- `_lokal\` (nicht im Repository, `.gitignore`) – unveränderter Original-VB6-Stand inkl. Kundenlizenzen und Binärdateien. Nichts daraus ins Repository übernehmen.

## Bauen, Testen, Versionieren

```powershell
.\build.ps1                       # Tests + dist\HS-Backup\, dist\HS-Backup.zip, dist\HS-Backup_Setup.exe
.\build.ps1 -OhneTests
dotnet build src\HSBackup\HSBackup.csproj          # nur Oberfläche kompilieren (Debug, inkl. Core)
dotnet build src\HSBackup.Cli\HSBackup.Cli.csproj  # nur Befehlszeile
dotnet test tests\HSBackup.Tests                   # alle Tests
dotnet test tests\HSBackup.Tests --filter "FullyQualifiedName~Zielpfad"   # einzelne Tests
```

- Die Version (`<Version>`) wird **nur** in `src\Directory.Build.props` gepflegt (ebenso Hersteller/Copyright/Lizenz); `build.ps1` liest sie dort. Der Programmname (`<AssemblyName>` = HS-Backup) steht in `src\HSBackup\HSBackup.csproj`, `AppInfo.Name` muss dazu passen. `build.ps1` baut GUI und CLI in denselben Ordner `dist\HS-Backup\` (beide exe + `HSBackup.Core.dll`); der Installer übernimmt den ganzen Ordner.
- `build.ps1` bricht ab, wenn `ReadMe.txt` die Version nicht in der Kopfzeile (`HS-Backup x.y.z`) **und** im Abschnitt „Versionen“ nennt.
- Das Setup braucht Inno Setup 6 (`%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`). Installer testen ohne Spuren: `Setup.exe /VERYSILENT /CURRENTUSER /DIR=<Testordner>`, danach `<Testordner>\unins000.exe /VERYSILENT`.
- Ende-zu-Ende ohne Klicken: `HS-Backup-cli.exe /quelle <q> /ziel <z>` bzw. `HS-Backup.exe <auftrag.bu> /auto` und Exitcode prüfen (0 ok, 1 Fehler, 2 abgebrochen, 3 Auftrag fehlt/ungültig, 4 läuft bereits). Achtung: Läufe schreiben Protokolle nach `%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle` – Testprotokolle danach entfernen.

## Wichtige Konventionen und Fallstricke

- **`.bu`-Format:** Kopfzeilen `#Schlüssel = Wert` (Ziel, BackupPfadName, Option, LW-Bezeichner, ArchivBit, Fehlergrenze, Wiederholungen, OrdnerErstellzeit – fehlt ein Schlüssel, gilt der Standard, z. B. Wiederholungen = 1, OrdnerErstellzeit = 1), danach je Zeile eine Quelle; Ordner enden auf `\*.*`. Gelesen werden auch das 1.x-Format ohne `#` und Windows-1252-Dateien (Fallback, wenn kein gültiges UTF-8); geschrieben wird UTF-8 mit BOM. Schlüssel/Wert werden per `=` getrennt, nicht über feste Spalten wie in 1.x. Rückwärtskompatibilität erhalten.
- **Kopierregeln (`BackupEngine`):** „nur geänderte“ = Ziel fehlt, Größe anders oder Quelle > 2 s neuer (FAT-Toleranz). Kopiert wird nach `*.hsbu-part`, dann umbenannt; Schreibschutz im Ziel wird aufgehoben. Mit `KeepFolderTimes` (Standard ein, `.bu`-Schlüssel `OrdnerErstellzeit`) erhalten Zielordner – auch die mit angelegten übergeordneten Ordner einer Quelle und schon vorhandene – Erstell- und Änderungszeit des Quellordners. Gesetzt wird erst nach dem Kopieren aller Dateien einer Quelle (`ApplyFolderTimes`), weil jedes Kopieren die Änderungszeit des Ordners neu setzt; die Änderungszeit zuletzt, da Samba-NAS (FRITZ!Box) keine Erstellzeit speichern und stattdessen die Änderungszeit melden. Laufwerks-/Freigabewurzeln bleiben unberührt, Fehler dabei werden ignoriert. Im Ziel wird nie gelöscht. Übersprungen: Reparse-Points/Junctions, `$RECYCLE.BIN`, `RECYCLED`, `RECYCLER`, `System Volume Information` und das Ziel selbst, falls es in einer Quelle liegt. Schlägt eine Datei fehl, wird sie bis zu `Retries`-mal (0–100, Standard 1) nach `RetryDelay` (1 s, abbrechbar) erneut versucht, liegengebliebene `*.hsbu-part` werden entfernt; verschwundene Quelldateien werden nicht wiederholt. Erst dann zählt der Fehler; erst bei mehr Fehlern als `ErrorLimit` Abbruch. Alle Dateizugriffe über `LongPath.Of()`, damit Pfade > 260 Zeichen unabhängig von der Windows-Einstellung funktionieren.
- **Darstellung:** wie HS-HEIC2JPG – alle Farben kommen aus der `Palette`, `MainForm.ApplyTheme()` setzt sie; neue Steuerelemente dort ergänzen. Fenster-Designs per `SetWindowTheme` erst im `HandleCreated` des Steuerelements. Im Modus System Reaktion auf `SystemEvents.UserPreferenceChanged` (in `Dispose` abmelden).
- **Barrierefreiheit:** Textfarben erfüllen WCAG 2.1 AA (Werte in `Theme.cs`, neue Farben nachrechnen). Kontrastdesign hat Vorrang. Schrift = Systemschrift, mindestens 10 pt; Pixelmaße nur über `S()`. Jedes Bedienelement hat ein eindeutiges Tastenkürzel – die vergebenen Buchstaben stehen als Kommentar oben in `MainForm.cs`. Eine Bezeichnung (`Label` mit `&`) muss im **selben Container direkt vor** ihrem Eingabefeld liegen (TabIndex), sonst melden Screenreader das Kürzel nicht oder falsch – deshalb baut `SettingsRow()` je Zeile ein eigenes Raster mit gemeinsamer Bezeichnungsbreite. Elemente ohne sprechenden Text brauchen `AccessibleName`. Wichtige Statusmeldungen über `SetStatus(text, announce: true)` (UIA-Benachrichtigung).
- **Prüfen der Barrierefreiheit:** UI Automation zeigt WinForms-Steuerelemente in dieser Umgebung nur als „Pane“ ohne Namen/Fokus; aussagekräftig ist MSAA (`AccessibleObjectFromWindow` über `oleacc.dll` je Kindfenster: Rolle, Name, Tastenkürzel, Beschreibung).
- **Screenshots:** per `PrintWindow` (Flag 2) aufnehmen, nicht per Bildschirmkopie (sonst landen fremde Fenster im Bild). Für `docs\` nur neutrale Demo-Pfade verwenden – keine Benutzernamen oder privaten Pfade (die Statuszeile zeigt deshalb nicht den Protokollpfad).
- Während eines Laufs (`cts != null`) sind Bearbeitung, Drag & Drop und Teile des Datei-Menüs gesperrt; Schließen bricht erst ab (`closeWhenDone`). Ein geänderter, bereits gespeicherter Auftrag wird vor dem Lauf automatisch gespeichert.
- **Urheber/Lizenz:** Als Urheber wird ausschließlich HubeSoft genannt; keine Bezüge zu früheren Auftraggebern oder Miturhebern in Code, Texten oder Dateien. Keine Lizenzprüfung.
- **Dateikodierung:** `.ps1` als UTF-8 **mit BOM** (Windows PowerShell 5.1), `ReadMe.txt`/`LICENSE.txt` mit CRLF. Bezeichner, UI-Texte und Kommentare sind deutsch.
