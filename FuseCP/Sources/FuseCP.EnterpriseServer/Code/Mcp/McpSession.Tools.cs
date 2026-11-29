// Copyright (C) 2026 FuseCP
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

#if NETCOREAPP
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.Json.Nodes;
using FuseCP.Providers;
using FuseCP.Providers.Common;
using FuseCP.Providers.Database;
using FuseCP.Providers.FTP;
using FuseCP.Providers.OS;
using FuseCP.Providers.Web;

namespace FuseCP.EnterpriseServer.Mcp
{
	public partial class McpSession
	{
		List<Tool> BuildTools()
		{
			var t = new List<Tool>();
			const string Files = McpAccessController.ScopeFilesRead, FilesW = McpAccessController.ScopeFilesWrite,
				DbR = McpAccessController.ScopeDbRead, DbW = McpAccessController.ScopeDbWrite,
				Ftp = McpAccessController.ScopeFtp, Ssl = McpAccessController.ScopeSsl, Site = McpAccessController.ScopeSite;

			// ---------------------------------------------------------------- site
			Add(t, "site_info", null,
				"Overview of this web site: domains, bindings, folders, state, ASP.NET/PHP settings, SSL, available database engines and the scopes this token has.",
				null, null, a => SiteInfo(), readOnly: true);

			Add(t, "site_control", Site,
				"Start, stop or restart the web site, or start/stop/recycle its application pool. Use 'recycle_pool' after deploying a new .NET build.",
				P(("action", "enum:start|stop|restart|start_pool|stop_pool|recycle_pool", "What to do")),
				new[] { "action" }, SiteControl);

			Add(t, "site_set_aspnet", Site,
				"Set the classic ASP.NET (.NET Framework) version of the site's application pool. Values: '4I' = .NET 4.x integrated (recommended, also used for ASP.NET Core sites), '4' = 4.x classic, '2I' / '2' = 2.0-3.5, '' = none.",
				P(("version", "enum:4I|4|2I|2|", "ASP.NET version code")),
				new[] { "version" }, SetAspNet);

			Add(t, "site_configure_dotnet_core", Site,
				"Configure the site to run an ASP.NET Core / .NET (Core) 5-10 application through the IIS ASP.NET Core Module: writes/updates web.config in the web root. " +
				"The .NET Hosting Bundle for the target version must be installed on the web server. Upload the published app (dotnet publish output) into the web root first.",
				P(("main_dll", "string", "Main assembly in the web root for framework-dependent apps, e.g. MyApp.dll"),
				  ("process_path", "string", "Executable for self-contained apps, e.g. .\\MyApp.exe (instead of main_dll)"),
				  ("arguments", "string", "Extra command line arguments"),
				  ("hosting_model", "enum:inprocess|outofprocess", "Default inprocess"),
				  ("environment", "string", "ASPNETCORE_ENVIRONMENT value, default Production"),
				  ("env_vars", "object", "Extra environment variables as {\"NAME\":\"value\"}"),
				  ("stdout_log", "boolean", "Write stdout logs to .\\logs\\stdout (for troubleshooting startup errors)")),
				null, ConfigureDotNetCore);

			Add(t, "site_set_php", Site,
				"Set the PHP version handling the site. Call site_info to see the available versions.",
				P(("version", "string", "Value from site_info.php.available, or '' to disable PHP")),
				new[] { "version" }, SetPhp);

			Add(t, "site_update_settings", Site,
				"Change common IIS settings of the site home folder. Only the fields you pass are changed.",
				P(("default_documents", "string[]", "Default documents in priority order"),
				  ("directory_browsing", "boolean", "Enable directory browsing"),
				  ("parent_paths", "boolean", "Enable parent paths (classic ASP)"),
				  ("write_permissions", "boolean", "Enable IIS write permission"),
				  ("dynamic_compression", "boolean", "Enable dynamic compression"),
				  ("static_compression", "boolean", "Enable static compression"),
				  ("redirect_url", "string", "Redirect the whole site to this URL ('' removes the redirect)")),
				null, UpdateSettings);

			// ---------------------------------------------------------------- files
			Add(t, "files_list", Files,
				"List a folder. Paths are relative to the site folder ('/' = site folder, 'wwwroot' = public web root).",
				P(("path", "string", "Folder, default '/'"), ("mask", "string", "Optional file mask, e.g. *.config")),
				null, FilesList, readOnly: true);

			Add(t, "files_read", Files,
				$"Read (download) a file. Text files come back as text, binary files as base64. Max {MaxReadBytes / 1024 / 1024} MB per call: use offset/length to read large files in chunks.",
				P(("path", "string", "File path"), ("offset", "integer", "Start byte, default 0"), ("length", "integer", "Bytes to read, default all (up to the limit)"),
				  ("encoding", "enum:auto|text|base64", "Default auto")),
				new[] { "path" }, FilesRead, readOnly: true);

			Add(t, "files_write", FilesW,
				$"Create or overwrite (upload) a file. Pass text in 'content', or binary data in 'content_base64'. Max {MaxWriteBytes / 1024 / 1024} MB per call: for bigger files send the first chunk normally and the rest with append=true. Missing folders are created.",
				P(("path", "string", "File path"), ("content", "string", "Text content (UTF-8)"), ("content_base64", "string", "Binary content as base64"),
				  ("append", "boolean", "Append to the end of an existing file instead of replacing it")),
				new[] { "path" }, FilesWrite);

			Add(t, "files_create_folder", FilesW, "Create a folder (and missing parents).",
				P(("path", "string", "Folder path")), new[] { "path" }, FilesCreateFolder);

			Add(t, "files_delete", FilesW, "Delete files or folders (folders are deleted recursively).",
				P(("paths", "string[]", "Paths to delete")), new[] { "paths" }, FilesDelete, destructive: true);

			Add(t, "files_move", FilesW, "Move files/folders into another folder, or rename one item (pass new_name).",
				P(("paths", "string[]", "Items to move"), ("destination", "string", "Target folder"), ("new_name", "string", "Rename the single item in 'paths' to this name instead of moving")),
				new[] { "paths" }, FilesMove);

			Add(t, "files_copy", FilesW, "Copy files/folders into another folder.",
				P(("paths", "string[]", "Items to copy"), ("destination", "string", "Target folder")),
				new[] { "paths", "destination" }, FilesCopy);

			Add(t, "files_zip", FilesW, "Create a zip archive from files/folders (useful to download a whole folder in one go).",
				P(("paths", "string[]", "Items to add"), ("archive", "string", "Zip file to create, e.g. backup/site.zip")),
				new[] { "paths", "archive" }, FilesZip);

			Add(t, "files_unzip", FilesW, "Extract zip archives into the folder that contains them (useful after uploading a deployment package).",
				P(("paths", "string[]", "Zip files")), new[] { "paths" }, FilesUnzip);

			// ---------------------------------------------------------------- databases
			Add(t, "db_list", DbR,
				"List the databases and database users of this hosting space, with server addresses for connection strings.",
				null, null, a => DbList(), readOnly: true);

			Add(t, "db_query", DbR,
				$"Run a SQL query against a database of this hosting space using a database user's own credentials (the server enforces that user's permissions). Returns up to {MaxQueryRows} rows per result set.",
				P(("database", "string", "Database name or id from db_list"), ("username", "string", "Database user"), ("password", "string", "That user's password"),
				  ("sql", "string", "SQL text")),
				new[] { "database", "username", "password", "sql" }, a => DbQuery(a, false), readOnly: true);

			Add(t, "db_execute", DbW,
				"Execute SQL that changes data or schema (INSERT/UPDATE/CREATE TABLE/...) with a database user's credentials. Returns no rows.",
				P(("database", "string", "Database name or id"), ("username", "string", "Database user"), ("password", "string", "That user's password"),
				  ("sql", "string", "SQL text")),
				new[] { "database", "username", "password", "sql" }, a => DbQuery(a, true), destructive: true);

			Add(t, "db_create", DbW,
				"Create a new database in the hosting space (counts against the plan's quota). Optionally grant existing users access.",
				P(("engine", "string", "Resource group from site_info.database_engines, e.g. MsSQL2022 or MySQL8"), ("name", "string", "Database name"),
				  ("users", "string[]", "Existing database user names to grant access")),
				new[] { "engine", "name" }, DbCreate);

			Add(t, "db_user_create", DbW,
				"Create a database user and grant it access to databases.",
				P(("engine", "string", "Resource group, e.g. MsSQL2022"), ("username", "string", "User name"), ("password", "string", "Password"),
				  ("databases", "string[]", "Database names to grant access")),
				new[] { "engine", "username", "password" }, DbUserCreate);

			Add(t, "db_user_update", DbW,
				"Change a database user's password and/or the databases it can access.",
				P(("user", "string", "User name or id"), ("password", "string", "New password (optional)"),
				  ("databases", "string[]", "Full list of databases the user should access (optional)")),
				new[] { "user" }, DbUserUpdate);

			Add(t, "db_backup", DbW,
				"Back up a database into the site folder (default folder 'backups').",
				P(("database", "string", "Database name or id"), ("folder", "string", "Target folder, default backups"), ("zip", "boolean", "Zip the backup, default true")),
				new[] { "database" }, DbBackup);

			Add(t, "db_restore", DbW,
				"Restore a database from a backup file (.bak / .sql / .zip) that is in the site folder. Overwrites the current data.",
				P(("database", "string", "Database name or id"), ("file", "string", "Backup file path in the site folder")),
				new[] { "database", "file" }, DbRestore, destructive: true);

			Add(t, "db_delete", DbW, "Delete a database or a database user.",
				P(("database", "string", "Database name or id to delete"), ("user", "string", "Database user name or id to delete")),
				null, DbDelete, destructive: true);

			// ---------------------------------------------------------------- ftp
			Add(t, "ftp_list", Ftp, "List FTP accounts of this hosting space.", null, null, a => FtpList(), readOnly: true);

			Add(t, "ftp_create", Ftp, "Create an FTP account whose home folder is inside this site.",
				P(("username", "string", "Account name"), ("password", "string", "Password"), ("folder", "string", "Home folder in the site, default '/'"),
				  ("can_read", "boolean", "Default true"), ("can_write", "boolean", "Default true")),
				new[] { "username", "password" }, FtpCreate);

			Add(t, "ftp_update", Ftp, "Change an FTP account's password, folder, permissions or enabled state.",
				P(("account", "string", "Account name or id"), ("password", "string", "New password"), ("folder", "string", "New home folder in the site"),
				  ("can_read", "boolean", ""), ("can_write", "boolean", ""), ("enabled", "boolean", "")),
				new[] { "account" }, FtpUpdate);

			Add(t, "ftp_delete", Ftp, "Delete an FTP account.", P(("account", "string", "Account name or id")), new[] { "account" }, FtpDelete, destructive: true);

			// ---------------------------------------------------------------- ssl
			Add(t, "ssl_status", Ssl, "Show the SSL certificate installed on the site and pending requests.", null, null, a => SslStatus(), readOnly: true);

			Add(t, "ssl_install_letsencrypt", Ssl,
				"Issue and install a free Let's Encrypt certificate for the site's domains (HTTP-01 validation: the domains must already point to this server). Also used to fix an expired certificate.",
				P(("email", "string", "Contact e-mail for Let's Encrypt (the server's default is used when set)")),
				null, SslLetsEncrypt);

			Add(t, "ssl_install_pfx", Ssl, "Install a certificate from a PFX/P12 file (base64) with its password.",
				P(("pfx_base64", "string", "PFX file as base64"), ("pfx_file", "string", "Or: path of a .pfx file already uploaded to the site folder"), ("password", "string", "PFX password")),
				null, SslInstallPfx);

			Add(t, "ssl_delete", Ssl, "Remove the installed certificate from the site.", null, null, a => SslDelete(), destructive: true);

			return t;
		}

