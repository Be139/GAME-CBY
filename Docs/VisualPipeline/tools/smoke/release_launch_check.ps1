# Launch check of the release package (Builds/HEARTH_Windows), 2026-12-02.
# Usage (PowerShell 7, project root):  pwsh -File Docs/VisualPipeline/tools/smoke/release_launch_check.ps1 -Phase A|B|C|Clean
#   A      first launch with no arguments (full screen); screenshot of the whole primary screen to check the 16:9 bars
#   B      a 1680x720 window, closed normally so Unity stores that size, then a launch without a size: the stored
#          size must come back as 16:9 (HearthDisplayPolicy)
#   C      windowed launch, Alt+Enter to full screen and back: typed when the game window is in front, otherwise the
#          key messages are posted to the game window only (no other window receives them)
#   Clean  removes the PlayerPrefs key and the LocalLow folder of the release product, which these launches create;
#          run it only if they did not exist before the first launch
# Output (screenshots, Player logs, results.txt) goes to Builds/Smoke/release/. The release build has no smoke runner.
#   -Monitor N  passes Unity's -monitor N (1-based) to every launch, e.g. to test on a 16:10 laptop panel or to keep
#               the test windows off the display someone is working on
# Every launch also samples the game's sockets every 50 ms (read-only), to see whether the game itself is what makes
# Windows Firewall ask "allow hearth.exe on public and private networks?". This script never changes firewall rules.
param([ValidateSet('A', 'B', 'C', 'Clean')][string]$Phase = 'A', [int]$Monitor = 0)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)))
$exe = Join-Path $root 'Builds/HEARTH_Windows/HEARTH.exe'
$out = Join-Path $root 'Builds/Smoke/release'
$prefsKey = 'HKCU:\Software\HEARTH Team\HEARTH'
$localLow = Join-Path $env:USERPROFILE 'AppData\LocalLow\HEARTH Team\HEARTH'
New-Item -ItemType Directory -Force $out | Out-Null

Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class HearthWin
{
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}

// every TCP and UDP endpoint one process owns right now, read from the IP Helper tables (what netstat shows)
public static class HearthNet
{
    [DllImport("iphlpapi.dll")] private static extern uint GetExtendedTcpTable(IntPtr table, ref int size, bool sort, int family, int tableClass, int reserved);
    [DllImport("iphlpapi.dll")] private static extern uint GetExtendedUdpTable(IntPtr table, ref int size, bool sort, int family, int tableClass, int reserved);
    private static readonly string[] TcpStates = { "?", "CLOSED", "LISTEN", "SYN_SENT", "SYN_RCVD", "ESTABLISHED", "FIN_WAIT1", "FIN_WAIT2", "CLOSE_WAIT", "CLOSING", "LAST_ACK", "TIME_WAIT", "DELETE_TCB" };

    public static string[] Endpoints(int pid)
    {
        var list = new System.Collections.Generic.List<string>();
        Read(true, 2, pid, list);
        Read(true, 23, pid, list);
        Read(false, 2, pid, list);
        Read(false, 23, pid, list);
        return list.ToArray();
    }

    private static uint Query(bool tcp, IntPtr table, ref int size, int family)
    {
        // TCP_TABLE_OWNER_PID_ALL = 5, UDP_TABLE_OWNER_PID = 1
        return tcp ? GetExtendedTcpTable(table, ref size, false, family, 5, 0) : GetExtendedUdpTable(table, ref size, false, family, 1, 0);
    }

    private static void Read(bool tcp, int family, int pid, System.Collections.Generic.List<string> list)
    {
        int size = 0;
        Query(tcp, IntPtr.Zero, ref size, family);
        size = size * 2 + 4096;   // the table can grow between the two calls
        IntPtr table = Marshal.AllocHGlobal(size);
        try
        {
            if (Query(tcp, table, ref size, family) != 0) return;
            bool v6 = family == 23;
            int rowSize = tcp ? (v6 ? 56 : 24) : (v6 ? 28 : 12);
            int count = Marshal.ReadInt32(table);
            for (int i = 0; i < count; i++)
            {
                IntPtr row = IntPtr.Add(table, 4 + i * rowSize);
                int pidOffset = tcp ? (v6 ? 52 : 20) : (v6 ? 24 : 8);
                if (Marshal.ReadInt32(row, pidOffset) != pid) continue;
                string local;
                if (v6) local = Address(row, 0, true) + ":" + Port(row, 20);
                else local = tcp ? Address(row, 4, false) + ":" + Port(row, 8) : Address(row, 0, false) + ":" + Port(row, 4);
                if (!tcp) { list.Add((v6 ? "UDP6 " : "UDP4 ") + local); continue; }
                int state = Marshal.ReadInt32(row, v6 ? 48 : 0);
                string name = state >= 0 && state < TcpStates.Length ? TcpStates[state] : state.ToString();
                string remote = v6 ? Address(row, 24, true) + ":" + Port(row, 44) : Address(row, 12, false) + ":" + Port(row, 16);
                list.Add((v6 ? "TCP6 " : "TCP4 ") + local + (state == 2 ? "" : " -> " + remote) + " " + name);
            }
        }
        finally { Marshal.FreeHGlobal(table); }
    }

