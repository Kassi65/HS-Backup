HS-Backup 2.5.0
===============
HubeSoft – MIT-Lizenz – https://hubesoft.de

Sichert Ordner (samt Unterordnern) und einzelne Dateien in einen Zielordner –
z. B. auf eine externe Festplatte, einen USB-Stick oder ein Netzlaufwerk. Die
Sicherung ist eine einfache Kopie mit derselben Ordnerstruktur; gesicherte
Dateien lassen sich jederzeit mit dem Explorer zurückkopieren.

Das Besondere ist die Geschwindigkeit: HS-Backup kopiert mehrere Dateien
gleichzeitig und liest jeden Ordner nur einmal. Im Test (4.040 Dateien,
537 MB) sicherte HS-Backup mehr als doppelt so schnell wie Robocopy und
rund siebenmal so schnell wie der Windows-Explorer; auf ein Netzlaufwerk
(NAS) ein Drittel schneller als Robocopy. Alle Messwerte stehen unter
https://github.com/Kassi65/HS-Backup/blob/main/README.de.md#geschwindigkeit

Installation
------------
Voraussetzung: Windows 10 oder 11 (64 Bit).

Mit Installationsprogramm (empfohlen):
  HS-Backup_Setup.exe starten und dem Assistenten folgen.
  Administratorrechte sind nicht nötig. Danach ist HS-Backup im Startmenü
  zu finden; entfernen über Windows-Einstellungen > Apps.

Hinweis zu Windows SmartScreen:
  Programm und Installationsprogramm sind nicht digital signiert. Beim
  ersten Start kann Windows daher "Der Computer wurde durch Windows
  geschützt" bzw. "Unbekannter Herausgeber" melden. Starten über
  "Weitere Informationen" > "Trotzdem ausführen".

Ohne Installation (portabel):
  ZIP-Datei entpacken und HS-Backup.exe per Doppelklick starten.

Sprache
-------
HS-Backup gibt es auf Deutsch, Englisch, Spanisch und Französisch. Beim ersten
Start gilt die Anzeigesprache von Windows (Englisch, wenn Windows eine andere
Sprache nutzt). Im Menü "Sprache" lässt sie sich jederzeit umstellen; die
Änderung wirkt sofort. Der Parameter /lang:de, /lang:en, /lang:es oder
/lang:fr legt die Sprache nur für diesen Start fest.

Bedienung
---------
1. Ordner oder Dateien in das Fenster ziehen oder über "Ordner hinzufügen …"
   bzw. "Dateien hinzufügen …" auswählen. Ordner werden immer samt
   Unterordnern gesichert.
2. Zielordner wählen (z. B. E:\ oder \\Server\Freigabe) und optional einen
   "Sicherungsordner im Ziel" angeben (z. B. HSBackup oder PC-Büro): Die
   Sicherung wird dann in diesem Ordner innerhalb des Zielordners abgelegt.
   So können sich mehrere PCs oder Aufträge ein Ziel teilen. Die Zeile
   "Beispiel" zeigt, wohin eine Quelle gesichert wird.
3. "Backup starten" klicken.

Der Auftrag (Quellen, Ziel, Optionen) wird beim Start des Backups automatisch
gespeichert. Beim ersten Start ist das der Standardauftrag
  %APPDATA%\HubeSoft\HS-Backup\default.bu
Über das Menü "Datei" lassen sich weitere Aufträge anlegen, öffnen und
speichern. Beim nächsten Programmstart wird automatisch der zuletzt
geöffnete oder gespeicherte Auftrag wieder geladen.

Optionen
--------
Kopieren:
  nur geänderte und neue Dateien (Standard)
    Kopiert wird, wenn die Datei im Ziel fehlt, eine andere Größe hat oder
    die Quelle neuer ist. Folgeläufe sind daher schnell.
  alle Dateien
    Kopiert jedes Mal alles.
Laufwerksbuchstaben als Ordner (Disk_C):
  Legt im Ziel je Laufwerk einen Ordner an (Disk_C, Disk_D …). Sinnvoll,
  wenn Quellen von mehreren Laufwerken gesichert werden. Netzwerkpfade
  landen immer unter UNC_Server\Freigabe.
Archivbit auswerten und danach zurücksetzen:
  Kopiert zusätzlich alle Dateien, deren Archivbit gesetzt ist, und setzt
  es nach dem Kopieren zurück.
Datum der Ordner (erstellt, geändert) aus der Quelle übernehmen (Standard: ein):
  Die Ordner im Ziel erhalten dieselbe Erstell- und Änderungszeit wie die
  Ordner in der Quelle – auch bereits vorhandene Ordner früherer
  Sicherungen. Ist die Option aus, tragen die Ordner die Zeit der Sicherung.
  Hinweis: Manche Netzlaufwerke (z. B. FRITZ!Box-NAS) speichern keine
  Erstellzeit; dort wird nur das Änderungsdatum übernommen, das der
  Explorer dann auch als Erstelldatum anzeigt.