		// =================================================================== site

		object SiteInfo()
		{
			var site = LiveSite;
			var pointers = WebServerController.GetWebSitePointers(siteItemId);
			var phpAvailable = PhpChoices(site);

			SSLCertificate cert = null;
			try { cert = WebServerController.GetSiteCert(siteItemId); } catch { }

			ServerState state = ServerState.Unknown; AppPoolState pool = AppPoolState.Unknown;
			try { state = WebServerController.GetSiteState(siteItemId); } catch { }
			try { pool = WebServerController.GetAppPoolState(siteItemId); } catch { }

			return new
			{
				site = site.Name,
				site_id = siteItemId,
				domains = new[] { site.Name }.Concat(pointers.Select(p => p.DomainName)).Distinct().ToArray(),
				bindings = (site.Bindings ?? new ServerBinding[0]).Select(b => $"{b.Protocol}://{(string.IsNullOrEmpty(b.Host) ? "*" : b.Host)}:{b.Port} ({b.IP})").ToArray(),
				ip_address = site.SiteIPAddress,
				site_folder = "/",
				web_root = ToSitePath(site.ContentPath),
				redirect_url = site.HttpRedirect,
				state = state.ToString(),
				app_pool_state = pool.ToString(),
				aspnet = new { version = site.AspNetInstalled, available = AspNetChoices(site) },
				php = new { version = site.PhpInstalled, available = phpAvailable },
				default_documents = (site.DefaultDocs ?? "").Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries),
				ssl = cert == null || cert.id == 0 ? null : new { cert.Hostname, cert.FriendlyName, cert.ExpiryDate, cert.Installed },
				database_engines = DatabaseGroups(),
				ftp_available = HasGroup(ResourceGroups.Ftp),
				scopes = scopes.OrderBy(s => s).ToArray()
			};
		}

