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

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using FuseCP.Providers.Common;
using FuseCP.Providers.ResultObjects;
using FuseCP.Providers.Web;

namespace FuseCP.EnterpriseServer
{
	/// <summary>
	/// Per web site access tokens for the AI / MCP endpoint (/mcp).
	///
	/// A token is bound to exactly one web site and carries a set of scopes. Only a SHA-256
	/// hash of the token is stored, in the SystemSettings table under the settings name
	/// "McpAccess.{siteItemId}", so no schema change is needed. The plain token is shown
	/// once when it is generated and cannot be read back.
	/// </summary>
	public class McpAccessController : ControllerBase
	{
		public const string TokenPrefix = "fcpmcp_";
		public const string SettingsNamePrefix = "McpAccess.";

		public const string ScopeFilesRead = "files.read";
		public const string ScopeFilesWrite = "files.write";
		public const string ScopeDbRead = "db.read";
		public const string ScopeDbWrite = "db.write";
		public const string ScopeFtp = "ftp";
		public const string ScopeSsl = "ssl";
		public const string ScopeSite = "site";

		public static readonly string[] AllScopes =
		{
			ScopeFilesRead, ScopeFilesWrite, ScopeDbRead, ScopeDbWrite, ScopeFtp, ScopeSsl, ScopeSite
		};

		// property names (keep away from the word "password": SetSystemSettings would encrypt it)
		const string PropEnabled = "Enabled";
		const string PropHash = "TokenHash";
		const string PropHint = "TokenHint";
		const string PropScopes = "Scopes";
		const string PropCreated = "CreatedUtc";
		const string PropCreatedBy = "CreatedBy";
		const string PropLastUsed = "LastUsedUtc";
		const string PropPackageId = "PackageId";

		public McpAccessController(ControllerBase provider) : base(provider) { }

		static string SettingsName(int siteItemId) => SettingsNamePrefix + siteItemId.ToString(CultureInfo.InvariantCulture);

		Dictionary<string, string> Load(int siteItemId)
		{
			var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			using (IDataReader reader = Database.GetSystemSettings(SettingsName(siteItemId)))
			{
				while (reader.Read())
					values[(string)reader["PropertyName"]] = reader["PropertyValue"] as string ?? "";
			}
			return values;
		}

		void Save(int siteItemId, Dictionary<string, string> values)
		{
			var doc = new XmlDocument();
			XmlElement root = doc.CreateElement("properties");
			foreach (var pair in values)
			{
				XmlElement property = doc.CreateElement("property");
				property.SetAttribute("name", pair.Key);
				property.SetAttribute("value", pair.Value ?? "");
				root.AppendChild(property);
			}
			Database.SetSystemSettings(SettingsName(siteItemId), root.OuterXml);
		}

		public static string[] ParseScopes(string scopes)
		{
			if (string.IsNullOrWhiteSpace(scopes)) return new string[0];
			return scopes.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
				.Select(s => s.Trim().ToLowerInvariant())
				.Where(s => AllScopes.Contains(s))
				.Distinct()
				.ToArray();
		}

