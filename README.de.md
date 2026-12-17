# HS-Backup

[English](README.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md)

**Das schnelle Backup für Windows.** HS-Backup sichert Ordner und Dateien **mehr als doppelt so schnell wie Robocopy** und **rund siebenmal so schnell wie der Windows-Explorer** – auf eine externe Festplatte, einen USB-Stick oder ein Netzlaufwerk ([Messwerte](#geschwindigkeit)). Dafür kopiert es mehrere Dateien gleichzeitig, liest jeden Ordner nur einmal und schiebt große Dateien am Windows-Dateicache vorbei.

Die Sicherung ist eine normale Kopie mit derselben Ordnerstruktur und lässt sich jederzeit mit dem Explorer zurückkopieren. Folgeläufe kopieren nur, was neu ist oder sich geändert hat.

<p>
  <img src="docs/screenshot-de-hell.png" alt="HS-Backup in heller Darstellung nach einem Backup-Lauf" width="49%">
  <img src="docs/screenshot-de-dunkel.png" alt="HS-Backup in dunkler Darstellung nach einem Backup-Lauf" width="49%">
</p>

## Funktionen

- Quellen per Drag & Drop oder Auswahldialog: ganze Ordner samt Unterordnern oder einzelne Dateien
- Nur geänderte und neue Dateien kopieren (Standard) oder immer alle
- Optional je Laufwerk ein eigener Ordner (`Disk_C` …) und Auswertung des Archivbits
- Datum der Ordner (Erstell- und Änderungszeit) wird aus der Quelle übernommen (abschaltbar)
- Kopiert mehrere Dateien gleichzeitig (Standard 4, einstellbar 1–32) mit der schnellen Windows-Kopierfunktion `CopyFile2`
- Einstellbare Wiederholungen bei Fehlern (z. B. kurz gesperrte Dateien oder Netzwerkaussetzer)
- Keine halb kopierten Dateien bei Abbruch; Zeitstempel bleiben erhalten; lange Pfade (> 260 Zeichen)
- Ergebnis je Quelle in der Liste, ausführliches Protokoll je Lauf
- Mehrere Backup-Aufträge (`*.bu`), Desktop-Verknüpfung je Auftrag
- Automatikmodus mit Exitcodes für die Windows-Aufgabenplanung
- Befehlszeilenprogramm `HS-Backup-cli.exe`: Backup ohne Fenster, Quellen und Ziel direkt als Parameter, Fortschritt in der Konsole
- Deutsch, Englisch, Spanisch und Französisch – folgt der Windows-Sprache, jederzeit umstellbar (Fenster, Installation, Protokolle, Befehlszeile)
- Helle und dunkle Darstellung (folgt standardmäßig Windows), Windows-Kontrastdesigns
- Barrierearm: Mindestkontrast nach WCAG 2.1 AA, Schrift folgt der Windows-Textgröße, vollständig per Tastatur bedienbar, Statusmeldungen für Screenreader
- 64-Bit-Programm, keine Installation von Laufzeitumgebungen nötig

## Geschwindigkeit

Gemessen wurde das Sichern von **4.040 Dateien mit zusammen 537 MB** (4.000 kleine Dateien zu 1–64 KB in 220 Ordnern und 40 Dateien zu je 10 MB) – einmal in ein leeres Ziel (*Kopieren*) und danach ein zweites Mal ohne Änderungen (*Prüfen*: nur vergleichen, nichts kopieren). Nach jedem Lauf wurde kontrolliert, ob alle Dateien vollständig im Ziel liegen.

| Programm | Kopieren lokal | Prüfen lokal | Kopieren NAS | Prüfen NAS |
|---|---:|---:|---:|---:|
| **HS-Backup** (Standard: 4 gleichzeitig) | **4,2 s** | 0,31 s | **109 s** | 2,0 s |
| **HS-Backup** (8 gleichzeitig) | **4,1 s** | 0,30 s | **96 s** | 3,7 s |
| Robocopy | 9,0 s | 0,18 s | 144 s | 1,3 s |
| Robocopy `/MT:8` (8 Threads) | 4,7 s | 0,08 s | 82 s ⚠️ unvollständig | – |
| Windows-Explorer | 31,0 s | 30,0 s¹ | Abbruch² | – |

- **Lokal:** von einer NVMe-SSD auf eine zweite SSD (SATA) im selben PC unter Windows 11, Median aus drei Läufen. **NAS:** über das Heimnetz auf ein FRITZ!Box-NAS (Samba), je ein Lauf.
- Robocopy lief mit den Optionen, die dem Verhalten von HS-Backup entsprechen: `/E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /XJ /FFT`.
- ⚠️ Robocopy `/MT:8` meldete beim NAS in zwei Messungen Fehler (Exitcode 9) und hatte **nicht alle Dateien kopiert**; erst ein weiterer Lauf holte sie nach. HS-Backup kopierte in jedem Lauf vollständig.
- ¹ Der Explorer kann nicht „nur Geändertes“ kopieren und ersetzt beim zweiten Lauf alle Dateien.
- ² Die Explorer-Kopie (Shell) zum NAS brach mit „Unerwarteter Netzwerkfehler“ ab.

**Ergebnis:** Beim Kopieren ist HS-Backup lokal mehr als doppelt so schnell wie Robocopy in der Standardeinstellung, etwas schneller als Robocopy mit 8 Threads und rund siebenmal so schnell wie der Explorer. Zum NAS sichert HS-Backup ein Drittel schneller als Robocopy – und im Gegensatz zu Robocopy `/MT:8` vollständig. Beim reinen Prüfen eines unveränderten Bestands sind alle Programme außer dem Explorer in Sekundenbruchteilen bis wenigen Sekunden fertig.

**Tipp:** Die Einstellung *Gleichzeitige Kopien* (Standard 4) lässt sich für SSDs und Netzlaufwerke erhöhen; für klassische Festplatten mit drehender Scheibe ist 1 oft am schnellsten.

## Download und Installation

Voraussetzung: Windows 10 oder 11 (64 Bit). Das benötigte .NET Framework 4.8 ist in Windows enthalten.

Unter [**Releases**](https://github.com/Kassi65/HS-Backup/releases/latest) gibt es:

| Datei | Beschreibung |
|---|---|
| `HS-Backup_Setup.exe` | Installationsprogramm (empfohlen) auf Deutsch, Englisch, Spanisch und Französisch. Installiert ohne Administratorrechte für den aktuellen Benutzer, wahlweise (mit Adminrechten) für alle Benutzer; Startmenü-Eintrag, Deinstallation über *Einstellungen › Apps*. |
| `HS-Backup.zip` | Portable Version: entpacken und `HS-Backup.exe` starten. |

> **Hinweis zu SmartScreen:** Programm und Setup sind nicht digital signiert. Windows meldet beim ersten Start daher eventuell „Der Computer wurde durch Windows geschützt“. Starten über *Weitere Informationen › Trotzdem ausführen*.

## Bedienung

1. Ordner oder Dateien ins Fenster ziehen (oder auf die Ablagefläche klicken).
2. Zielordner wählen, optional einen *Sicherungsordner im Ziel* angeben (z. B. `HSBackup` oder `PC-Büro`), in dem die Sicherung abgelegt wird – die Zeile *Beispiel* zeigt, wohin gesichert wird.
3. **Backup starten** klicken.

Der Auftrag wird beim Start gespeichert (beim ersten Mal: `%APPDATA%\HubeSoft\HS-Backup\default.bu`); beim nächsten Programmstart wird der zuletzt verwendete Auftrag wieder geladen. Protokolle liegen unter `%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle`.

### Sprache

Das Programm nutzt die Anzeigesprache von Windows (Englisch, wenn es keine der vier ist). Umstellen im Menü *Sprache*, oder für einen Start mit `/lang:de`, `/lang:en`, `/lang:es` bzw. `/lang:fr`.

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
HS-Backup-cli.exe /source <Pfad> [/source <Pfad> …] /target <Ordner> [Optionen]

/source <Pfad>        Ordner (samt Unterordnern) oder Datei; mehrfach möglich
/target <Ordner>      Zielordner (Laufwerk, Ordner oder \\Server\Freigabe)
/folder <Name>        Sicherungsordner im Ziel
/all                  alle Dateien kopieren (Standard: nur geänderte und neue)
/changed              nur geänderte und neue Dateien kopieren
/drivefolders         im Ziel je Laufwerk ein Ordner (Disk_C …)
/archivebit           Archivbit auswerten und danach zurücksetzen
/foldertime           Datum der Ordner (erstellt, geändert) aus der Quelle übernehmen (Standard)
/nofoldertime         Datum der Ordner nicht übernehmen
/errorlimit <n>       Abbruch nach mehr als n Fehlern (Standard 1000)
/retries <n>          erneute Versuche je Datei nach einem Fehler, 0–100 (Standard 1)
/parallel <n>         Dateien gleichzeitig kopieren, 1–32 (Standard 4)
/save <Datei.bu>      Auftrag als .bu-Datei speichern, ohne zu sichern
/silent               keine Fortschrittsanzeige, nur das Ergebnis
/lang:de|en|es|fr     Sprache für diesen Aufruf
/?                    Hilfe
```

Beispiele:

```bat
HS-Backup-cli.exe /source "C:\Eigene Dateien" /source C:\Mail\post.pst /target E:\ /folder PC1
HS-Backup-cli.exe Auftrag.bu /all /retries 3
HS-Backup-cli.exe /source C:\Daten /target \\nas\backup /save C:\Auftraege\nas.bu
```

Strg+C bricht sauber ab (Exitcode `2`); die Exitcodes und Protokolle sind dieselben wie bei `HS-Backup.exe`. Die deutschen Schalter früherer Versionen (`/quelle`, `/ziel`, `/alle`, `/ruhig` …) gelten weiter.

### Format der Auftragsdatei

Die Schlüssel der Auftragsdatei sind englisch und in allen Sprachen gleich:

```text
#Target = E:\
#Folder = \HSBackup\
#ChangedOnly = 1           0 = alle Dateien, 1 = nur geänderte
#DriveFolders = 0          1 = Ordner Disk_C usw. im Ziel
#ArchiveBit = 0            1 = Archivbit auswerten und zurücksetzen
#ErrorLimit = 1000
#Retries = 1               erneute Versuche je Datei nach einem Fehler (0–100)
#Parallel = 4              gleichzeitig kopierte Dateien (1–32)
#FolderTime = 1            1 = Datum der Ordner (erstellt, geändert) aus der Quelle übernehmen
C:\Users\Name\Documents\*.*
C:\Users\Name\Desktop\Wichtig.txt
```

Die Erklärungen rechts gehören nicht in die Datei. Aufträge mit den deutschen Schlüsseln früherer Versionen (auch aus HS-Backup 1.x) lassen sich unverändert öffnen; beim Speichern entstehen die englischen Schlüssel, die Versionen vor 2.5 nicht verstehen.

Weitere Hinweise stehen in der [ReadMe.de.txt](ReadMe.de.txt), die auch dem Programm beiliegt.

## Selbst bauen

Benötigt: ein aktuelles [.NET SDK](https://dotnet.microsoft.com/download) (getestet mit .NET 10) und für das Setup [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                               # Tests, Programm, ZIP und Setup → dist\
dotnet test tests\HSBackup.Tests          # nur die Tests
```

Die Version wird nur in `src\Directory.Build.props` gepflegt (gilt für `HS-Backup.exe`, `HS-Backup-cli.exe` und `HSBackup.Core.dll`). Der Ordner `legacy\vb6` enthält den Quelltext der Visual-Basic-6-Version 1.x zum Nachschlagen.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Programmdateien und Setup werden von GitHub Actions aus diesem Repository gebaut ([release.yml](.github/workflows/release.yml)) und über SignPath signiert; jede Signierung wird von Hand freigegeben.

Datenschutz: Das Programm überträgt keine Daten an andere Systeme im Netzwerk, außer der Benutzer oder die Person, die es installiert oder bedient, verlangt das ausdrücklich. (Original: „This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.“)

## Lizenz

HS-Backup steht unter der [MIT-Lizenz](LICENSE.txt) – © 1999–2026 [HubeSoft](https://hubesoft.de).

Programmseite: [hubesoft.de/projekte/hs-backup](https://hubesoft.de/projekte/hs-backup/)

Weitere Programme und Informationen: **[hubesoft.de](https://hubesoft.de)**
