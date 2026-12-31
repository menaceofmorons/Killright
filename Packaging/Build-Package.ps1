param(
    [Alias('Version')]
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')]
    [string]$VersionOverride
)

$ErrorActionPreference = 'Stop'

$version   = '1.0.0-beta.3'
if ($VersionOverride) { $version = $VersionOverride }
$codeRoot= Split-Path $PSScriptRoot -Parent
$engineDir = Join-Path $codeRoot 'killright_engine'
$uiProject = Join-Path $codeRoot 'KillRight\Killright.UI\Killright.UI.csproj'
$out       = Join-Path $PSScriptRoot 'out'
$appDir    = Join-Path $out 'app'
$setupExe  = Join-Path $out "KillRight-v$version-Setup.exe"

$guideSource  = Join-Path $codeRoot 'Docs\User-Guide.md'
$imagesSource = Join-Path $codeRoot 'Docs\images'
if (-not (Test-Path $guideSource -PathType Leaf)) { throw "User guide missing: $guideSource" }
if (-not (Test-Path $imagesSource -PathType Container)) { throw "User guide images missing: $imagesSource" }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Path $appDir | Out-Null

Push-Location $engineDir
$ErrorActionPreference = 'Continue'
try { cargo build --release; if ($LASTEXITCODE -ne 0) { throw 'cargo build --release failed' } } finally { Pop-Location; $ErrorActionPreference = 'Stop' }
$engineTargetDir = if ($env:CARGO_TARGET_DIR) { $env:CARGO_TARGET_DIR } else { Join-Path $engineDir 'target' }
$engineDll = Join-Path $engineTargetDir 'release\killright_engine.dll'

dotnet publish $uiProject -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:SatelliteResourceLanguages=en -p:DebugType=none -p:DebugSymbols=false -p:ReleaseBuild=true -p:Version=$version -o $appDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

Copy-Item $engineDll (Join-Path $appDir 'killright_engine.dll') -Force
if ((Get-FileHash $engineDll).Hash -ne (Get-FileHash (Join-Path $appDir 'killright_engine.dll')).Hash) { throw 'engine DLL copy mismatch' }

$docsDir = Join-Path $appDir 'Docs'
New-Item -ItemType Directory -Path $docsDir | Out-Null
Copy-Item $guideSource $docsDir
Copy-Item $imagesSource (Join-Path $docsDir 'images') -Recurse
foreach ($image in [regex]::Matches((Get-Content $guideSource -Raw), '\]\((images/[^)\s]+)\)') | ForEach-Object { $_.Groups[1].Value }) {
    if (-not (Test-Path (Join-Path $docsDir $image))) { throw "Guide image missing from package: $image" }
}

if (Get-ChildItem $appDir -Recurse -Force -File -Filter 'developer.flag') { throw "developer.flag must not be packaged: found under $appDir" }

$makensis =Join-Path $env:LOCALAPPDATA 'tauri\NSIS\makensis.exe'
if (-not (Test-Path $makensis)) { throw "makensis.exe not found at $makensis" }
$numericVersion = (($version -replace '-.*$', '') + '.0')
& $makensis "/DAPP_DIR=$appDir" "/DOUT_FILE=$setupExe" "/DAPP_VERSION=$version" "/DAPP_VERSION_NUMERIC=$numericVersion" (Join-Path $PSScriptRoot 'KillRight.nsi')
if ($LASTEXITCODE -ne 0) { throw 'makensis failed' }
Write-Host "Built $setupExe ($([math]::Round((Get-Item $setupExe).Length / 1MB, 1)) MB)"
