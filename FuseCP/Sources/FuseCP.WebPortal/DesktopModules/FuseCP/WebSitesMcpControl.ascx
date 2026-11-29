<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="WebSitesMcpControl.ascx.cs" Inherits="FuseCP.Portal.WebSitesMcpControl" %>
<div class="fcp-mcp">
    <div class="fcp-mcp-intro">
        <div class="fcp-mcp-intro-icon"><i class="bi bi-robot" aria-hidden="true"></i></div>
        <div>
            <h3 class="fcp-mcp-title">Connect an AI assistant to this web site</h3>
            <p class="fcp-mcp-lead">
                Model Context Protocol (MCP) lets an AI assistant such as Claude, ChatGPT, Gemini, Cursor or VS Code Copilot manage this site for you:
                upload and download files, work with its databases, create FTP accounts, fix SSL, and switch the .NET / PHP version.
                The access token only works for <strong><asp:Literal ID="litSiteName" runat="server" /></strong> and only for the permissions you tick below.
            </p>
        </div>
        <div class="fcp-mcp-status">
            <asp:Label ID="lblStatus" runat="server" CssClass="badge" />
        </div>
    </div>

    <asp:PlaceHolder ID="pnlError" runat="server" Visible="false">
        <div class="alert alert-danger" role="alert"><asp:Literal ID="litError" runat="server" /></div>
    </asp:PlaceHolder>

    <%-- one-time token display --%>
    <asp:PlaceHolder ID="pnlNewToken" runat="server" Visible="false">
        <div class="alert alert-warning fcp-mcp-token-alert" role="alert">
            <div class="fcp-mcp-token-head">
                <i class="bi bi-key-fill" aria-hidden="true"></i>
                <strong>Copy your access token now. For security it is shown only once.</strong>
            </div>
            <div class="input-group">
                <input type="text" readonly="readonly" class="form-control font-monospace" id="fcpMcpToken" value="<%= Server.HtmlEncode(NewToken) %>" />
                <button type="button" class="btn btn-dark" data-fcp-copy="#fcpMcpToken"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
            </div>
            <div class="fcp-mcp-hint">Anyone with this token can act on this site with the permissions below. If it leaks, click <em>Regenerate token</em>.</div>
        </div>
    </asp:PlaceHolder>

    <div class="row g-4">
        <div class="col-xl-7">
            <div class="card fcp-mcp-card h-100">
                <div class="card-header"><i class="bi bi-plug" aria-hidden="true"></i>&nbsp;Connection</div>
                <div class="card-body">
                    <label class="form-label" for="fcpMcpEndpoint">MCP server URL</label>
                    <div class="input-group mb-3">
                        <input type="text" readonly="readonly" class="form-control font-monospace" id="fcpMcpEndpoint" value="<%= Server.HtmlEncode(EndpointUrl) %>" />
                        <button type="button" class="btn btn-outline-secondary" data-fcp-copy="#fcpMcpEndpoint"><i class="bi bi-clipboard" aria-hidden="true"></i></button>
                    </div>

                    <asp:PlaceHolder ID="pnlTokenInfo" runat="server" Visible="false">
                        <dl class="fcp-mcp-facts">
                            <dt>Token</dt><dd class="font-monospace">fcpmcp_<%= SiteItemId %>_••••••••<asp:Literal ID="litTokenHint" runat="server" /></dd>
                            <dt>Created</dt><dd><asp:Literal ID="litCreated" runat="server" /></dd>
                            <dt>Last used</dt><dd><asp:Literal ID="litLastUsed" runat="server" /></dd>
                        </dl>
                    </asp:PlaceHolder>

                    <div class="fcp-mcp-clients">
                        <ul class="nav nav-pills fcp-mcp-client-tabs" role="tablist">
                            <li class="nav-item"><button type="button" class="nav-link active" data-fcp-mcp-tab="claudecode">Claude Code</button></li>
                            <li class="nav-item"><button type="button" class="nav-link" data-fcp-mcp-tab="desktop">Claude Desktop / Cursor</button></li>
                            <li class="nav-item"><button type="button" class="nav-link" data-fcp-mcp-tab="vscode">VS Code</button></li>
                            <li class="nav-item"><button type="button" class="nav-link" data-fcp-mcp-tab="web">claude.ai</button></li>
                            <li class="nav-item"><button type="button" class="nav-link" data-fcp-mcp-tab="chatgpt">ChatGPT</button></li>
                            <li class="nav-item"><button type="button" class="nav-link" data-fcp-mcp-tab="gemini">Gemini</button></li>
                        </ul>
                        <div class="fcp-mcp-client-pane" data-fcp-mcp-pane="claudecode">
                            <p>Run in a terminal:</p>
                            <pre class="fcp-mcp-code" id="fcpMcpCc"><%= Server.HtmlEncode(SnippetClaudeCode) %></pre>
                            <button type="button" class="btn btn-sm btn-outline-secondary" data-fcp-copy="#fcpMcpCc"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
                        </div>
                        <div class="fcp-mcp-client-pane" data-fcp-mcp-pane="desktop" hidden="hidden">
                            <p>Add to <code>claude_desktop_config.json</code> (Settings › Developer › Edit Config) or Cursor's <code>~/.cursor/mcp.json</code>. Needs Node.js.</p>
                            <pre class="fcp-mcp-code" id="fcpMcpDesk"><%= Server.HtmlEncode(SnippetDesktop) %></pre>
                            <button type="button" class="btn btn-sm btn-outline-secondary" data-fcp-copy="#fcpMcpDesk"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
                        </div>
                        <div class="fcp-mcp-client-pane" data-fcp-mcp-pane="vscode" hidden="hidden">
                            <p>Add to <code>.vscode/mcp.json</code> in your project:</p>
                            <pre class="fcp-mcp-code" id="fcpMcpVs"><%= Server.HtmlEncode(SnippetVsCode) %></pre>
                            <button type="button" class="btn btn-sm btn-outline-secondary" data-fcp-copy="#fcpMcpVs"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
                        </div>
                        <div class="fcp-mcp-client-pane" data-fcp-mcp-pane="web" hidden="hidden">
                            <p>In claude.ai open <em>Settings › Connectors › Add custom connector</em> and paste this URL. The token is part of the URL, so keep the URL secret.</p>
                            <pre class="fcp-mcp-code" id="fcpMcpWeb"><%= Server.HtmlEncode(SnippetUrl) %></pre>
                            <button type="button" class="btn btn-sm btn-outline-secondary" data-fcp-copy="#fcpMcpWeb"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
                            <%= PublicUrlWarning %>
                        </div>
                        <div class="fcp-mcp-client-pane" data-fcp-mcp-pane="chatgpt" hidden="hidden">
                            <ol class="fcp-mcp-steps">
                                <li>In ChatGPT open <em>Settings › Apps &amp; Connectors › Advanced settings</em> and turn on <strong>Developer mode</strong>.</li>
                                <li>Back in <em>Apps &amp; Connectors</em> click <strong>Create</strong>, enter a name, paste the URL below as <em>MCP Server URL</em>, set <em>Authentication</em> to <strong>No authentication</strong> (the token is inside the URL) and confirm.</li>
                                <li>In a chat click <strong>+</strong> › <em>Developer mode</em> and pick the connector.</li>
                            </ol>
                            <pre class="fcp-mcp-code" id="fcpMcpGpt"><%= Server.HtmlEncode(SnippetUrl) %></pre>
                            <button type="button" class="btn btn-sm btn-outline-secondary" data-fcp-copy="#fcpMcpGpt"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
                            <%= PublicUrlWarning %>
                        </div>
                        <div class="fcp-mcp-client-pane" data-fcp-mcp-pane="gemini" hidden="hidden">
                            <p>Gemini CLI: run in a terminal</p>
                            <pre class="fcp-mcp-code" id="fcpMcpGem"><%= Server.HtmlEncode(SnippetGemini) %></pre>
                            <button type="button" class="btn btn-sm btn-outline-secondary" data-fcp-copy="#fcpMcpGem"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
                            <p class="mt-3">…or add it to <code>~/.gemini/settings.json</code>:</p>
                            <pre class="fcp-mcp-code" id="fcpMcpGemJson"><%= Server.HtmlEncode(SnippetGeminiJson) %></pre>
                            <button type="button" class="btn btn-sm btn-outline-secondary" data-fcp-copy="#fcpMcpGemJson"><i class="bi bi-clipboard" aria-hidden="true"></i>&nbsp;Copy</button>
                        </div>
                    </div>
                    <p class="fcp-mcp-hint mb-0">
                        <i class="bi bi-book" aria-hidden="true"></i>&nbsp;Step-by-step guide:
                        <a href="<%= ResolveUrl("~/Docs/mcp.html") %>" target="_blank" rel="noopener">How to connect an AI assistant with MCP</a>
                    </p>
                </div>
            </div>
        </div>

        <div class="col-xl-5">
            <div class="card fcp-mcp-card h-100">
                <div class="card-header"><i class="bi bi-shield-check" aria-hidden="true"></i>&nbsp;What the AI may do</div>
                <div class="card-body">
                    <div class="fcp-mcp-scopes">
                        <label class="fcp-mcp-scope"><asp:CheckBox ID="chkFilesRead" runat="server" /><span><strong>Read files</strong><small>List and download files of this site</small></span></label>
                        <label class="fcp-mcp-scope"><asp:CheckBox ID="chkFilesWrite" runat="server" /><span><strong>Change files</strong><small>Upload, edit, delete, zip and unzip</small></span></label>
                        <label class="fcp-mcp-scope"><asp:CheckBox ID="chkDbRead" runat="server" /><span><strong>Query databases</strong><small>List databases, run SELECT with a DB user's own login</small></span></label>
                        <label class="fcp-mcp-scope"><asp:CheckBox ID="chkDbWrite" runat="server" /><span><strong>Manage databases</strong><small>Create/delete databases and users, run SQL changes, backup &amp; restore</small></span></label>
                        <label class="fcp-mcp-scope"><asp:CheckBox ID="chkFtp" runat="server" /><span><strong>FTP accounts</strong><small>Create, change and delete FTP accounts inside this site</small></span></label>
                        <label class="fcp-mcp-scope"><asp:CheckBox ID="chkSsl" runat="server" /><span><strong>SSL certificates</strong><small>Check, issue Let's Encrypt, install PFX, remove</small></span></label>
                        <label class="fcp-mcp-scope"><asp:CheckBox ID="chkSite" runat="server" /><span><strong>Site configuration</strong><small>.NET Framework / .NET Core, PHP, default documents, restart</small></span></label>
                    </div>
                    <div class="fcp-mcp-actions">
                        <asp:LinkButton ID="btnEnable" runat="server" CssClass="btn btn-primary" OnClick="btnEnable_Click" CausesValidation="false">
                            <i class="bi bi-key" aria-hidden="true"></i>&nbsp;Generate access token
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnUpdate" runat="server" CssClass="btn btn-success" OnClick="btnUpdate_Click" CausesValidation="false">
                            <i class="bi bi-check-lg" aria-hidden="true"></i>&nbsp;Save permissions
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnRegenerate" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnEnable_Click" CausesValidation="false"
                            OnClientClick="return confirm('Generate a new token? The current token stops working immediately and connected AI clients must be updated.');">
                            <i class="bi bi-arrow-repeat" aria-hidden="true"></i>&nbsp;Regenerate token
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnDisable" runat="server" CssClass="btn btn-outline-danger" OnClick="btnDisable_Click" CausesValidation="false"
                            OnClientClick="return confirm('Revoke AI access to this web site? Connected AI clients lose access immediately.');">
                            <i class="bi bi-x-octagon" aria-hidden="true"></i>&nbsp;Revoke access
                        </asp:LinkButton>
                    </div>
                    <p class="fcp-mcp-hint mb-0">Every action the AI takes runs as the hosting space owner, respects the plan's quotas and is written to the audit log.</p>
                </div>
            </div>
        </div>
    </div>
