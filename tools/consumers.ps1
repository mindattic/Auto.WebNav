#Requires -Version 5.1
<#
.SYNOPSIS
    Lists every project in the workspace that consumes AutoWebNav or AutoWebNav.WebView2 as a NuGet
    package: repo, project, package and version, flagging anything below the current version in this
    repo's Directory.Build.props.

.DESCRIPTION
    Walks the workspace (by default the folder that holds this repo) for *.csproj files and reads their
    PackageReference items. A reference with no Version of its own (central package management) takes
    the version from the nearest Directory.Packages.props above it. A repo's projects come from
    `git ls-files`, so only tracked projects are listed and its asset and build trees are never walked;
    a folder that is not a repo is walked, skipping bin, obj, node_modules and other build output.
    AutoWebNav's own projects are not listed.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\consumers.ps1
    powershell -ExecutionPolicy Bypass -File tools\consumers.ps1 -Root D:\Projects -OutdatedOnly
#>
param([string]$Root = '', [switch]$OutdatedOnly)

$ErrorActionPreference = 'Stop'
$repoDir = Split-Path $PSScriptRoot
if (-not $Root) { $Root = Split-Path $repoDir }
$Root = (Resolve-Path $Root).Path.TrimEnd('\')

$packageIds = @('AutoWebNav', 'AutoWebNav.WebView2')
$skipDirs = @('bin', 'obj', 'node_modules', '.git', '.vs', '.idea', 'packages', 'Library', 'Temp',
    'Intermediate', 'Binaries', 'Saved', 'DerivedDataCache', 'artifacts')

[xml]$props = Get-Content (Join-Path $repoDir 'Directory.Build.props')
$currentText = @($props.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]

# Turns "5.0.0", "[4.0.0, )", "4.*" or "5.0.0-beta" into a comparable [version], or $null.
function ConvertTo-PackageVersion([string]$text) {
    if (-not $text) { return $null }
    $m = [regex]::Match($text, '\d+(\.\d+){0,3}')
    if (-not $m.Success) { return $null }
    $parts = $m.Value.Split('.')
    while ($parts.Count -lt 2) { $parts += '0' }
    return [version]($parts -join '.')
}
$current = ConvertTo-PackageVersion $currentText

# The tracked *.csproj files of the repo at $dir. Asking git reads its index instead of the disk, which
# is what keeps a workspace of Unity and Unreal trees to seconds.
function Get-TrackedProjects([string]$dir) {
    $paths = & git -C $dir -c core.quotepath=off ls-files -- '*.csproj'
    if ($LASTEXITCODE -ne 0) { Write-Warning "git could not list $dir"; return }
    foreach ($path in $paths) {
        if (@($path.Split('/') | Where-Object { $skipDirs -contains $_ }).Count) { continue }
        $full = Join-Path $dir $path.Replace('/', '\')
        if (Test-Path -LiteralPath $full) { Get-Item -LiteralPath $full }
    }
}

# Collects *.csproj under $dir: a repo below it answers through git, anything else is walked, pruning
# build-output folders and links.
function Find-Projects([string]$dir) {
    $items = Get-ChildItem -LiteralPath $dir -Force -ErrorAction SilentlyContinue
    foreach ($item in $items) {
        if ($item.PSIsContainer) {
            if ($skipDirs -contains $item.Name -or $item.Name.EndsWith('.worktrees')) { continue }
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
            if (Test-Path -LiteralPath (Join-Path $item.FullName '.git')) { Get-TrackedProjects $item.FullName }
            else { Find-Projects $item.FullName }
        } elseif ($item.Extension -eq '.csproj') {
            $item
        }
    }
}

# Reads the central PackageVersion for $id from the nearest Directory.Packages.props above $dir.
$centralCache = @{}
function Get-CentralVersion([string]$dir, [string]$id) {
    while ($dir -and $dir.Length -ge $Root.Length) {
        $file = Join-Path $dir 'Directory.Packages.props'
        if (Test-Path -LiteralPath $file) {
            if (-not $centralCache.ContainsKey($file)) {
                $map = @{}
                try {
                    [xml]$x = Get-Content -LiteralPath $file -Raw
                    foreach ($pv in $x.SelectNodes('//*[local-name()="PackageVersion"]')) {
                        $map[$pv.GetAttribute('Include')] = $pv.GetAttribute('Version')
                    }
                } catch { }
                $centralCache[$file] = $map
            }
            $v = $centralCache[$file][$id]
            if ($v) { return $v }
            return $null
        }
        $dir = Split-Path $dir
    }
    return $null
}

# The repo is the first folder under $Root on the project's path.
function Get-RepoName([string]$path) {
    $rel = $path.Substring($Root.Length).TrimStart('\')
    return $rel.Split('\')[0]
}

$rows = @()
foreach ($proj in Find-Projects $Root) {
    if ($proj.FullName.StartsWith($repoDir + '\', [StringComparison]::OrdinalIgnoreCase)) { continue }
    $content = Get-Content -LiteralPath $proj.FullName -Raw -ErrorAction SilentlyContinue
    if (-not $content -or $content -notmatch 'AutoWebNav') { continue }
    try { [xml]$xml = $content } catch { Write-Warning "Could not parse $($proj.FullName)"; continue }

    foreach ($ref in $xml.SelectNodes('//*[local-name()="PackageReference"]')) {
        $id = $ref.GetAttribute('Include')
        if (-not $id) { $id = $ref.GetAttribute('Update') }
        if ($packageIds -notcontains $id) { continue }

        $versionText = $ref.GetAttribute('Version')
        if (-not $versionText) { $versionText = $ref.GetAttribute('VersionOverride') }
        if (-not $versionText) {
            $child = $ref.SelectSingleNode('*[local-name()="Version" or local-name()="VersionOverride"]')
            if ($child) { $versionText = $child.InnerText.Trim() }
        }
        if (-not $versionText) { $versionText = Get-CentralVersion $proj.DirectoryName $id }

        $parsed = ConvertTo-PackageVersion $versionText
        $status = if (-not $parsed) { 'unknown' }
                  elseif ($current -and $parsed -lt $current) { 'OUTDATED' }
                  elseif ($current -and $parsed -gt $current) { 'ahead' }
                  else { 'current' }

        $rows += [pscustomobject]@{
            Repo    = Get-RepoName $proj.FullName
            Project = $proj.BaseName
            Package = $id
            Version = if ($versionText) { $versionText } else { '(none)' }
            Status  = $status
        }
    }
}

$rows = @($rows | Sort-Object Repo, Project, Package)
$outdated = @($rows | Where-Object { $_.Status -eq 'OUTDATED' })
$shown = if ($OutdatedOnly) { $outdated } else { $rows }

Write-Host "  AutoWebNav current version: $currentText (Directory.Build.props)" -ForegroundColor Cyan
Write-Host "  Scanned: $Root" -ForegroundColor Gray
if ($shown.Count -eq 0) {
    Write-Host '  No matching consumers found.' -ForegroundColor Gray
} else {
    $shown | Format-Table -AutoSize | Out-String -Width 200 | Out-Host
}
$repoCount = @($rows | Select-Object -ExpandProperty Repo -Unique).Count
$color = if ($outdated.Count) { 'Yellow' } else { 'Green' }
Write-Host "  $($rows.Count) reference(s) in $repoCount repo(s); $($outdated.Count) below $currentText." -ForegroundColor $color
