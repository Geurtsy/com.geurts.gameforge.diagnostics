<#
.SYNOPSIS
Runs only an explicitly marked disposable foreground player on a separate Windows desktop.
.DESCRIPTION
Never switches desktops, activates user windows, injects desktop input or captures the user's desktop.
The player writes its own rendered PNGs. Audio is disabled from launch. Use a fresh report directory.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ProjectRoot,
    [Parameter(Mandatory=$true)][string]$PlayerPath,
    [Parameter(Mandatory=$true)][string]$ReportDirectory,
    [ValidateRange(1,1800)][int]$TimeoutSeconds = 300
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$project = [IO.Path]::GetFullPath($ProjectRoot)
$player = [IO.Path]::GetFullPath($PlayerPath)
$output = [IO.Path]::GetFullPath($ReportDirectory)
if (-not (Test-Path -LiteralPath (Join-Path $project 'ConsoleForegroundValidation.marker')) -or
    -not $player.StartsWith((Join-Path $project 'Evidence/Players') + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath $player -PathType Leaf) -or (Test-Path -LiteralPath $output) -or
    -not $output.StartsWith((Join-Path $project 'Evidence/Players') + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Use the marked disposable project, its built player and a fresh report folder below Evidence/Players.'
}
[void][IO.Directory]::CreateDirectory($output)
Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>Creates an unselected private desktop and launches one test process there without a console window.</summary>
public static class ConsoleForegroundIsolatedDesktop
{
    /// <summary>Native process startup layout; lpDesktop explicitly prevents placement on the user's desktop.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public uint cb; public string lpReserved, lpDesktop, lpTitle;
        public uint dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public ushort wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }
    /// <summary>Owned native process/thread handles returned from the one explicit launch.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation { public IntPtr hProcess, hThread; public uint dwProcessId, dwThreadId; }
    /// <summary>Durable launch outcome, including absence of the player from the launcher's original desktop.</summary>
    public sealed class Outcome { public uint ProcessId, ExitCode; public string Desktop; public bool WindowOnOriginalDesktop, TimedOut; }
    /// <summary>Receives windows from a read-only enumeration; it never activates or manipulates them.</summary>
    private delegate bool WindowCallback(IntPtr window, IntPtr parameter);
    /// <summary>Creates a new desktop without selecting it.</summary>
    [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, uint flags, uint access, IntPtr security);
    /// <summary>Releases the owned desktop handle.</summary>
    [DllImport("user32.dll", SetLastError=true)] private static extern bool CloseDesktop(IntPtr desktop);
    /// <summary>Reads the original desktop for this launcher thread.</summary>
    [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint thread);
    /// <summary>Reads windows belonging to one specified desktop.</summary>
    [DllImport("user32.dll", SetLastError=true)] private static extern bool EnumDesktopWindows(IntPtr desktop, WindowCallback callback, IntPtr parameter);
    /// <summary>Reads the process owner of a window without interacting with it.</summary>
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    /// <summary>Identifies the launcher's current thread.</summary>
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    /// <summary>Starts the player on its explicitly named isolated desktop.</summary>
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] private static extern bool CreateProcess(string application, StringBuilder command, IntPtr processSecurity, IntPtr threadSecurity, bool inherit, uint flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInformation process);
    /// <summary>Waits only for the owned process; the host CLI runs independently of the user interface.</summary>
    [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
    /// <summary>Retrieves the actual owned process exit code.</summary>
    [DllImport("kernel32.dll")] private static extern bool GetExitCodeProcess(IntPtr process, out uint code);
    /// <summary>Stops only an owned test process that exceeded its explicit deadline.</summary>
    [DllImport("kernel32.dll")] private static extern bool TerminateProcess(IntPtr process, uint code);
    /// <summary>Releases an owned process/thread handle.</summary>
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

    /// <summary>Runs a visible renderer on an unselected desktop, preserving the user's normal desktop and input.</summary>
    /// <param name="application">The previously built disposable test player.</param>
    /// <param name="command">The fully quoted explicit arguments; no shell interprets them.</param>
    /// <param name="directory">The disposable process working directory.</param>
    /// <param name="timeoutSeconds">The owned-process lifetime bound.</param>
    /// <returns>The actual exit and isolation observations.</returns>
    public static Outcome Run(string application, string command, string directory, int timeoutSeconds)
    {
        string name = "GeurtsForegroundValidation_" + Guid.NewGuid().ToString("N");
        IntPtr original = GetThreadDesktop(GetCurrentThreadId());
        IntPtr desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero);
        if (desktop == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
        var process = new ProcessInformation();
        try
        {
            var startup = new StartupInfo { cb = (uint)Marshal.SizeOf(typeof(StartupInfo)), lpDesktop = name };
            // CREATE_NO_WINDOW covers console subprocess startup. GUI windows belong exclusively to
            // the unselected desktop; there is deliberately no SwitchDesktop or input-injection API.
            if (!CreateProcess(application, new StringBuilder(command), IntPtr.Zero, IntPtr.Zero, false, 0x08000000, IntPtr.Zero, directory, ref startup, out process))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            var result = new Outcome { ProcessId = process.dwProcessId, Desktop = name };
            WindowCallback inspect = (window, parameter) => { uint owner; GetWindowThreadProcessId(window, out owner); if (owner == process.dwProcessId) result.WindowOnOriginalDesktop = true; return true; };
            uint elapsed = 0, limit = checked((uint)timeoutSeconds * 1000);
            while (WaitForSingleObject(process.hProcess, 100) == 258)
            {
                if (!EnumDesktopWindows(original, inspect, IntPtr.Zero)) throw new Win32Exception(Marshal.GetLastWin32Error());
                elapsed += 100;
                if (result.WindowOnOriginalDesktop || elapsed >= limit)
                { result.TimedOut = elapsed >= limit; TerminateProcess(process.hProcess, 124); WaitForSingleObject(process.hProcess, 10000); break; }
            }
            uint code; if (!GetExitCodeProcess(process.hProcess, out code)) throw new Win32Exception(Marshal.GetLastWin32Error());
            result.ExitCode = code; return result;
        }
        finally
        {
            uint finalCode;
            if (process.hProcess != IntPtr.Zero && GetExitCodeProcess(process.hProcess, out finalCode) && finalCode == 259)
            { TerminateProcess(process.hProcess, 125); WaitForSingleObject(process.hProcess, 10000); }
            if (process.hThread != IntPtr.Zero) CloseHandle(process.hThread);
            if (process.hProcess != IntPtr.Zero) CloseHandle(process.hProcess);
            CloseDesktop(desktop);
        }
    }
}
'@
$report = Join-Path $output 'Acceptance.json'
$log = Join-Path $output 'Player.log'
$command = '"' + $player + '" -disable-audio -screen-fullscreen 0 -screen-width 1280 -screen-height 720 --foreground-report "' + $report + '" -logFile "' + $log + '"'
$result = [ConsoleForegroundIsolatedDesktop]::Run($player, $command, $project, $TimeoutSeconds)
$result | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'Launch.json')
if ($result.ExitCode -ne 0 -or $result.TimedOut -or $result.WindowOnOriginalDesktop -or -not (Test-Path -LiteralPath $report)) {
    throw "Isolated player failed: exit $($result.ExitCode); timeout $($result.TimedOut); original-desktop window $($result.WindowOnOriginalDesktop). See $output."
}
$acceptance = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
if (-not $acceptance.Passed) { throw "Player acceptance failed: $($acceptance.Failure)" }
$result | ConvertTo-Json
