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
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using FuseCP.EnterpriseServer;

namespace FuseCP.Portal
{
	/// <summary>"AI / MCP" tab of Web Site Properties: per-site MCP access token and scopes.</summary>
	public partial class WebSitesMcpControl : FuseCPControlBase
	{
		const string TokenPlaceholder = "<YOUR_TOKEN>";

		protected int SiteItemId => PanelRequest.ItemID;
		protected string NewToken { get; private set; }
		protected string EndpointUrl { get; private set; }
		bool enabled;
		string siteName;

		public void BindWebItem(string name)
		{
			siteName = name;
			ViewState["McpSiteName"] = name;
		}

		Dictionary<CheckBox, string> ScopeBoxes => new Dictionary<CheckBox, string>
		{
			[chkFilesRead] = "files.read",
			[chkFilesWrite] = "files.write",
			[chkDbRead] = "db.read",
			[chkDbWrite] = "db.write",
			[chkFtp] = "ftp",
			[chkSsl] = "ssl",
			[chkSite] = "site",
		};

		string SelectedScopes => string.Join(",", ScopeBoxes.Where(p => p.Key.Checked).Select(p => p.Value));

		protected override void OnPreRender(EventArgs e)
		{
			base.OnPreRender(e);
			if (Visible) BindAccess(!IsPostBack || ViewState["McpBound"] == null);
		}

		void BindAccess(bool loadScopes)
		{
			siteName ??= ViewState["McpSiteName"] as string ?? "";
			litSiteName.Text = Server.HtmlEncode(siteName);
			EndpointUrl = GetEndpointUrl();

			EnterpriseServer.SystemSettings access = null;
			try { access = ES.Services.WebServers.GetMcpAccess(SiteItemId); }
			catch (Exception ex) { ShowError("Could not load AI access settings: " + ex.Message); }

			enabled = access != null && access["Enabled"] == "True";
			lblStatus.Text = enabled ? "<i class=\"bi bi-circle-fill\"></i>&nbsp;Enabled" : "<i class=\"bi bi-circle\"></i>&nbsp;Disabled";
			lblStatus.CssClass = enabled ? "badge fcp-mcp-badge fcp-mcp-badge-on" : "badge fcp-mcp-badge fcp-mcp-badge-off";

			pnlTokenInfo.Visible = enabled;
			if (enabled)
			{
				litTokenHint.Text = Server.HtmlEncode(access["TokenHint"] ?? "");
				litCreated.Text = Server.HtmlEncode(FormatUtc(access["CreatedUtc"]) + (string.IsNullOrEmpty(access["CreatedBy"]) ? "" : " by " + access["CreatedBy"]));
				litLastUsed.Text = Server.HtmlEncode(string.IsNullOrEmpty(access["LastUsedUtc"]) ? "never" : FormatUtc(access["LastUsedUtc"]));
			}

			if (loadScopes)
			{
				var scopes = enabled ? (access["Scopes"] ?? "").Split(',') : ScopeBoxes.Values.ToArray(); // default: everything ticked
				foreach (var pair in ScopeBoxes) pair.Key.Checked = scopes.Contains(pair.Value);
				ViewState["McpBound"] = true;
			}

			btnEnable.Visible = !enabled;
			btnUpdate.Visible = enabled;
			btnRegenerate.Visible = enabled;
			btnDisable.Visible = enabled;
			pnlNewToken.Visible = !string.IsNullOrEmpty(NewToken);
		}

