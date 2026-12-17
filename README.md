# HS-Backup

**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md)

**The fast backup for Windows.** HS-Backup backs up folders and files **more than twice as fast as Robocopy** and **about seven times as fast as Windows Explorer** – to an external drive, a USB stick or a network drive ([measurements](#speed)). To do so, it copies several files at once, reads each folder only once and moves large files past the Windows file cache.

The backup is an ordinary copy with the same folder structure and can be copied back with Explorer at any time. Follow-up runs copy only what is new or has changed.

<p>
  <img src="docs/screenshot-en-hell.png" alt="HS-Backup in light appearance after a backup run" width="49%">
  <img src="docs/screenshot-en-dunkel.png" alt="HS-Backup in dark appearance after a backup run" width="49%">
</p>

## Features

- Sources by drag and drop or file dialog: whole folders including subfolders, or individual files
- Copy only changed and new files (default) or always all files
- Optionally one folder per drive (`Disk_C` …) and evaluation of the archive bit
- Folder dates (created and modified) are taken over from the source (can be switched off)
- Copies several files at once (default 4, adjustable 1–32) using the fast Windows copy function `CopyFile2`
- Adjustable retries after errors (e.g. briefly locked files or network dropouts)
- No half-copied files after cancelling; time stamps are preserved; long paths (> 260 characters)
- Result per source in the list, a detailed log for every run
- Several backup jobs (`*.bu`), a desktop shortcut per job
- Automatic mode with exit codes for the Windows Task Scheduler
- Command-line program `HS-Backup-cli.exe`: backup without a window, sources and target as parameters, progress in the console
- English, German, Spanish and French – follows the Windows language, can be changed at any time (window, installer, logs, command line)
- Light and dark appearance (follows Windows by default), Windows contrast themes
- Accessible: minimum contrast according to WCAG 2.1 AA, font follows the Windows text size, fully keyboard operable, status messages for screen readers
- 64-bit program, no runtime installation required

## Speed

We measured backing up **4,040 files with 537 MB in total** (4,000 small files of 1–64 KB in 220 folders and 40 files of 10 MB each) – once into an empty target (*copy*) and then a second time without changes (*check*: compare only, copy nothing). After every run we verified that all files were completely present in the target.

| Program | Copy local | Check local | Copy NAS | Check NAS |
|---|---:|---:|---:|---:|
| **HS-Backup** (default: 4 at once) | **4.2 s** | 0.31 s | **109 s** | 2.0 s |
| **HS-Backup** (8 at once) | **4.1 s** | 0.30 s | **96 s** | 3.7 s |
| Robocopy | 9.0 s | 0.18 s | 144 s | 1.3 s |
| Robocopy `/MT:8` (8 threads) | 4.7 s | 0.08 s | 82 s ⚠️ incomplete | – |
| Windows Explorer | 31.0 s | 30.0 s¹ | aborted² | – |

- **Local:** from an NVMe SSD to a second SSD (SATA) in the same PC on Windows 11, median of three runs. **NAS:** over the home network to a FRITZ!Box NAS (Samba), one run each.
- Robocopy ran with the options matching the behaviour of HS-Backup: `/E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /XJ /FFT`.
- ⚠️ Robocopy `/MT:8` reported errors (exit code 9) on the NAS in two measurements and had **not copied all files**; only another run fetched them. HS-Backup copied completely in every run.
- ¹ Explorer cannot copy "changes only" and replaces all files on the second run.
- ² The Explorer (shell) copy to the NAS aborted with "An unexpected network error occurred".

**Result:** when copying, HS-Backup is locally more than twice as fast as Robocopy with default settings, slightly faster than Robocopy with 8 threads and about seven times as fast as Explorer. To the NAS, HS-Backup is one third faster than Robocopy – and, unlike Robocopy `/MT:8`, complete. When only checking unchanged data, all programs except Explorer finish within a fraction of a second to a few seconds.

**Tip:** the setting *Simultaneous copies* (default 4) can be raised for SSDs and network drives; for classic hard disks with spinning platters 1 is often fastest.

## Download and installation

Requirement: Windows 10 or 11 (64-bit). The required .NET Framework 4.8 is included in Windows.

[**Releases**](https://github.com/Kassi65/HS-Backup/releases/latest) contain:

| File | Description |
|---|---|
| `HS-Backup_Setup.exe` | Installer (recommended), in English, German, Spanish and French. Installs for the current user without administrator rights, optionally (with admin rights) for all users; Start menu entry, uninstall via *Settings › Apps*. |
| `HS-Backup.zip` | Portable version: unzip and run `HS-Backup.exe`. |

> **SmartScreen note:** program and setup are not digitally signed. On first start Windows may therefore report "Windows protected your PC". Start it via *More info › Run anyway*.

## Usage

1. Drag folders or files into the window (or click the drop area).
2. Choose the target folder, optionally enter a *Backup folder in target* (e.g. `HSBackup` or `Office-PC`) in which the backup is stored – the *Example* line shows where it goes.
3. Click **Start backup**.

The job is saved on start (the first time: `%APPDATA%\HubeSoft\HS-Backup\default.bu`); on the next program start the job used last is loaded again. Logs are stored in `%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle`.

### Language

The program uses the Windows display language (English if it is not one of the four). Change it in the *Language* menu, or for one start with `/lang:de`, `/lang:en`, `/lang:es` or `/lang:fr`.

### Command line and Task Scheduler

```text
HS-Backup.exe                    opens the job used last
HS-Backup.exe job.bu             opens the job and starts immediately
HS-Backup.exe job.bu /auto       starts and then closes without asking
HS-Backup.exe /?                 shows the help
```

Exit codes: `0` no errors, `1` with errors, `2` cancelled, `3` job not found or invalid, `4` job is already running.

### Command-line program without window

`HS-Backup-cli.exe` is located next to `HS-Backup.exe`, backs up without a window and shows progress and result in the console. Sources and target can be given directly – a `.bu` file is not required. With a `.bu` file the options complement or override its settings.

```text
HS-Backup-cli.exe job.bu [options]
HS-Backup-cli.exe /source <path> [/source <path> …] /target <folder> [options]

/source <path>        folder (including subfolders) or file; can be repeated
/target <folder>      target folder (drive, folder or \\Server\Share)
/folder <name>        backup folder in the target
/all                  copy all files (default: only changed and new ones)
/changed              copy only changed and new files
/drivefolders         one folder per drive in the target (Disk_C …)
/archivebit           use the archive bit and reset it afterwards
/foldertime           keep folder dates (created, modified) from the source (default)
/nofoldertime         do not keep folder dates
/errorlimit <n>       cancel after more than n errors (default 1000)
/retries <n>          retries per file after an error, 0–100 (default 1)
/parallel <n>         files copied at the same time, 1–32 (default 4)
/save <file.bu>       save the job as a .bu file without backing up
/silent               no progress display, only the result
/lang:de|en|es|fr     language for this call
/?                    help
```

Examples:

```bat
HS-Backup-cli.exe /source "C:\My Files" /source C:\Mail\post.pst /target E:\ /folder PC1
HS-Backup-cli.exe job.bu /all /retries 3
HS-Backup-cli.exe /source C:\Data /target \\nas\backup /save C:\Jobs\nas.bu
```

Ctrl+C cancels cleanly (exit code `2`); exit codes and logs are the same as for `HS-Backup.exe`. The German switches of earlier versions (`/quelle`, `/ziel`, `/alle`, `/ruhig` …) still work.

### Job file format

The keys in the job file are English and the same in every language:

```text
#Target = E:\              target folder
#Folder = \HSBackup\       backup folder in the target
#ChangedOnly = 1           0 = all files, 1 = only changed ones
#DriveFolders = 0          1 = folders Disk_C etc. in the target
#ArchiveBit = 0            1 = use and reset the archive bit
#ErrorLimit = 1000         error limit
#Retries = 1               retries per file after an error (0–100)
#Parallel = 4              files copied at the same time (1–32)
#FolderTime = 1            1 = keep folder dates (created, modified) from the source
C:\Users\Name\Documents\*.*
C:\Users\Name\Desktop\Important.txt
```

The descriptions on the right are explanations only and do not belong in the file. Jobs with the German keys of earlier versions (including HS-Backup 1.x) can be opened unchanged; saving writes the English keys, which versions before 2.5 do not understand.

Further notes are in [ReadMe.txt](ReadMe.txt), which is also included with the program.

## Building from source

Required: a current [.NET SDK](https://dotnet.microsoft.com/download) (tested with .NET 10) and, for the setup, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                               # tests, program, ZIP and setup → dist\
dotnet test tests\HSBackup.Tests          # tests only
```

The version is maintained only in `src\Directory.Build.props` (for `HS-Backup.exe`, `HS-Backup-cli.exe` and `HSBackup.Core.dll`). The folder `legacy\vb6` contains the source code of the Visual Basic 6 version 1.x for reference.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Program files and setup are built from this repository by GitHub Actions ([release.yml](.github/workflows/release.yml)) and signed through SignPath; every signing request is approved manually.

Privacy policy: This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

## License

HS-Backup is released under the [MIT License](LICENSE.txt) – © 1999–2026 [HubeSoft](https://hubesoft.de).

Program page: [hubesoft.de/projekte/hs-backup](https://hubesoft.de/projekte/hs-backup/)

More programs and information: **[hubesoft.de](https://hubesoft.de)**
