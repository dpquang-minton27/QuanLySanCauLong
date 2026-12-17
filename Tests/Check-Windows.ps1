param(
    [string]$TestServer,
    [ValidateSet('Debug','Release')][string]$Configuration='Debug',
    [switch]$IncludeDemo,
    [switch]$BuildOnly,
    [string]$MSBuildPath,
    [string]$LocalDBPath
)
$ErrorActionPreference='Stop'
if (!$BuildOnly -and [string]::IsNullOrWhiteSpace($TestServer)) {
    throw 'Specify a private test SQL instance via -TestServer, or use -BuildOnly.'
}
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

function Find-LocalDB {
    $cmd = Get-Command SqlLocalDB.exe -CommandType Application -ErrorAction SilentlyContinue |
        Where-Object { $_.Source -and (Test-Path -LiteralPath $_.Source -PathType Leaf) } |
        Select-Object -First 1
    if ($cmd) { return [string]$cmd.Source }
    $folders = @([Environment]::GetFolderPath('ProgramFiles'),[Environment]::GetFolderPath('ProgramFilesX86')) |
        Where-Object { $_ } | Select-Object -Unique
    foreach ($folder in $folders) {
        $hit = Resolve-Path (Join-Path $folder 'Microsoft SQL Server\*\Tools\Binn\SqlLocalDB.exe') -ErrorAction SilentlyContinue |
            Sort-Object -Property @{Expression={ if ($_.Path -match '\\Microsoft SQL Server\\(\d+)\\') { [int]$Matches[1] } else { 0 } }} -Descending |
            Select-Object -First 1
        if ($hit -and (Test-Path -LiteralPath $hit.Path -PathType Leaf)) { return [string]$hit.Path }
    }
}

if (!$MSBuildPath) { $MSBuildPath = Find-MSBuild }
if (!$MSBuildPath -or !(Test-Path -LiteralPath $MSBuildPath -PathType Leaf)) { throw 'MSBuild.exe not found. Open Developer PowerShell.' }
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $buildGroup = if ($Configuration -eq 'Debug') { 'W01' } else { 'W02' }
    Write-Host "[$buildGroup] MSBuild $Configuration"
    & $MSBuildPath .\QuanLySanCauLong.sln /m /t:Rebuild "/p:Configuration=$Configuration"
    if ($LASTEXITCODE -ne 0) { throw "Application build failed ($LASTEXITCODE)." }
    $app = Join-Path $root "QuanLySanCauLong\bin\$Configuration"
    foreach ($p in @('QuanLySanCauLong.exe','QuanLySanCauLong.exe.config','Database\01_CreateDatabase.sql',
        'Database\03_MigrationVanHanh.sql','DemoData\DatSan.xml','Research\DuongGiaHX.xml','Templates\DatSan.xlsx',
        'Schema\DatSan.xsd','Schema\BaoCaoDatSan.xsd','Schema\BaoCaoHoaDon.xsd','XSLT\ChiTietHoaDon.xslt')) {
        if (!(Test-Path (Join-Path $app $p))) { throw "Missing build output: $p" }
    }
    Write-Host "[$buildGroup] Build and application output checks completed"
    & $MSBuildPath .\Tests\WindowsIntegration.csproj /t:Rebuild "/p:Configuration=$Configuration"
    if ($LASTEXITCODE -ne 0) { throw "Test harness build failed ($LASTEXITCODE)." }
    if ($BuildOnly) {
        Write-Host '[W03-W22] Integration Not Run: build-only invocation.'
        exit 0
    }
    & .\Tests\bin\WindowsIntegration\WindowsIntegration.exe $TestServer
    if ($LASTEXITCODE -ne 0) { throw "SQL integration failed ($LASTEXITCODE)." }
    if ($IncludeDemo) {
        if (!$LocalDBPath) { $LocalDBPath = Find-LocalDB }
        if (!$LocalDBPath -or !(Test-Path -LiteralPath $LocalDBPath -PathType Leaf)) { throw 'SqlLocalDB.exe not found.' }
        $instance = 'QLSCVerify_' + [Guid]::NewGuid().ToString('N')
        & $LocalDBPath create $instance
        if ($LASTEXITCODE -ne 0) { throw "Cannot create private LocalDB test instance $instance." }
        try {
            & $LocalDBPath start $instance
            if ($LASTEXITCODE -ne 0) { throw "Cannot start private LocalDB test instance $instance." }
            & .\Tests\bin\WindowsIntegration\WindowsIntegration.exe ("(localdb)\" + $instance) --demo-isolated
            if ($LASTEXITCODE -ne 0) { throw "Demo integration failed ($LASTEXITCODE)." }
        } finally {
            & $LocalDBPath stop $instance
            Write-Host "Private test instance retained: $instance"
        }
    }
} finally {
    Pop-Location
}
