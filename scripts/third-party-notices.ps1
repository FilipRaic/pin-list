# Writes THIRD-PARTY-NOTICES.txt: the licenses of everything that ships inside the PinList apps. The file is built into
# PinList (Settings, Help, Licenses), because those licenses ask for their text to come with the app.
# Run it after adding or removing a package, and now and then after updates: scripts\third-party-notices.ps1
# It reads the packages of the last build, so build the Android app and the Windows package first (see the README).
# It also needs the internet, for the few licenses that aren't in the packages.
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$out = Join-Path $repo "THIRD-PARTY-NOTICES.txt"
$text = New-Object Text.StringBuilder

# ---- The packages of both apps, as name -> folder ----
$packages = @{}
foreach ($project in "PinList", "PinList.Android") {
    $assetsFile = Join-Path $repo "src\$project\obj\project.assets.json"
    if (-not (Test-Path $assetsFile)) { throw "$assetsFile is missing. Build the project first." }
    $assets = Get-Content $assetsFile -Raw -Encoding UTF8 | ConvertFrom-Json
    $root = @($assets.packageFolders.PSObject.Properties.Name)[0]
    foreach ($library in $assets.libraries.PSObject.Properties) {
        if ($library.Value.type -ne "package") { continue }
        $name = $library.Name.Split("/")[0]
        $packages[$name] = Join-Path $root $library.Value.path
    }
}

function Get-PackageFile([string] $package, [string] $file) {
    if (-not $packages.ContainsKey($package)) { throw "The package $package isn't used any more. Update this script." }
    [IO.File]::ReadAllText((Join-Path $packages[$package] $file))
}

function Get-WebFile([string] $url) {
    $client = New-Object Net.WebClient
    $client.Encoding = [Text.Encoding]::UTF8
    $client.DownloadString($url)
}

function Add-Section([string] $title, [string] $about, [string] $license) {
    $line = "=" * 80
    $body = $license.TrimStart([char]0xFEFF).Replace("`r`n", "`n").Trim()
    [void] $text.Append("$line`n$title`n$about`n$line`n`n$body`n`n")
}

# Google's libraries carry the licenses of what's inside them: third_party_licenses.txt has the texts one after the
# other, third_party_licenses.json says where each one is. The same text is in many of them, so each comes once.
function Get-PlayServicesNotices {
    Add-Type -AssemblyName System.IO.Compression.FileSystem, System.Web.Extensions
    $json = New-Object Web.Script.Serialization.JavaScriptSerializer # ConvertFrom-Json refuses "Kotlin" next to "kotlin"
    $libraries = Get-ChildItem (Join-Path $env:LOCALAPPDATA "XamarinBuildDownloadCache\playservices*") -Recurse -Filter "*.aar"
    if (-not $libraries) { throw "Google's libraries aren't on this computer yet. Build the Android app first." }
    $names = [ordered] @{}
    foreach ($library in $libraries | Sort-Object Name) {
        $zip = [IO.Compression.ZipFile]::OpenRead($library.FullName)
        try {
            $parts = @{}
            foreach ($file in "third_party_licenses.json", "third_party_licenses.txt") {
                $copy = New-Object IO.MemoryStream
                $stream = $zip.GetEntry($file).Open()
                $stream.CopyTo($copy)
                $stream.Dispose()
                $parts[$file] = $copy.ToArray()
            }
        }
        finally { $zip.Dispose() }
        $index = $json.DeserializeObject([Text.Encoding]::UTF8.GetString($parts["third_party_licenses.json"]))
        foreach ($entry in $index.GetEnumerator()) {
            $license = [Text.Encoding]::UTF8.GetString($parts["third_party_licenses.txt"], $entry.Value["start"], $entry.Value["length"]).Trim()
            if (-not $names.Contains($license)) { $names[$license] = @() }
            if ($names[$license] -notcontains $entry.Key) { $names[$license] += $entry.Key }
        }
    }
    ($names.GetEnumerator() | ForEach-Object { "$(($_.Value | Sort-Object) -join ', ')`n$('-' * 80)`n`n$($_.Key)" }) -join "`n`n`n"
}

# ---- The sections ----
$avaloniaVersion = Split-Path $packages["Avalonia"] -Leaf
$runtime = Get-ChildItem (Join-Path $root "microsoft.netcore.app.runtime.win-x64") -Directory |
    Sort-Object { [version] ($_.Name -replace "-.*$", "") } | Select-Object -Last 1
