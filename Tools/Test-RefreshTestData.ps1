$ErrorActionPreference = 'Stop'

$script = Join-Path (Split-Path $PSScriptRoot -Parent) 'scripts\refresh-test-data.ps1'
$root = Join-Path $env:TEMP ('KillRight-RefreshTestData-' + [guid]::NewGuid().ToString('N'))
$probeOutput = Join-Path $root 'probe-output.txt'
$script:Failed = 0
$script:Passed = 0

function Assert([bool]$Condition, [string]$What) {
    if ($Condition) {
        $script:Passed++
        Write-Host "[PASS] $What" -ForegroundColor Green
    }
    else {
        $script:Failed++
        Write-Host "[FAIL] $What" -ForegroundColor Red
    }
}

function New-File([string]$Path, [string]$Text) {
    New-Item -ItemType Directory -Path (Split-Path $Path) -Force | Out-Null
    [IO.File]::WriteAllText($Path, $Text)
}

function Get-Manifest([string]$Folder, [switch]$WithTimes) {
    $items = @(Get-ChildItem -LiteralPath $Folder -Recurse -Force | Sort-Object FullName)
    $lines = foreach ($item in $items) {
        $line = $item.FullName.Substring($Folder.Length)
        if (-not $item.PSIsContainer) { $line += '|' + (Get-FileHash -LiteralPath $item.FullName).Hash }
        if ($WithTimes) {
            $line += "|$($item.Attributes)"
            if (-not $item.PSIsContainer) { $line += "|$($item.LastWriteTimeUtc.Ticks)" }
        }
        $line
    }
    return ($lines -join "`n")
}

function New-Case([string]$Name) {
    $case = Join-Path $root $Name
    $local = Join-Path $case 'live local'
    $build = Join-Path $case 'out (test) & build\app'
    New-Item -ItemType Directory -Path $local, $build -Force | Out-Null
    New-File (Join-Path $build 'Killright.UI.exe') 'stub'
    New-File (Join-Path $build 'config\settings.json') '{ "recentWindowDays": 14 }'
    $testProfile = "$build-test-profile"
    return [pscustomobject]@{
        Local       = $local
        Live        = Join-Path $local 'KillRight'
        Build       = $build
        TestProfile = $testProfile
        TestData    = Join-Path $testProfile 'AppData\Local\KillRight'
        Launcher    = Join-Path $build 'Start-TestBuild.cmd'
    }
}

function Add-LiveData($Case) {
    New-File (Join-Path $Case.Live 'KillRight.db') 'database'
    New-File (Join-Path $Case.Live 'ui-state.json') '{}'
    New-File (Join-Path $Case.Live 'Backups\KillRight-1.db') 'backup'
    New-File (Join-Path $Case.Live 'hidden.txt') 'hidden'
    (Get-Item -LiteralPath (Join-Path $Case.Live 'hidden.txt')).Attributes = 'Hidden'
}

function Invoke-Refresh($Case, [string]$Build = $Case.Build, [string]$LocalAppData = $Case.Local) {
    $saved = $env:LOCALAPPDATA
    $env:LOCALAPPDATA = $LocalAppData
    try {
        $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $script $Build | Out-String
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = ($output -replace '\r?\n', '') }
    }
    finally {
        $env:LOCALAPPDATA = $saved
    }
}

function New-Probe {
    $source = Join-Path $root 'probe'
    New-File (Join-Path $source 'Program.cs') @'
using System;
using System.IO;
var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KillRight");
var output = Environment.GetEnvironmentVariable("KILLRIGHT_PROBE_OUTPUT")!;
File.WriteAllLines(output + ".tmp", new[]
{
    folder,
    Environment.GetEnvironmentVariable("USERPROFILE")!,
    Environment.GetEnvironmentVariable("LOCALAPPDATA")!,
    File.ReadAllText(Path.Combine(folder, "KillRight.db"))
});
File.Move(output + ".tmp", output);
'@
    New-File (Join-Path $source 'probe.csproj') '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>WinExe</OutputType><TargetFramework>net10.0-windows</TargetFramework><Nullable>enable</Nullable><AssemblyName>Killright.UI</AssemblyName></PropertyGroup></Project>'
    $out = Join-Path $source 'out'
    & dotnet build (Join-Path $source 'probe.csproj') -o $out -v quiet -nologo --disable-build-servers | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'The probe app did not build.' }
    return $out
}

