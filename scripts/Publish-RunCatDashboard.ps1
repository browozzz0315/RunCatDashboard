[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$scriptDirectory = (Resolve-Path -LiteralPath $PSScriptRoot).Path
$repositoryRoot = (Resolve-Path -LiteralPath (Join-Path $scriptDirectory '..')).Path
$projectPath = Join-Path $repositoryRoot 'src\RunCatDashboard.App\RunCatDashboard.App.csproj'
$artifactRoot = Join-Path $repositoryRoot 'artifacts\release'
$stagingPath = Join-Path $artifactRoot 'win-x64'
$packagePath = Join-Path $artifactRoot 'RunCatDashboard-v1-win-x64.zip'

function Assert-PathInsideRepository {
    param(
        [Parameter(Mandatory)]
        [string]$Path,
        [Parameter(Mandatory)]
        [string]$Root
    )

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $fullRoot = [System.IO.Path]::GetFullPath($Root).TrimEnd(
        [System.IO.Path]::DirectorySeparatorChar,
        [System.IO.Path]::AltDirectorySeparatorChar)
    $rootPrefix = $fullRoot + [System.IO.Path]::DirectorySeparatorChar

    if (-not $fullPath.Equals($fullRoot, [System.StringComparison]::OrdinalIgnoreCase) -and
        -not $fullPath.StartsWith($rootPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside the repository: $fullPath"
    }
}

function Get-ContaminationReason {
    param(
        [Parameter(Mandatory)]
        [string]$RelativePath
    )

    $normalizedPath = $RelativePath.Replace('\', '/')
    $fileName = [System.IO.Path]::GetFileName($normalizedPath)

    if ($fileName -match '(?i)^settings(?:[.-].*)?\.json$' -or
        $normalizedPath -match '(?i)(^|/)settings(/|$)') {
        return 'settings file'
    }

    if ($fileName -match '(?i)\.log(?:\..*)?$' -or
        $normalizedPath -match '(?i)(^|/)logs(/|$)') {
        return 'diagnostic log'
    }

    if ($normalizedPath -match '(?i)(^|/)animations(/|$)' -or
        $fileName -match '(?i)^custom-[0-9a-f]{32}') {
        return 'custom user animation'
    }

    if ($normalizedPath -match '(?i)(^|/)(tests?|test-results?|bin|obj|\.tokensave)(/|$)' -or
        $fileName -match '(?i)(^|[._-])(tests?|testhost|xunit|coverlet)([._-]|$)') {
        return 'test or build artifact'
    }

    if ($normalizedPath -match '(?i)(^|/)(\.git|\.worktrees|\.agents|\.codex|docs?|scripts?|src|assets|cats)(/|$)' -or
        $fileName -match '(?i)^(AGENTS\.md|README\.md)$' -or
        $fileName -match '(?i)\.(cs|xaml|csproj|slnx|ps1|psm1)$') {
        return 'repository-only source or metadata'
    }

    if ($normalizedPath -match '(?i)(^|/)(issue|worktree)[^/]*(/|$)' -or
        $fileName -match '(?i)(^|[-_.])(issue|worktree)([-_.]|$)') {
        return 'stale issue or worktree artifact'
    }

    return $null
}

function Get-StagingRelativePath {
    param(
        [Parameter(Mandatory)]
        [string]$StagingDirectory,
        [Parameter(Mandatory)]
        [string]$FilePath
    )

    $fullStagingDirectory = [System.IO.Path]::GetFullPath($StagingDirectory).Replace(
        [System.IO.Path]::AltDirectorySeparatorChar,
        [System.IO.Path]::DirectorySeparatorChar).TrimEnd(
            [System.IO.Path]::DirectorySeparatorChar,
            [System.IO.Path]::AltDirectorySeparatorChar)
    $fullFilePath = [System.IO.Path]::GetFullPath($FilePath).Replace(
        [System.IO.Path]::AltDirectorySeparatorChar,
        [System.IO.Path]::DirectorySeparatorChar)
    $stagingPrefix = $fullStagingDirectory + [System.IO.Path]::DirectorySeparatorChar

    if (-not $fullFilePath.StartsWith($stagingPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Validated file is outside the staging directory: $fullFilePath"
    }

    return $fullFilePath.Substring($stagingPrefix.Length).Replace(
        [System.IO.Path]::DirectorySeparatorChar,
        '/')
}

function Assert-CleanPackageDirectory {
    param(
        [Parameter(Mandatory)]
        [string]$Directory
    )

    $files = @(Get-ChildItem -LiteralPath $Directory -Recurse -Force -File)
    $violations = [System.Collections.Generic.List[string]]::new()
    foreach ($file in $files) {
        $relativePath = Get-StagingRelativePath $Directory $file.FullName
        $reason = Get-ContaminationReason $relativePath
        if ($null -ne $reason) {
            $violations.Add("$($relativePath): $reason")
        }
    }

    if ($violations.Count -gt 0) {
        throw "Package contamination detected:`n$($violations -join [Environment]::NewLine)"
    }

    return $files
}

if (-not (Test-Path -LiteralPath $projectPath -PathType Leaf)) {
    throw "Application project was not found: $projectPath"
}

Assert-PathInsideRepository $artifactRoot $repositoryRoot
Assert-PathInsideRepository $stagingPath $repositoryRoot
Assert-PathInsideRepository $packagePath $repositoryRoot

if (Test-Path -LiteralPath $stagingPath) {
    Remove-Item -LiteralPath $stagingPath -Recurse -Force
}
if (Test-Path -LiteralPath $packagePath) {
    Remove-Item -LiteralPath $packagePath -Force
}
New-Item -ItemType Directory -Path $stagingPath -Force | Out-Null

$publishArguments = @(
    'publish',
    $projectPath,
    '--configuration',
    'Release',
    '--runtime',
    'win-x64',
    '--self-contained',
    'true',
    '--output',
    $stagingPath,
    '-p:PublishTrimmed=false',
    '-p:PublishSingleFile=false',
    '-p:PublishReadyToRun=false'
)

Write-Host 'Publishing RunCatDashboard for win-x64...'
& dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$applicationPath = Join-Path $stagingPath 'RunCatDashboard.exe'
if (-not (Test-Path -LiteralPath $applicationPath -PathType Leaf)) {
    throw "Published application executable was not found: $applicationPath"
}

$stagingFiles = @(Assert-CleanPackageDirectory $stagingPath)
if ($stagingFiles.Count -eq 0) {
    throw "Published staging directory is empty: $stagingPath"
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $stagingPath,
    $packagePath,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false)

$archive = [System.IO.Compression.ZipFile]::OpenRead($packagePath)
try {
    $packageEntries = @($archive.Entries | Where-Object { -not $_.FullName.EndsWith('/') })
    $violations = [System.Collections.Generic.List[string]]::new()
    foreach ($entry in $packageEntries) {
        $reason = Get-ContaminationReason $entry.FullName
        if ($null -ne $reason) {
            $violations.Add("$($entry.FullName): $reason")
        }
    }

    if ($violations.Count -gt 0) {
        throw "Package archive contamination detected:`n$($violations -join [Environment]::NewLine)"
    }
}
finally {
    $archive.Dispose()
}

$stagingBytes = [int64](($stagingFiles | Measure-Object -Property Length -Sum).Sum)
$packageInfo = Get-Item -LiteralPath $packagePath

Write-Host "Staging directory: $stagingPath"
Write-Host "Package archive: $packagePath"
Write-Host "Staging file count: $($stagingFiles.Count)"
Write-Host "Staging total bytes: $stagingBytes"
Write-Host "Package file count: $($packageEntries.Count)"
Write-Host "Package size bytes: $($packageInfo.Length)"
Write-Host 'Package contamination validation: passed'
