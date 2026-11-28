<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="Login.ascx.cs" Inherits="FuseCP.Portal.Login" %>

<div class="card-body fcp-auth-form" runat="server" id="userPwdDiv">
    <p class="fcp-auth-sub">Welcome back. Sign in with your control panel account.</p>

    <div class="fcp-auth-field">
        <asp:Label runat="server" AssociatedControlID="txtUsername" CssClass="fcp-auth-label" Text="Username" />
        <div class="fcp-auth-input">
            <i class="bi bi-person" aria-hidden="true"></i>
            <asp:TextBox ID="txtUsername" runat="server" CssClass="form-control" autocomplete="username" placeholder="Enter your username"></asp:TextBox>
        </div>
        <asp:RequiredFieldValidator ID="usernameValidator" runat="server" ErrorMessage="*" Text="" ControlToValidate="txtUsername" Display="None" ValidationGroup="LoginForm"></asp:RequiredFieldValidator>
    </div>

    <div class="fcp-auth-field">
        <asp:Label runat="server" AssociatedControlID="txtPassword" CssClass="fcp-auth-label" Text="Password" />
        <div class="fcp-auth-input">
            <i class="bi bi-lock" aria-hidden="true"></i>
            <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" TextMode="Password" autocomplete="current-password" placeholder="Enter your password"></asp:TextBox>
            <button type="button" class="fcp-auth-eye" aria-label="Show password" title="Show password"><i class="bi bi-eye" aria-hidden="true"></i></button>
        </div>
        <asp:RequiredFieldValidator ID="passwordValidator" runat="server" ErrorMessage="*" Text="" ControlToValidate="txtPassword" Display="None" ValidationGroup="LoginForm"></asp:RequiredFieldValidator>
    </div>

    <div class="fcp-auth-row">
        <div class="fcp-auth-remember">
            <asp:CheckBox ID="chkRemember" runat="server" meta:resourcekey="chkRemember" Text="Remember me on this computer"></asp:CheckBox>
        </div>
        <asp:LinkButton ID="cmdForgotPassword" runat="server" CssClass="fcp-auth-link" CausesValidation="False" OnClick="cmdForgotPassword_Click">Forgot password?</asp:LinkButton>
    </div>

    <asp:LinkButton ID="btnLogin" runat="server" CssClass="btn btn-primary fcp-auth-submit" OnClick="btnLogin_Click" ValidationGroup="LoginForm" CausesValidation="True">
        <asp:Localize runat="server" meta:resourcekey="btnLogin" /><i class="bi bi-arrow-right" aria-hidden="true"></i></asp:LinkButton>
</div>

<div class="card-body fcp-auth-form" runat="server" id="tokenDiv" visible="false">
    <p class="fcp-auth-sub">Enter the verification code we just sent you to finish signing in.</p>
    <div class="fcp-auth-field">
        <asp:Label runat="server" AssociatedControlID="txtPin" CssClass="fcp-auth-label" Text="Verification code" />
        <div class="fcp-auth-input">
            <i class="bi bi-shield-lock" aria-hidden="true"></i>
            <asp:TextBox ID="txtPin" runat="server" CssClass="form-control fcp-auth-pin" placeholder="000000"></asp:TextBox>
        </div>
        <asp:RequiredFieldValidator ID="pinValidator" runat="server" ErrorMessage="*" Text="" ControlToValidate="txtPin" Display="None" ValidationGroup="PinForm"></asp:RequiredFieldValidator>
    </div>
    <asp:LinkButton ID="StyleButton2" runat="server" CssClass="btn btn-primary fcp-auth-submit" OnClick="btnVerifyPin_Click" ValidationGroup="PinForm" CausesValidation="True">
        <asp:Localize runat="server" meta:resourcekey="btnLogin" /><i class="bi bi-arrow-right" aria-hidden="true"></i>
    </asp:LinkButton>
    <div class="fcp-auth-resend">
        Didn&rsquo;t get a code?
        <asp:LinkButton runat="server" ID="btnResendPin" CssClass="fcp-auth-link" OnClick="btnResendPin_Click">
            <asp:Localize runat="server" meta:resourcekey="btResendPin" />
        </asp:LinkButton>
    </div>