    private static int Port(IntPtr row, int offset)
    {
        int raw = Marshal.ReadInt32(row, offset);
        return ((raw & 0xFF) << 8) | ((raw >> 8) & 0xFF);
    }

    private static string Address(IntPtr row, int offset, bool v6)
    {
        if (!v6) return Marshal.ReadByte(row, offset) + "." + Marshal.ReadByte(row, offset + 1) + "." + Marshal.ReadByte(row, offset + 2) + "." + Marshal.ReadByte(row, offset + 3);
        var groups = new string[8];
        for (int i = 0; i < 8; i++) groups[i] = ((Marshal.ReadByte(row, offset + 2 * i) << 8) | Marshal.ReadByte(row, offset + 2 * i + 1)).ToString("x");
        return "[" + string.Join(":", groups) + "]";
    }
}
'@
# physical pixels on every display (per-monitor aware v2), so a display with its own scaling is measured correctly
if (-not [HearthWin]::SetProcessDpiAwarenessContext([IntPtr](-4))) { [HearthWin]::SetProcessDPIAware() | Out-Null }
Add-Type -AssemblyName System.Drawing, System.Windows.Forms

function Write-Result([string]$line) {
    $stamped = '{0:HH:mm:ss} [{1}] {2}' -f (Get-Date), $Phase, $line
    Write-Host $stamped   # not to the pipeline: functions that return values call this too
    Add-Content -Path (Join-Path $out 'results.txt') -Value $stamped
}

function Save-Screen([string]$name, $process) {
    # the display the game window is on (the primary display when there is no window yet)
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen
    if ($process) { $process.Refresh(); if ($process.MainWindowHandle -ne [IntPtr]::Zero) { $screen = [System.Windows.Forms.Screen]::FromHandle($process.MainWindowHandle) } }
    Write-Result ("game display {0} {1}x{2} primary={3}" -f $screen.DeviceName, $screen.Bounds.Width, $screen.Bounds.Height, $screen.Primary)
    $bounds = $screen.Bounds
    $bitmap = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
    $path = Join-Path $out "$name.png"
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    Write-Result "screenshot $name.png ($($bounds.Width)x$($bounds.Height) screen)"
}

function Get-ClientSize($process) {
    $process.Refresh()
    $rect = New-Object HearthWin+RECT
    [HearthWin]::GetClientRect($process.MainWindowHandle, [ref]$rect) | Out-Null
    return '{0}x{1}' -f ($rect.Right - $rect.Left), ($rect.Bottom - $rect.Top)
}

function Test-GameInFront($process) {
    $processId = [uint32]0
    [HearthWin]::GetWindowThreadProcessId([HearthWin]::GetForegroundWindow(), [ref]$processId) | Out-Null
    return $processId -eq $process.Id
}

