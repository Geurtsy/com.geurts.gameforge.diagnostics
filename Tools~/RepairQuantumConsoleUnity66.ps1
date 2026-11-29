# Explicit host-side compatibility repair for separately acquired, versioned Unity dependencies.
# Run with Unity closed. Default mode is read-only.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ProjectRoot,
    [Parameter(Mandatory=$true)][Alias("QuantumConsoleSource", "TextMeshProShaders")][string]$SourceRoot,
    [ValidateSet("QuantumConsole", "TextMeshPro")][string]$Library = "QuantumConsole",
    [string]$SourceVersion,
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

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

function Get-LibraryInput([string]$Root, [string]$Relative) {
    if ([IO.Path]::IsPathRooted($Relative) -or $Relative -notmatch '^[^\\:]+$' -or
        @($Relative.Split('/') | Where-Object { $_ -in @('', '.', '..') }).Count) { throw "Unsafe compatibility source path: $Relative" }
    $path = Require-RegularPath (Join-Path $Root $Relative)
    if (-not $path.StartsWith($Root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or
        -not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Compatibility input is outside the selected source or is not a file: $Relative" }
    return $path
}

function Get-FileObservation([string]$Path) {
    $file = Get-Item -LiteralPath (Require-RegularPath $Path) -Force
    return [pscustomobject]@{ Length=$file.Length; Modified=$file.LastWriteTimeUtc }
}

function Require-Unchanged([string]$Path, $Expected) {
    $current = Get-FileObservation $Path
    if ($current.Length -ne $Expected.Length -or $current.Modified -ne $Expected.Modified) { throw "Library input changed after review: $Path" }
}

function Require-ClosedUnity([string]$Root) {
    $lockPath = Join-Path $Root 'Temp/UnityLockfile'
    if (Test-Path -LiteralPath $lockPath) {
        [void](Require-RegularPath $lockPath)
        try { $lock = [IO.File]::Open($lockPath, 'Open', 'ReadWrite', 'None'); $lock.Dispose() }
        catch { throw 'Close this project in Unity before inspecting or applying the compatibility repair.' }
    }
}

function Get-ContextCount([string]$Text, [string]$Context) {
    if ([string]::IsNullOrEmpty($Context)) { throw 'A compatibility edit has an empty context.' }
    $first = $Text.IndexOf($Context, [StringComparison]::Ordinal)
    if ($first -lt 0) { return 0 }
    if ($first -eq $Text.LastIndexOf($Context, [StringComparison]::Ordinal)) { return 1 }
    return 2
}

function Get-RepairState([string]$Text, $Change) {
    $before = 0
    $after = 0
    foreach ($edit in $Change.edits) {
        $original = Get-ContextCount $Text $edit.before
        $repaired = Get-ContextCount $Text $edit.after
        if ($original -eq 1 -and $repaired -eq 0) { $before++ }
        elseif ($original -eq 0 -and $repaired -eq 1) { $after++ }
        else { throw "Unknown or ambiguous edit context; no change planned for $($Change.path)" }
    }
    if ($before -ne 0 -and $after -ne 0) { throw "Partially repaired file; no change planned for $($Change.path)" }
    if ($after -gt 0) { return 'repaired' }
    if ($before -gt 0) { return 'original' }
    throw "No reviewed edits were declared for $($Change.path)"
}

$manifestName = if ($Library -eq 'TextMeshPro') { 'TextMeshProUnity66Compatibility.json' } else { 'QuantumConsoleUnity66Compatibility.json' }
$expectedCount = if ($Library -eq 'TextMeshPro') { 2 } else { 8 }
$profile = Get-Content -LiteralPath (Join-Path $PSScriptRoot $manifestName) -Raw | ConvertFrom-Json
if ($profile.schemaVersion -ne 2 -or $profile.files.Count -ne $expectedCount -or $profile.sourceInputs.Count -lt $expectedCount) {
    throw 'Unsupported compatibility profile.'
}
if ($SourceVersion -and $SourceVersion -cne $profile.sourceVersion) { throw "The $Library profile requires source version $($profile.sourceVersion)." }

$project = Require-RegularPath $ProjectRoot
$source = Require-RegularPath $SourceRoot
$assets = Require-RegularPath (Join-Path $project 'Assets')
if (-not $source.StartsWith($assets + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath $source -PathType Container)) {
    throw 'Select the separately acquired library source directory below this project Assets directory.'
}
$versionText = [IO.File]::ReadAllText((Require-RegularPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt')))
if ($versionText -notmatch '(?m)^m_EditorVersion:\s*(\d+)\.(\d+)\.(\d+)f(\d+)\s*$') { throw 'A known final Unity Editor version is required.' }
$unityVersion = [version]($Matches[1] + '.' + $Matches[2] + '.' + $Matches[3] + '.' + $Matches[4])
if ($profile.minimumUnity -notmatch '^(\d+\.\d+\.\d+)f(\d+)$' -or $unityVersion -lt [version]($Matches[1] + '.' + $Matches[2])) {
    throw "This repair requires Unity $($profile.minimumUnity) or newer."
}
Require-ClosedUnity $project

# Verify the required member inventory before reading or changing any reviewed input.
$inputs = @{}
foreach ($member in $profile.sourceInputs) {
    if ($inputs.ContainsKey($member.path)) { throw "Duplicate compatibility source member: $($member.path)" }
    $inputs[$member.path] = Get-LibraryInput $source $member.path
}
$encoding = New-Object Text.UTF8Encoding($false, $true)
$plans = New-Object 'System.Collections.Generic.List[object]'
$reviewed = @{}
foreach ($change in $profile.files) {
    if (-not $inputs.ContainsKey($change.path) -or $reviewed.ContainsKey($change.path)) { throw "Unexpected compatibility edit target: $($change.path)" }
    $reviewed[$change.path] = $true
    $path = $inputs[$change.path]
    $sourceState = Get-FileObservation $path
    $metadataPath = Get-LibraryInput $source ($change.path + '.meta')
    $metadataState = Get-FileObservation $metadataPath
    $bytes = [IO.File]::ReadAllBytes($path)
    Require-Unchanged $path $sourceState
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191
    $text = $encoding.GetString($bytes)
    if ($hasBom) { $text = $text.Substring(1) }
    $normalized = $text.Replace("`r`n", "`n").Replace("`r", "`n")
    if ((Get-RepairState $normalized $change) -eq 'repaired') { continue }
    $output = $text
    foreach ($edit in $change.edits) {
        $parts = @($edit.before.Split("`n") | ForEach-Object { [regex]::Escape($_) })
        $context = [regex]::Match($output, ($parts -join '(?:\r\n|\r|\n)'))
        if (-not $context.Success) { throw "Exact edit context disappeared for $($change.path)" }
        $newline = [regex]::Match($context.Value, '\r\n|\r|\n').Value
        if (-not $newline) { $newline = [regex]::Match($output, '\r\n|\r|\n').Value }
        if (-not $newline) { $newline = "`n" }
        $replacement = $edit.after.Replace("`n", $newline)
        $output = $output.Substring(0, $context.Index) + $replacement + $output.Substring($context.Index + $context.Length)
    }
    $normalizedOutput = $output.Replace("`r`n", "`n").Replace("`r", "`n")
    if ((Get-RepairState $normalizedOutput $change) -ne 'repaired') { throw "Review failed for $($change.path)" }
    $outputBytes = $encoding.GetBytes($output)
    if ($hasBom) { $outputBytes = [byte[]](239,187,191) + $outputBytes }
    $plans.Add([pscustomobject]@{
        Path=$path; Source=$sourceState; Bytes=$outputBytes; Relative=$change.path
        MetadataPath=$metadataPath; Metadata=$metadataState
    })
}

$changed = New-Object 'System.Collections.Generic.List[string]'
$backupRoot = $null
if ($Apply -and $plans.Count -gt 0) {
    if (-not $SourceVersion) { throw "Supply -SourceVersion $($profile.sourceVersion) after confirming the original acquired library version." }
    Require-ClosedUnity $project
    foreach ($plan in $plans) {
        Require-Unchanged $plan.Path $plan.Source
        Require-Unchanged $plan.MetadataPath $plan.Metadata
    }
    # The staging and original-backup paths share the target volume.
    $backupParent = $project
    foreach ($directory in @('Library', 'GeurtsDiagnostics', 'CompatibilityBackups')) {
        $backupParent = Join-Path $backupParent $directory
        [void][IO.Directory]::CreateDirectory($backupParent)
        [void](Require-RegularPath $backupParent)
    }
    $backupRoot = Join-Path $backupParent ([guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($backupRoot)
    try {
        foreach ($plan in $plans) {
            $backup = Join-Path $backupRoot $plan.Relative
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($backup))
            $staged = $backup + '.staged'
            [IO.File]::WriteAllBytes($staged, $plan.Bytes)
            Require-ClosedUnity $project
            Require-Unchanged $plan.Path $plan.Source
            Require-Unchanged $plan.MetadataPath $plan.Metadata
            [IO.File]::Replace($staged, $plan.Path, $backup)
            $changed.Add($plan.Path)
            Require-Unchanged $plan.MetadataPath $plan.Metadata
        }
    }
    catch { throw "Compatibility repair stopped. Original backups: $backupRoot. Completed files: $($changed -join ', '). $($_.Exception.Message)" }
}
[pscustomobject]@{
    Profile=$profile.profile; Version=$profile.version; RequiredSourceVersion=$profile.sourceVersion
    Applied=[bool]$Apply; ValidatedInputs=$inputs.Count; Pending=$plans.Count; Changed=$changed.ToArray(); BackupRoot=$backupRoot
    Next='Compile with default diagnostics and run the owning validation.'
} | ConvertTo-Json -Depth 5
