#Requires -Version 5.1
<#
  Baut HS-Backup.exe und HS-Backup-cli.exe (64 Bit) und erstellt die Weitergabe-Pakete:
    dist\HS-Backup\             (beide exe, HSBackup.Core.dll, LICENSE.txt, ReadMe*.txt)
    dist\HS-Backup.zip          (portable Version)
    dist\HS-Backup_Setup.exe    (Installationsprogramm, benötigt Inno Setup 6)
  Die Dateinamen enthalten bewusst keine Versionsnummer; ein neuer Build ersetzt den alten.
  Programmname (<AssemblyName>) steht in src\HSBackup\HSBackup.csproj, die Version (<Version>)
  ausschließlich in src\Directory.Build.props (gilt für Oberfläche, Befehlszeile und Core).
  Voraussetzung zum Bauen: .NET SDK (zum Ausführen der exe nicht nötig), Internet beim ersten Lauf.
  -OhneTests überspringt die automatischen Tests, -OhneSetup das Installationsprogramm.
#>
param([switch]$OhneTests, [switch]$OhneSetup)
$ErrorActionPreference = 'Stop'
$root    = $PSScriptRoot
$projekt = Join-Path $root 'src\HSBackup\HSBackup.csproj'
$cli     = Join-Path $root 'src\HSBackup.Cli\HSBackup.Cli.csproj'
$props   = Join-Path $root 'src\Directory.Build.props'

$version = ([xml](Get-Content -LiteralPath $props -Raw -Encoding UTF8)).Project.PropertyGroup.Version |
           Where-Object { $_ } | Select-Object -First 1
$prog    = ([xml](Get-Content -LiteralPath $projekt -Raw -Encoding UTF8)).Project.PropertyGroup.AssemblyName |
           Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw "<Version> fehlt in $props." }
if (-not $prog)    { throw "<AssemblyName> fehlt in $projekt." }

# Alle vier ReadMe-Dateien müssen zur Version passen (Kopfzeile und Versionsliste)
$v = [regex]::Escape($version)
foreach ($datei in 'ReadMe.txt', 'ReadMe.de.txt', 'ReadMe.es.txt', 'ReadMe.fr.txt') {
    $readme = Get-Content -LiteralPath (Join-Path $root $datei) -Raw -Encoding UTF8
    if ($readme -notmatch "(?m)^$([regex]::Escape($prog)) $v\s*$" -or $readme -notmatch "(?m)^$v\s") {
        throw "$datei nennt '$prog $version' nicht in Kopfzeile und Versionsliste – bitte nachtragen."
    }
}

# Texte: alle Schlüssel in allen vier Sprachen, gleiche Platzhalter
& (Join-Path $root 'tools\Pruefe-Sprachen.ps1')

if (-not $OhneTests) {
    Write-Host 'Führe Tests aus …'
    & dotnet test (Join-Path $root 'tests\HSBackup.Tests') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Tests fehlgeschlagen (Exitcode $LASTEXITCODE)." }
}

$dist  = Join-Path $root 'dist'
$paket = Join-Path $dist $prog
if (Test-Path -LiteralPath $paket) { Remove-Item -LiteralPath $paket -Recurse -Force }

Write-Host "Baue $prog $version …"
foreach ($p in $projekt, $cli) {
    & dotnet build $p -c Release -o $paket --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet build fehlgeschlagen für $p (Exitcode $LASTEXITCODE)." }
}

# Nur weitergeben, was zum Ausführen nötig ist (die .exe.config beider Programme bleibt)
Get-ChildItem -LiteralPath $paket -File |
    Where-Object { $_.Extension -in '.pdb', '.config' -and $_.Name -notlike '*.exe.config' } |
    Remove-Item -Force

$zip = "$paket.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path $paket -DestinationPath $zip

if ($OhneSetup) { Write-Host "Fertig: $paket`n        $zip"; return }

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
