[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
function Find-MSBuild {
    # Get-Command may return several ApplicationInfo objects. Select one path.
    $vsRoot = $env:VSINSTALLDIR
    if ($vsRoot) {
        foreach ($relative in @('MSBuild\Current\Bin\amd64\MSBuild.exe','MSBuild\Current\Bin\MSBuild.exe')) {
            $candidate = Join-Path $vsRoot $relative
            if (Test-Path -LiteralPath $candidate -PathType Leaf) { return [string]$candidate }
        }
    }
    $cmd = Get-Command MSBuild.exe -CommandType Application -ErrorAction SilentlyContinue |
        Where-Object { $_.Source -and $_.Source -notmatch '\\Microsoft\.NET\\Framework(?:64)?\\' -and (Test-Path -LiteralPath $_.Source -PathType Leaf) } |
        Select-Object -First 1
    if ($cmd) { return [string]$cmd.Source }
    $folder = [Environment]::GetFolderPath('ProgramFilesX86')
    if (!$folder) { return }
    $vswhere = Join-Path $folder 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere -PathType Leaf) {
        $candidate = & $vswhere -latest -prerelease -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' |
            Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | Select-Object -First 1
        if ($candidate) { return [string]$candidate }
    }
}

$msbuild=Find-MSBuild
if (!$msbuild) { throw 'Mo Developer PowerShell hoac cai Visual Studio Build Tools va .NET Framework 4.8 targeting pack.' }
$archive=Join-Path $PSScriptRoot 'Release-Portable'
if (Test-Path $archive) { throw 'Thu muc Release-Portable da ton tai. Doi ten thu muc cu truoc khi tao ban moi.' }
& $msbuild (Join-Path $PSScriptRoot 'QuanLySanCauLong.sln') /t:Rebuild /p:Configuration=Release /m
if ($LASTEXITCODE -ne 0) { throw 'MSBuild that bai.' }
$bin=Join-Path $PSScriptRoot 'QuanLySanCauLong\bin\Release'
$null=New-Item -ItemType Directory -Path $archive
Copy-Item (Join-Path $bin '*') $archive -Recurse
Copy-Item (Join-Path $PSScriptRoot 'README.md') $archive
Copy-Item (Join-Path $PSScriptRoot 'Setup') $archive -Recurse
& powershell.exe -NoProfile -File (Join-Path $archive 'Setup.ps1') -RequireExe
if ($LASTEXITCODE -ne 0) { throw 'Kiem tra goi Release that bai.' }
Write-Host "Release: $archive"