$github = "https://raw.githubusercontent.com"
$android = ($packages.Keys | Where-Object { $_ -match "^Xamarin\." -and $_ -notmatch "GooglePlayServices|Build\.Download" } |
    ForEach-Object { $_ -replace "^Xamarin\.", "" } | Sort-Object) -join ", "

[void] $text.Append("PinList is open source under the MIT license (https://github.com/FilipRaic/pin-list).`n`n")
[void] $text.Append("It contains the software and the font listed below. Thank you to everyone who made them.`n`n")

Add-Section "Avalonia" "The user interface. https://avaloniaui.net" `
    (Get-WebFile "$github/AvaloniaUI/Avalonia/$avaloniaVersion/licence.md")
Add-Section "Inter" "The font of the apps. https://rsms.me/inter" `
    ([IO.File]::ReadAllText((Join-Path $repo "docs\fonts\OFL-Inter.txt")))
Add-Section "Fluent UI System Icons" "The icons. https://github.com/microsoft/fluentui-system-icons" `
    (Get-WebFile "$github/microsoft/fluentui-system-icons/main/LICENSE")
Add-Section "SkiaSharp and HarfBuzzSharp" "Drawing and text. https://github.com/mono/SkiaSharp" `
    (Get-PackageFile "SkiaSharp" "LICENSE.txt")
Add-Section "ANGLE" "Drawing on Windows. https://chromium.googlesource.com/angle/angle" `
    (Get-PackageFile "Avalonia.Angle.Windows.Natives" "LICENSE")
Add-Section "MicroCom" "Part of Avalonia. https://github.com/kekekeks/MicroCom" `
    (Get-WebFile "$github/kekekeks/MicroCom/master/LICENSE")
Add-Section "Tmds.DBus" "Part of Avalonia. https://github.com/tmds/Tmds.DBus" `
    (Get-WebFile "$github/tmds/Tmds.DBus/main/COPYING")
Add-Section ".NET" "The runtime in every app, with Windows Forms on Windows. https://dot.net" `
    ([IO.File]::ReadAllText((Join-Path $runtime.FullName "LICENSE.TXT")))
Add-Section "Google Play services" "Google sign-in, Android only. https://developers.google.com/android" `
    ("Copyright Google LLC. Used under the Android Software Development Kit License Agreement,`n" +
     "https://developer.android.com/studio/terms.html`n`nThe .NET bindings:`n`n" +
     (Get-PackageFile "Xamarin.GooglePlayServices.Auth" "LICENSE.md"))
Add-Section "AndroidX, Kotlin and other Android libraries" "Android only: $android" `
    ("Copyright The Android Open Source Project, JetBrains s.r.o., The JSpecify Authors and contributors.`n`n" +
     "The .NET bindings:`n`n" + (Get-PackageFile "Xamarin.AndroidX.Work.Runtime" "LICENSE.md") + "`n`n" +
     (Get-PackageFile "Xamarin.AndroidX.Work.Runtime" "THIRD-PARTY-NOTICES.txt"))
Add-Section "Third-party software in Avalonia" "https://github.com/AvaloniaUI/Avalonia/blob/master/NOTICE.md" `
    (Get-WebFile "$github/AvaloniaUI/Avalonia/$avaloniaVersion/NOTICE.md")
Add-Section "Third-party software in SkiaSharp and HarfBuzzSharp" "With Skia and HarfBuzz themselves" `
    (Get-PackageFile "SkiaSharp.NativeAssets.Win32" "THIRD-PARTY-NOTICES.txt")
Add-Section "Third-party software in Google Play services" "Android only" (Get-PlayServicesNotices)
Add-Section "Third-party software in .NET" "https://github.com/dotnet/runtime" `
    ([IO.File]::ReadAllText((Join-Path $runtime.FullName "THIRD-PARTY-NOTICES.TXT")))

$clean = ($text.ToString().TrimEnd() -split "`n" | ForEach-Object { $_.TrimEnd() }) -join "`r`n"
[IO.File]::WriteAllText($out, $clean + "`r`n", (New-Object Text.UTF8Encoding $false))
Write-Host "Wrote $out ($([math]::Round((Get-Item $out).Length / 1KB)) KB, .NET $($runtime.Name), Avalonia $avaloniaVersion)"
