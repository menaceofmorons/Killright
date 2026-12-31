param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$Build
)

$ErrorActionPreference = 'Stop'

$exeName = 'Killright.UI.exe'
$launcherName = 'Start-TestBuild.cmd'

function Stop-Refused([string]$Message) {
    Write-Host "REFUSED: $Message Nothing was changed." -ForegroundColor Red
    exit 2
}

function Test-IsWithin([string]$Path, [string]$Folder) {
    $full = [IO.Path]::GetFullPath($Path).TrimEnd('\') + '\'
    $root = [IO.Path]::GetFullPath($Folder).TrimEnd('\') + '\'
    return $full.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)
}

$buildPath = $Build.TrimEnd('"')
if (-not (Test-Path -LiteralPath (Join-Path $buildPath $exeName) -PathType Leaf)) {
    Stop-Refused "'$buildPath' is not a built app folder: it has no $exeName."
}
$buildPath = (Resolve-Path -LiteralPath $buildPath).ProviderPath.TrimEnd('\')

$settingsPath = Join-Path $buildPath 'config\settings.json'
if (Test-Path -LiteralPath $settingsPath) {
    try {
        $backupFolder = (Get-Content -LiteralPath $settingsPath -Raw -Encoding UTF8 | ConvertFrom-Json).backupFolder
    }
    catch {
        Stop-Refused "'$settingsPath' could not be read, so its BackupFolder cannot be checked. $($_.Exception.Message)"
    }

    if ($backupFolder -and [IO.Path]::IsPathRooted($backupFolder)) {
        Stop-Refused "'$settingsPath' sets BackupFolder to the absolute path '$backupFolder', so the test build would write its backups outside the test copy. Remove it from the build's settings and run again."
    }
}

if (-not $env:LOCALAPPDATA) {
    Stop-Refused 'LOCALAPPDATA is not set, so the live data folder cannot be found.'
}

$live = Join-Path $env:LOCALAPPDATA 'KillRight'
$testProfile = "$buildPath-test-profile"
$testAppData = Join-Path $testProfile 'AppData'
$testLocal = Join-Path $testAppData 'Local'
$testData = Join-Path $testLocal 'KillRight'

if ((Test-IsWithin $testData $live) -or (Test-IsWithin $live $testProfile) -or (Test-IsWithin $buildPath $live)) {
    Stop-Refused "The build folder '$buildPath' and the live data folder '$live' overlap."
}

foreach ($folder in @($testProfile, $testAppData, $testLocal, $testData)) {
    if ((Test-Path -LiteralPath $folder) -and (Get-Item -LiteralPath $folder -Force).LinkType) {
        Stop-Refused "'$folder' is a link to another folder. Remove the link and run again."
    }
}

if (Test-Path -LiteralPath $testData) {
    try {
        Remove-Item -LiteralPath $testData -Recurse -Force
    }
    catch {
        Write-Host "FAILED: the old test copy '$testData' could not be removed. Close the test build and run again. $($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }
}

New-Item -ItemType Directory -Path $testLocal -Force | Out-Null

if (Test-Path -LiteralPath $live -PathType Container) {
    Copy-Item -LiteralPath $live -Destination $testData -Recurse -Force
    Write-Host "Copied the live data '$live' to '$testData'."
}
else {
    New-Item -ItemType Directory -Path $testData | Out-Null
    Write-Host "No live data folder at '$live': the test build starts with an empty data folder '$testData'." -ForegroundColor Yellow
}

$launcher = Join-Path $buildPath $launcherName
Set-Content -LiteralPath $launcher -Encoding Ascii -Value @(
    '@echo off'
    'setlocal'
    'for %%I in ("%~dp0.") do set "USERPROFILE=%%~fI-test-profile"'
    'set "LOCALAPPDATA=%USERPROFILE%\AppData\Local"'
    'if not exist "%LOCALAPPDATA%\KillRight\" goto missing'
    "start `"`" /d `"%~dp0.`" `"%~dp0$exeName`" %*"
    'exit /b 0'
    ':missing'
    'echo The test data folder is missing. Run refresh-test-data.ps1 on this build folder again.'
    'exit /b 1'
)

Write-Host "Start the test build with '$launcher'."
exit 0
