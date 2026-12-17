[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$runId = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$resultPath = Join-Path (Join-Path $project 'TestResults') $runId
$null = New-Item -ItemType Directory -Path $resultPath
$overview = Join-Path $resultPath 'TongHop.txt'

function Note([string]$Line) {
    $Line | Tee-Object -FilePath $overview -Append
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

function Confirm-TestAccess([string]$Server) {
    $connection = $null
    try {
        # Windows PowerShell 5.1 adapts IDictionary members as keys. Use
        # canonical SQL keywords explicitly, not CLR property names.
        $settings = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
        $settings['Data Source'] = $Server
        $settings['Initial Catalog'] = 'master'
        $settings['Integrated Security'] = $true
        $settings['Connect Timeout'] = 4
        $settings['Pooling'] = $false
        $connection = [System.Data.SqlClient.SqlConnection]::new($settings.get_ConnectionString())
        $connection.Open()
        $command = $connection.CreateCommand()
        try {
            $command.CommandTimeout = 4
            $command.CommandText = @"
SELECT CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE DATABASE')=1
 OR HAS_PERMS_BY_NAME(NULL,NULL,'CREATE ANY DATABASE')=1
 OR HAS_PERMS_BY_NAME(NULL,NULL,'ALTER ANY DATABASE')=1 THEN 1 ELSE 0 END
"@
            return ([int]$command.ExecuteScalar() -eq 1)
        } finally { $command.Dispose() }
    } catch {
        Add-Content -LiteralPath $overview -Value ("SQL check {0}: {1}" -f $Server,$_.Exception.GetBaseException().Message)
        return $false
    } finally {
        if ($connection) { $connection.Dispose() }
    }
}

function Get-LocalSqlCandidates {
    $localRegistry = @(
        'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions',
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Microsoft SQL Server Local DB\Installed Versions'
    )
    if (@($localRegistry | Where-Object { Test-Path -LiteralPath $_ }).Count) {
        '(localdb)\MSSQLLocalDB'
    }
    '.\SQLEXPRESS'
    '.'
    foreach ($key in @('HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL',
                       'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Microsoft SQL Server\Instance Names\SQL')) {
        $item = Get-Item -LiteralPath $key -ErrorAction SilentlyContinue
        if (!$item) { continue }
        foreach ($instance in $item.GetValueNames()) {
            if ($instance -match '^[a-zA-Z][a-zA-Z0-9_]{0,30}$' -and $instance -ne 'MSSQLSERVER') {
                '.\' + $instance
            }
        }
    }
}

$privateInstance = $null
$localdb = $null
$exitStatus = 0
try {
    Note "Run $runId"
    Note ('Windows: ' + [Environment]::OSVersion.Version + ' | PowerShell: ' + $PSVersionTable.PSVersion)
    Note "Results: $resultPath"
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'WindowsEvidence.csv') -Destination (Join-Path $resultPath 'WindowsEvidence.csv')
    $msbuild = Find-MSBuild
    if (!$msbuild -or $msbuild -isnot [string] -or !(Test-Path -LiteralPath $msbuild -PathType Leaf)) {
        Note '[W01][W02] Not Run: MSBuild.exe from Visual Studio or Build Tools was not found.'
        Note '[W03-W22] Not Run: application and test harness have not been built.'
        exit 2
    }
    Note "MSBuild: $msbuild"
    $fingerprint = @(Get-ChildItem -LiteralPath (Join-Path $project 'QuanLySanCauLong') -Recurse -File |
        Where-Object { $_.FullName -notmatch '\\(bin|obj|\.vs)\\' -and $_.Extension -in '.cs','.sql','.xml','.xsd','.xslt','.csproj','.config' })
    $fingerprint += @(Get-ChildItem -LiteralPath (Join-Path $project 'Database') -Filter '*.sql' -File)
    $fingerprint += @(Get-Item -LiteralPath (Join-Path $project 'QuanLySanCauLong.sln'),(Join-Path $PSScriptRoot 'WindowsIntegration.cs'),(Join-Path $PSScriptRoot 'WindowsIntegration.csproj'),$PSCommandPath,(Join-Path $PSScriptRoot 'Check-Windows.ps1'))
    $fingerprint | Sort-Object FullName | ForEach-Object {
        $itemPath = $_.FullName.Substring($project.Length + 1)
        [pscustomobject]@{ Path=$itemPath; SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
    } | Export-Csv -LiteralPath (Join-Path $resultPath 'Source-SHA256.csv') -NoTypeInformation -Encoding UTF8

    $server = $null
    $localdb = Find-LocalDB
    if ($localdb) {
        if ($localdb -isnot [string] -or !(Test-Path -LiteralPath $localdb -PathType Leaf)) { throw "Invalid LocalDB executable path." }
        Note "LocalDB: $localdb"
    }
    $enableFullDemo = $false
    if ($localdb) {
        $privateInstance = 'QLSCSubmission_' + [Guid]::NewGuid().ToString('N')
        & $localdb create $privateInstance | Out-File -FilePath (Join-Path $resultPath 'LocalDB.txt')
        if ($LASTEXITCODE -eq 0) {
            & $localdb start $privateInstance | Out-File -FilePath (Join-Path $resultPath 'LocalDB.txt') -Append
            if ($LASTEXITCODE -eq 0) {
                $candidate = '(localdb)\' + $privateInstance
                if (Confirm-TestAccess $candidate) {
                    $server = $candidate
                    $enableFullDemo = $true
                }
            }
        }
    }
    if (!$server) {
        foreach ($candidate in (Get-LocalSqlCandidates | Select-Object -Unique)) {
            if (Confirm-TestAccess $candidate) {
                $server = $candidate
                break
            }
        }
    }
    if ($server) { Note ("Test SQL: {0}; all harness writes use new, isolated catalogs." -f $server) }
    else { Note '[W03-W22] Not Run: no local SQL instance with permission to create a test catalog.' }
    if (!$enableFullDemo) { Note '[W04-W06] Isolated full demo seeding and upgrade Not Run: private LocalDB could not be provisioned.' }

    # Run Debug and Release even if the first configuration fails.
    $check = Join-Path $PSScriptRoot 'Check-Windows.ps1'
    foreach ($configuration in @('Debug','Release')) {
        $childArgs = @('-NoLogo','-NoProfile','-ExecutionPolicy','Bypass','-File',$check,
                       '-Configuration',$configuration,'-MSBuildPath',$msbuild)
        if ($server) { $childArgs += @('-TestServer',$server) } else { $childArgs += '-BuildOnly' }
        if ($enableFullDemo) { $childArgs += @('-IncludeDemo','-LocalDBPath',$localdb) }
        $log = Join-Path $resultPath ($configuration + '.log')
        $prior = $ErrorActionPreference
        try {
            $ErrorActionPreference = 'Continue'
            & powershell.exe @childArgs 2>&1 | Tee-Object -FilePath $log
            $childExit = $LASTEXITCODE
        } finally { $ErrorActionPreference = $prior }
        Note ("{0} exit code: {1}; review {0}.log for individual assertions." -f $configuration,$childExit)
        if ($childExit -ne 0) { $exitStatus = 1 }
    }
    if (!$server -and $exitStatus -eq 0) { $exitStatus = 2 }
    Note 'Manual UI, DPI, external EXE launch and machine-transfer checks require separate evidence. See WindowsEvidence.csv.'
} catch {
    Note ('Runner failed: ' + $_.Exception.GetBaseException().Message)
    $exitStatus = 1
} finally {
    if ($privateInstance -and $localdb) {
        $reported = $ErrorActionPreference
        try {
            $ErrorActionPreference = 'Continue'
            & $localdb stop $privateInstance 2>&1 | Out-File -FilePath (Join-Path $resultPath 'LocalDB.txt') -Append
            Note "Private test instance retained: $privateInstance."
        } finally { $ErrorActionPreference = $reported }
    }
    Note "Results: $resultPath"
}
exit $exitStatus