		List<string> PhpChoices(WebSite site)
		{
			var list = new List<string> { "" };
			if (QuotaEnabled(Quotas.WEB_PHP4)) list.Add("4");
			if (QuotaEnabled(Quotas.WEB_PHP5))
			{
				if (!string.IsNullOrEmpty(site.Php5VersionsInstalled))
					list.AddRange(site.Php5VersionsInstalled.Split('|').Select(v => "5|" + v.Split(';')[0]));
				else list.Add("5");
			}
			return list;
		}

		List<string> AspNetChoices(WebSite site)
		{
			var list = new List<string>();
			if (QuotaEnabled(Quotas.WEB_ASPNET40)) { if (site.IIs7) list.Add("4I"); list.Add("4"); }
			if (QuotaEnabled(Quotas.WEB_ASPNET20)) { if (site.IIs7) list.Add("2I"); list.Add("2"); }
			if (!site.IIs7) list.Add("");
			return list;
		}

		object SiteControl(JsonObject a)
		{
			string action = Str(a, "action", true);
			switch (action)
			{
				case "start": Check(WebServerController.ChangeSiteState(siteItemId, ServerState.Started), "Start site"); break;
				case "stop": Check(WebServerController.ChangeSiteState(siteItemId, ServerState.Stopped), "Stop site"); break;
				case "restart":
					Check(WebServerController.ChangeSiteState(siteItemId, ServerState.Stopped), "Stop site");
					Check(WebServerController.ChangeSiteState(siteItemId, ServerState.Started), "Start site");
					break;
				case "start_pool": Check(WebServerController.ChangeAppPoolState(siteItemId, AppPoolState.Started), "Start application pool"); break;
				case "stop_pool": Check(WebServerController.ChangeAppPoolState(siteItemId, AppPoolState.Stopped), "Stop application pool"); break;
				case "recycle_pool": Check(WebServerController.ChangeAppPoolState(siteItemId, AppPoolState.Recycle), "Recycle application pool"); break;
				default: throw Fail("Unknown action " + action);
			}
			return new
			{
				done = action,
				state = WebServerController.GetSiteState(siteItemId).ToString(),
				app_pool_state = WebServerController.GetAppPoolState(siteItemId).ToString()
			};
		}

		object SetAspNet(JsonObject a)
		{
			string version = Str(a, "version") ?? "";
			var site = LiveSite;
			var choices = AspNetChoices(site);
			if (!choices.Contains(version))
				throw Fail($"ASP.NET version '{version}' is not allowed by the hosting plan. Allowed: {string.Join(", ", choices.Select(c => c == "" ? "(none)" : c))}");
			site.AspNetInstalled = version;
			Check(WebServerController.UpdateWebSite(site), "Update web site");
			liveSite = null;
			return new { aspnet = LiveSite.AspNetInstalled };
		}

		object SetPhp(JsonObject a)
		{
			string version = Str(a, "version") ?? "";
			var site = LiveSite;
			var allowed = PhpChoices(site);
			if (!allowed.Contains(version))
				throw Fail($"PHP version '{version}' is not available. Available: {string.Join(", ", allowed.Select(v => v == "" ? "(none)" : v))}");
			site.PhpInstalled = version;
			Check(WebServerController.UpdateWebSite(site), "Update web site");
			liveSite = null;
			return new { php = LiveSite.PhpInstalled };
		}

