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
- Datum der Ordner (Erstell- und Änderungszeit) wird aus der Quelle übernommen (abschaltbar)
- Einstellbare Wiederholungen bei Fehlern (z. B. kurz gesperrte Dateien oder Netzwerkaussetzer)
- Keine halb kopierten Dateien bei Abbruch; Zeitstempel bleiben erhalten; lange Pfade (> 260 Zeichen)
- Ergebnis je Quelle in der Liste, ausführliches Protokoll je Lauf
- Mehrere Backup-Aufträge (`*.bu`), Desktop-Verknüpfung je Auftrag
- Automatikmodus mit Exitcodes für die Windows-Aufgabenplanung
- Befehlszeilenprogramm `HS-Backup-cli.exe`: Backup ohne Fenster, Quellen und Ziel direkt als Parameter, Fortschritt in der Konsole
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

Der Auftrag wird beim Start gespeichert (beim ersten Mal: `%APPDATA%\HubeSoft\HS-Backup\default.bu`); beim nächsten Programmstart wird der zuletzt verwendete Auftrag wieder geladen. Protokolle liegen unter `%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle`.

### Kommandozeile und Aufgabenplanung

```text
HS-Backup.exe                     öffnet den zuletzt verwendeten Auftrag
HS-Backup.exe Auftrag.bu          öffnet den Auftrag und startet sofort
HS-Backup.exe Auftrag.bu /auto    startet und schließt danach ohne Rückfrage
HS-Backup.exe /?                  zeigt die Hilfe
```

Exitcodes: `0` fehlerfrei, `1` mit Fehlern, `2` abgebrochen, `3` Auftrag nicht gefunden oder ungültig, `4` Auftrag läuft bereits.

### Befehlszeilenprogramm ohne Fenster

`HS-Backup-cli.exe` liegt neben `HS-Backup.exe`, sichert ohne Fenster und zeigt Fortschritt und Ergebnis in der Konsole. Quellen und Ziel können direkt angegeben werden – eine `.bu`-Datei ist nicht nötig. Mit einer `.bu`-Datei ergänzen bzw. überschreiben die Optionen deren Angaben.

```text
HS-Backup-cli.exe Auftrag.bu [Optionen]
HS-Backup-cli.exe /quelle <Pfad> [/quelle <Pfad> …] /ziel <Ordner> [Optionen]

/quelle <Pfad>        Ordner (samt Unterordnern) oder Datei; mehrfach möglich
/ziel <Ordner>        Zielordner (Laufwerk, Ordner oder \\Server\Freigabe)
/ordner <Name>        Sicherungsordner im Ziel
/alle                 alle Dateien kopieren (Standard: nur geänderte und neue)
/geaendert            nur geänderte und neue Dateien kopieren
/laufwerksordner      im Ziel je Laufwerk ein Ordner (Disk_C …)
/archivbit            Archivbit auswerten und danach zurücksetzen
/ordnerzeit           Datum der Ordner (erstellt, geändert) aus der Quelle übernehmen (Standard)
/keineordnerzeit      Datum der Ordner nicht übernehmen
/fehlergrenze <n>     Abbruch nach mehr als n Fehlern (Standard 1000)
/wiederholungen <n>   erneute Versuche je Datei nach einem Fehler, 0–100 (Standard 1)
/speichern <Datei.bu> Auftrag als .bu-Datei speichern, ohne zu sichern
/ruhig                keine Fortschrittsanzeige, nur das Ergebnis
/?                    Hilfe
```

Beispiele:

```bat
HS-Backup-cli.exe /quelle "C:\Eigene Dateien" /quelle C:\Mail\post.pst /ziel E:\ /ordner PC1
HS-Backup-cli.exe Auftrag.bu /alle /wiederholungen 3
HS-Backup-cli.exe /quelle C:\Daten /ziel \\nas\backup /speichern C:\Auftraege\nas.bu
```

Strg+C bricht sauber ab (Exitcode `2`); die Exitcodes und Protokolle sind dieselben wie bei `HS-Backup.exe`.

### Format der Auftragsdatei

```text
#Ziel = E:\
#BackupPfadName = \HSBackup\
#Option = 1            0 = alle Dateien, 1 = nur geänderte
#LW-Bezeichner = 0     1 = Ordner Disk_C usw. im Ziel
#ArchivBit = 0         1 = Archivbit auswerten und zurücksetzen
#Fehlergrenze = 1000
#Wiederholungen = 1    erneute Versuche je Datei nach einem Fehler (0–100)
#OrdnerErstellzeit = 1 1 = Datum der Ordner (erstellt, geändert) aus der Quelle übernehmen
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

Die Version wird nur in `src\Directory.Build.props` gepflegt (gilt für `HS-Backup.exe`, `HS-Backup-cli.exe` und `HSBackup.Core.dll`). Der Ordner `legacy\vb6` enthält den Quelltext der Visual-Basic-6-Version 1.x zum Nachschlagen.

## Lizenz

HS-Backup steht unter der [MIT-Lizenz](LICENSE.txt) – © 1999–2026 [HubeSoft](https://hubesoft.de).

Weitere Programme und Informationen: **[hubesoft.de](https://hubesoft.de)**
