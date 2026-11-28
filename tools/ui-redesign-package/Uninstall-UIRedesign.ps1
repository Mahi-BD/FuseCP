<#
.SYNOPSIS
    Rolls back the FuseCP Portal UI redesign using a backup made by Install-UIRedesign.ps1.

.EXAMPLE
    .\Uninstall-UIRedesign.ps1 -BackupPath "C:\FuseCP\FuseCP-UI-backup-20261128-101500"
.EXAMPLE
    .\Uninstall-UIRedesign.ps1 -BackupPath "..." -RestoreMailTemplates -ConnectionString "Server=...;Database=FuseCP;..."
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$BackupPath,
    [switch]$RestoreMailTemplates,
    [string]$ConnectionString
)
$ErrorActionPreference = 'Stop'
$manifestFile = Join-Path $BackupPath 'manifest.txt'
if (-not (Test-Path $manifestFile)) { Write-Host "No manifest.txt in $BackupPath" -ForegroundColor Red; exit 1 }

$lines  = Get-Content $manifestFile
$portal = ($lines | Where-Object { $_ -like 'portal=*' }) -replace '^portal=', ''
$bin    = ($lines | Where-Object { $_ -like 'bin=*' })    -replace '^bin=', ''
$pool   = ($lines | Where-Object { $_ -like 'pool=*' })   -replace '^pool=', ''
Write-Host "Restoring $portal from $BackupPath"

Import-Module WebAdministration -ErrorAction SilentlyContinue
$poolExists = (Get-Command Get-WebAppPoolState -ErrorAction SilentlyContinue) -and (Test-Path "IIS:\AppPools\$pool")
if ($poolExists -and (Get-WebAppPoolState $pool).Value -ne 'Stopped') { Stop-WebAppPool $pool; Start-Sleep 4 }
try {
    foreach ($l in $lines | Where-Object { $_ -match "^(replaced|added)`t" }) {
        $kind, $rel = $l -split "`t", 2
        $target = Join-Path $portal ($rel -replace '^bin_dotnet\\', "$bin\")
        if ($kind -eq 'replaced') { Copy-Item (Join-Path $BackupPath "files\$rel") $target -Force }
        elseif (Test-Path $target) { Remove-Item $target -Force }
    }
    Write-Host 'Files restored.'
}
finally { if ($poolExists) { Start-WebAppPool $pool } }

if ($RestoreMailTemplates) {
    $json = Join-Path $BackupPath 'mail-templates-before.json'
    if (-not (Test-Path $json)) { Write-Host 'No mail template backup in this folder.' -ForegroundColor Yellow; exit 0 }
    if (-not $ConnectionString) { Write-Host 'Pass -ConnectionString to restore the mail templates.' -ForegroundColor Red; exit 1 }
    $rows = Get-Content $json -Raw | ConvertFrom-Json
    $conn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString; $conn.Open()
    $tx = $conn.BeginTransaction()
    try {
        foreach ($r in $rows) {
            $cmd = $conn.CreateCommand(); $cmd.Transaction = $tx
            $cmd.CommandText = "UPDATE UserSettings SET PropertyValue=@v WHERE UserID=@u AND SettingsName=@s AND PropertyName=@p; IF @@ROWCOUNT=0 INSERT INTO UserSettings (UserID, SettingsName, PropertyName, PropertyValue) VALUES (@u,@s,@p,@v)"
            [void]$cmd.Parameters.AddWithValue('@u', [int]$r.UserID)
            [void]$cmd.Parameters.AddWithValue('@s', [string]$r.SettingsName)
            [void]$cmd.Parameters.AddWithValue('@p', [string]$r.PropertyName)
            [void]$cmd.Parameters.AddWithValue('@v', [string]$r.PropertyValue)
            [void]$cmd.ExecuteNonQuery()
        }
        $tx.Commit(); Write-Host ("Restored {0} mail template rows." -f $rows.Count)
    } catch { $tx.Rollback(); throw } finally { $conn.Close() }
}