		object UpdateSettings(JsonObject a)
		{
			var site = LiveSite;
			var docs = StrArray(a, "default_documents");
			if (docs.Length > 0) site.DefaultDocs = string.Join(",", docs);
			site.EnableDirectoryBrowsing = Bool(a, "directory_browsing") ?? site.EnableDirectoryBrowsing;
			site.EnableParentPaths = Bool(a, "parent_paths") ?? site.EnableParentPaths;
			site.EnableWritePermissions = Bool(a, "write_permissions") ?? site.EnableWritePermissions;
			site.EnableDynamicCompression = Bool(a, "dynamic_compression") ?? site.EnableDynamicCompression;
			site.EnableStaticCompression = Bool(a, "static_compression") ?? site.EnableStaticCompression;
			string redirect = Str(a, "redirect_url");
			if (redirect != null)
			{
				if (redirect.Length > 0 && !(redirect.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || redirect.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
					throw Fail("redirect_url must start with http:// or https://");
				site.HttpRedirect = redirect;
			}
			Check(WebServerController.UpdateWebSite(site), "Update web site");
			liveSite = null;
			var s = LiveSite;
			return new
			{
				default_documents = s.DefaultDocs,
				directory_browsing = s.EnableDirectoryBrowsing,
				parent_paths = s.EnableParentPaths,
				write_permissions = s.EnableWritePermissions,
				dynamic_compression = s.EnableDynamicCompression,
				static_compression = s.EnableStaticCompression,
				redirect_url = s.HttpRedirect
			};
		}

		object ConfigureDotNetCore(JsonObject a)
		{
			string mainDll = Str(a, "main_dll");
			string processPath = Str(a, "process_path");
			if (string.IsNullOrEmpty(mainDll) && string.IsNullOrEmpty(processPath))
				throw Fail("Pass main_dll (framework-dependent app) or process_path (self-contained app).");
			foreach (var v in new[] { mainDll, processPath })
				if (!string.IsNullOrEmpty(v) && (v.Contains("..") || v.Contains(':') || v.Contains('"') || v.Contains('<') ||
					v.StartsWith("\\") || v.StartsWith("/") || v.StartsWith(".\\\\") || v.Contains("\\\\")))
					throw Fail("main_dll / process_path must be a plain file name inside the web root.");

			string hostingModel = Str(a, "hosting_model") ?? "inprocess";
			if (hostingModel != "inprocess" && hostingModel != "outofprocess") throw Fail("hosting_model must be inprocess or outofprocess.");
			string env = Str(a, "environment") ?? "Production";
			bool stdout = Bool(a, "stdout_log") ?? false;
			string args = Str(a, "arguments") ?? "";

			string exe = string.IsNullOrEmpty(processPath) ? "dotnet" : processPath;
			string arguments = string.IsNullOrEmpty(processPath) ? (".\\" + mainDll.TrimStart('.', '\\', '/') + (args.Length > 0 ? " " + args : "")) : args;

			var envVars = new List<KeyValuePair<string, string>> { new("ASPNETCORE_ENVIRONMENT", env) };
			if (a["env_vars"] is JsonObject extra)
				foreach (var kv in extra) envVars.Add(new(kv.Key, kv.Value?.ToString() ?? ""));

			string webRoot = LiveSite.ContentPath;
			string configPath = webRoot.TrimEnd(sep) + sep + "web.config";
			var sb = new StringBuilder();
			sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
			sb.AppendLine("<configuration>");
			sb.AppendLine("  <location path=\".\" inheritInChildApplications=\"false\">");
			sb.AppendLine("    <system.webServer>");
			sb.AppendLine("      <handlers>");
			sb.AppendLine("        <add name=\"aspNetCore\" path=\"*\" verb=\"*\" modules=\"AspNetCoreModuleV2\" resourceType=\"Unspecified\" />");
			sb.AppendLine("      </handlers>");
			sb.Append("      <aspNetCore processPath=\"").Append(SecurityElement.Escape(exe)).Append("\" arguments=\"").Append(SecurityElement.Escape(arguments))
				.Append("\" stdoutLogEnabled=\"").Append(stdout ? "true" : "false").Append("\" stdoutLogFile=\".\\logs\\stdout\" hostingModel=\"").Append(hostingModel).AppendLine("\">");
			sb.AppendLine("        <environmentVariables>");
			foreach (var kv in envVars)
				sb.Append("          <environmentVariable name=\"").Append(SecurityElement.Escape(kv.Key)).Append("\" value=\"").Append(SecurityElement.Escape(kv.Value)).AppendLine("\" />");
			sb.AppendLine("        </environmentVariables>");
			sb.AppendLine("      </aspNetCore>");
			sb.AppendLine("    </system.webServer>");
			sb.AppendLine("  </location>");
			sb.AppendLine("</configuration>");

			// keep a copy of an existing web.config
			string backup = null;
			if (FilesController.FileExists(packageId, configPath))
			{
				backup = configPath + ".bak-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
				byte[] old = FilesController.GetFileBinaryContent(packageId, configPath);
				Check(FilesController.UpdateFileBinaryContent(packageId, backup, old), "Back up web.config");
			}
			Check(FilesController.UpdateFileBinaryContent(packageId, configPath, Encoding.UTF8.GetBytes(sb.ToString())), "Write web.config");
			if (stdout && !FilesController.DirectoryExists(packageId, webRoot.TrimEnd(sep) + sep + "logs"))
				FilesController.CreateFolder(packageId, webRoot.TrimEnd(sep) + sep + "logs");

			// ASP.NET Core Module needs an IIS 7+ pool; make sure ASP.NET isn't switched off on old setups
			var site = LiveSite;
			if (string.IsNullOrEmpty(site.AspNetInstalled) && AspNetChoices(site).Contains("4I"))
			{
				site.AspNetInstalled = "4I";
				Check(WebServerController.UpdateWebSite(site), "Update web site");
				liveSite = null;
			}
			try { WebServerController.ChangeAppPoolState(siteItemId, AppPoolState.Recycle); } catch { }

			return new
			{
				web_config = ToSitePath(configPath),
				previous_config_backup = backup == null ? null : ToSitePath(backup),
				process_path = exe,
				arguments,
				hosting_model = hostingModel,
				note = "Requires the matching .NET Hosting Bundle on the server. If the site shows HTTP 500.30/500.31, enable stdout_log and read wwwroot/logs."
			};
		}

		// =================================================================== files

		object FilesList(JsonObject a)
		{
			string path = ToPackagePath(Str(a, "path"));
			string mask = Str(a, "mask");
			var files = string.IsNullOrEmpty(mask) ? FilesController.GetFiles(packageId, path, true) : FilesController.GetFilesByMask(packageId, path, mask);
			if (files == null) throw Fail("Folder not found: " + ToSitePath(path));
			return new
			{
				path = ToSitePath(path),
				items = files.Select(f => new
				{
					name = f.Name,
					type = f.IsDirectory ? "folder" : "file",
					size = f.IsDirectory ? (long?)null : f.Size,
					modified = f.Changed
				}).ToArray()
			};
		}

		long FileSize(string packagePath)
		{
			var list = FilesController.GetFiles(packageId, ParentOf(packagePath), true);
			var f = list?.FirstOrDefault(x => !x.IsDirectory && string.Equals(x.Name, NameOf(packagePath), StringComparison.OrdinalIgnoreCase));
			if (f == null) throw Fail("File not found: " + ToSitePath(packagePath));
			return f.Size;
		}

		object FilesRead(JsonObject a)
		{
			string path = ToPackagePath(Str(a, "path", true));
			long size = FileSize(path);
			int offset = Math.Max(0, Int(a, "offset", 0));
			int length = Int(a, "length", (int)Math.Min(MaxReadBytes, Math.Max(0, size - offset)));
			length = Math.Min(length, MaxReadBytes);
			byte[] data = length <= 0 ? new byte[0] : FilesController.GetFileBinaryChunk(packageId, path, offset, length) ?? new byte[0];

			string mode = Str(a, "encoding") ?? "auto";
			bool asText = mode == "text" || (mode == "auto" && LooksLikeText(data));
			bool more = offset + data.Length < size;
			var header = new StringBuilder();
			header.Append("path: ").Append(ToSitePath(path)).Append(" | size: ").Append(size).Append(" bytes | offset: ").Append(offset)
				.Append(" | returned: ").Append(data.Length).Append(" bytes | encoding: ").Append(asText ? "text" : "base64");
			if (more) header.Append(" | MORE DATA: call again with offset=").Append(offset + data.Length);
			return header.ToString() + "\n\n" + (asText ? DecodeText(data) : Convert.ToBase64String(data));
		}

		static bool LooksLikeText(byte[] data)
		{
			int n = Math.Min(data.Length, 8000);
			for (int i = 0; i < n; i++) if (data[i] == 0) return false;
			try { new UTF8Encoding(false, true).GetString(data, 0, n > 3 && n < data.Length ? n - 3 : n); return true; }
			catch { return false; }
		}

		static string DecodeText(byte[] data)
		{
			if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF) return Encoding.UTF8.GetString(data, 3, data.Length - 3);
			return Encoding.UTF8.GetString(data);
		}

