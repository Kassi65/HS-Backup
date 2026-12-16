HS-Backup 2.5.0
===============
HubeSoft – MIT License – https://hubesoft.de

Backs up folders (including subfolders) and individual files to a target folder –
for example on an external drive, a USB stick or a network drive. The backup is
a plain copy with the same folder structure; you can copy your files back with
Windows Explorer at any time.

What makes it special is its speed: HS-Backup copies several files at once and
reads each folder only once. In a test (4,040 files, 537 MB) HS-Backup backed up
more than twice as fast as Robocopy and about seven times as fast as Windows
Explorer; to a network drive (NAS) it was one third faster than Robocopy. All
measurements are listed at
https://github.com/Kassi65/HS-Backup#speed

Installation
------------
Requirement: Windows 10 or 11 (64-bit).

With the installer (recommended):
  Run HS-Backup_Setup.exe and follow the wizard. No administrator rights are
  needed. HS-Backup then appears in the Start menu; remove it via Windows
  Settings > Apps.

Note on Windows SmartScreen:
  Program and installer are not digitally signed. On first start Windows may
  therefore report "Windows protected your PC" or "Unknown publisher". Start it
  via "More info" > "Run anyway".

Without installation (portable):
  Unzip the ZIP file and double-click HS-Backup.exe.

Language
--------
HS-Backup is available in English, German, Spanish and French. On first start it
uses the Windows display language (English if Windows uses another language).
You can change it at any time in the "Language" menu; the change takes effect
immediately. The parameter /lang:de, /lang:en, /lang:es or /lang:fr sets the
language for one start only.

Usage
-----
1. Drag folders or files into the window, or choose them with "Add folder …" or
   "Add files …". Folders are always backed up including their subfolders.
2. Choose the target folder (e.g. E:\ or \\Server\Share) and optionally enter a
   "Backup folder in target" (e.g. HSBackup or Office-PC): the backup is then
   stored in this folder inside the target folder. This way several PCs or jobs
   can share one target. The "Example" line shows where a source will be copied.
3. Click "Start backup".

The job (sources, target, options) is saved automatically when the backup
starts. On first start this is the default job
  %APPDATA%\HubeSoft\HS-Backup\default.bu
The "File" menu lets you create, open and save further jobs. On the next start
the job you opened or saved last is loaded again.

Options
-------
Copy:
  only changed and new files (default)
    A file is copied if it is missing in the target, has a different size or
    the source is newer. Follow-up runs are therefore fast.
  all files
    Copies everything every time.
Drive letters as folders (Disk_C):
  Creates one folder per drive in the target (Disk_C, Disk_D …). Useful when
  sources from several drives are backed up. Network paths are always stored
  under UNC_Server\Share.
Use archive bit and reset it afterwards:
  Additionally copies all files whose archive bit is set and resets it after
  copying.
Keep folder dates (created, modified) from the source (default: on):
  Folders in the target get the same creation and modification time as the
  folders in the source – including folders left from earlier backups. If the
  option is off, the folders carry the time of the backup.
  Note: some network drives (e.g. FRITZ!Box NAS) do not store a creation time;
  there only the modification date is applied, which Explorer then also shows
  as the creation date.
Error limit:
  Files that cannot be read (e.g. because they are open) are skipped and listed
  in the log. If more errors than specified occur, the backup is cancelled
  (default 1000).
Retries after errors:
  If a file cannot be copied (e.g. briefly locked or the network briefly
  disconnected), it is tried again after one second – as often as specified
  (0 to 100, default 1). Only if all attempts fail does it count as an error.
Simultaneous copies:
  The number of files HS-Backup copies at the same time (1 to 32, default 4).
  More speeds up SSDs and network drives; for classic hard disks (with spinning
  platters) 1 is often fastest.

Notes
-----
- No files are deleted in the target: what was deleted in the source remains in
  the backup.
- No half-copied files are left behind: if a run is cancelled, HS-Backup removes
  the file it was just copying. An existing file in the target is replaced only
  once the new version has been copied completely (temporary file *.hsbu-part).
- Modification and creation dates of files are preserved; read-only files in the
  target are overwritten.
- The Recycle Bin, "System Volume Information", links to other folders
  (junctions) and the target folder itself (if it lies inside a source) are
  skipped.
- Paths longer than 260 characters are supported.
- After each run the list shows the result for every source. "Show log" opens
  the detailed log with all errors; the last 30 logs per job are kept in
  %LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle
- "File > Create desktop shortcut …" creates a shortcut that runs the job
  immediately on double-click.
- "Appearance" menu: "System" (default) follows the Windows setting for light or
  dark app mode; alternatively always "Light" or "Dark". Appearance and language
  are saved in
  %APPDATA%\HubeSoft\HS-Backup\einstellungen.ini
- Keyboard: Alt shows the access keys; Tab moves between the fields, Del removes
  selected sources.
