<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="WebSitesHomeFolderControl.ascx.cs" Inherits="FuseCP.Portal.WebSitesHomeFolderControl" %>
<%@ Register Src="UserControls/FileLookup.ascx" TagName="FileLookup" TagPrefix="uc1" %>
<div class="fcp-hf">

    <section class="fcp-hf-section">
        <h4 class="fcp-hf-title"><i class="bi bi-folder2-open" aria-hidden="true"></i> Content location</h4>
        <div class="fcp-hf-location">
        <div class="fcp-hf-choice">
            <div class="fcp-hf-pill"><asp:RadioButton ID="rbLocationFolder" meta:resourcekey="rbLocationFolder" GroupName="Content" AutoPostBack="True"
                Text="Directory in your home folder" runat="server" Checked="True" OnCheckedChanged="rbLocationFolder_CheckedChanged" /></div>
            <div class="fcp-hf-pill"><asp:RadioButton ID="rbLocationRedirect" meta:resourcekey="rbLocationRedirect" GroupName="Content" AutoPostBack="True"
                Text="Redirection to URL" runat="server" OnCheckedChanged="rbLocationRedirect_CheckedChanged" /></div>
        </div>

        <div id="tblFolder" runat="server" class="fcp-hf-field">
            <asp:Label ID="lblSitePath" runat="server" meta:resourcekey="lblSitePath" Text="Path:" CssClass="fcp-hf-label" />
            <div class="fcp-hf-control">
                <uc1:FileLookup ID="fileLookup" runat="server" />
            </div>
        </div>

        <div id="tblRedirect" runat="server" class="fcp-hf-field">
            <span class="fcp-hf-label">URL:</span>
            <div class="fcp-hf-control">
                <asp:TextBox ID="txtRedirectUrl" runat="server" CssClass="form-control" Width="420px" />
                <asp:RequiredFieldValidator ID="valRedirection" CssClass="text-danger small" ControlToValidate="txtRedirectUrl" Display="Dynamic"
                    ErrorMessage="Please enter the redirection URL" runat="server" />
                <div class="fcp-hf-checks mt-2">
                    <div class="fcp-hf-check"><asp:CheckBox ID="chkRedirectExactUrl" Text="The exact URL entered above" runat="server" /></div>
                    <div class="fcp-hf-check"><asp:CheckBox ID="chkRedirectDirectoryBelow" Text="A directory below URL entered" runat="server" /></div>
                    <div class="fcp-hf-check"><asp:CheckBox ID="chkRedirectPermanent" Text="A permanent redirection to this resource" runat="server" /></div>
                </div>
            </div>
        </div>
        </div>
    </section>

    <div class="fcp-hf-grid">
        <section class="fcp-hf-card">
            <h4 class="fcp-hf-title"><i class="bi bi-shield-lock" aria-hidden="true"></i>
                <asp:Label ID="lblSecuritySettings" runat="server" meta:resourcekey="lblSecuritySettings" Text="Security Settings:" /></h4>
            <div class="fcp-hf-checks">
                <div class="fcp-hf-check"><asp:CheckBox ID="chkWrite" meta:resourcekey="chkAllowWrite" Text="Write" runat="server" /></div>
                <div class="fcp-hf-check"><asp:CheckBox ID="chkDirectoryBrowsing" meta:resourcekey="chkAllowDirectoryBrowsing" Text="Directory browsing" runat="server" /></div>
                <div class="fcp-hf-check"><asp:CheckBox ID="chkParentPaths" meta:resourcekey="chkParentPaths" Text="Enabled Parent Paths" runat="server" /></div>
                <div id="rowDedicatedPool" runat="server" class="fcp-hf-check">
                    <asp:CheckBox ID="chkDedicatedPool" meta:resourcekey="chkDedicatedPool" Text="Dedicated Application Pool" runat="server" />
                </div>
            </div>
        </section>

        <asp:PlaceHolder runat="server" ID="pnlCustomAuth">
        <section class="fcp-hf-card">
            <h4 class="fcp-hf-title"><i class="bi bi-person-lock" aria-hidden="true"></i>
                <asp:Label ID="lblAuthentication" runat="server" meta:resourcekey="lblAuthentication" Text="Authentication:" /></h4>
            <div class="fcp-hf-checks">
                <div class="fcp-hf-check"><asp:CheckBox ID="chkAuthAnonymous" meta:resourcekey="chkAuthAnonymous" Text="Enable anonymous access" runat="server" /></div>
                <div class="fcp-hf-check"><asp:CheckBox ID="chkAuthWindows" meta:resourcekey="chkAuthWindows" Text="Integrated Windows authentication" runat="server" /></div>
                <div class="fcp-hf-check"><asp:CheckBox ID="chkAuthBasic" meta:resourcekey="chkAuthBasic" Text="Basic authentication" runat="server" /></div>
            </div>
        </section>
        </asp:PlaceHolder>

        <section class="fcp-hf-card">
            <h4 class="fcp-hf-title"><i class="bi bi-file-zip" aria-hidden="true"></i>
                <asp:Label ID="lblCompression" runat="server" meta:resourcekey="lblCompression" Text="Compression:" /></h4>
            <div class="fcp-hf-checks">
                <div class="fcp-hf-check"><asp:CheckBox ID="chkDynamicCompression" meta:resourcekey="chkDynamicCompression" Text="Enable dynamic compression" runat="server" /></div>
                <div class="fcp-hf-check"><asp:CheckBox ID="chkStaticCompression" meta:resourcekey="chkStaticCompression" Text="Enable static compression" runat="server" /></div>
            </div>
        </section>

        <asp:PlaceHolder runat="server" ID="pnlDefaultDocuments">
        <section class="fcp-hf-card">
            <h4 class="fcp-hf-title"><i class="bi bi-file-earmark-text" aria-hidden="true"></i>
                <asp:Label ID="lblDefaultDocuments" runat="server" meta:resourcekey="lblDefaultDocuments" Text="Default Documents:" /></h4>
            <asp:TextBox ID="txtDefaultDocs" runat="server" TextMode="MultiLine" Rows="6" CssClass="form-control fcp-hf-docs" />
            <div class="fcp-hf-hint">One file name per line, in order of priority.</div>
        </section>
        </asp:PlaceHolder>
    </div>
</div>