		object FilesWrite(JsonObject a)
		{
			string path = ToPackagePath(Str(a, "path", true));
			if (path.TrimEnd(sep).Equals(siteRoot, StringComparison.OrdinalIgnoreCase)) throw Fail("Path must be a file.");
			string text = Str(a, "content");
			string b64 = Str(a, "content_base64");
			byte[] data;
			if (b64 != null)
			{
				try { data = Convert.FromBase64String(b64); } catch (FormatException) { throw Fail("content_base64 is not valid base64."); }
			}
			else data = Encoding.UTF8.GetBytes(text ?? "");
			if (data.Length > MaxWriteBytes) throw Fail($"Chunk too large ({data.Length} bytes). Send at most {MaxWriteBytes} bytes per call and use append=true for the rest.");

			string parent = ParentOf(path);
			if (!FilesController.DirectoryExists(packageId, parent)) Check(FilesController.CreateFolder(packageId, parent), "Create folder");

			bool append = Bool(a, "append") ?? false;
			if (append) Check(FilesController.AppendFileBinaryChunk(packageId, path, data), "Append to file");
			else Check(FilesController.UpdateFileBinaryContent(packageId, path, data), "Write file");
			return new { path = ToSitePath(path), written = data.Length, appended = append, size = FileSize(path) };
		}

		object FilesCreateFolder(JsonObject a)
		{
			string path = ToPackagePath(Str(a, "path", true));
			if (FilesController.DirectoryExists(packageId, path)) return new { path = ToSitePath(path), created = false, note = "already exists" };
			// create parents one by one
			string current = siteRoot;
			foreach (var part in path.Substring(siteRoot.Length).Split(new[] { sep }, StringSplitOptions.RemoveEmptyEntries))
			{
				current = current + sep + part;
				if (!FilesController.DirectoryExists(packageId, current)) Check(FilesController.CreateFolder(packageId, current), "Create folder");
			}
			return new { path = ToSitePath(path), created = true };
		}

		string[] PathsArg(JsonObject a, string name = "paths")
		{
			var paths = StrArray(a, name).Select(ToPackagePath).ToArray();
			if (paths.Length == 0) throw Fail($"Argument '{name}' is required.");
			if (paths.Any(p => p.TrimEnd(sep).Equals(siteRoot, StringComparison.OrdinalIgnoreCase)))
				throw Fail("The site folder itself cannot be used here.");
			return paths;
		}

