# Takes the raw Windows screenshots for the Microsoft Store (store/graphics/screenshots/raw/desktop-*.png) from the
# packaged app, without anything showing on screen: the window is drawn into a picture below the monitors.
#
#   powershell -ExecutionPolicy Bypass -File build-store.ps1 -NoOpen     # or -LocalTest; either fills the layout
#   powershell -ExecutionPolicy Bypass -File store/graphics/source/capture_windows.ps1
#   python store/graphics/source/make_screenshots.py desktop
#
# The light shots need the app's light theme and the dark one its dark theme, so for the length of the script the
# app's settings.json says so. If you had settings (theme, recent colors), they're put back afterwards.
param(
    [string]$Exe = (Join-Path $PSScriptRoot '..\..\..\StoryBoarder.Desktop\obj\Store\layout\StoryBoarder.exe')
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path $Exe)) {
    $Exe = Join-Path $PSScriptRoot '..\..\..\StoryBoarder.Desktop\obj\Store\test-layout\StoryBoarder.exe'
    if (-not (Test-Path $Exe)) { throw 'Build the package first: build-store.ps1 (see the top of this script).' }
}
$Exe = (Resolve-Path $Exe).Path
$raw = Join-Path (Split-Path $PSScriptRoot) 'screenshots\raw'
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices; using System.Text;
public static class Off {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
  [StructLayout(LayoutKind.Sequential)] public struct WINDOWPLACEMENT { public int length, flags, showCmd; public POINT min, max; public RECT normal; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct STARTUPINFO {
    public int cb; public string reserved, desktop, title; public int x, y, xs, ys, xc, yc, fill, flags; public short show, r2; public IntPtr r3, hin, hout, herr; }
  [StructLayout(LayoutKind.Sequential)] public struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int pid, tid; }
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool CreateProcess(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, int flags, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, int cmd);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool GetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);
  [DllImport("user32.dll")] public static extern bool SetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int flags);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, int flags);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  public static IntPtr FindMain(int pid) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => { int p; GetWindowThreadProcessId(h, out p);
      if (p == pid && GetWindow(h, 4) == IntPtr.Zero) { var s = new StringBuilder(256); GetWindowText(h, s, 256);
        if (s.ToString().Contains("Story Boarder")) { found = h; return false; } } return true; }, IntPtr.Zero);
    return found; }
}
"@
[Off]::SetProcessDPIAware() | Out-Null

function Save-Capture([string]$Board, [string]$Out, [int]$Width = 1920, [int]$Height = 1080) {
    # Start the app minimized and inactive (SW_SHOWMINNOACTIVE), with the board to open.
    $si = New-Object Off+STARTUPINFO
    $si.cb = [Runtime.InteropServices.Marshal]::SizeOf($si)
    $si.flags = 1; $si.show = 7
    $pi = New-Object Off+PROCESS_INFORMATION
    $cmd = New-Object Text.StringBuilder ("`"$Exe`" `"$Board`"")
    if (-not [Off]::CreateProcess([NullString]::Value, $cmd, [IntPtr]::Zero, [IntPtr]::Zero, $false, 0, [IntPtr]::Zero,
            (Split-Path $Exe), [ref]$si, [ref]$pi)) { throw "Couldn't start $Exe" }
    $p = Get-Process -Id $pi.pid
    try {
        $h = [IntPtr]::Zero
        $deadline = (Get-Date).AddSeconds(30)
        while ($h -eq [IntPtr]::Zero -and (Get-Date) -lt $deadline -and -not $p.HasExited) {
            Start-Sleep -Milliseconds 300; $h = [Off]::FindMain($pi.pid)
        }
        if ($h -eq [IntPtr]::Zero) { throw 'The app window never appeared.' }
        Start-Sleep -Seconds 1
        # Restore it, still inactive, below every monitor.
        $wp = New-Object Off+WINDOWPLACEMENT
        $wp.length = [Runtime.InteropServices.Marshal]::SizeOf($wp)
        [Off]::GetWindowPlacement($h, [ref]$wp) | Out-Null
        $wp.normal.L = 0; $wp.normal.T = 3000; $wp.normal.R = $Width + 16; $wp.normal.B = 3000 + $Height + 39
        $wp.showCmd = 4; $wp.flags = 0   # SW_SHOWNOACTIVATE
        [Off]::SetWindowPlacement($h, [ref]$wp) | Out-Null
        Start-Sleep -Milliseconds 800
        # Size the inside to $Width x $Height (Windows may keep it a little shorter: no taller than the screen).
        for ($i = 0; $i -lt 3; $i++) {
            $wr = New-Object Off+RECT; $cr = New-Object Off+RECT
            [Off]::GetWindowRect($h, [ref]$wr) | Out-Null; [Off]::GetClientRect($h, [ref]$cr) | Out-Null
            $dw = $Width - $cr.R; $dh = $Height - $cr.B
            if ($dw -eq 0 -and $dh -eq 0) { break }
            [Off]::SetWindowPos($h, [IntPtr]::Zero, $wr.L, $wr.T, ($wr.R - $wr.L) + $dw, ($wr.B - $wr.T) + $dh, 0x14) | Out-Null
            Start-Sleep -Milliseconds 500
        }
        Start-Sleep -Seconds 4   # let the board load its pictures and settle
        $cr = New-Object Off+RECT; [Off]::GetClientRect($h, [ref]$cr) | Out-Null
        $bmp = New-Object System.Drawing.Bitmap $cr.R, $cr.B
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $hdc = $g.GetHdc()
        $ok = [Off]::PrintWindow($h, $hdc, 3)   # PW_CLIENTONLY | PW_RENDERFULLCONTENT
        $g.ReleaseHdc($hdc); $g.Dispose()
        if (-not $ok) { throw 'PrintWindow failed.' }
        $bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
        Write-Host "Saved $Out ($($cr.R)x$($cr.B))"
        [Off]::PostMessage($h, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null   # WM_CLOSE
        if (-not $p.WaitForExit(5000)) { $p.Kill() }
    }
    finally { if (-not $p.HasExited) { $p.Kill() } }
}

$settingsDir = Join-Path $env:LOCALAPPDATA 'StoryBoarder'
$settings = Join-Path $settingsDir 'settings.json'
$hadDir = Test-Path $settingsDir
$saved = if (Test-Path $settings) { Get-Content $settings -Raw } else { $null }
try {
    New-Item -ItemType Directory -Force $settingsDir | Out-Null
    Set-Content $settings '{"Theme":"Light"}' -NoNewline
    Save-Capture (Join-Path $PSScriptRoot 'sample.storyboard') (Join-Path $raw 'desktop-1-overview.png')
    Save-Capture (Join-Path $PSScriptRoot 'sample-acts.storyboard') (Join-Path $raw 'desktop-2-acts.png')
    Save-Capture (Join-Path $PSScriptRoot 'sample-world.storyboard') (Join-Path $raw 'desktop-3-world.png')
    Set-Content $settings '{"Theme":"Dark"}' -NoNewline
    Save-Capture (Join-Path $PSScriptRoot 'sample.storyboard') (Join-Path $raw 'desktop-4-dark.png')
}
finally {
    if ($null -ne $saved) { Set-Content $settings $saved -NoNewline }
    elseif ($hadDir) { Remove-Item $settings -ErrorAction SilentlyContinue }
    else { Remove-Item $settingsDir -Recurse -Force -ErrorAction SilentlyContinue }
}