</div>

<div class="card-footer fcp-auth-prefs">
    <div class="fcp-auth-pref">
        <asp:Label ID="lblLanguage" runat="server" CssClass="visually-hidden" meta:resourcekey="lblLanguage" Text="Preferred Language:" AssociatedControlID="ddlLanguage"></asp:Label>
        <i class="bi bi-translate" aria-hidden="true"></i>
        <asp:DropDownList ID="ddlLanguage" runat="server" CssClass="form-select form-select-sm" AutoPostBack="True" OnSelectedIndexChanged="ddlLanguage_SelectedIndexChanged"></asp:DropDownList>
    </div>
    <div class="fcp-auth-pref">
        <asp:Label ID="lblTheme" runat="server" CssClass="visually-hidden" meta:resourcekey="lblTheme" Text="Theme mode:" AssociatedControlID="ddlTheme"></asp:Label>
        <i class="bi bi-circle-half" aria-hidden="true"></i>
        <asp:DropDownList ID="ddlTheme" runat="server" CssClass="form-select form-select-sm"></asp:DropDownList>
    </div>
</div>

<script type="text/javascript">
    (function () {
        var themeCookieName = 'UserThemeMode';

        function byIdSuffix(idSuffix) {
            return document.querySelector('[id$="' + idSuffix + '"]');
        }

        function setCookie(name, value, days) {
            var expires = '';
            if (typeof days === 'number') {
                var date = new Date();
                date.setTime(date.getTime() + (days * 24 * 60 * 60 * 1000));
                expires = '; expires=' + date.toUTCString();
            }
            document.cookie = name + '=' + encodeURIComponent(value) + expires + '; path=/; SameSite=Lax';
        }

        function clearCookie(name) {
            document.cookie = name + '=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/; SameSite=Lax';
        }

        function applyThemeMode(mode) {
            var html = document.documentElement;
            html.classList.remove('light-theme', 'dark-theme');
            if (mode === 'light-theme' || mode === 'dark-theme') {
                html.classList.add(mode);
            }
        }

        function wireEnterToClick(inputSuffix, buttonSuffix) {
            var input = byIdSuffix(inputSuffix);
            if (!input) return;

            input.addEventListener('keydown', function (event) {
                if (event.key !== 'Enter') return;

                var button = byIdSuffix(buttonSuffix);
                if (!button) return;

                event.preventDefault();
                button.click();
            });
        }

        function wireThemeMode() {
            var themeSelect = byIdSuffix('ddlTheme');
            if (!themeSelect) return;

            themeSelect.addEventListener('change', function () {
                var selectedMode = (themeSelect.value || '').toLowerCase();

                if (selectedMode === 'auto') {
                    clearCookie(themeCookieName);
                    applyThemeMode('');
                } else if (selectedMode === 'dark-theme' || selectedMode === 'light-theme') {
                    setCookie(themeCookieName, selectedMode, 60);
                    applyThemeMode(selectedMode);
                } else {
                    setCookie(themeCookieName, 'light-theme', 60);
                    applyThemeMode('light-theme');
                }

                window.location.reload();
            });
        }

        function wirePasswordEye() {
            var btn = document.querySelector('.fcp-auth-eye');
            var input = byIdSuffix('txtPassword');
            if (!btn || !input) return;
            btn.addEventListener('click', function () {
                var show = input.type === 'password';
                input.type = show ? 'text' : 'password';
                btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
                btn.title = btn.getAttribute('aria-label');
                btn.querySelector('i').className = show ? 'bi bi-eye-slash' : 'bi bi-eye';
                input.focus();
            });
        }

        function init() {
            wirePasswordEye();
            wireEnterToClick('txtUsername', 'btnLogin');
            wireEnterToClick('txtPassword', 'btnLogin');
            wireEnterToClick('txtPin', 'StyleButton2');
            wireThemeMode();
        }

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', init);
        } else {
            init();
        }
    })();
</script>
