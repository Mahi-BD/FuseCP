<%@ Control AutoEventWireup="true" %>
<%@ Register TagPrefix="fcp" TagName="SiteFooter" Src="~/DesktopModules/FuseCP/SkinControls/SiteFooter.ascx" %>
<%@ Register TagPrefix="fcp" TagName="TopMenu" Src="~/DesktopModules/FuseCP/SkinControls/TopMenu.ascx" %>
<%@ Register TagPrefix="fcp" TagName="Logo" Src="~/DesktopModules/FuseCP/SkinControls/Logo.ascx" %>
<%@ Register TagPrefix="fcp" TagName="SignedInUser" Src="~/DesktopModules/FuseCP/SkinControls/SignedInUser.ascx" %>
<%@ Register TagPrefix="fcp" TagName="GlobalSearch" Src="~/DesktopModules/FuseCP/SkinControls/GlobalSearch.ascx" %>
<%@ Register TagPrefix="fcp" TagName="UserSpaceBreadcrumb" Src="~/DesktopModules/FuseCP/SkinControls/UserSpaceBreadcrumb.ascx" %>
<%@ Register TagPrefix="fcp" TagName="ThemeScripts" Src="~/DesktopModules/FuseCP/SkinControls/ThemeScripts.ascx" %>
<%-- Generated from the FuseCP modern shell template: keep the skins in sync when editing. --%>
<script>
    (function (d) {
        d.body.classList.add('fcp-has-shell');
        try { if (localStorage.getItem('fcp-nav-collapsed') === '1') d.documentElement.classList.add('fcp-nav-collapsed'); } catch (e) { }
    })(document);
</script>
<asp:ScriptManager ID="scriptManager" runat="server" EnablePartialRendering="true" EnableScriptGlobalization="true" EnableScriptLocalization="true">
    <Services>
        <asp:ServiceReference Path="~/DesktopModules/FuseCP/TaskManager.asmx" />
    </Services>
</asp:ScriptManager>
<div class="fcp-app" id="SkinOutline">
    <header class="fcp-topbar">
        <button type="button" class="fcp-icon-btn fcp-nav-toggle" aria-controls="fcpSidebar" aria-expanded="false" aria-label="Toggle navigation" title="Menu">
            <i class="bi bi-list" aria-hidden="true"></i>
        </button>
        <div class="fcp-brand fcp-brand-top logo">
            <fcp:Logo ID="logoTop" runat="server" />
        </div>
        <div class="fcp-topbar-search" id="fcpTopSearch" role="search">
            <fcp:GlobalSearch ID="globalSearch" runat="server" />
        </div>
        <div class="fcp-topbar-actions">
            <button type="button" class="fcp-icon-btn fcp-search-toggle" aria-controls="fcpTopSearch" aria-expanded="false" aria-label="Search" title="Search">
                <i class="bi bi-search" aria-hidden="true"></i>
            </button>
            <button type="button" class="fcp-icon-btn fcp-theme-toggle" aria-label="Toggle dark mode" title="Toggle dark mode">
                <i class="bi bi-moon-stars" aria-hidden="true"></i><i class="bi bi-sun" aria-hidden="true"></i>
            </button>
            <fcp:SignedInUser ID="signedInUser" runat="server" />
        </div>
    </header>

    <aside class="fcp-sidebar" id="fcpSidebar" aria-label="Main menu">
        <div class="fcp-sidebar-brand logo">
            <fcp:Logo ID="logo" runat="server" />
        </div>
        <div class="fcp-sidebar-scroll">
            <nav id="main-nav" class="main-nav">
                <fcp:TopMenu ID="leftMenu" runat="server" MenuAlignment="left" />
                <asp:PlaceHolder ID="LeftPane" runat="server"></asp:PlaceHolder>
                <fcp:TopMenu ID="rightMenu" runat="server" MenuAlignment="right" />
            </nav>
        </div>
        <div class="fcp-sidebar-foot">
            <button type="button" class="fcp-icon-btn fcp-collapse-btn" data-label-collapse="Collapse menu" data-label-expand="Expand menu" aria-label="Collapse menu" title="Collapse menu">
                <i class="bi bi-chevron-bar-left" aria-hidden="true"></i>
            </button>
        </div>
    </aside>
    <div class="fcp-backdrop" aria-hidden="true"></div>

    <div class="fcp-main">
        <main class="fcp-content primary-content" id="SkinContent">
            <div class="primary-content-heading">
                <fcp:UserSpaceBreadcrumb ID="UserSpaceBreadcrumb" runat="server" />
                <div id="ContentOneColumn" class="row">
                    <div id="Center" class="col-12 col-xl-9">
                        <asp:PlaceHolder ID="ContentPane" runat="server"></asp:PlaceHolder>
                    </div>
                    <div id="Right" class="col-12 col-xl-3">
                        <asp:PlaceHolder ID="RightPane" runat="server"></asp:PlaceHolder>
                    </div>
                </div>
            </div>
        </main>
        <footer id="Footer" class="fcp-footer content-footer">
            <fcp:SiteFooter ID="footer" runat="server" />
        </footer>
    </div>
</div>
<!-- Javascript -->
<fcp:ThemeScripts ID="themeScripts" runat="server" />
