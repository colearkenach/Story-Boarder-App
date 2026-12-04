# Builds the Microsoft Store package (.msix) of the Windows app.
#
#   powershell -ExecutionPolicy Bypass -File build-store.ps1              # to upload in Partner Center
#   powershell -ExecutionPolicy Bypass -File build-store.ps1 -LocalTest   # to try it on this PC first
#
# Store packages aren't signed here: Microsoft signs them when the Store publishes them, which is what makes Windows
# trust the app (no SmartScreen warning) and keeps it up to date.
#
# -LocalTest builds the same app as "Story Boarder (test)", under a made-up identity. Windows won't install an
# unsigned .msix, so instead it registers the package's folder, which needs Developer Mode (Settings > System >
# Advanced > Developer Mode). Remove it again in Settings > Apps, or:
#   Get-AppxPackage StoryBoarder.LocalTest | Remove-AppxPackage
#
# Every Store update needs a higher version: raise <Version> in Directory.Build.props (2.1.0 becomes 2.1.0.0 here).
param(
    [switch]$LocalTest,
    [switch]$NoOpen  # don't open the output folder at the end
)
$ErrorActionPreference = 'Stop'

# makeappx and makepri come with the Windows SDK; take the newest one installed.
$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $makeappx) {
    throw 'makeappx.exe not found. Install the Windows SDK: https://developer.microsoft.com/windows/downloads/windows-sdk/'
}
$makepri = Join-Path $makeappx.DirectoryName 'makepri.exe'

$desktop = Join-Path $PSScriptRoot 'StoryBoarder.Desktop'
$work = Join-Path $desktop 'obj\Store'
# The package's contents, as they'll be installed. A -LocalTest build runs from this folder, so it lives apart.
$layout = Join-Path $work $(if ($LocalTest) { 'test-layout' } else { 'layout' })
$outDir = Join-Path $desktop 'bin\Store'
if ($LocalTest) { Get-AppxPackage StoryBoarder.LocalTest | Remove-AppxPackage }   # an earlier test, run from $layout
Remove-Item $layout, (Join-Path $work 'pri') -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $layout, $outDir | Out-Null

# The app version from Directory.Build.props, with the fourth number 0 (the Store keeps that one for itself).
$v = [version](dotnet msbuild $desktop -getProperty:Version -nologo).Trim()
$version = "$($v.Major).$($v.Minor).$([Math]::Max($v.Build, 0)).0"

# The manifest, with the version and (for -LocalTest) the test identity filled in.
[xml]$manifest = Get-Content (Join-Path $desktop 'Package\AppxManifest.xml') -Raw
$package = $manifest.Package
$package.Identity.Version = $version
if ($LocalTest) {
    $package.Identity.Name = 'StoryBoarder.LocalTest'
    $package.Identity.Publisher = 'CN=Story Boarder local test'
    $package.Properties.PublisherDisplayName = 'Local test'
    $package.Properties.DisplayName = 'Story Boarder (test)'
    $package.Applications.Application.VisualElements.DisplayName = 'Story Boarder (test)'
}
elseif ($manifest.OuterXml -match 'REPLACE-WITH') {
    throw ('First copy your app identity from Partner Center into StoryBoarder.Desktop\Package\AppxManifest.xml ' +
           '(see store\microsoft-store.md), or build with -LocalTest to try the package on this PC.')
}
$manifest.Save((Join-Path $layout 'AppxManifest.xml'))

Write-Host "`nBuilding Story Boarder $version for the Microsoft Store (a minute or two)..." -ForegroundColor Cyan
# Self-contained, so it doesn't need .NET installed; separate files rather than one big .exe, so Store updates only
# download the files that changed.
dotnet publish $desktop -c Release -r win-x64 --self-contained -p:PublishSingleFile=false -p:DebugType=none `
    -o $layout -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'The build failed (see above).' }
# Debugging symbols that come with the graphics libraries (about 100 MB): users don't need them.
Get-ChildItem $layout -Recurse -Filter *.pdb | Remove-Item -Force

# Tile, Start menu and taskbar icons (made by store/graphics/source/make_windows_images.py), and the index Windows
# uses to pick the right size of each (resources.pri).
Copy-Item (Join-Path $desktop 'Package\Images') (Join-Path $layout 'Images') -Recurse
$priRoot = Join-Path $work 'pri'   # makepri indexes only what's here: the images, not the app's files
Copy-Item (Join-Path $desktop 'Package\Images') (Join-Path $priRoot 'Images') -Recurse
$priConfig = Join-Path $work 'priconfig.xml'
& $makepri createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o | Out-Null
[xml]$config = Get-Content $priConfig -Raw
$packaging = $config.SelectSingleNode('/resources/packaging')
if ($packaging) { $packaging.ParentNode.RemoveChild($packaging) | Out-Null }   # one package, not split by scale
$config.Save($priConfig)
$log = & $makepri new /pr $priRoot /cf $priConfig /mn (Join-Path $layout 'AppxManifest.xml') `
    /of (Join-Path $layout 'resources.pri') /o 2>&1
if ($LASTEXITCODE -ne 0) { $log | Write-Host; throw 'makepri failed (see above).' }

$name = if ($LocalTest) { "StoryBoarder-$version-x64-LocalTest.msix" } else { "StoryBoarder-$version-x64.msix" }
$msix = Join-Path $outDir $name
$log = & $makeappx.FullName pack /d $layout /p $msix /o 2>&1
if ($LASTEXITCODE -ne 0) { $log | Write-Host; throw 'makeappx failed (see above).' }

$size = '{0:N0} MB' -f ((Get-Item $msix).Length / 1MB)
if ($LocalTest) {
    # The .msix was made only to check the package is valid; the test runs from the folder.
    Remove-Item $msix
    $devMode = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' -ErrorAction SilentlyContinue).AllowDevelopmentWithoutDevLicense
    if ($devMode -ne 1) {
        throw (('The package is valid ({0}), but installing a test build needs Developer Mode: Settings > System > ' +
                'Advanced > Developer Mode. Turn it on and run this again.') -f $size)
    }
    Add-AppxPackage -Register (Join-Path $layout 'AppxManifest.xml')
    Write-Host "`nInstalled `"Story Boarder (test)`": find it in the Start menu." -ForegroundColor Green
    Write-Host 'Remove it in Settings > Apps when you are done.'
    return
}
else {
    Write-Host "`nReady to upload in Partner Center (Submission > Packages), $size`:" -ForegroundColor Green
    Write-Host "  $msix"
}
if (-not $NoOpen) { Start-Process explorer.exe "/select,`"$msix`"" }
