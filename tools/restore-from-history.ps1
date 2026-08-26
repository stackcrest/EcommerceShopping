<#
Restores zero-byte source files in the repo from Cursor's local file history.

Usage:
  pwsh tools/restore-from-history.ps1            # dry run, reports what can be restored
  pwsh tools/restore-from-history.ps1 -Apply     # actually restores files

Only ever writes to files that are currently zero bytes, so it cannot overwrite
existing work. Every restored file is taken from the newest non-empty version
recorded in the editor's local history.
#>
[CmdletBinding()]
param(
    [switch]$Apply,
    [string]$RepoRoot,
    [string]$HistoryRoot = "$env:APPDATA\Cursor\User\History"
)

$ErrorActionPreference = 'Stop'

if (-not $RepoRoot) {
    $RepoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
    $RepoRoot = Split-Path -Parent $RepoRoot
}

if (-not (Test-Path $HistoryRoot)) {
    throw "Local history folder not found: $HistoryRoot"
}

$sourceExtensions = @('.cs', '.cshtml', '.css', '.js', '.json')

Write-Host "Scanning for zero-byte source files under $RepoRoot\src ..." -ForegroundColor Cyan

$emptyFiles = Get-ChildItem -Path (Join-Path $RepoRoot 'src') -Recurse -File |
    Where-Object {
        $_.Length -eq 0 -and
        $sourceExtensions -contains $_.Extension -and
        $_.FullName -notmatch '\\(obj|bin)\\'
    }

Write-Host "Found $($emptyFiles.Count) zero-byte source files." -ForegroundColor Yellow

# Index local history by the absolute path each entry refers to.
Write-Host "Indexing local history ..." -ForegroundColor Cyan

$historyIndex = @{}

Get-ChildItem -Path $HistoryRoot -Recurse -Filter 'entries.json' | ForEach-Object {
    $entriesFile = $_
    try {
        $meta = Get-Content $entriesFile.FullName -Raw | ConvertFrom-Json
    }
    catch {
        return
    }

    if (-not $meta.resource) { return }

    # Convert the file:/// URI into a normalized local path key.
    $raw = $meta.resource -replace '^file:///', ''
    $path = [Uri]::UnescapeDataString($raw)
    $path = $path -replace '/', '\'
    $key = $path.ToLowerInvariant()

    $historyIndex[$key] = [pscustomobject]@{
        Directory = $entriesFile.DirectoryName
        Entries   = $meta.entries
    }
}

Write-Host "Indexed $($historyIndex.Count) history records." -ForegroundColor Yellow

$restorable = @()
$missing = @()

foreach ($file in $emptyFiles) {
    $key = $file.FullName.ToLowerInvariant()
    $record = $historyIndex[$key]

    if (-not $record) {
        $missing += $file.FullName
        continue
    }

    # Newest version that actually has content wins.
    $best = $record.Entries |
        Sort-Object -Property timestamp -Descending |
        ForEach-Object { Join-Path $record.Directory $_.id } |
        Where-Object { (Test-Path $_) -and ((Get-Item $_).Length -gt 0) } |
        Select-Object -First 1

    if (-not $best) {
        $missing += $file.FullName
        continue
    }

    $restorable += [pscustomobject]@{
        Target = $file.FullName
        Source = $best
        Bytes  = (Get-Item $best).Length
    }
}

Write-Host ""
Write-Host "Restorable: $($restorable.Count)" -ForegroundColor Green
Write-Host "No history:  $($missing.Count)" -ForegroundColor Red
Write-Host ""

$restorable |
    Select-Object Bytes, @{ Name = 'File'; Expression = { $_.Target.Substring($RepoRoot.Length + 1) } } |
    Sort-Object File |
    Format-Table -AutoSize |
    Out-String -Width 200 |
    Write-Host

if ($missing.Count -gt 0) {
    Write-Host "Files with no usable history entry:" -ForegroundColor Red
    $missing | ForEach-Object { Write-Host "  $($_.Substring($RepoRoot.Length + 1))" }
    Write-Host ""
}

if (-not $Apply) {
    Write-Host "Dry run only. Re-run with -Apply to restore the files above." -ForegroundColor Cyan
    return
}

foreach ($item in $restorable) {
    Copy-Item -Path $item.Source -Destination $item.Target -Force
    Write-Host "Restored $($item.Target.Substring($RepoRoot.Length + 1)) ($($item.Bytes) bytes)"
}

Write-Host ""
Write-Host "Restored $($restorable.Count) files." -ForegroundColor Green