Fehlergrenze:
  Dateien, die nicht gelesen werden können (z. B. weil sie geöffnet sind),
  werden übersprungen und im Protokoll aufgeführt. Treten mehr Fehler als
  angegeben auf, bricht das Backup ab (Standard 1000).
Wiederholungen bei Fehlern:
  Lässt sich eine Datei nicht kopieren (z. B. kurz gesperrt oder Netzwerk
  kurz getrennt), wird sie nach einer Sekunde erneut versucht – so oft wie
  angegeben (0 bis 100, Standard 1). Erst wenn alle Versuche scheitern,
  zählt das als Fehler.
Gleichzeitige Kopien:
  So viele Dateien kopiert HS-Backup gleichzeitig (1 bis 32, Standard 4).
  Mehr beschleunigt SSDs und Netzlaufwerke; für klassische Festplatten
  (mit drehender Scheibe) ist 1 oft am schnellsten.

Hinweise
--------
- Im Ziel werden keine Dateien gelöscht: Was in der Quelle gelöscht wurde,
  bleibt in der Sicherung erhalten.
- Es bleiben keine halb kopierten Dateien zurück: Wird ein Lauf
  abgebrochen, entfernt HS-Backup die gerade kopierte Datei wieder. Eine
  schon vorhandene Datei im Ziel wird erst ersetzt, wenn die neue Fassung
  vollständig kopiert ist (Hilfsdatei *.hsbu-part).
- Änderungs- und Erstelldatum der Dateien bleiben erhalten; schreibgeschützte
  Dateien im Ziel werden überschrieben.
- Übersprungen werden Papierkorb, "System Volume Information", Verknüpfungen
  auf andere Ordner (Junctions) und der Zielordner selbst, falls er innerhalb
  einer Quelle liegt.
- Pfade mit mehr als 260 Zeichen werden unterstützt.
- Nach jedem Lauf zeigt die Liste je Quelle das Ergebnis. Das ausführliche
  Protokoll mit allen Fehlern öffnet "Protokoll anzeigen"; gespeichert werden
  die letzten 30 Protokolle je Auftrag unter
  %LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle
- "Datei > Verknüpfung auf dem Desktop erstellen …" legt eine Verknüpfung an,
  die den Auftrag per Doppelklick sofort ausführt.
- Menü "Darstellung": "System" (Standard) folgt der Windows-Einstellung für
  den hellen/dunklen App-Modus; alternativ fest "Hell" oder "Dunkel".
  Darstellung und Sprache werden gespeichert unter
  %APPDATA%\HubeSoft\HS-Backup\einstellungen.ini
- Bedienung per Tastatur: Alt zeigt die Tastenkürzel an; Tab wechselt zwischen
  den Feldern, Entf entfernt markierte Quellen.
- Barrierefreiheit: Die Schrift folgt der Windows-Einstellung "Textgröße"
  (mindestens 10 pt), alle Texte erfüllen den Mindestkontrast nach
  WCAG 2.1 AA, Statusmeldungen werden Screenreadern angesagt. Ein
  Windows-Kontrastdesign wird automatisch übernommen.

Kommandozeile und Aufgabenplanung
---------------------------------
  HS-Backup.exe                     öffnet den zuletzt verwendeten Auftrag
  HS-Backup.exe Auftrag.bu          öffnet den Auftrag und startet sofort
  HS-Backup.exe Auftrag.bu /auto    startet und schließt danach ohne Rückfrage
  HS-Backup.exe /?                  zeigt die Hilfe

Ein Auftrag ohne Pfadangabe wird im Ordner %APPDATA%\HubeSoft\HS-Backup und
neben HS-Backup.exe gesucht.

Exitcodes: 0 = fehlerfrei, 1 = mit Fehlern, 2 = abgebrochen,
           3 = Auftrag nicht gefunden oder ungültig, 4 = Auftrag läuft bereits.

Regelmäßiges Backup mit der Windows-Aufgabenplanung:
  Aufgabe erstellen > Aktion "Programm starten" > Programm: HS-Backup.exe,
  Argumente: "C:\Pfad\zum\Auftrag.bu" /auto