		object FilesDelete(JsonObject a)
		{
			var paths = PathsArg(a);
			var web = LiveSite.ContentPath.TrimEnd(sep);
			if (paths.Any(p => p.TrimEnd(sep).Equals(web, StringComparison.OrdinalIgnoreCase)))
				throw Fail("The web root folder itself cannot be deleted (delete its contents instead).");
			Check(FilesController.DeleteFiles(packageId, paths), "Delete");
			return new { deleted = paths.Select(ToSitePath).ToArray() };
		}

		object FilesMove(JsonObject a)
		{
			var paths = PathsArg(a);
			string newName = Str(a, "new_name");
			if (!string.IsNullOrEmpty(newName))
			{
				if (paths.Length != 1) throw Fail("new_name works with exactly one path.");
				if (newName.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 || newName.Trim('.').Length == 0) throw Fail("new_name must be a plain name.");
				string target = ParentOf(paths[0]) + sep + newName;
				Check(FilesController.RenameFile(packageId, paths[0], target), "Rename");
				return new { renamed = ToSitePath(paths[0]), to = ToSitePath(target) };
			}
			string dest = ToPackagePath(Str(a, "destination", true));
			Check(FilesController.MoveFiles(packageId, paths, dest), "Move");
			return new { moved = paths.Select(ToSitePath).ToArray(), to = ToSitePath(dest) };
		}

		object FilesCopy(JsonObject a)
		{
			var paths = PathsArg(a);
			string dest = ToPackagePath(Str(a, "destination", true));
			Check(FilesController.CopyFiles(packageId, paths, dest), "Copy");
			return new { copied = paths.Select(ToSitePath).ToArray(), to = ToSitePath(dest) };
		}

		object FilesZip(JsonObject a)
		{
			var paths = PathsArg(a);
			string archive = ToPackagePath(Str(a, "archive", true));
			if (!archive.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) archive += ".zip";
			// FilesController.ZipFiles does not recurse into folders: expand them to files here
			string root = ParentOf(paths[0]);
			if (paths.Any(p => !ParentOf(p).Equals(root, StringComparison.OrdinalIgnoreCase))) root = siteRoot;
			var files = new List<string>();
			void Collect(string p, bool isDir)
			{
				if (files.Count > 50000) throw Fail("Too many files to zip in one call (over 50 000).");
				if (!isDir) { files.Add(p); return; }
				foreach (var f in FilesController.GetFiles(packageId, p, true) ?? new List<SystemFile>())
					Collect(p.TrimEnd(sep) + sep + f.Name, f.IsDirectory);
			}
			foreach (var p in paths)
			{
				if (p.Equals(archive, StringComparison.OrdinalIgnoreCase)) continue;
				Collect(p, FilesController.DirectoryExists(packageId, p));
			}
			files.RemoveAll(f => f.Equals(archive, StringComparison.OrdinalIgnoreCase));
			if (files.Count == 0) throw Fail("Nothing to zip (the selected folders are empty).");
			Check(FilesController.ZipRemoteFiles(packageId, root, files.ToArray(), archive), "Zip");
			return new { archive = ToSitePath(archive), files = files.Count, size = FileSize(archive) };
		}

		object FilesUnzip(JsonObject a)
		{
			var paths = PathsArg(a);
			var result = FilesController.UnzipFiles(packageId, paths);
			return new { extracted = (result ?? new string[0]).Select(ToSitePath).ToArray() };
		}

		// =================================================================== databases

		List<SqlDatabase> AllDatabases() => DatabaseGroups().SelectMany(g => DatabaseServerController.GetSqlDatabases(packageId, g, false)).ToList();
		List<SqlUser> AllDbUsers() => DatabaseGroups().SelectMany(g => DatabaseServerController.GetSqlUsers(packageId, g, false)).ToList();

		SqlDatabase FindDatabase(string nameOrId)
		{
			var all = AllDatabases();
			var db = int.TryParse(nameOrId, out int id) ? all.FirstOrDefault(d => d.Id == id) : null;
			db ??= all.FirstOrDefault(d => string.Equals(d.Name, nameOrId, StringComparison.OrdinalIgnoreCase));
			if (db == null) throw Fail($"Database '{nameOrId}' was not found in this hosting space. Call db_list.");
			return db;
		}

		SqlUser FindDbUser(string nameOrId)
		{
			var all = AllDbUsers();
			var u = int.TryParse(nameOrId, out int id) ? all.FirstOrDefault(d => d.Id == id) : null;
			u ??= all.FirstOrDefault(d => string.Equals(d.Name, nameOrId, StringComparison.OrdinalIgnoreCase));
			if (u == null) throw Fail($"Database user '{nameOrId}' was not found in this hosting space. Call db_list.");
			return u;
		}

		void RequireEngine(string engine)
		{
			if (!DatabaseGroups().Contains(engine, StringComparer.OrdinalIgnoreCase))
				throw Fail($"Database engine '{engine}' is not available in this hosting space. Available: {string.Join(", ", DatabaseGroups())}");
		}

		object DbList()
		{
			var servers = new Dictionary<int, (string ext, string inner)>();
			(string ext, string inner) Address(int serviceId)
			{
				if (!servers.TryGetValue(serviceId, out var v))
				{
					var settings = ServerController.GetServiceSettings(serviceId);
					v = (settings?["ExternalAddress"], settings?["InternalAddress"]);
					servers[serviceId] = v;
				}
				return v;
			}