		static string Hash(string token)
		{
			using (var sha = SHA256.Create())
				return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(token)));
		}

		/// <summary>Loads the site through the caller's security context (null = no access).</summary>
		WebSite GetAccessibleSite(int siteItemId) => PackageController.GetPackageItem(siteItemId) as WebSite;

		/// <summary>Returns the MCP access state for a site (never the token or its hash).</summary>
		public SystemSettings GetMcpAccess(int siteItemId)
		{
			var result = new SystemSettings { SettingsArray = new string[0][] };
			WebSite site = GetAccessibleSite(siteItemId);
			if (site == null) return result;

			var values = Load(siteItemId);
			bool enabled = values.TryGetValue(PropEnabled, out var en) && en == "True" && values.ContainsKey(PropHash);
			result["Enabled"] = enabled ? "True" : "False";
			if (enabled)
			{
				result["TokenHint"] = values.TryGetValue(PropHint, out var hint) ? hint : "";
				result["Scopes"] = values.TryGetValue(PropScopes, out var scopes) ? scopes : "";
				result["CreatedUtc"] = values.TryGetValue(PropCreated, out var created) ? created : "";
				result["CreatedBy"] = values.TryGetValue(PropCreatedBy, out var by) ? by : "";
				result["LastUsedUtc"] = values.TryGetValue(PropLastUsed, out var used) ? used : "";
			}
			return result;
		}

		/// <summary>
		/// Generates a new token for the site (replacing any previous one). The token is returned
		/// in Value and is not stored in plain text.
		/// </summary>
		public StringResultObject EnableMcpAccess(int siteItemId, string scopes)
		{
			var result = new StringResultObject();

			int accountCheck = SecurityContext.CheckAccount(DemandAccount.NotDemo | DemandAccount.IsActive);
			if (accountCheck < 0) { result.ErrorCodes.Add(accountCheck.ToString(CultureInfo.InvariantCulture)); return result; }

			WebSite site = GetAccessibleSite(siteItemId);
			if (site == null) { result.ErrorCodes.Add(BusinessErrorCodes.ERROR_WEB_SITE_PACKAGE_ITEM_NOT_FOUND.ToString(CultureInfo.InvariantCulture)); return result; }

			int packageCheck = SecurityContext.CheckPackage(site.PackageId, DemandPackage.IsActive);
			if (packageCheck < 0) { result.ErrorCodes.Add(packageCheck.ToString(CultureInfo.InvariantCulture)); return result; }

			string[] scopeList = ParseScopes(scopes);
			if (scopeList.Length == 0) { result.ErrorCodes.Add("MCP_NO_SCOPES"); return result; }

			TaskManager.StartTask("WEB_SITE", "MCP_ENABLE", site.Name, siteItemId);
			TaskManager.WriteParameter("Scopes", string.Join(",", scopeList));
			try
			{
				byte[] random = RandomNumberGenerator.GetBytes(32);
				string secret = Convert.ToBase64String(random).TrimEnd('=').Replace('+', '-').Replace('/', '_');
				string token = TokenPrefix + siteItemId.ToString(CultureInfo.InvariantCulture) + "_" + secret;

				var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
				{
					[PropEnabled] = "True",
					[PropHash] = Hash(token),
					[PropHint] = token.Substring(token.Length - 4),
					[PropScopes] = string.Join(",", scopeList),
					[PropCreated] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
					[PropCreatedBy] = UserController.GetUserInternally(SecurityContext.User.UserId)?.Username ?? SecurityContext.User.UserId.ToString(CultureInfo.InvariantCulture),
					[PropPackageId] = site.PackageId.ToString(CultureInfo.InvariantCulture),
				};
				Save(siteItemId, values);

				result.Value = token;
				result.IsSuccess = true;
			}
			catch (Exception ex)
			{
				result.AddError("MCP_ENABLE", ex);
				TaskManager.WriteError(ex);
			}
			finally
			{
				TaskManager.CompleteTask();
			}
			return result;
		}

		/// <summary>Changes the scopes of the existing token (the token itself stays the same).</summary>
		public ResultObject UpdateMcpScopes(int siteItemId, string scopes)
		{
			var result = new ResultObject();

			int accountCheck = SecurityContext.CheckAccount(DemandAccount.NotDemo | DemandAccount.IsActive);
			if (accountCheck < 0) { result.ErrorCodes.Add(accountCheck.ToString(CultureInfo.InvariantCulture)); return result; }

			WebSite site = GetAccessibleSite(siteItemId);
			if (site == null) { result.ErrorCodes.Add(BusinessErrorCodes.ERROR_WEB_SITE_PACKAGE_ITEM_NOT_FOUND.ToString(CultureInfo.InvariantCulture)); return result; }

			string[] scopeList = ParseScopes(scopes);
			if (scopeList.Length == 0) { result.ErrorCodes.Add("MCP_NO_SCOPES"); return result; }

			var values = Load(siteItemId);
			if (!values.TryGetValue(PropEnabled, out var en) || en != "True") { result.ErrorCodes.Add("MCP_NOT_ENABLED"); return result; }

			TaskManager.StartTask("WEB_SITE", "MCP_SCOPES", site.Name, siteItemId);
			TaskManager.WriteParameter("Scopes", string.Join(",", scopeList));
			try
			{
				values[PropScopes] = string.Join(",", scopeList);
				Save(siteItemId, values);
				result.IsSuccess = true;
			}
			catch (Exception ex)
			{
				result.AddError("MCP_SCOPES", ex);
				TaskManager.WriteError(ex);
			}
			finally
			{
				TaskManager.CompleteTask();
			}
			return result;
		}

		/// <summary>Revokes the site's token. Any connected AI client loses access immediately.</summary>
		public ResultObject DisableMcpAccess(int siteItemId)
		{
			var result = new ResultObject();

			int accountCheck = SecurityContext.CheckAccount(DemandAccount.NotDemo);
			if (accountCheck < 0) { result.ErrorCodes.Add(accountCheck.ToString(CultureInfo.InvariantCulture)); return result; }

			WebSite site = GetAccessibleSite(siteItemId);
			if (site == null) { result.ErrorCodes.Add(BusinessErrorCodes.ERROR_WEB_SITE_PACKAGE_ITEM_NOT_FOUND.ToString(CultureInfo.InvariantCulture)); return result; }

			TaskManager.StartTask("WEB_SITE", "MCP_DISABLE", site.Name, siteItemId);
			try
			{
				Save(siteItemId, new Dictionary<string, string>());
				result.IsSuccess = true;
			}
			catch (Exception ex)
			{
				result.AddError("MCP_DISABLE", ex);
				TaskManager.WriteError(ex);
			}
			finally
			{
				TaskManager.CompleteTask();
			}
			return result;
		}

		/// <summary>
		/// Validates a presented token without any security context. Returns the site item id
		/// and scopes on success. Callers must then run as the hosting space owner.
		/// </summary>
		public bool ValidateToken(string token, out int siteItemId, out string[] scopes)
		{
			siteItemId = 0;
			scopes = new string[0];
			if (string.IsNullOrEmpty(token) || token.Length > 200 || !token.StartsWith(TokenPrefix, StringComparison.Ordinal)) return false;

			string rest = token.Substring(TokenPrefix.Length);
			int sep = rest.IndexOf('_');
			if (sep <= 0 || !int.TryParse(rest.Substring(0, sep), NumberStyles.None, CultureInfo.InvariantCulture, out int id)) return false;

			var values = Load(id);
			if (!values.TryGetValue(PropEnabled, out var en) || en != "True") return false;
			if (!values.TryGetValue(PropHash, out var storedHash) || string.IsNullOrEmpty(storedHash)) return false;

			byte[] a = Encoding.ASCII.GetBytes(Hash(token));
			byte[] b = Encoding.ASCII.GetBytes(storedHash.ToUpperInvariant());
			if (!CryptographicOperations.FixedTimeEquals(a, b)) return false;

			siteItemId = id;
			scopes = ParseScopes(values.TryGetValue(PropScopes, out var s) ? s : "");

			// record last use, at most once a minute
			try
			{
				if (!values.TryGetValue(PropLastUsed, out var last) ||
					!DateTime.TryParse(last, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var lastUsed) ||
					DateTime.UtcNow - lastUsed > TimeSpan.FromMinutes(1))
				{
					// re-read right before writing: if access was revoked, rotated or re-scoped meanwhile,
					// writing the copy loaded above would silently undo that change
					var fresh = Load(id);
					bool stillValid = fresh.TryGetValue(PropEnabled, out var fe) && fe == "True" &&
						fresh.TryGetValue(PropHash, out var fh) && fh == storedHash;
					if (!stillValid) { siteItemId = 0; scopes = new string[0]; return false; } // revoked or rotated just now
					scopes = ParseScopes(fresh.TryGetValue(PropScopes, out var fs) ? fs : "");
					fresh[PropLastUsed] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
					Save(id, fresh);
				}
			}
			catch { /* last-used is informational only */ }

			return true;
		}
	}
}
