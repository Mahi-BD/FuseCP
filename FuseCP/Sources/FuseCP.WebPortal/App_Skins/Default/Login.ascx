<%@ Control AutoEventWireup="true" %>
<%@ Register TagPrefix="fcp" TagName="SiteFooter" Src="~/DesktopModules/FuseCP/SkinControls/SiteFooter.ascx" %>
<%@ Register TagPrefix="fcp" TagName="Logo" Src="~/DesktopModules/FuseCP/SkinControls/Logo.ascx" %>
<%@ Register TagPrefix="fcp" TagName="ThemeScripts" Src="~/DesktopModules/FuseCP/SkinControls/ThemeScripts.ascx" %>
<div class="fcp-auth">
    <aside class="fcp-auth-brand" aria-hidden="true">
        <div class="fcp-auth-brand-top">
            <span class="fcp-auth-brand-mark"><i class="bi bi-hdd-stack"></i></span>
            <span class="fcp-auth-brand-name">Hosting Control Panel</span>
        </div>
        <div class="fcp-auth-brand-copy">
            <h2>Everything you host, managed from one place.</h2>
            <p>Web sites, domains, e-mail, databases and servers &mdash; with the tools to keep them running smoothly.</p>
            <ul class="fcp-auth-features">
                <li><span><i class="bi bi-globe2"></i></span><div><strong>Web sites &amp; domains</strong>IIS sites, DNS zones, SSL and pointers</div></li>
                <li><span><i class="bi bi-envelope"></i></span><div><strong>Mail, databases &amp; FTP</strong>Mailboxes, SQL Server, MySQL and FTP accounts</div></li>
                <li><span><i class="bi bi-shield-check"></i></span><div><strong>Secure by default</strong>Two-step verification and role-based access</div></li>
            </ul>
        </div>
        <div class="fcp-auth-brand-foot">&copy; <%= DateTime.Now.Year %> &middot; Powered by FuseCP</div>
    </aside>

    <main class="fcp-auth-main">
        <div class="fcp-auth-panel" id="SkinContent">
            <a class="fcp-auth-logo" href='<%= Page.ResolveUrl("~/") %>'>
                <asp:Image runat="server" SkinID="Logo" alt="FuseCP" />
            </a>
            <asp:PlaceHolder ID="ContentPane" runat="server"></asp:PlaceHolder>
            <div class="fcp-auth-footer">
                <fcp:SiteFooter ID="SiteFooter2" runat="server" />
            </div>
        </div>
    </main>
</div>

<!-- Javascript -->
<fcp:ThemeScripts ID="themeScripts" runat="server" />
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/fcp-form-layouts.js") %>'></script>
