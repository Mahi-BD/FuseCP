<#
.SYNOPSIS
    Installs the FuseCP Portal UI redesign onto an existing FuseCP 2.0.x portal.

.DESCRIPTION
    - Finds the FuseCP Portal folder (or use -PortalPath).
    - Backs up every file it is going to replace into a timestamped folder
      (Uninstall-UIRedesign.ps1 restores from it).
    - Stops the portal application pool, copies the new files, prepares the
      logo upload folder (Uploads\Branding) and starts the pool again.
    - Optional: -ApplyMailTemplates replaces the system (UserID = 1) e-mail
      templates with the new responsive designs. The current templates are
      exported to the backup folder first.

.EXAMPLE
    .\Install-UIRedesign.ps1
.EXAMPLE
    .\Install-UIRedesign.ps1 -PortalPath "C:\FuseCP\Portal" -AppPool "FuseCP Portal"
.EXAMPLE
    .\Install-UIRedesign.ps1 -ApplyMailTemplates -EnterpriseServerPath "C:\FuseCP\Enterprise Server"
.EXAMPLE
    .\Install-UIRedesign.ps1 -DryRun
#>
[CmdletBinding()]
param(
    [string]$PortalPath,
    [string]$AppPool,
    [switch]$ApplyMailTemplates,
    [string]$EnterpriseServerPath,
    [string]$ConnectionString,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$here  = Split-Path -Parent $MyInvocation.MyCommand.Path
$files = Join-Path $here 'files'
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'

function Info($m)  { Write-Host "  $m" }
function Step($m)  { Write-Host ""; Write-Host "==> $m" -ForegroundColor Cyan }
function Fail($m)  { Write-Host "ERROR: $m" -ForegroundColor Red; exit 1 }

# ------------------------------------------------------------------ checks --
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin -and -not $DryRun) { Fail 'Run this script from an elevated (Administrator) PowerShell.' }
if (-not (Test-Path $files)) { Fail "Package folder 'files' not found next to the script." }

Import-Module WebAdministration -ErrorAction SilentlyContinue

Step 'Locating the FuseCP Portal'
if (-not $PortalPath) {
    $candidates = @()
    if (Get-Command Get-Website -ErrorAction SilentlyContinue) {
        foreach ($s in Get-Website) {
            $p = [Environment]::ExpandEnvironmentVariables($s.physicalPath)
            if (Test-Path (Join-Path $p 'DesktopModules\FuseCP')) { $candidates += [pscustomobject]@{ Path = $p; Pool = $s.applicationPool; Site = $s.name } }
        }
    }
    foreach ($p in 'C:\FuseCP\Portal', 'C:\FuseCP\FuseCP.WebPortal', 'C:\SolidCP\Portal') {
        if ((Test-Path (Join-Path $p 'DesktopModules\FuseCP')) -and -not ($candidates.Path -contains $p)) { $candidates += [pscustomobject]@{ Path = $p; Pool = $null; Site = $null } }
    }
    if ($candidates.Count -eq 0) { Fail 'Could not find the portal. Pass -PortalPath "<folder that contains DesktopModules\FuseCP>".' }
    if ($candidates.Count -gt 1)  { $candidates | Format-Table | Out-String | Write-Host; Fail 'More than one portal found. Pass -PortalPath.' }
    $PortalPath = $candidates[0].Path
    if (-not $AppPool) { $AppPool = $candidates[0].Pool }
}
if (-not (Test-Path (Join-Path $PortalPath 'DesktopModules\FuseCP'))) { Fail "$PortalPath is not a FuseCP Portal folder." }
if (-not $AppPool) { $AppPool = 'FuseCP Portal' }
Info "Portal folder : $PortalPath"
Info "App pool      : $AppPool"

$bin = if (Test-Path (Join-Path $PortalPath 'bin_dotnet')) { 'bin_dotnet' } else { 'bin' }
Info "Assemblies in : $bin"

# ------------------------------------------------------------- file list --
$list = Get-ChildItem $files -Recurse -File | ForEach-Object { $_.FullName.Substring($files.Length + 1) }
Info ("{0} files to install" -f $list.Count)

$backup = Join-Path (Split-Path $PortalPath -Parent) ("FuseCP-UI-backup-" + $stamp)
if ($DryRun) {
    Step 'Dry run - nothing will be changed'
    $list | ForEach-Object { Info $_ }
    Info "Backup would go to $backup"
    exit 0
}