</div>
<script>
(function () {
    // delegated on document so it keeps working after partial (UpdatePanel) postbacks
    if (window.fcpMcpWired) return;
    window.fcpMcpWired = true;
    document.addEventListener('click', function (e) {
        var root = e.target.closest && e.target.closest('.fcp-mcp');
        if (!root) return;
        var copy = e.target.closest('[data-fcp-copy]');
        if (copy) {
            var el = root.querySelector(copy.getAttribute('data-fcp-copy'));
            var text = el.value !== undefined && el.tagName === 'INPUT' ? el.value : el.textContent;
            var done = function () { var o = copy.innerHTML; copy.innerHTML = '<i class="bi bi-check2"></i>&nbsp;Copied'; setTimeout(function () { copy.innerHTML = o; }, 1500); };
            if (navigator.clipboard && window.isSecureContext) navigator.clipboard.writeText(text).then(done);
            else { var t = document.createElement('textarea'); t.value = text; document.body.appendChild(t); t.select(); document.execCommand('copy'); t.remove(); done(); }
            return;
        }
        var tab = e.target.closest('[data-fcp-mcp-tab]');
        if (tab) {
            var name = tab.getAttribute('data-fcp-mcp-tab');
            root.querySelectorAll('[data-fcp-mcp-tab]').forEach(function (b) { b.classList.toggle('active', b === tab); });
            root.querySelectorAll('[data-fcp-mcp-pane]').forEach(function (p) { p.hidden = p.getAttribute('data-fcp-mcp-pane') !== name; });
        }
    });
})();
</script>