try {
    $case = New-Case 'copy'
    Add-LiveData $case
    $before = Get-Manifest $case.Live -WithTimes
    $result = Invoke-Refresh $case
    Assert ($result.ExitCode -eq 0) 'first run exits 0'
    Assert ((Get-Manifest $case.TestData) -ceq (Get-Manifest $case.Live)) 'the copy matches the live folder'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged by the first run'

    New-File (Join-Path $case.TestData 'KillRight.db') 'changed by the test build'
    New-File (Join-Path $case.TestData 'stale.txt') 'stale'
    New-File (Join-Path $case.Live 'KillRight.db') 'newer database'
    Remove-Item -LiteralPath (Join-Path $case.Live 'ui-state.json')
    $before = Get-Manifest $case.Live -WithTimes
    $result = Invoke-Refresh $case
    Assert ($result.ExitCode -eq 0) 'second run exits 0'
    Assert ((Get-Manifest $case.TestData) -ceq (Get-Manifest $case.Live)) 'the second run refreshes the copy'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged by the second run'

    Assert (Test-Path -LiteralPath $case.Launcher) 'the launcher is in the build folder'
    $launcher = Get-Content -LiteralPath $case.Launcher -Raw
    Assert ($launcher.Contains('set "USERPROFILE=') -and $launcher.Contains('set "LOCALAPPDATA=')) 'the launcher sets USERPROFILE and LOCALAPPDATA'

    $probe = New-Probe
    Copy-Item -Path (Join-Path $probe '*') -Destination $case.Build -Recurse -Force
    $env:KILLRIGHT_PROBE_OUTPUT = $probeOutput
    try {
        & $case.Launcher
        $deadline = (Get-Date).AddSeconds(60)
        while (-not (Test-Path -LiteralPath $probeOutput) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 200 }
    }
    finally {
        Remove-Item Env:KILLRIGHT_PROBE_OUTPUT
    }
    $seen = @(if (Test-Path -LiteralPath $probeOutput) { Get-Content -LiteralPath $probeOutput })
    Assert ($seen.Count -eq 4 -and $seen[0] -eq $case.TestData) "a .NET process started through the launcher resolves the copy (got '$($seen[0])')"
    Assert ($seen.Count -eq 4 -and $seen[1] -eq $case.TestProfile -and $seen[2] -eq (Split-Path $case.TestData)) 'that process sees the test USERPROFILE and LOCALAPPDATA'
    Assert ($seen.Count -eq 4 -and $seen[3] -ceq 'newer database') 'that process reads the copied data'

    $case = New-Case 'no-live'
    New-File (Join-Path $case.TestData 'stale.txt') 'stale'
    $result = Invoke-Refresh $case
    Assert ($result.ExitCode -eq 0) 'a missing live folder exits 0'
    Assert ($result.Output.Contains('No live data folder')) 'a missing live folder gives a clear message'
    Assert ((Test-Path -LiteralPath $case.TestData) -and @(Get-ChildItem -LiteralPath $case.TestData -Force).Count -eq 0) 'a missing live folder gives an empty test folder under AppData\Local'
    Assert (-not (Test-Path -LiteralPath $case.Live)) 'a missing live folder is not created'
    Assert (Test-Path -LiteralPath $case.Launcher) 'a missing live folder still gets a launcher'

    $case = New-Case 'absolute-backup'
    Add-LiveData $case
    New-File (Join-Path $case.Build 'config\settings.json') '{ "backupFolder": "C:\\KillRightBackups" }'
    $before = Get-Manifest $case.Live -WithTimes
    $result = Invoke-Refresh $case
    Assert ($result.ExitCode -eq 2 -and $result.Output.Contains('BackupFolder')) 'an absolute BackupFolder is refused with a message'
    Assert (-not (Test-Path -LiteralPath $case.TestProfile) -and -not (Test-Path -LiteralPath $case.Launcher)) 'the refusal writes no copy and no launcher'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged by the refusal'
    New-File (Join-Path $case.Build 'config\settings.json') '{ "backupFolder": "Backups" }'
    Assert ((Invoke-Refresh $case).ExitCode -eq 0) 'a relative BackupFolder is accepted'

    $case = New-Case 'link'
    Add-LiveData $case
    New-Item -ItemType Directory -Path (Split-Path $case.TestData) -Force | Out-Null
    New-Item -ItemType Junction -Path $case.TestData -Target $case.Live | Out-Null
    $before = Get-Manifest $case.Live -WithTimes
    $result = Invoke-Refresh $case
    Assert ($result.ExitCode -eq 2) 'a test folder that links to another folder is refused'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder behind the link is unchanged'
    [IO.Directory]::Delete($case.TestData)

    $case = New-Case 'no-exe'
    Remove-Item -LiteralPath (Join-Path $case.Build 'Killright.UI.exe')
    $result = Invoke-Refresh $case
    Assert ($result.ExitCode -eq 2 -and -not (Test-Path -LiteralPath $case.TestProfile)) 'a folder without the app is refused'

    $case = New-Case 'overlap'
    Add-LiveData $case
    $inside = Join-Path $case.Live 'app'
    New-File (Join-Path $inside 'Killright.UI.exe') 'stub'
    $before = Get-Manifest $case.Live -WithTimes
    $result = Invoke-Refresh $case -Build $inside
    Assert ($result.ExitCode -eq 2 -and $result.Output.Contains('overlap')) 'a build folder inside the live folder is refused'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged by the overlap refusal'

    $case = New-Case 'bad-settings'
    Add-LiveData $case
    New-File (Join-Path $case.Build 'config\settings.json') '{ not json'
    $before = Get-Manifest $case.Live -WithTimes
    $result = Invoke-Refresh $case
    Assert ($result.ExitCode -eq 2 -and $result.Output.Contains('could not be read')) 'an unreadable settings.json is refused'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged by the settings refusal'

    $case = New-Case 'no-localappdata'
    Add-LiveData $case
    $before = Get-Manifest $case.Live -WithTimes
    $result = Invoke-Refresh $case -LocalAppData ''
    Assert ($result.ExitCode -eq 2 -and $result.Output.Contains('LOCALAPPDATA is not set')) 'an unset LOCALAPPDATA is refused'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged without LOCALAPPDATA'

    $case = New-Case 'locked-copy'
    Add-LiveData $case
    New-File (Join-Path $case.TestData 'KillRight.db') 'held by the test build'
    $before = Get-Manifest $case.Live -WithTimes
    $lock = [IO.File]::Open((Join-Path $case.TestData 'KillRight.db'), 'Open', 'Read', 'None')
    try {
        $result = Invoke-Refresh $case
    }
    finally {
        $lock.Dispose()
    }
    Assert ($result.ExitCode -eq 1 -and $result.Output.Contains('could not be removed')) 'a locked old test copy fails with exit 1'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged when the old copy is locked'

    $case = New-Case 'missing-data'
    Add-LiveData $case
    $before = Get-Manifest $case.Live -WithTimes
    Assert ((Invoke-Refresh $case).ExitCode -eq 0) 'the run before removing the test data exits 0'
    Remove-Item -LiteralPath $case.TestData -Recurse -Force
    $output = & $case.Launcher | Out-String
    Assert ($LASTEXITCODE -eq 1 -and $output.Contains('The test data folder is missing')) 'the launcher refuses to start without the test data folder'
    Assert ((Get-Manifest $case.Live -WithTimes) -ceq $before) 'the live folder is unchanged by the refused start'
}
finally {
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host "Result: $script:Passed passed, $script:Failed failed"
if ($script:Failed -gt 0) { exit 1 }
exit 0
