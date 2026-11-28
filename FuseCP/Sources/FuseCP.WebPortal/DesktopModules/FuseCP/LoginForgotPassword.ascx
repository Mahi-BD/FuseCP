<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="LoginForgotPassword.ascx.cs" Inherits="FuseCP.Portal.LoginForgotPassword" %>
<div class="card-body fcp-auth-form fcp-forgot-password">
	<p class="fcp-auth-sub">Enter your username and we&rsquo;ll e-mail you instructions to reset your password.</p>
	<div class="fcp-auth-field">
		<asp:Label ID="lblUsername" runat="server" meta:resourcekey="lblUsername" Text="User name:" CssClass="fcp-auth-label" AssociatedControlID="txtUsername"></asp:Label>
		<div class="fcp-auth-input">
			<i class="bi bi-person" aria-hidden="true"></i>
			<asp:TextBox ID="txtUsername" runat="server" CssClass="form-control" autocomplete="username" placeholder="Enter your username"></asp:TextBox>
		</div>
		<asp:RequiredFieldValidator ID="usernameValidator" runat="server" ControlToValidate="txtUsername" ErrorMessage="Please enter your username"
			Display="Dynamic" SetFocusOnError="true" CssClass="fcp-auth-error"></asp:RequiredFieldValidator>
	</div>
	<asp:LinkButton ID="btnSend" CssClass="btn btn-primary fcp-auth-submit" runat="server" OnClick="btnSend_Click"><asp:Localize runat="server" meta:resourcekey="btnSendtext" /><i class="bi bi-send" aria-hidden="true"></i></asp:LinkButton>
	<div class="fcp-auth-resend">
		<asp:LinkButton ID="cmdBack" runat="server" CssClass="fcp-auth-link" CausesValidation="False" OnClick="cmdBack_Click"><i class="bi bi-arrow-left" aria-hidden="true"></i>&nbsp;<asp:Localize runat="server" meta:resourcekey="cmdBack" /></asp:LinkButton>
	</div>
</div>