			return new
			{
				engines = DatabaseGroups(),
				databases = AllDatabases().Select(d => new
				{
					id = d.Id, name = d.Name, engine = d.GroupName,
					server_external = Address(d.ServiceId).ext, server_internal = Address(d.ServiceId).inner,
					users = d.Users
				}).ToArray(),
				users = AllDbUsers().Select(u => new { id = u.Id, name = u.Name, engine = u.GroupName, databases = u.Databases }).ToArray(),
				note = "Passwords are not stored readable. Create a new user (db_user_create) or reset one (db_user_update) if you need credentials."
			};
		}

		object DbQuery(JsonObject a, bool nonQuery)
		{
			var db = FindDatabase(Str(a, "database", true));
			string user = Str(a, "username", true), password = Str(a, "password", true), sql = Str(a, "sql", true);
			var server = DatabaseServerController.GetDatabaseServer(db.ServiceId);
			try
			{
				if (nonQuery)
				{
					server.ExecuteSqlNonQuerySafe(db.Name, user, password, sql);
					return new { database = db.Name, executed = true };
				}
				DataSet ds = server.ExecuteSqlQuerySafe(db.Name, user, password, sql);
				var sets = new List<object>();
				foreach (DataTable table in ds != null ? ds.Tables.Cast<DataTable>() : Enumerable.Empty<DataTable>())
				{
					var cols = table.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray();
					var rows = table.Rows.Cast<DataRow>().Take(MaxQueryRows)
						.Select(r => cols.ToDictionary(c => c, c => r[c] == DBNull.Value ? null : FormatValue(r[c]))).ToArray();
					sets.Add(new { columns = cols, row_count = table.Rows.Count, truncated = table.Rows.Count > MaxQueryRows, rows });
				}
				return new { database = db.Name, results = sets };
			}
			catch (Exception ex)
			{
				throw Fail("SQL error: " + (ex.InnerException?.Message ?? ex.Message));
			}
		}

		static object FormatValue(object v) => v switch
		{
			byte[] b => "0x" + Convert.ToHexString(b.Length > 64 ? b.Take(64).ToArray() : b) + (b.Length > 64 ? "..." : ""),
			DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
			_ => v
		};

		object DbCreate(JsonObject a)
		{
			string engine = Str(a, "engine", true);
			RequireEngine(engine);
			var item = new SqlDatabase { PackageId = packageId, Name = Str(a, "name", true), Users = StrArray(a, "users") };
			int id = DatabaseServerController.AddSqlDatabase(item, engine);
			Check(id, "Create database");
			return new { created = item.Name, id, engine };
		}

		object DbUserCreate(JsonObject a)
		{
			string engine = Str(a, "engine", true);
			RequireEngine(engine);
			var item = new SqlUser { PackageId = packageId, Name = Str(a, "username", true), Password = Str(a, "password", true), Databases = StrArray(a, "databases") };
			int id = DatabaseServerController.AddSqlUser(item, engine);
			Check(id, "Create database user");
			return new { created = item.Name, id, engine, databases = item.Databases };
		}

		object DbUserUpdate(JsonObject a)
		{
			var found = FindDbUser(Str(a, "user", true));
			var user = DatabaseServerController.GetSqlUser(found.Id);
			string pw = Str(a, "password");
			user.Password = string.IsNullOrEmpty(pw) ? "" : pw;
			if (a.ContainsKey("databases")) user.Databases = StrArray(a, "databases");
			Check(DatabaseServerController.UpdateSqlUser(user), "Update database user");
			return new { updated = user.Name, password_changed = !string.IsNullOrEmpty(pw), databases = user.Databases };
		}

		object DbBackup(JsonObject a)
		{
			var db = FindDatabase(Str(a, "database", true));
			string folder = ToPackagePath(Str(a, "folder") ?? "backups");
			bool zip = Bool(a, "zip") ?? true;
			string name = db.Name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + (db.GroupName.StartsWith("MsSQL", StringComparison.OrdinalIgnoreCase) ? ".bak" : ".sql");
			string file = DatabaseServerController.BackupSqlDatabase(db.Id, name, zip, false, folder);
			if (file == null) throw Fail("Backup failed.");
			string saved = folder + sep + System.IO.Path.GetFileName(file.Replace('\\', '/'));
			return new { database = db.Name, backup = ToSitePath(saved) };
		}

		object DbRestore(JsonObject a)
		{
			var db = FindDatabase(Str(a, "database", true));
			string file = ToPackagePath(Str(a, "file", true));
			if (!FilesController.FileExists(packageId, file)) throw Fail("Backup file not found: " + ToSitePath(file));
			Check(DatabaseServerController.RestoreSqlDatabase(db.Id, null, new[] { file }), "Restore database");
			return new { database = db.Name, restored_from = ToSitePath(file) };
		}

		object DbDelete(JsonObject a)
		{
			string dbName = Str(a, "database"), userName = Str(a, "user");
			if (string.IsNullOrEmpty(dbName) && string.IsNullOrEmpty(userName)) throw Fail("Pass 'database' or 'user'.");
			var done = new List<string>();
			if (!string.IsNullOrEmpty(dbName))
			{
				var db = FindDatabase(dbName);
				Check(DatabaseServerController.DeleteSqlDatabase(db.Id), "Delete database");
				done.Add("database " + db.Name);
			}
			if (!string.IsNullOrEmpty(userName))
			{
				var u = FindDbUser(userName);
				Check(DatabaseServerController.DeleteSqlUser(u.Id), "Delete database user");
				done.Add("user " + u.Name);
			}
			return new { deleted = done };
		}

		// =================================================================== ftp

		void RequireFtp()
		{
			if (!HasGroup(ResourceGroups.Ftp)) throw Fail("FTP is not part of this hosting plan.");
		}

