[CmdletBinding()]
param(
    [switch]$InstallLocalDb,
    [string]$LocalDbInstaller,
    [switch]$OpenDownloadPages,
    [switch]$RequireExe
)
$ErrorActionPreference = 'Stop'
$localDbHelp = 'https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb'
$frameworkHelp = 'https://dotnet.microsoft.com/download/dotnet-framework/net48'
$registry = @(
    'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Microsoft SQL Server Local DB\Installed Versions'
)
function Has-LocalDb {
    foreach ($key in $registry) {
        if ((Test-Path $key) -and (Get-ChildItem $key | Select-Object -First 1)) { return $true }
    }
    return $false
}
$release = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue).Release
$frameworkOk = $release -ge 528040
if (!$frameworkOk) {
    Write-Warning 'Thieu .NET Framework 4.8 tro len.'
    Write-Host $frameworkHelp
    if ($OpenDownloadPages) { Start-Process $frameworkHelp }
}
$local = Has-LocalDb
if (!$local) {
    Write-Host 'Chua phat hien LocalDB. Neu da co SQL Server, ung dung se thu ket noi SQL Server.'
    Write-Host $localDbHelp
    if ($OpenDownloadPages) { Start-Process $localDbHelp }
}
if (!$local -and $InstallLocalDb) {
    if (!$LocalDbInstaller) { throw 'Chi dinh tep SqlLocalDB.msi tai tu Microsoft qua -LocalDbInstaller.' }
    $msi = (Resolve-Path -LiteralPath $LocalDbInstaller).Path
    if ([IO.Path]::GetFileName($msi) -ine 'SqlLocalDB.msi') { throw 'Tep can co ten SqlLocalDB.msi.' }
    $signature = Get-AuthenticodeSignature -LiteralPath $msi
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|,\s*)O=Microsoft Corporation(,|$)') {
        throw 'Tep MSI can co chu ky Microsoft hop le.'
    }
    $principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Mo PowerShell bang Run as administrator de cai LocalDB.' }
    if ((Read-Host 'Cai LocalDB tu tep da kiem tra? Go CO de chap thuan') -ceq 'CO') {
        $process = Start-Process msiexec.exe -ArgumentList @('/i', ('"' + $msi + '"')) -Wait -PassThru
        if ($process.ExitCode -eq 3010) { Write-Warning 'Khoi dong lai Windows de hoan tat.' }
        elseif ($process.ExitCode -ne 0) { throw "MSI tra ma $($process.ExitCode)." }
        $local = Has-LocalDb
    }
}
$data = Join-Path $env:LOCALAPPDATA 'QuanLySanCauLong'
$null = New-Item -ItemType Directory -Path $data -Force
$probe = Join-Path $data ("setup-" + [Guid]::NewGuid().ToString('N') + '.tmp')
try { [IO.File]::WriteAllText($probe, 'write probe') } finally { if (Test-Path $probe) { Remove-Item -LiteralPath $probe } }

$exe = Join-Path $PSScriptRoot 'QuanLySanCauLong.exe'
if ($RequireExe -or (Test-Path $exe)) {
    foreach ($file in @('QuanLySanCauLong.exe','QuanLySanCauLong.exe.config','Database\01_CreateDatabase.sql','Database\06_KiemTraCauTruc.sql',
                        'Database\07_PhienBan.sql','BootstrapData\Manifest.xml','DemoData\DatSan.xml','Schema\Bootstrap_Manifest.xsd','XSLT\HoaDon.xslt',
                        'Resources\AppIcon.ico','Research\DuongGiaHX.xml')) {
        if (!(Test-Path (Join-Path $PSScriptRoot $file))) { throw "Thieu tai nguyen chay: $file" }
    }
}
if (!$frameworkOk) { exit 2 }
Write-Host 'Kiem tra runtime va thu muc ghi xong. SQL se duoc thu khi ung dung khoi dong.'
