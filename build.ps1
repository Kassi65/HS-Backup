#Requires -Version 5.1
<#
  Baut HS-Backup.exe (64 Bit) und erstellt die Weitergabe-Pakete:
    dist\HS-Backup\             (exe, LICENSE.txt, ReadMe.txt)
    dist\HS-Backup.zip          (portable Version)
    dist\HS-Backup_Setup.exe    (Installationsprogramm, benötigt Inno Setup 6)
  Die Dateinamen enthalten bewusst keine Versionsnummer; ein neuer Build ersetzt den alten.
  Programmname (<AssemblyName>) und Version (<Version>) werden ausschließlich in
  src\HSBackup\HSBackup.csproj gepflegt.
  Voraussetzung zum Bauen: .NET SDK (zum Ausführen der exe nicht nötig), Internet beim ersten Lauf.
  -OhneTests überspringt die automatischen Tests.
#>
param([switch]$OhneTests)
$ErrorActionPreference = 'Stop'
$root    = $PSScriptRoot
$projekt = Join-Path $root 'src\HSBackup\HSBackup.csproj'

$gruppen = ([xml](Get-Content -LiteralPath $projekt -Raw -Encoding UTF8)).Project.PropertyGroup
$version = $gruppen.Version      | Where-Object { $_ } | Select-Object -First 1
$prog    = $gruppen.AssemblyName | Where-Object { $_ } | Select-Object -First 1
if (-not $version -or -not $prog) { throw "<Version> oder <AssemblyName> fehlt in $projekt." }

# ReadMe muss zur Version passen (Kopfzeile und Versionsliste)
$readme = Get-Content -LiteralPath (Join-Path $root 'ReadMe.txt') -Raw -Encoding UTF8
$v = [regex]::Escape($version)
if ($readme -notmatch "(?m)^$([regex]::Escape($prog)) $v\s*$" -or $readme -notmatch "(?m)^$v\s") {
    throw "ReadMe.txt nennt '$prog $version' nicht in Kopfzeile und Versionsliste – bitte nachtragen."
}

if (-not $OhneTests) {
    Write-Host 'Führe Tests aus …'
    & dotnet test (Join-Path $root 'tests\HSBackup.Tests') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Tests fehlgeschlagen (Exitcode $LASTEXITCODE)." }
}

$dist  = Join-Path $root 'dist'
$paket = Join-Path $dist $prog
if (Test-Path -LiteralPath $paket) { Remove-Item -LiteralPath $paket -Recurse -Force }

Write-Host "Baue $prog $version …"
& dotnet build $projekt -c Release -o $paket --nologo -v minimal
if ($LASTEXITCODE -ne 0) { throw "dotnet build fehlgeschlagen (Exitcode $LASTEXITCODE)." }

# Nur weitergeben, was zum Ausführen nötig ist
Get-ChildItem -LiteralPath $paket -File |
    Where-Object { $_.Extension -in '.pdb', '.config' -and $_.Name -ne "$prog.exe.config" } |
    Remove-Item -Force

$zip = "$paket.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path $paket -DestinationPath $zip

# Installationsprogramm mit Inno Setup 6 (https://jrsoftware.org/isinfo.php)
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
          "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
          "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 nicht gefunden (ISCC.exe). Installieren: winget install JRSoftware.InnoSetup --scope user' }

$setup = Join-Path $dist "${prog}_Setup.exe"
if (Test-Path -LiteralPath $setup) { Remove-Item -LiteralPath $setup -Force }
Write-Host "Erstelle Installationsprogramm …"
& $iscc /Q "/DAppVersion=$version" "/DSourceDir=$paket" "/DOutputDir=$dist" (Join-Path $root 'installer\HS-Backup.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup fehlgeschlagen (Exitcode $LASTEXITCODE)." }

Write-Host "Fertig: $paket"
Write-Host "        $zip"
Write-Host "        $setup"
