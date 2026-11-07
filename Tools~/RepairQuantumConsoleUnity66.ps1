# Explicit host-side compatibility repair for a separately licensed QC 2.6.7 installation.
# No vendor assets are installed or redistributed. Run with Unity closed. Default mode is read-only.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ProjectRoot,
    [Parameter(Mandatory=$true)][Alias("QuantumConsoleSource", "TextMeshProShaders")][string]$SourceRoot,
    [ValidateSet("QuantumConsole", "TextMeshPro")][string]$Library = "QuantumConsole",
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$manifestName = if ($Library -eq 'TextMeshPro') { 'TextMeshProUnity66Compatibility.json' } else { 'QuantumConsoleUnity66Compatibility.json' }
$expectedCount = if ($Library -eq 'TextMeshPro') { 2 } else { 8 }
$compatibility = Get-Content -LiteralPath (Join-Path $PSScriptRoot $manifestName) -Raw | ConvertFrom-Json
if ($compatibility.schemaVersion -ne 1 -or $compatibility.files.Count -ne $expectedCount) { throw 'Unsupported compatibility profile.' }

function Require-RegularPath([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $current = Get-Item -LiteralPath $resolved -Force
    while ($null -ne $current) {
        if (($current.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Linked/reparse path refused: $resolved" }
        $parent = [IO.Path]::GetDirectoryName($current.FullName)
        if ([string]::IsNullOrEmpty($parent) -or $parent -eq $current.FullName) { break }
        $current = Get-Item -LiteralPath $parent -Force
    }
    return $resolved
}

function Hash-Bytes([byte[]]$Bytes) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($Bytes)).Replace('-','').ToLowerInvariant() }
    finally { $sha.Dispose() }
}

function Hash-Text([string]$Text) { return Hash-Bytes ([Text.Encoding]::UTF8.GetBytes($Text)) }

$project = Require-RegularPath $ProjectRoot
$source = Require-RegularPath $SourceRoot
$assets = Require-RegularPath (Join-Path $project 'Assets')
if (-not $source.StartsWith($assets + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Select the separately acquired library source directory below this project Assets directory.'
}
$versionText = [IO.File]::ReadAllText((Join-Path $project 'ProjectSettings/ProjectVersion.txt'))
if ($versionText -notmatch '(?m)^m_EditorVersion:\s*(\d+)\.(\d+)\.(\d+)f(\d+)\s*$') { throw 'A known final Unity Editor version is required.' }
$unityVersion = [version]($Matches[1] + '.' + $Matches[2] + '.' + $Matches[3] + '.' + $Matches[4])
if ($unityVersion -lt [version]'6000.6.3.1') { throw 'This repair requires Unity 6000.6.3f1 or newer.' }
# Check the actual lock rather than treating a stale lock file as a running Editor.
$lockPath = Join-Path $project 'Temp/UnityLockfile'
if (Test-Path -LiteralPath $lockPath) {
    try { $lock = [IO.File]::Open($lockPath, 'Open', 'ReadWrite', 'None'); $lock.Dispose() }
    catch { throw 'Close this project in Unity before inspecting or applying the compatibility repair.' }
}
$encoding = New-Object Text.UTF8Encoding($false, $true)
$plans = New-Object 'System.Collections.Generic.List[object]'
$repaired = @{}
foreach ($file in $compatibility.files) { $repaired[$file.path] = $file }

# Validate every known source input and prepare all edits before writing any file.
foreach ($sourceInput in $compatibility.sourceInputs) {
    if ([IO.Path]::IsPathRooted($sourceInput.path) -or $sourceInput.path -match '(^|[\\/])\.\.([\\/]|$)') { throw 'Unsafe compatibility source path.' }
    $path = Require-RegularPath (Join-Path $source $sourceInput.path)
    if (-not $path.StartsWith($source + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Compatibility input escapes the selected source.' }
    $bytes = [IO.File]::ReadAllBytes($path)
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191
    $text = $encoding.GetString($bytes)
    if ($hasBom) { $text = $text.Substring(1) }
    $normalized = $text.Replace("`r`n", "`n").Replace("`r", "`n")
    $hash = Hash-Text $normalized
    $change = $repaired[$sourceInput.path]
    if ($null -ne $change -and $hash -eq $change.repairedNormalizedSha256) { continue }
    if ($hash -ne $sourceInput.normalizedSha256) { throw "Unknown or locally edited library source; no files changed: $($sourceInput.path)" }
    if ($null -eq $change) { continue }
    $output = $normalized
    foreach ($edit in $change.edits) {
        $first = $output.IndexOf($edit.before, [StringComparison]::Ordinal)
        if ($first -lt 0 -or $output.IndexOf($edit.before, $first + $edit.before.Length, [StringComparison]::Ordinal) -ge 0) {
            throw "Ambiguous library edit; no files changed: $($sourceInput.path)"
        }
        $output = $output.Replace($edit.before, $edit.after)
    }
    if ((Hash-Text $output) -ne $change.repairedNormalizedSha256) { throw "Compatibility result hash mismatch; no files changed: $($sourceInput.path)" }
    # Preserve original UTF-8 BOM, newline convention and final-newline state.
    $newline = if ($text.Contains("`r`n")) { "`r`n" } elseif ($text.Contains("`r")) { "`r" } else { "`n" }
    $output = $output.Replace("`n", $newline)
    $outputBytes = $encoding.GetBytes($output)
    if ($hasBom) { $outputBytes = [byte[]](239,187,191) + $outputBytes }
    $metadataPath = Require-RegularPath ($path + '.meta')
    $plans.Add([pscustomobject]@{ Path=$path; OriginalHash=(Hash-Bytes $bytes); Bytes=$outputBytes; MetadataPath=$metadataPath; MetadataHash=(Hash-Bytes ([IO.File]::ReadAllBytes($metadataPath))) })
}
$changed = New-Object 'System.Collections.Generic.List[string]'
try {
    if ($Apply) {
        foreach ($plan in $plans) {
            [void](Require-RegularPath $plan.Path)
            if ((Hash-Bytes ([IO.File]::ReadAllBytes($plan.Path))) -ne $plan.OriginalHash -or
                (Hash-Bytes ([IO.File]::ReadAllBytes($plan.MetadataPath))) -ne $plan.MetadataHash) {
                throw "Library input changed after review: $($plan.Path)"
            }
        }
        foreach ($plan in $plans) {
            [IO.File]::WriteAllBytes($plan.Path, $plan.Bytes)
            $changed.Add($plan.Path)
            if ((Hash-Bytes ([IO.File]::ReadAllBytes($plan.Path))) -ne (Hash-Bytes $plan.Bytes) -or
                (Hash-Bytes ([IO.File]::ReadAllBytes($plan.MetadataPath))) -ne $plan.MetadataHash) {
                throw "Library write/metadata verification failed: $($plan.Path)"
            }
        }
    }
    [pscustomobject]@{ Profile=$compatibility.profile; Version=$compatibility.version; Applied=[bool]$Apply; ValidatedInputs=$compatibility.sourceInputs.Count; Pending=$plans.Count; Changed=$changed.ToArray(); Next='Compile with warnings-as-errors and run the owning validation. This is a Geurts-maintained derivative, not an official vendor update.' } | ConvertTo-Json -Depth 5
}
catch { throw "Compatibility repair stopped. Completed files: $($changed -join ', '). $($_.Exception.Message)" }
