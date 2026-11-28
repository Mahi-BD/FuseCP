# FuseCP Portal — UI Redesign

A modern, consistent look for the FuseCP WebPortal: aligned list pages, cleaner
forms, working dialogs, a mail-template editor with live preview, logo upload,
a new folder picker, a redesigned Web Site Properties page and a new sign-in
page. Light and dark themes, phone-friendly layouts.

> Branch: `ui-redesign` · Package: `FuseCP-Portal-UI-Redesign-2.0.0-ui.1.zip`
> (see [Releases](https://github.com/Mahi-BD/FuseCP/releases)) · Portal only —
> Enterprise Server and Server are unchanged.

---

## Contents

- [What's new](#whats-new)
- [Screenshots](#screenshots)
- [Install the update package](#install-the-update-package)
- [Roll back](#roll-back)
- [E-mail templates](#e-mail-templates)
- [For developers](#for-developers)
- [Known limitations](#known-limitations)

---

## What's new

| Area | Change |
| --- | --- |
| **Sign-in** | Split layout with a brand panel, labelled fields with icons, show/hide password, “Remember me” and “Forgot password?” on one row, full-width sign-in button, compact language/theme pickers. Matching Forgot Password and verification-code screens. |
| **List pages** | Checkbox and status-icon columns line up under the card icon, the create button sits on the title line, names left / actions right, the current page number is visible, a clean quota footer. Same layout on all list pages. |
| **Dialogs** | The header close (✕) button works in every modal; one consistent 8 px gap between buttons in every button bar. |
| **Forms** | Labels centred on the field line; Edit Hosting Plan quota groups as cards with the counters on one line. |
| **Web Site Properties** | Site name, IP and *Add Web Site Pointer* on one line, slim pointer list, status card with coloured state dots and compact start/stop buttons, equal-height header cards, Home Folder tab as cards (security, authentication, compression, default documents), Delete on the left and Save on the right. Fixed: *Save* buttons lost their labels after any postback. |
| **Folder picker** | Folder icon + caret on the input; dropdown panel with chevrons, folder icons, full-row hover and a highlighted selection (24 pages use it). |
| **Mail templates** | Editor with a settings grid, enable switch, HTML / Text / SMS tabs, live preview (desktop / mobile) with sample data, and click-to-insert template variables. |
| **E-mail designs** | 15 new responsive, e-mail-client-safe templates (optional). |
| **Appearance & Branding** | Real logo upload (PNG, JPG, GIF, WebP up to 1 MB, content-checked) with a live preview on dark and light backgrounds, or keep using a URL. |

## Screenshots

### Sign-in
| Light | Dark | Phone |
| --- | --- | --- |
| ![Sign-in](images/01-sign-in.png) | ![Sign-in dark](images/01b-sign-in-dark.png) | ![Sign-in phone](images/01c-sign-in-phone.png) |

### Account and hosting space
![Account home](images/02-account-home.png)
![Hosting space](images/03-hosting-space.png)

### List pages
![Web sites list](images/04-web-sites-list.png)
![Customers list](images/05-customers-list.png)

### Web Site Properties
![Web Site Properties](images/06-web-site-properties.png)

Dark theme:

![Web Site Properties dark](images/12-web-site-properties-dark.png)

### Folder picker
![Folder picker](images/07-folder-picker.png)

### Edit Hosting Plan
![Edit hosting plan](images/08-edit-hosting-plan.png)

### Mail template editor
![Mail template editor](images/09-mail-template-editor.png)

### Appearance & Branding (logo upload)
![Appearance and branding](images/10-appearance-branding.png)

### Dialogs
![Modal dialog](images/11-modal-dialog.png)

### Phone
<img src="images/13-phone-web-sites.png" alt="Web sites on a phone" width="320">

### New e-mail templates
| Account summary | Password reset code |
| --- | --- |
| ![Account summary e-mail](images/14-email-account-summary.png) | ![Reset code e-mail](images/15-email-reset-code.png) |

---

## Install the update package

**Requirements:** FuseCP Portal 2.0.x (.NET 10 portal, `bin_dotnet` folder),
Windows Server with IIS, PowerShell 5.1+, run as Administrator.

1. Download `FuseCP-Portal-UI-Redesign-2.0.0-ui.1.zip` from the release and
   check it against the `.sha256` file.
2. Extract it on the portal server and open an **elevated** PowerShell in the
   extracted folder.
3. Preview the changes:
   ```powershell
   .\Install-UIRedesign.ps1 -DryRun
   ```
4. Install:
   ```powershell
   .\Install-UIRedesign.ps1
   ```
   The script finds the portal in IIS. With more than one portal, pass
   `-PortalPath "C:\FuseCP\Portal" -AppPool "FuseCP Portal"`.
5. *(Optional)* apply the new e-mail templates:
   ```powershell
   .\Install-UIRedesign.ps1 -ApplyMailTemplates -EnterpriseServerPath "C:\FuseCP\Enterprise Server"
   # or: -ConnectionString "<FuseCP database connection string>"
   ```
6. Open the portal and press **Ctrl+F5** once.

What the installer does:

- backs up every file it replaces to `<portal parent>\FuseCP-UI-backup-<date-time>\`
  (with a `manifest.txt`);
- stops the portal app pool, copies the files, starts the pool again;
- creates `<portal>\Uploads\Branding` and gives the app pool account Modify rights
  (needed for logo upload);
- with `-ApplyMailTemplates`: exports the current templates to
  `mail-templates-before.json` in the backup folder, then applies the new ones in
  one transaction.

## Roll back

```powershell
.\Uninstall-UIRedesign.ps1 -BackupPath "C:\FuseCP\FuseCP-UI-backup-<date-time>"
# also restore the e-mail templates:
.\Uninstall-UIRedesign.ps1 -BackupPath "..." -RestoreMailTemplates -ConnectionString "..."
```

## E-mail templates

- Source of truth: [`FuseCP/Sources/Tools/MailTemplates/Modern/build.py`](../../FuseCP/Sources/Tools/MailTemplates/Modern/build.py).
  It writes one `.html` per template and `apply-modern-mail-templates.sql`.
- Branding placeholders (*Hosting Company*, `panel.hostingcompany.com`,
  `support@hostingcompany.com`) are constants at the top of `build.py` — change
  them and run `python3 build.py`, or edit each template in
  *Configuration → Mail Templates*.
- Template rules: a literal `#` must be written `##` (the engine evaluates
  `#expr#`), so no numeric HTML entities. *Enterprise Solution Report* is sent
  without evaluation, so the generator writes plain `#` there.
- All templates were evaluated with FuseCP's own template engine
  (`FuseCP.Templates`) for both branches of every condition.

## For developers

| What | Where |
| --- | --- |
| Theme styles (edit this) | `App_Themes/Default/Styles/modern.less` → compiled into `main.css` (never edit `main.css` by hand) |
| Shell / modal helpers | `App_Themes/Default/js/fcp-shell.js` (`fcpCloseModal`) |
| Mail-template editor | `App_Themes/Default/js/fcp-mailtemplates.js` |
| Sign-in | `App_Skins/Default/Login.ascx`, `DesktopModules/FuseCP/Login.ascx`, `LoginForgotPassword.ascx` |
| Folder picker | `DesktopModules/FuseCP/UserControls/FileLookup.ascx` |
| Web Site Properties | `WebSitesEditSite.ascx`, `WebSitesHomeFolderControl.ascx` |
| Save/Save & Exit fix | `UserControls/ItemButtonPanel.ascx.cs` |
| Logo upload | `SettingsAppearanceBranding.ascx(.cs)` |
| Update package | `tools/ui-redesign-package/` (`build-package.sh`, install/uninstall scripts) |

Build the package:

```bash
cd FuseCP/Sources/FuseCP.WebPortal/DesktopModules/FuseCP
dotnet build FuseCP.Portal.Modules.csproj -c Release
cd -; tools/ui-redesign-package/build-package.sh 2.0.0-ui.1
# -> artifacts/ui-redesign/FuseCP-Portal-UI-Redesign-2.0.0-ui.1.zip
```

All server control IDs used by code-behind are kept, so customised code keeps
working. The layout relies on CSS `:has()` (all current browsers).

## Known limitations

- This is a **portal update package**, not the full MSI installer — install
  FuseCP first, then apply the package.
- New wording on the sign-in page, folder picker header and Home Folder tab is
  English-only for now (existing translated strings are still used elsewhere).
- The two-step verification code screen and the Virtual Apps / Shared SSL pages
  that reuse the Home Folder layout were not visually tested.
- The e-mail templates are applied for the system account (UserID 1); resellers
  with their own templates keep theirs.
