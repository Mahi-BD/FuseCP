FuseCP Portal - UI Redesign update package
==========================================

What it is
----------
A drop-in update for the FuseCP WebPortal (FuseCP 2.0.x, .NET 10 portal):
modern list pages and forms, working modal close buttons, a new mail template
editor with live preview, logo upload on the Appearance & Branding page, a new
folder picker, a redesigned Web Site Properties page and a new sign-in page.
Optional: 15 new responsive e-mail templates.

Only the Portal is changed. Enterprise Server and Server are not touched.

Requirements
------------
- FuseCP Portal 2.0.x (the build that uses the bin_dotnet folder / .NET 10).
- Windows Server with IIS, PowerShell 5.1 or later, run as Administrator.

Install
-------
1. Extract the zip on the portal server.
2. Open PowerShell as Administrator in the extracted folder.
3. Preview what will be changed:
       .\Install-UIRedesign.ps1 -DryRun
4. Install:
       .\Install-UIRedesign.ps1
   The script finds the portal in IIS. If you have several, pass
       -PortalPath "C:\FuseCP\Portal" -AppPool "FuseCP Portal"
5. Optional - replace the system e-mail templates with the new designs:
       .\Install-UIRedesign.ps1 -ApplyMailTemplates -EnterpriseServerPath "C:\FuseCP\Enterprise Server"
   (or -ConnectionString "<FuseCP database connection string>")
6. Open the portal and press Ctrl+F5 once to refresh cached styles.

The script backs up every file it replaces into
    <portal parent folder>\FuseCP-UI-backup-<date-time>\
and, when templates are applied, exports the current templates there as
mail-templates-before.json.

Roll back
---------
    .\Uninstall-UIRedesign.ps1 -BackupPath "C:\FuseCP\FuseCP-UI-backup-<date-time>"
add  -RestoreMailTemplates -ConnectionString "..."  to restore the templates too.

Notes
-----
- The e-mail templates use placeholder branding ("Hosting Company",
  panel.hostingcompany.com, support@hostingcompany.com). Edit them under
  Configuration > Mail Templates, or change the constants in
  Tools/MailTemplates/Modern/build.py and regenerate.
- Uploaded logos are stored in <portal>\Uploads\Branding (the script gives
  the app pool account Modify rights on it).
- SHA256SUMS.txt lists a checksum for every file in the package.
