<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="UserOrganization.ascx.cs" Inherits="FuseCP.Portal.UserOrganization" %>
<%@ Import Namespace="FuseCP.Portal" %>


<asp:Panel ID="UserOrgPanel" runat="server" Visible="false">

    <asp:Repeater ID="OrgList" runat="server" EnableViewState="false">
        <ItemTemplate>
          
                <h4 class="fcp-tile-group-title"><asp:Label ID="lblOrg" runat="server" meta:resourcekey="lblOrg" Text='<%# Eval("Text") %>' /></h4>
            


                <div class="IconsBlock">
                    <div class="fcp-tiles">
                                <asp:Repeater ID="OrgIcons" runat="server" DataSource='<%# GetIconMenuItems(Eval("ChildItems")) %>'>
                                    <ItemTemplate>
                                        <asp:Panel ID="IconPanel" runat="server" CssClass="Icon fcp-tile">
                                            <asp:HyperLink ID="imgLink" runat="server" CssClass="fcp-tile-link" NavigateUrl='<%# Eval("NavigateURL") %>'>
                                                <span class="fcp-tile-icon"><asp:Image ID="imgIcon" runat="server" CssClass="fcp-package-icon" ImageUrl='<%# Eval("ImageUrl") %>' AlternateText="" /></span>
                                                <span class="fcp-tile-label"><%# HttpUtility.HtmlEncode(Convert.ToString(Eval("Text"))) %></span>
                                            </asp:HyperLink>
                                        </asp:Panel>
                                        <asp:Panel ID="IconMenu" runat="server" CssClass="IconMenu" Visible='<%# IsIconMenuVisible(Eval("ChildItems")) %>'>
                                            <ul>
                                                <asp:Repeater ID="MenuItems" runat="server" DataSource='<%# GetIconMenuItems(Eval("ChildItems")) %>'>
                                                    <ItemTemplate>
                                                        <li><asp:HyperLink ID="HyperLink1" runat="server" NavigateUrl='<%# Eval("NavigateURL") %>'><%# Eval("Text") %></asp:HyperLink></li>
                                                    </ItemTemplate>
                                                </asp:Repeater>
                                            </ul>
                                        </asp:Panel>
                                        <ajaxToolkit:HoverMenuExtender TargetControlID="IconPanel" PopupControlID="IconMenu" runat="server"
                                            PopupPosition="Right" HoverCssClass="Icon fcp-tile Hover"></ajaxToolkit:HoverMenuExtender>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                </div>

        </ItemTemplate>
    </asp:Repeater>

</asp:Panel>