		static string FormatUtc(string iso)
		{
			if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d))
				return d.ToUniversalTime().ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture) + " UTC";
			return iso ?? "";
		}

		/// <summary>
		/// The public MCP URL. Override with &lt;McpEndpointUrl&gt; in App_Data/SiteSettings.config when the
		/// portal sits behind a proxy or the Enterprise Server runs on its own host.
		/// </summary>
		string GetEndpointUrl()
		{
			string configured = WebPortal.PortalConfiguration.SiteSettings["McpEndpointUrl"];
			if (!string.IsNullOrWhiteSpace(configured)) return configured.Trim().TrimEnd('/');

			string es = WebPortal.PortalConfiguration.SiteSettings["EnterpriseServer"] ?? "";
			if (es.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || es.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
				return es.TrimEnd('/') + "/mcp";

			// Enterprise Server embedded in the portal (assembly://): same host as this page
			string scheme = Request.Headers["X-Forwarded-Proto"];
			if (string.IsNullOrEmpty(scheme)) scheme = Request.Url.Scheme;
			string host = Request.Headers["X-Forwarded-Host"];
			if (string.IsNullOrEmpty(host)) host = Request.Url.IsDefaultPort ? Request.Url.Host : Request.Url.Host + ":" + Request.Url.Port;
			string app = (Request.ApplicationPath ?? "/").TrimEnd('/');
			return scheme.Split(',')[0].Trim() + "://" + host.Split(',')[0].Trim() + app + "/mcp";
		}

		string Token => string.IsNullOrEmpty(NewToken) ? TokenPlaceholder : NewToken;
		string ServerName => "fusecp-" + new string((siteName ?? "site").Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-').ToArray());

		protected string SnippetClaudeCode =>
			$"claude mcp add --transport http {ServerName} {EndpointUrl} --header \"Authorization: Bearer {Token}\"";

		protected string SnippetDesktop =>
			"{\n" +
			"  \"mcpServers\": {\n" +
			$"    \"{ServerName}\": {{\n" +
			"      \"command\": \"npx\",\n" +
			$"      \"args\": [\"-y\", \"mcp-remote\", \"{EndpointUrl}\", \"--header\", \"Authorization: Bearer {Token}\"]\n" +
			"    }\n" +
			"  }\n" +
			"}";

		protected string SnippetVsCode =>
			"{\n" +
			"  \"servers\": {\n" +
			$"    \"{ServerName}\": {{\n" +
			"      \"type\": \"http\",\n" +
			$"      \"url\": \"{EndpointUrl}\",\n" +
			$"      \"headers\": {{ \"Authorization\": \"Bearer {Token}\" }}\n" +
			"    }\n" +
			"  }\n" +
			"}";

		protected string SnippetUrl => EndpointUrl + "/" + Token;

		protected string SnippetGemini =>
			$"gemini mcp add --transport http {ServerName} {EndpointUrl} --header \"Authorization: Bearer {Token}\"";

		protected string SnippetGeminiJson =>
			"{\n" +
			"  \"mcpServers\": {\n" +
			$"    \"{ServerName}\": {{\n" +
			$"      \"httpUrl\": \"{EndpointUrl}\",\n" +
			$"      \"headers\": {{ \"Authorization\": \"Bearer {Token}\" }}\n" +
			"    }\n" +
			"  }\n" +
			"}";

		/// <summary>Cloud apps (claude.ai, ChatGPT) connect from the internet: warn when the URL is not public HTTPS.</summary>
		protected string PublicUrlWarning
		{
			get
			{
				if (!Uri.TryCreate(EndpointUrl, UriKind.Absolute, out var u)) return "";
				bool privateHost = u.IsLoopback || u.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
					(System.Net.IPAddress.TryParse(u.Host, out var ip) && IsPrivate(ip));
				if (u.Scheme == "https" && !privateHost) return "";
				return "<p class=\"fcp-mcp-hint text-warning-emphasis mb-0\"><i class=\"bi bi-exclamation-triangle\" aria-hidden=\"true\"></i>&nbsp;" +
					"This app connects from the internet, so it needs a public <strong>https://</strong> address. " +
					"Ask your provider to set <code>McpEndpointUrl</code>, or use Claude Code / Gemini CLI / VS Code on your own computer.</p>";
			}
		}

		static bool IsPrivate(System.Net.IPAddress ip)
		{
			var b = ip.GetAddressBytes();
			if (b.Length != 4) return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || System.Net.IPAddress.IsLoopback(ip);
			return b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
		}

		void ShowError(string message)
		{
			pnlError.Visible = true;
			litError.Text = Server.HtmlEncode(message);
		}

		static string Describe(List<string> codes)
		{
			if (codes == null || codes.Count == 0) return "unknown error";
			return string.Join("; ", codes.Select(c => c switch
			{
				"MCP_NO_SCOPES" => "tick at least one permission",
				"MCP_NOT_ENABLED" => "AI access is not enabled",
				_ => c.Split(';')[0]
			}));
		}

		protected void btnEnable_Click(object sender, EventArgs e)
		{
			try
			{
				var result = ES.Services.WebServers.EnableMcpAccess(SiteItemId, SelectedScopes);
				if (result.IsSuccess) NewToken = result.Value;
				else ShowError("Could not generate a token: " + Describe(result.ErrorCodes));
			}
			catch (Exception ex) { ShowError("Could not generate a token: " + ex.Message); }
		}

		protected void btnUpdate_Click(object sender, EventArgs e)
		{
			try
			{
				var result = ES.Services.WebServers.UpdateMcpScopes(SiteItemId, SelectedScopes);
				if (!result.IsSuccess) ShowError("Could not save permissions: " + Describe(result.ErrorCodes));
			}
			catch (Exception ex) { ShowError("Could not save permissions: " + ex.Message); }
		}

		protected void btnDisable_Click(object sender, EventArgs e)
		{
			try
			{
				var result = ES.Services.WebServers.DisableMcpAccess(SiteItemId);
				if (!result.IsSuccess) ShowError("Could not revoke access: " + Describe(result.ErrorCodes));
				else ViewState["McpBound"] = null; // reset checkboxes to defaults
			}
			catch (Exception ex) { ShowError("Could not revoke access: " + ex.Message); }
		}
	}
}