# ---------------------------------------------------------------- backup --
Step "Backing up current files to $backup"
New-Item -ItemType Directory -Force $backup | Out-Null
$manifest = @()
foreach ($rel in $list) {
    $target = Join-Path $PortalPath ($rel -replace '^bin_dotnet\\', "$bin\")
    $dst = Join-Path $backup 'files' | Join-Path -ChildPath $rel
    if (Test-Path $target) {
        New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
        Copy-Item $target $dst -Force
        $manifest += "replaced`t$rel"
    } else {
        $manifest += "added`t$rel"
    }
}
@("portal=$PortalPath", "bin=$bin", "pool=$AppPool") + $manifest | Set-Content (Join-Path $backup 'manifest.txt') -Encoding UTF8
Info ("backed up {0} existing files" -f ($manifest | Where-Object { $_ -like 'replaced*' }).Count)

# ------------------------------------------------------------------ copy --
Step 'Installing files'
$poolExists = (Get-Command Get-WebAppPoolState -ErrorAction SilentlyContinue) -and (Test-Path "IIS:\AppPools\$AppPool")
if ($poolExists) { Info "stopping app pool '$AppPool'"; if ((Get-WebAppPoolState $AppPool).Value -ne 'Stopped') { Stop-WebAppPool $AppPool }; Start-Sleep 4 }
else { Write-Warning "App pool '$AppPool' not found - files will be copied without restarting it." }

try {
    foreach ($rel in $list) {
        $target = Join-Path $PortalPath ($rel -replace '^bin_dotnet\\', "$bin\")
        New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
        Copy-Item (Join-Path $files $rel) $target -Force
    }
    Info 'files copied'

    # logo uploads (Appearance & Branding page)
    $up = Join-Path $PortalPath 'Uploads\Branding'
    New-Item -ItemType Directory -Force $up | Out-Null
    if ($poolExists) {
        $acct = "IIS AppPool\$AppPool"
        $ident = (Get-ItemProperty "IIS:\AppPools\$AppPool").processModel
        if ($ident.identityType -eq 'SpecificUser' -and $ident.userName) { $acct = $ident.userName }
        elseif ($ident.identityType -eq 'NetworkService') { $acct = 'NETWORK SERVICE' }
        elseif ($ident.identityType -eq 'LocalSystem') { $acct = 'SYSTEM' }
        & icacls $up /grant ("{0}:(OI)(CI)M" -f $acct) /T /Q | Out-Null
        Info "Uploads\Branding ready (Modify for $acct)"
    }
}
finally {
    if ($poolExists) { Start-WebAppPool $AppPool; Info "app pool '$AppPool' started" }
}

# --------------------------------------------------------- mail templates --
if ($ApplyMailTemplates) {
    Step 'Applying new e-mail templates'
    if (-not $ConnectionString) {
        if (-not $EnterpriseServerPath) {
            foreach ($p in 'C:\FuseCP\Enterprise Server', 'C:\FuseCP\EnterpriseServer', 'C:\FuseCP\FuseCP.EnterpriseServer') { if (Test-Path (Join-Path $p 'web.config')) { $EnterpriseServerPath = $p; break } }
        }
        if (-not $EnterpriseServerPath) { Fail 'Pass -EnterpriseServerPath or -ConnectionString to apply the mail templates.' }
        [xml]$cfg = Get-Content (Join-Path $EnterpriseServerPath 'web.config')
        $node = $cfg.configuration.connectionStrings.add | Where-Object { $_.name -eq 'EnterpriseServer' } | Select-Object -First 1
        if (-not $node) { Fail "No 'EnterpriseServer' connection string in $EnterpriseServerPath\web.config." }
        $ConnectionString = $node.connectionString
    }
    $conn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
    $conn.Open()
    try {
        $cmd = $conn.CreateCommand()
        $cmd.CommandText = "SELECT UserID, SettingsName, PropertyName, CAST(PropertyValue AS nvarchar(max)) AS PropertyValue FROM UserSettings WHERE UserID = 1 AND SettingsName LIKE '%Letter'"
        $t = New-Object System.Data.DataTable; $t.Load($cmd.ExecuteReader())
        $t | Select-Object UserID, SettingsName, PropertyName, PropertyValue | ConvertTo-Json -Depth 3 | Set-Content (Join-Path $backup 'mail-templates-before.json') -Encoding UTF8
        Info ("exported {0} current template rows" -f $t.Rows.Count)

        $sql = [IO.File]::ReadAllText((Join-Path $here 'mail-templates\apply-modern-mail-templates.sql'), [Text.Encoding]::UTF8)
        $tx = $conn.BeginTransaction()
        $cmd = $conn.CreateCommand(); $cmd.Transaction = $tx; $cmd.CommandTimeout = 120; $cmd.CommandText = $sql
        try { [void]$cmd.ExecuteNonQuery(); $tx.Commit(); Info 'templates applied' }
        catch { $tx.Rollback(); throw }
    }
    finally { $conn.Close() }
}

Step 'Done'
Info "Backup: $backup"
Info "To roll back: .\Uninstall-UIRedesign.ps1 -BackupPath `"$backup`""
Info 'Clear the browser cache (Ctrl+F5) the first time you open the portal.'