		FtpAccount FindFtp(string nameOrId)
		{
			var all = FtpServerController.GetFtpAccounts(packageId, false);
			var acc = int.TryParse(nameOrId, out int id) ? all.FirstOrDefault(f => f.Id == id) : null;
			acc ??= all.FirstOrDefault(f => string.Equals(f.Name, nameOrId, StringComparison.OrdinalIgnoreCase));
			if (acc == null) throw Fail($"FTP account '{nameOrId}' was not found in this hosting space.");
			return acc;
		}

		object FtpList()
		{
			RequireFtp();
			return FtpServerController.GetFtpAccounts(packageId, false).Select(f =>
			{
				FtpAccount full = null;
				try { full = FtpServerController.GetFtpAccount(f.Id); } catch { }
				return new
				{
					id = f.Id, name = f.Name,
					folder = full?.Folder == null ? null : ToSitePath(full.Folder),
					can_read = full?.CanRead, can_write = full?.CanWrite, enabled = full?.Enabled
				};
			}).ToArray();
		}

		object FtpCreate(JsonObject a)
		{
			RequireFtp();
			var item = new FtpAccount
			{
				PackageId = packageId,
				Name = Str(a, "username", true),
				Password = Str(a, "password", true),
				Folder = ToPackagePath(Str(a, "folder")),
				CanRead = Bool(a, "can_read") ?? true,
				CanWrite = Bool(a, "can_write") ?? true,
				Enabled = true
			};
			int id = FtpServerController.AddFtpAccount(item);
			Check(id, "Create FTP account");
			var created = FtpServerController.GetFtpAccount(id);
			return new { created = created?.Name ?? item.Name, id, folder = ToSitePath(item.Folder), host = LiveSite.Name };
		}

		object FtpUpdate(JsonObject a)
		{
			RequireFtp();
			var acc = FtpServerController.GetFtpAccount(FindFtp(Str(a, "account", true)).Id);
			string pw = Str(a, "password");
			acc.Password = string.IsNullOrEmpty(pw) ? "" : pw;
			string folder = Str(a, "folder");
			// an account that belongs to another site of the hosting space is never touched, even to move it here
			if (!InSite(acc.Folder))
				throw Fail("This FTP account's folder is outside this web site; it can only be managed from the control panel.");
			if (folder != null) acc.Folder = ToPackagePath(folder);
			acc.CanRead = Bool(a, "can_read") ?? acc.CanRead;
			acc.CanWrite = Bool(a, "can_write") ?? acc.CanWrite;
			acc.Enabled = Bool(a, "enabled") ?? acc.Enabled;
			Check(FtpServerController.UpdateFtpAccount(acc), "Update FTP account");
			return new { updated = acc.Name, folder = ToSitePath(acc.Folder), acc.CanRead, acc.CanWrite, acc.Enabled, password_changed = !string.IsNullOrEmpty(pw) };
		}

		object FtpDelete(JsonObject a)
		{
			RequireFtp();
			var acc = FtpServerController.GetFtpAccount(FindFtp(Str(a, "account", true)).Id);
			if (!InSite(acc.Folder))
				throw Fail("This FTP account's folder is outside this web site; it can only be deleted from the control panel.");
			Check(FtpServerController.DeleteFtpAccount(acc.Id), "Delete FTP account");
			return new { deleted = acc.Name };
		}

		// =================================================================== ssl

		void RequireSsl()
		{
			if (!QuotaEnabled(Quotas.WEB_SSL)) throw Fail("SSL is not enabled in this hosting plan.");
		}

		object SslStatus()
		{
			RequireSsl();
			var cert = WebServerController.GetSiteCert(siteItemId);
			var all = WebServerController.GetCertificatesForSite(siteItemId) ?? new List<SSLCertificate>();
			return new
			{
				installed = cert == null || cert.id == 0 ? null : new
				{
					cert.id, cert.Hostname, cert.FriendlyName, cert.DistinguishedName, cert.ValidFrom, cert.ExpiryDate, cert.SerialNumber,
					expired = cert.ExpiryDate != default && cert.ExpiryDate < DateTime.Now,
					days_left = cert.ExpiryDate == default ? (int?)null : (int)(cert.ExpiryDate - DateTime.Now).TotalDays
				},
				certificates = all.Select(c => new { c.id, c.Hostname, c.Installed, c.ExpiryDate }).ToArray()
			};
		}

		object SslLetsEncrypt(JsonObject a)
		{
			RequireSsl();
			string email = Str(a, "email");
			if (string.IsNullOrEmpty(email))
			{
				var owner = UserController.GetUser(SecurityContext.User.UserId);
				email = owner?.Email;
			}
			Check(WebServerController.LEInstallCertificate(siteItemId, email), "Let's Encrypt");
			return SslStatus();
		}

		object SslInstallPfx(JsonObject a)
		{
			RequireSsl();
			byte[] pfx;
			string b64 = Str(a, "pfx_base64"), file = Str(a, "pfx_file");
			if (!string.IsNullOrEmpty(b64))
			{
				try { pfx = Convert.FromBase64String(b64); } catch (FormatException) { throw Fail("pfx_base64 is not valid base64."); }
			}
			else if (!string.IsNullOrEmpty(file)) pfx = FilesController.GetFileBinaryContent(packageId, ToPackagePath(file));
			else throw Fail("Pass pfx_base64 or pfx_file.");
			Check(WebServerController.InstallPfx(pfx, siteItemId, Str(a, "password") ?? ""), "Install PFX");
			return SslStatus();
		}

		object SslDelete()
		{
			RequireSsl();
			var cert = WebServerController.GetSiteCert(siteItemId);
			if (cert == null || cert.id == 0) throw Fail("No certificate is installed on this site.");
			Check(WebServerController.DeleteCertificate(siteItemId, cert), "Delete certificate");
			return new { deleted = cert.Hostname, cert.SerialNumber };
		}
	}
}
#endif
