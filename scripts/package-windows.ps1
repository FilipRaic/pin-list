# Builds PinList for Windows (with .NET inside, nothing else to install) and its installer, PinList-Setup.exe.
# The release, the CI and publish.bat all use this script. It needs Inno Setup 6, which GitHub's Windows machines have.
# Usage: scripts\package-windows.ps1 [-Out <folder>] [-WithApp]
#   -Out      where PinList-Setup.exe goes (default: release)
#   -WithApp  also puts PinList.exe and its libraries there. Then a missing Inno Setup is only a warning.
param(
    [string] $Out = "release",
    [switch] $WithApp
)
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
$version = ([xml](Get-Content (Join-Path $repo "Version.props"))).Project.PropertyGroup.Version

# ---- Inno Setup's compiler ----
$iscc = @(
    $env:ISCC
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc -and -not $WithApp) {
    throw "Inno Setup 6 was not found. Install it with: winget install JRSoftware.InnoSetup"
}

# ---- The app: one exe with .NET inside, and the native libraries of Avalonia next to it ----
$work = Join-Path ([IO.Path]::GetTempPath()) "pinlist-windows-build"
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force $Out | Out-Null
$app = if ($WithApp) { $Out } else { $work }

Write-Host "Building PinList $version for Windows..."
dotnet publish (Join-Path $repo "src\PinList\PinList.csproj") -c Release -f net11.0-windows10.0.19041.0 -r win-x64 `
    --self-contained true -p:PublishSingleFile=true -o $app
if ($LASTEXITCODE -ne 0) { throw "The build failed." }
if (-not (Test-Path (Join-Path $app "PinList.exe"))) { throw "PinList.exe was not built." }

# ---- The installer ----
if ($iscc) {
    Write-Host "Building the installer..."
    & $iscc /Qp "/DAppVersion=$version" "/DSourceDir=$app" "/O$Out" (Join-Path $PSScriptRoot "PinList.iss")
    if ($LASTEXITCODE -ne 0) { throw "The installer build failed." }
    Write-Host "Done: $(Join-Path $Out 'PinList-Setup.exe')"
}
else {
    Write-Warning "No installer was built, because Inno Setup 6 was not found (winget install JRSoftware.InnoSetup)."
}
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
exit 0
