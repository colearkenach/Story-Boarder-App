# Renders the HTML store graphics to PNGs (no transparency), using Microsoft Edge without a window:
#   feature-graphic.html -> ../feature-graphic.png                    Google Play feature graphic, 1024x500
#   poster-art.html      -> ../windows/poster-art-720.png, -1440.png   Microsoft Store 2:3 poster art
#   hero-art.html        -> ../windows/super-hero-art-1920.png, -3840.png   Microsoft Store 16:9 super hero art
#
#   powershell -File store/graphics/source/render.ps1              # all of them
#   powershell -File store/graphics/source/render.ps1 poster hero  # only those whose page name starts with these
param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Only)
$ErrorActionPreference = 'Stop'
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$graphics = Split-Path $PSScriptRoot
$jobs = @(
    @{ Html = 'feature-graphic.html'; Out = 'feature-graphic.png'; Width = 1024; Height = 500; Scale = 1 }
    @{ Html = 'poster-art.html'; Out = 'windows\poster-art-720.png'; Width = 720; Height = 1080; Scale = 1 }
    @{ Html = 'poster-art.html'; Out = 'windows\poster-art-1440.png'; Width = 720; Height = 1080; Scale = 2 }
    @{ Html = 'hero-art.html'; Out = 'windows\super-hero-art-1920.png'; Width = 1920; Height = 1080; Scale = 1 }
    @{ Html = 'hero-art.html'; Out = 'windows\super-hero-art-3840.png'; Width = 1920; Height = 1080; Scale = 2 }
)
Add-Type -AssemblyName System.Drawing
foreach ($job in $jobs) {
    if ($Only -and -not ($Only | Where-Object { $job.Html.StartsWith($_) })) { continue }
    $html = Join-Path $PSScriptRoot $job.Html
    $out = Join-Path $graphics $job.Out
    New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
    $profile = Join-Path $env:TEMP 'storyboarder-render'
    # Width and height are in page pixels; Scale 2 renders every page pixel as 2x2, for the large sizes.
    Start-Process -FilePath $edge -Wait -RedirectStandardError (Join-Path $env:TEMP 'storyboarder-render.log') -ArgumentList @(
        '--headless', '--disable-gpu', '--hide-scrollbars', "--force-device-scale-factor=$($job.Scale)",
        "--window-size=$($job.Width),$($job.Height)", '--allow-file-access-from-files', "--user-data-dir=$profile",
        "--screenshot=$out", "file:///$($html -replace '\\','/')")
    # Edge saves 32-bit PNGs; the stores want 24-bit (no transparency).
    $img = [System.Drawing.Image]::FromFile($out)
    $rgb = New-Object System.Drawing.Bitmap $img.Width, $img.Height, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($rgb); $g.DrawImage($img, 0, 0, $img.Width, $img.Height); $g.Dispose(); $img.Dispose()
    $rgb.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output "Saved $out ($($rgb.Width)x$($rgb.Height))"
    $rgb.Dispose()
}
