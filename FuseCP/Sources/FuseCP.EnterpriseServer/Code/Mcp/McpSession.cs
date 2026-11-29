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
	/// <summary>
	/// One MCP request, authenticated by a site token. Runs as the owner of the hosting space
	/// so every call goes through FuseCP's normal permission, quota and audit checks; on top of
	/// that, files are confined to the site folder and tools to the token's scopes.
	/// </summary>
	public partial class McpSession : ControllerBase
	{
		const int MaxReadBytes = 4 * 1024 * 1024;     // per files_read call
		const int MaxWriteBytes = 16 * 1024 * 1024;   // per files_write call (decoded)
		const int MaxQueryRows = 500;

		int siteItemId;
		HashSet<string> scopes = new HashSet<string>();
		WebSite siteItem;          // database item (no live IIS data)
		WebSite liveSite;          // loaded on demand from the web server
		int packageId;
		string siteRoot;           // package-relative folder of the site, e.g. \example.com
		char sep = '\\';

		public string SiteName => siteItem?.Name ?? "";

		public McpSession() : base() { }
		public McpSession(ControllerBase provider) : base(provider) { }

		public bool Authenticate(string token)
		{
			// read token data and site/package rows without a user context ...
			SecurityContext.SetThreadSupervisorPrincipal();
			var access = new McpAccessController(this);
			if (!access.ValidateToken(token, out siteItemId, out string[] tokenScopes)) return false;

			siteItem = PackageController.GetPackageItem(siteItemId) as WebSite;
			if (siteItem == null) return false;
			packageId = siteItem.PackageId;

			PackageInfo package = PackageController.GetPackage(packageId);
			if (package == null) return false;

			// ... then drop to the hosting space owner for everything else
			UserInfo owner = UserController.GetUser(package.UserId);
			if (owner == null || owner.Status != UserStatus.Active) return false;
			SecurityContext.SetThreadPrincipal(owner);

			scopes = new HashSet<string>(tokenScopes);

			string content = LiveSite.ContentPath ?? ("\\" + siteItem.Name + "\\wwwroot");
			if (content.IndexOf('/') >= 0 && content.IndexOf('\\') < 0) sep = '/';
			content = content.TrimEnd(sep);
			int cut = content.LastIndexOf(sep);
			siteRoot = cut > 0 ? content.Substring(0, cut) : content;
			if (string.IsNullOrEmpty(siteRoot)) siteRoot = sep + siteItem.Name;
			return true;
		}

		WebSite LiveSite => liveSite ??= WebServerController.GetWebSite(siteItemId);

		public string Instructions() =>
			$"You are connected to the FuseCP hosted web site '{SiteName}'. " +
			$"File paths are relative to the site folder ({siteRoot}); the public web root is '{ToSitePath(LiveSite.ContentPath)}'. " +
			$"Granted scopes: {string.Join(", ", scopes.OrderBy(s => s))}. " +
			"Call site_info first. Databases and FTP accounts belong to the whole hosting space. " +
			"To query a database you need a database user name and password (create one with db_user_create if allowed). " +
			"Large files: use offset/length with files_read and append=true with files_write to move data in chunks.";

		#region tool registry

		class Tool
		{
			public string Name, Description, Scope;
			public JsonObject Schema;
			public bool ReadOnly, Destructive;
			public Func<JsonObject, object> Run;
		}

		List<Tool> tools;
		List<Tool> Tools => tools ??= BuildTools();

		void Add(List<Tool> list, string name, string scope, string description, JsonObject properties, string[] required,
			Func<JsonObject, object> run, bool readOnly = false, bool destructive = false)
		{
			var schema = new JsonObject { ["type"] = "object", ["properties"] = properties ?? new JsonObject() };
			if (required != null && required.Length > 0) schema["required"] = new JsonArray(required.Select(r => (JsonNode)r).ToArray());
			list.Add(new Tool { Name = name, Scope = scope, Description = description, Schema = schema, Run = run, ReadOnly = readOnly, Destructive = destructive });
		}

		static JsonObject P(params (string name, string type, string description)[] props)
		{
			var o = new JsonObject();
			foreach (var (name, type, description) in props)
			{
				JsonObject p;
				if (type == "string[]") p = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } };
				else if (type.StartsWith("enum:")) p = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(type.Substring(5).Split('|').Select(v => (JsonNode)v).ToArray()) };
				else p = new JsonObject { ["type"] = type };
				p["description"] = description;
				o[name] = p;
			}
			return o;
		}

		bool Allowed(Tool t) => t.Scope == null || scopes.Contains(t.Scope);

		public JsonArray ListTools()
		{
			var list = new JsonArray();
			foreach (var t in Tools.Where(Allowed))
			{
				list.Add(new JsonObject
				{
					["name"] = t.Name,
					["description"] = t.Description,
					["inputSchema"] = t.Schema.DeepClone(),
					["annotations"] = new JsonObject
					{
						["readOnlyHint"] = t.ReadOnly,
						["destructiveHint"] = t.Destructive,
						["openWorldHint"] = false
					}
				});
			}
			return list;
		}

		public JsonObject CallTool(string name, JsonObject args)
		{
			var tool = Tools.FirstOrDefault(t => t.Name == name);
			if (tool == null) return ToolError("Unknown tool: " + name);
			if (!Allowed(tool)) return ToolError($"This token does not have the '{tool.Scope}' scope. Ask the site owner to enable it on the web site's AI / MCP tab.");

			try
			{
				object value = tool.Run(args);
				string text = value is string s ? s : System.Text.Json.JsonSerializer.Serialize(value, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
				return new JsonObject
				{
					["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }),
					["isError"] = false
				};
			}
			catch (McpToolException ex) { return ToolError(ex.Message); }
			catch (Exception ex) { return ToolError(ex.GetType().Name + ": " + ex.Message); }
		}

		static JsonObject ToolError(string message) => new JsonObject
		{
			["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = message }),
			["isError"] = true
		};

		class McpToolException : Exception { public McpToolException(string m) : base(m) { } }
		static Exception Fail(string message) => new McpToolException(message);

		static void Check(int code, string action)
		{
			if (code < 0) throw Fail($"{action} failed (FuseCP error {code}).");
		}

		static void Check(ResultObject result, string action)
		{
			if (result == null) throw Fail(action + " failed.");
			if (!result.IsSuccess)
				throw Fail($"{action} failed: {string.Join("; ", result.ErrorCodes ?? new List<string>())}");
		}

		#endregion

		#region argument helpers

		static string Str(JsonObject a, string name, bool required = false)
		{
			string v = null;
			if (a.TryGetPropertyValue(name, out var n) && n != null)
				v = n is JsonValue jv && jv.TryGetValue<string>(out var s) ? s : n.ToJsonString();
			if (required && string.IsNullOrEmpty(v)) throw Fail($"Argument '{name}' is required.");
			return v;
		}

		static int Int(JsonObject a, string name, int def)
		{
			if (!a.TryGetPropertyValue(name, out var n) || n == null) return def;
			if (n is JsonValue jv)
			{
				if (jv.TryGetValue<int>(out int i)) return i;
				if (jv.TryGetValue<long>(out long l)) return (int)l;
				if (jv.TryGetValue<double>(out double d)) return (int)d;
				if (jv.TryGetValue<string>(out string s) && int.TryParse(s, out i)) return i;
			}
			throw Fail($"Argument '{name}' must be a number.");
		}

		static bool? Bool(JsonObject a, string name)
		{
			if (!a.TryGetPropertyValue(name, out var n) || n == null) return null;
			if (n is JsonValue jv)
			{
				if (jv.TryGetValue<bool>(out bool b)) return b;
				if (jv.TryGetValue<string>(out string s) && bool.TryParse(s, out b)) return b;
			}
			throw Fail($"Argument '{name}' must be true or false.");
		}

		static string[] StrArray(JsonObject a, string name)
		{
			if (!a.TryGetPropertyValue(name, out var n) || n == null) return new string[0];
			if (n is JsonArray arr) return arr.Select(x => (string)x).Where(x => !string.IsNullOrEmpty(x)).ToArray();
			string s = Str(a, name);
			return string.IsNullOrEmpty(s) ? new string[0] : s.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
		}

		#endregion

		#region path helpers

		/// <summary>Maps a site-relative path to a package path, refusing anything outside the site folder.</summary>
		string ToPackagePath(string path)
		{
			path = (path ?? "").Trim().Replace('/', sep).Replace('\\', sep);
			// characters the file layer silently strips are refused here, so the path that is checked
			// is exactly the path that is used
			if (path.IndexOfAny(new[] { ':', '\0', '?', '%', '*', '"', '<', '>', '|', '$' }) >= 0 || path.Any(char.IsControl) || path.StartsWith(new string(sep, 2)))
				throw Fail("Invalid path. Use a path relative to the site folder, e.g. wwwroot/index.html (no : ? % * \" < > | $ characters).");

			var parts = new List<string>();
			foreach (var part in path.Split(new[] { sep }, StringSplitOptions.RemoveEmptyEntries))
			{
				if (part == ".") continue;
				if (part.Contains("..") && part.Trim('.').Length == 0 || part.Trim().Length == 0 || part.Trim('.', ' ').Length == 0)
					throw Fail("'..' is not allowed in paths.");
				parts.Add(part);
			}
			string joined = string.Join(sep.ToString(), parts);

			// already a package path that starts with the site folder?
			string rootNoSep = siteRoot.TrimStart(sep);
			if (joined.Equals(rootNoSep, StringComparison.OrdinalIgnoreCase)) return siteRoot;
			if (joined.StartsWith(rootNoSep + sep, StringComparison.OrdinalIgnoreCase)) return sep + joined;

			return parts.Count == 0 ? siteRoot : siteRoot + sep + joined;
		}

		/// <summary>True when a package path is the site folder or lies below it (prefix plus separator).</summary>
		bool InSite(string packagePath)
		{
			if (string.IsNullOrEmpty(packagePath)) return false;
			string p = packagePath.Replace('/', sep).Replace('\\', sep).TrimEnd(sep);
			string root = siteRoot.TrimEnd(sep);
			return p.Equals(root, StringComparison.OrdinalIgnoreCase) || p.StartsWith(root + sep, StringComparison.OrdinalIgnoreCase);
		}

		string ToSitePath(string packagePath)
		{
			if (string.IsNullOrEmpty(packagePath)) return "/";
			if (packagePath.StartsWith(siteRoot, StringComparison.OrdinalIgnoreCase))
				packagePath = packagePath.Substring(siteRoot.Length);
			string p = packagePath.Replace('\\', '/');
			return p.StartsWith("/") ? p : "/" + p;
		}

		string ParentOf(string packagePath)
		{
			int i = packagePath.TrimEnd(sep).LastIndexOf(sep);
			return i <= 0 ? sep.ToString() : packagePath.Substring(0, i);
		}

		string NameOf(string packagePath)
		{
			string p = packagePath.TrimEnd(sep);
			return p.Substring(p.LastIndexOf(sep) + 1);
		}

		#endregion

		#region quota / group helpers

		bool QuotaEnabled(string quotaName)
		{
			var q = PackageController.GetPackageQuota(packageId, quotaName);
			return q != null && q.QuotaAllocatedValue != 0;
		}

		List<string> DatabaseGroups()
		{
			var context = PackageController.GetPackageContext(packageId);
			return context.GroupsArray
				.Where(g => g.Enabled && (g.GroupName.StartsWith("MsSQL", StringComparison.OrdinalIgnoreCase)
					|| g.GroupName.StartsWith("MySQL", StringComparison.OrdinalIgnoreCase)
					|| g.GroupName.StartsWith("MariaDB", StringComparison.OrdinalIgnoreCase)))
				.Select(g => g.GroupName)
				.ToList();
		}

		bool HasGroup(string groupName)
		{
			var context = PackageController.GetPackageContext(packageId);
			return context.Groups.TryGetValue(groupName, out var g) && g.Enabled;
		}

		T OwnItem<T>(int itemId, string what) where T : ServiceProviderItem
		{
			var item = PackageController.GetPackageItem(itemId) as T;
			if (item == null || item.PackageId != packageId)
				throw Fail($"{what} {itemId} was not found in this hosting space.");
			return item;
		}

		#endregion
	}
}
#endif
