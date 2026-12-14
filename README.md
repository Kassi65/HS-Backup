# HS-Backup

Einfaches Backup für Windows: Ordner (samt Unterordnern) und einzelne Dateien werden in einen Zielordner gespiegelt – auf eine externe Festplatte, einen USB-Stick oder ein Netzlaufwerk. Die Sicherung ist eine normale Kopie mit derselben Ordnerstruktur und lässt sich jederzeit mit dem Explorer zurückkopieren.

<p>
  <img src="docs/screenshot-hell.png" alt="HS-Backup in heller Darstellung nach einem Backup-Lauf" width="49%">
  <img src="docs/screenshot-dunkel.png" alt="HS-Backup in dunkler Darstellung nach einem Backup-Lauf" width="49%">
</p>

## Funktionen

- Quellen per Drag & Drop oder Auswahldialog: ganze Ordner samt Unterordnern oder einzelne Dateien
- Nur geänderte und neue Dateien kopieren (Standard) oder immer alle
- Optional je Laufwerk ein eigener Ordner (`Disk_C` …) und Auswertung des Archivbits
- Keine halb kopierten Dateien bei Abbruch; Zeitstempel bleiben erhalten; lange Pfade (> 260 Zeichen)
- Ergebnis je Quelle in der Liste, ausführliches Protokoll je Lauf
- Mehrere Backup-Aufträge (`*.bu`), Desktop-Verknüpfung je Auftrag
- Automatikmodus mit Exitcodes für die Windows-Aufgabenplanung
- Helle und dunkle Darstellung (folgt standardmäßig Windows), Windows-Kontrastdesigns
- Barrierearm: Mindestkontrast nach WCAG 2.1 AA, Schrift folgt der Windows-Textgröße, vollständig per Tastatur bedienbar, Statusmeldungen für Screenreader
- 64-Bit-Programm, keine Installation von Laufzeitumgebungen nötig

## Download und Installation

Voraussetzung: Windows 10 oder 11 (64 Bit). Das benötigte .NET Framework 4.8 ist in Windows enthalten.

Unter [**Releases**](https://github.com/Kassi65/HS-Backup/releases/latest) gibt es:

| Datei | Beschreibung |
|---|---|
| `HS-Backup_Setup.exe` | Installationsprogramm (empfohlen). Installiert ohne Administratorrechte für den aktuellen Benutzer, wahlweise (mit Adminrechten) für alle Benutzer; Startmenü-Eintrag, Deinstallation über *Einstellungen › Apps*. |
| `HS-Backup.zip` | Portable Version: entpacken und `HS-Backup.exe` starten. |

> **Hinweis zu SmartScreen:** Programm und Setup sind nicht digital signiert. Windows meldet beim ersten Start daher eventuell „Der Computer wurde durch Windows geschützt“. Starten über *Weitere Informationen › Trotzdem ausführen*.

## Bedienung

1. Ordner oder Dateien ins Fenster ziehen (oder auf die Ablagefläche klicken).
2. Zielordner wählen, optional einen *Sicherungsordner im Ziel* angeben (z. B. `HSBackup` oder `PC-Büro`), in dem die Sicherung abgelegt wird – die Zeile *Beispiel* zeigt, wohin gesichert wird.
3. **Backup starten** klicken.

Der Auftrag wird beim Start gespeichert (Standard: `%APPDATA%\HubeSoft\HS-Backup\default.bu`). Protokolle liegen unter `%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle`.

### Kommandozeile und Aufgabenplanung

```text
HS-Backup.exe                     öffnet den Standardauftrag
HS-Backup.exe Auftrag.bu          öffnet den Auftrag und startet sofort
HS-Backup.exe Auftrag.bu /auto    startet und schließt danach ohne Rückfrage
HS-Backup.exe /?                  zeigt die Hilfe
```

Exitcodes: `0` fehlerfrei, `1` mit Fehlern, `2` abgebrochen, `3` Auftrag nicht gefunden oder ungültig, `4` Auftrag läuft bereits.

### Format der Auftragsdatei

```text
#Ziel = E:\
#BackupPfadName = \HSBackup\
#Option = 1            0 = alle Dateien, 1 = nur geänderte
#LW-Bezeichner = 0     1 = Ordner Disk_C usw. im Ziel
#ArchivBit = 0         1 = Archivbit auswerten und zurücksetzen
#Fehlergrenze = 1000
C:\Users\Name\Documents\*.*
C:\Users\Name\Desktop\Wichtig.txt
```

Aufträge aus HS-Backup 1.x können unverändert geöffnet werden.

Weitere Hinweise stehen in der [ReadMe.txt](ReadMe.txt), die auch dem Programm beiliegt.

## Selbst bauen

Benötigt: ein aktuelles [.NET SDK](https://dotnet.microsoft.com/download) (getestet mit .NET 10) und für das Setup [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                               # Tests, Programm, ZIP und Setup → dist\
dotnet test tests\HSBackup.Tests          # nur die Tests
```

Name und Version werden nur in `src\HSBackup\HSBackup.csproj` gepflegt. Der Ordner `legacy\vb6` enthält den Quelltext der Visual-Basic-6-Version 1.x zum Nachschlagen.

## Lizenz

HS-Backup steht unter der [MIT-Lizenz](LICENSE.txt) – © 1999–2026 [HubeSoft](https://hubesoft.de).

Weitere Programme und Informationen: **[hubesoft.de](https://hubesoft.de)**