function Start-Game([string[]]$arguments, [string]$logName) {
    if (Get-Process -Name HEARTH -ErrorAction SilentlyContinue) { throw 'HEARTH.exe is already running' }
    $log = Join-Path $out "$logName.log"
    $all = @($arguments)
    if ($Monitor -gt 0) { $all += @('-monitor', "$Monitor") }
    $process = Start-Process -FilePath $exe -ArgumentList ($all + @('-logFile', "`"$log`"")) -PassThru
    Write-Result "launched $logName : $($all -join ' ')"
    return $process
}

# read-only: every socket the game owns, sampled every 50 ms for the given time (replaces a plain wait), so a socket
# that exists only for a moment while the game starts is still seen. Windows Firewall asks "allow hearth.exe on
# public and private networks?" when a program listens on a TCP port or binds a UDP port.
function Watch-Network($process, [int]$seconds) {
    $first = [ordered]@{}
    $last = @{}
    $clock = [System.Diagnostics.Stopwatch]::StartNew()
    while ($clock.Elapsed.TotalSeconds -lt $seconds) {
        $now = $clock.Elapsed.TotalSeconds
        foreach ($endpoint in [HearthNet]::Endpoints($process.Id)) {
            if (-not $first.Contains($endpoint)) { $first[$endpoint] = $now }
            $last[$endpoint] = $now
        }
        Start-Sleep -Milliseconds 50
    }
    if ($first.Count -eq 0) { Write-Result "network, first $seconds s sampled every 50 ms: no sockets"; return }
    foreach ($endpoint in $first.Keys) { Write-Result ('network: {0} seen {1:N2}-{2:N2} s' -f $endpoint, $first[$endpoint], $last[$endpoint]) }
}

# Alt+Enter: typed when the game window is in front; otherwise WM_SYSKEYDOWN/UP for Enter with the Alt bit are posted
# to the game window only, so no other window receives keys
function Send-AltEnter($process) {
    [HearthWin]::SetForegroundWindow($process.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 600
    if (Test-GameInFront $process) {
        [System.Windows.Forms.SendKeys]::SendWait('%{ENTER}')
        return 'typed (game in front)'
    }
    $process.Refresh()
    [HearthWin]::PostMessage($process.MainWindowHandle, 0x0104, [IntPtr]0x0D, [IntPtr]0x201C0001) | Out-Null
    Start-Sleep -Milliseconds 80
    [HearthWin]::PostMessage($process.MainWindowHandle, 0x0105, [IntPtr]0x0D, [IntPtr]0xE01C0001L) | Out-Null
    return 'posted to the game window (not in front)'
}

function Stop-Game($process) {
    $process.CloseMainWindow() | Out-Null
    if ($process.WaitForExit(20000)) { Write-Result "closed normally, exit code $($process.ExitCode)" }
    else { Stop-Process -Id $process.Id -Force; Write-Result 'did not close in 20 s, killed' }
}

# read-only: which TCP ports the game listens on and which UDP endpoints it holds (a listening socket is what
# makes Windows Firewall ask "allow hearth.exe on public and private networks?")
function Show-Listeners($process) {
    $tcp = Get-NetTCPConnection -OwningProcess $process.Id -State Listen -ErrorAction SilentlyContinue |
        ForEach-Object { '{0}:{1}' -f $_.LocalAddress, $_.LocalPort }
    $udp = Get-NetUDPEndpoint -OwningProcess $process.Id -ErrorAction SilentlyContinue |
        ForEach-Object { '{0}:{1}' -f $_.LocalAddress, $_.LocalPort }
    Write-Result ('network: TCP listening [{0}] UDP [{1}]' -f ($tcp -join ', '), ($udp -join ', '))
}

function Show-Prefs {
    if (-not (Test-Path $prefsKey)) { Write-Result 'PlayerPrefs key: none'; return }
    $values = Get-ItemProperty $prefsKey
    $screen = $values.PSObject.Properties | Where-Object { $_.Name -like 'Screenmanager*' } |
        ForEach-Object { '{0}={1}' -f ($_.Name -replace '_h\d+$', ''), $_.Value }
    Write-Result ('PlayerPrefs screen values: ' + ($screen -join ', '))
}

function Show-PolicyLog([string]$logName) {
    $log = Join-Path $out "$logName.log"
    $lines = Select-String -Path $log -Pattern 'HearthDisplayPolicy|Exception|error CS|NullReference' -SimpleMatch:$false |
        ForEach-Object { $_.Line.Trim() }
    if ($lines) { $lines | ForEach-Object { Write-Result "log: $_" } } else { Write-Result "log: no policy lines, no exceptions ($logName)" }
}

switch ($Phase) {
    'A' {
        Write-Result ("before: prefs key exists={0}, LocalLow folder exists={1}" -f (Test-Path $prefsKey), (Test-Path $localLow))
        $name = if ($Monitor -gt 0) { "A_monitor$Monitor" } else { 'A_first_launch' }
        $game = Start-Game @() $name
        Watch-Network $game 25
        Write-Result "client size $(Get-ClientSize $game), in front=$(Test-GameInFront $game)"
        Show-Listeners $game
        Save-Screen $name $game
        Stop-Game $game
        Show-Prefs
        Show-PolicyLog $name
    }
    'B' {
        $game = Start-Game @('-screen-fullscreen', '0', '-screen-width', '1680', '-screen-height', '720') 'B1_wide_window'
        Watch-Network $game 20
        Write-Result "client size $(Get-ClientSize $game) (command-line size is kept)"
        Stop-Game $game
        Show-Prefs
        $game = Start-Game @('-screen-fullscreen', '0') 'B2_restored_window'
        Watch-Network $game 20
        Write-Result "client size $(Get-ClientSize $game) (expected 16:9)"
        Save-Screen 'B2_restored_window' $game
        Stop-Game $game
        Show-Prefs
        Show-PolicyLog 'B2_restored_window'
    }
    'C' {
        $game = Start-Game @('-screen-fullscreen', '0') 'C_alt_enter'
        Watch-Network $game 20
        Write-Result "windowed client size $(Get-ClientSize $game)"
        Write-Result "Alt+Enter $(Send-AltEnter $game)"
        Start-Sleep -Seconds 5
        Write-Result "after Alt+Enter: client size $(Get-ClientSize $game)"
        Save-Screen 'C_after_alt_enter' $game
        Write-Result "second Alt+Enter $(Send-AltEnter $game)"
        Start-Sleep -Seconds 4
        Write-Result "after second Alt+Enter: client size $(Get-ClientSize $game)"
        Stop-Game $game
        Show-Prefs
        Show-PolicyLog 'C_alt_enter'
    }
    'Clean' {
        if (Test-Path $prefsKey) { Remove-Item $prefsKey -Recurse; Write-Result "removed $prefsKey" }
        if (Test-Path $localLow) {
            Write-Result ('LocalLow contents: ' + ((Get-ChildItem $localLow -Recurse -Force | ForEach-Object { $_.Name }) -join ', '))
            Remove-Item $localLow -Recurse -Force
            Write-Result "removed $localLow"
        }
        $company = Split-Path $prefsKey -Parent
        Write-Result ("left in place: {0} (other products: {1})" -f $company, ((Get-ChildItem $company -ErrorAction SilentlyContinue | ForEach-Object { $_.PSChildName }) -join ', '))
    }
}