Befehlszeilenprogramm HS-Backup-cli.exe (ohne Fenster)
------------------------------------------------------
HS-Backup-cli.exe liegt neben HS-Backup.exe und sichert ohne Fenster; der
Fortschritt und das Ergebnis erscheinen in der Konsole. Quellen und Ziel
können direkt angegeben werden – eine .bu-Datei ist nicht nötig:

  HS-Backup-cli.exe Auftrag.bu [Optionen]
  HS-Backup-cli.exe /source <Pfad> [/source <Pfad> ...] /target <Ordner> [Optionen]

  /source <Pfad>       Ordner (samt Unterordnern) oder Datei; mehrfach möglich
  /target <Ordner>     Zielordner (Laufwerk, Ordner oder \\Server\Freigabe)
  /folder <Name>       Sicherungsordner im Ziel
  /all                 alle Dateien kopieren (Standard: nur geänderte und neue)
  /changed             nur geänderte und neue Dateien kopieren
  /drivefolders        im Ziel je Laufwerk ein Ordner (Disk_C ...)
  /archivebit          Archivbit auswerten und danach zurücksetzen
  /foldertime          Datum der Ordner (erstellt, geändert) aus der Quelle
                       übernehmen (Standard)
  /nofoldertime        Datum der Ordner nicht übernehmen
  /errorlimit <n>      Abbruch nach mehr als n Fehlern (Standard 1000)
  /retries <n>         erneute Versuche je Datei nach einem Fehler, 0-100
                       (Standard 1)
  /parallel <n>        Dateien gleichzeitig kopieren, 1-32 (Standard 4)
  /save <Datei.bu>     Auftrag als .bu-Datei speichern, ohne zu sichern
  /silent              keine Fortschrittsanzeige, nur das Ergebnis
  /lang:de|en|es|fr    Sprache für diesen Aufruf
  /?                   Hilfe

Mit einer .bu-Datei ergänzen bzw. überschreiben die Optionen deren Angaben.
Strg+C bricht den Lauf sauber ab. Die Exitcodes sind dieselben wie oben;
das Protokoll wird wie bei HS-Backup.exe gespeichert. Die deutschen Schalter
früherer Versionen (/quelle, /ziel, /ordner, /alle, /ruhig ...) gelten weiter.

Beispiele:
  HS-Backup-cli.exe /source "C:\Eigene Dateien" /source C:\Mail\post.pst /target E:\ /folder PC1
  HS-Backup-cli.exe Auftrag.bu /all /retries 3
  HS-Backup-cli.exe /source C:\Daten /target \\nas\backup /save C:\Auftraege\nas.bu

Aufträge aus HS-Backup 1.x (*.bu) können unverändert geöffnet werden.

Lizenz
------
HS-Backup: MIT-Lizenz, Copyright (c) 1999-2026 HubeSoft (siehe LICENSE.txt).

Webseite: https://hubesoft.de
Quelltext und Downloads: https://github.com/Kassi65/HS-Backup

Versionen
---------
2.5.0  Auftragsdateien (.bu) haben jetzt englische Schlüssel (Target, Retries
       ...). Aufträge mit den deutschen Schlüsseln lassen sich weiter öffnen;
       Versionen vor 2.5 können die neuen Schlüssel nicht lesen.
2.4.0  Zusätzlich zu Deutsch auch Englisch, Spanisch und Französisch: Fenster,
       Installation, Hilfe, Protokolle und Befehlszeile. Die Sprache folgt
       Windows und lässt sich im Menü "Sprache" umstellen. Die Befehlszeile
       hat jetzt englische Schalter (/source, /target ...); die deutschen
       gelten weiter.
2.3.2  Absturz beim Entfernen markierter Quellen aus der Liste behoben.
2.3.1  Das Datum der Ordner wird am Ende der Sicherung deutlich schneller
       übernommen: nur noch, wo es abweicht, für mehrere Ordner gleichzeitig
       und mit einem Zugriff je Ordner. Die Statuszeile zeigt dabei
       "Datum der Ordner wird übernommen ...". Auf Netzlaufwerken ohne
       Erstellzeit (z. B. FRITZ!Box-NAS) wird es nicht mehr bei jedem Lauf
       neu geschrieben.
2.3.0  Deutlich schnellere Sicherung: mehrere Dateien werden gleichzeitig
       kopiert (neue Option "Gleichzeitige Kopien", 1 bis 32, Standard 4;
       Befehlszeile /parallel), jeder Ordner wird nur einmal gelesen und
       große Dateien werden am Windows-Dateicache vorbei kopiert.
2.2.1  Die Ordner im Ziel erhalten jetzt auch das Änderungsdatum der Quelle
       (das zeigt der Explorer an). Wirkt auch auf Netzlaufwerken ohne
       Erstellzeit, z. B. FRITZ!Box-NAS.
2.2.0  Neue Option "Erstellzeit der Ordner aus der Quelle übernehmen"
       (Standard: ein).
2.1.0  Befehlszeilenprogramm HS-Backup-cli.exe: Backup ohne Fenster, Quellen
       und Ziel direkt als Parameter, Fortschritt und Ergebnis in der
       Konsole. Neue Option "Wiederholungen bei Fehlern" (0 bis 100,
       Standard 1). Beim Start wird der zuletzt verwendete Auftrag geladen.
2.0.1  Verweise auf die Webseite https://hubesoft.de (Menü "Hilfe",
       Über-Dialog, Windows-App-Liste).
2.0.0  Neuentwicklung in C# als 64-Bit-Programm: neues Design (hell, dunkel,
       Kontrastdesign), Drag & Drop, Ergebnis je Quelle, Protokolle,
       Automatikmodus mit Exitcodes, lange Pfade, barrierearm.
       Keine Lizenzdatei mehr nötig – HS-Backup ist jetzt quelloffen
       (MIT-Lizenz).
1.3    Letzte Version für Visual Basic 6 (1999–2003).