- Accessibility: the font follows the Windows "Text size" setting (at least
  10 pt), all texts meet the WCAG 2.1 AA minimum contrast, status messages are
  announced to screen readers. A Windows contrast theme is applied
  automatically.

Command line and Task Scheduler
-------------------------------
  HS-Backup.exe                    opens the job used last
  HS-Backup.exe job.bu             opens the job and starts immediately
  HS-Backup.exe job.bu /auto       starts and then closes without asking
  HS-Backup.exe /?                 shows the help

A job given without a path is searched for in %APPDATA%\HubeSoft\HS-Backup and
next to HS-Backup.exe.

Exit codes: 0 = no errors, 1 = with errors, 2 = cancelled,
            3 = job not found or invalid, 4 = job is already running.

Regular backups with the Windows Task Scheduler:
  Create task > action "Start a program" > program: HS-Backup.exe,
  arguments: "C:\Path\to\job.bu" /auto

Command-line program HS-Backup-cli.exe (without window)
-------------------------------------------------------
HS-Backup-cli.exe is located next to HS-Backup.exe and backs up without a
window; progress and result appear in the console. Sources and target can be
given directly – a .bu file is not required:

  HS-Backup-cli.exe job.bu [options]
  HS-Backup-cli.exe /source <path> [/source <path> ...] /target <folder> [options]

  /source <path>       folder (including subfolders) or file; can be repeated
  /target <folder>     target folder (drive, folder or \\Server\Share)
  /folder <name>       backup folder in the target
  /all                 copy all files (default: only changed and new ones)
  /changed             copy only changed and new files
  /drivefolders        one folder per drive in the target (Disk_C ...)
  /archivebit          use the archive bit and reset it afterwards
  /foldertime          keep folder dates (created, modified) from the source
                       (default)
  /nofoldertime        do not keep folder dates
  /errorlimit <n>      cancel after more than n errors (default 1000)
  /retries <n>         retries per file after an error, 0-100 (default 1)
  /parallel <n>        files copied at the same time, 1-32 (default 4)
  /save <file.bu>      save the job as a .bu file without backing up
  /silent              no progress display, only the result
  /lang:de|en|es|fr    language for this call
  /?                   help

With a .bu file the options complement or override its settings. Ctrl+C cancels
the run cleanly. The exit codes are the same as above; the log is saved as for
HS-Backup.exe. The German switches of earlier versions (/quelle, /ziel, /ordner,
/alle, /ruhig ...) still work.

Examples:
  HS-Backup-cli.exe /source "C:\My Files" /source C:\Mail\post.pst /target E:\ /folder PC1
  HS-Backup-cli.exe job.bu /all /retries 3
  HS-Backup-cli.exe /source C:\Data /target \\nas\backup /save C:\Jobs\nas.bu

Jobs from HS-Backup 1.x (*.bu) can be opened unchanged.

License
-------
HS-Backup: MIT License, Copyright (c) 1999-2026 HubeSoft (see LICENSE.txt).

Website: https://hubesoft.de
Source code and downloads: https://github.com/Kassi65/HS-Backup

Versions
--------
2.5.0  Job files (.bu) now use English keys (Target, Retries ...). Jobs with the
       German keys can still be opened; versions before 2.5 cannot read the
       new keys.
2.4.0  English, Spanish and French in addition to German: window, installer,
       help, logs and command line. The language follows Windows and can be
       changed in the "Language" menu. The command line now has English
       switches (/source, /target ...); the German ones still work.
2.3.2  Fixed a crash when removing selected sources from the list.
2.3.1  Folder dates are applied much faster at the end of a backup: only where
       they differ, for several folders at once and with one access per folder.
       The status line shows "Applying folder dates ...". On network drives
       without creation time (e.g. FRITZ!Box NAS) they are no longer rewritten
       on every run.
2.3.0  Much faster backups: several files are copied at the same time (new
       option "Simultaneous copies", 1 to 32, default 4; command line
       /parallel), each folder is read only once and large files are copied
       bypassing the Windows file cache.
2.2.1  Folders in the target now also get the modification date of the source
       (which is what Explorer shows). Also works on network drives without
       creation time, e.g. FRITZ!Box NAS.
2.2.0  New option to keep the creation time of folders from the source
       (default: on).
2.1.0  Command-line program HS-Backup-cli.exe: backup without window, sources
       and target as parameters, progress and result in the console. New option
       "Retries after errors" (0 to 100, default 1). The job used last is loaded
       on start.
2.0.1  References to the website https://hubesoft.de ("Help" menu, About
       dialog, Windows app list).
2.0.0  Rewritten in C# as a 64-bit program: new design (light, dark, contrast
       theme), drag and drop, result per source, logs, automatic mode with exit
       codes, long paths, accessible. No license file needed any more –
       HS-Backup is now open source (MIT License).
1.3    Last version for Visual Basic 6 (1999–2003).
