<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="SignedInUser.ascx.cs" Inherits="FuseCP.Portal.SkinControls.SignedInUser" %>

<asp:Panel ID="AnonymousPanel" runat="server" CssClass="signedin-anonymous">
	<asp:HyperLink ID="lnkSignIn" runat="server" meta:resourcekey="lnkSignIn">Sign In</asp:HyperLink>
</asp:Panel>

<asp:Panel ID="LoggedPanel" runat="server" CssClass="fcp-user">
    <button type="button" class="fcp-user-btn" aria-haspopup="true" aria-expanded="false" aria-controls="fcpUserMenu">
        <span class="fcp-avatar" aria-hidden="true"><asp:Literal ID="litUserInitial" runat="server" /></span>
        <span class="fcp-user-name"><asp:Literal ID="litUserName" runat="server" /></span>
        <i class="bi bi-chevron-down" aria-hidden="true"></i>
    </button>
    <div class="dropdown-menu dropdown-menu-end" id="fcpUserMenu" role="menu">
        <div class="fcp-user-head">
            <span class="fcp-avatar" aria-hidden="true"><asp:Literal ID="litUserInitial2" runat="server" /></span>
            <span class="min-w-0">
                <strong><asp:Literal ID="litUserFullName" runat="server" /></strong>
                <small><asp:Literal ID="litUserRole" runat="server" /></small>
            </span>
        </div>
        <asp:HyperLink ID="lnkEditUserDetails" runat="server" CssClass="dropdown-item" role="menuitem">
            <i class="bi bi-person-gear" aria-hidden="true"></i>
            <asp:Localize runat="server" meta:resourcekey="lnkEditUserDetails" Text="My Account" />
        </asp:HyperLink>
        <div class="fcp-user-theme" role="group" aria-label="Theme">
            <button type="button" data-fcp-theme="light"><i class="bi bi-sun" aria-hidden="true"></i>Light</button>
            <button type="button" data-fcp-theme="dark"><i class="bi bi-moon-stars" aria-hidden="true"></i>Dark</button>
            <button type="button" data-fcp-theme="system"><i class="bi bi-circle-half" aria-hidden="true"></i>System</button>
        </div>
        <asp:LinkButton ID="cmdSignOut" runat="server" CausesValidation="false" OnClick="cmdSignOut_Click" CssClass="dropdown-item fcp-user-signout" role="menuitem">
            <i class="bi bi-box-arrow-right" aria-hidden="true"></i>
            <asp:Localize runat="server" meta:resourcekey="cmdSignOut" Text="Sign Out" />
        </asp:LinkButton>
    </div>
</asp:Panel>

<%-- Legacy compact panel: kept for code-behind compatibility, hidden by the modern shell. --%>
<asp:Panel ID="LoggedPanelSm" runat="server" CssClass="signedin-mobile" Visible="false">
    <asp:HyperLink ID="lnkEditUserDetailsSm" runat="server"><i class="bi bi-person" aria-hidden="true"></i></asp:HyperLink>
    <asp:LinkButton ID="cmdSignOutSm" runat="server" CausesValidation="false" OnClick="cmdSignOut_Click"><i class="bi bi-box-arrow-right" aria-hidden="true"></i></asp:LinkButton>
</asp:Panel>
