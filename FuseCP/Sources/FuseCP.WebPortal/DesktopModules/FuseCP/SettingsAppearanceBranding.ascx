<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="SettingsAppearanceBranding.ascx.cs" Inherits="FuseCP.Portal.SettingsAppearanceBranding" %>
<%@ Import Namespace="FuseCP.Portal" %>
<%@ Register TagPrefix="fcp" TagName="CollapsiblePanel" Src="UserControls/CollapsiblePanel.ascx" %>

<fcp:CollapsiblePanel id="secAppearanceBranding" runat="server"
    TargetControlID="AppearanceBrandingPanel" Text="Appearance and Branding">
</fcp:CollapsiblePanel>
<asp:Panel ID="AppearanceBrandingPanel" runat="server" Height="0" style="overflow:hidden">
    <div class="fcp-branding" data-max-bytes="1048576" data-default-logo="<%= PortalUtils.GetThemedImage("logo.png") %>">

        <%-- Logo ------------------------------------------------------------------ --%>
        <section class="fcp-branding-section">
            <header class="fcp-branding-head">
                <h4><i class="bi bi-image"></i> <asp:Label ID="lblLogoImage" runat="server" Text="Logo Image"></asp:Label></h4>
                <p>Shown in the sidebar and on sign-in, and used as <code>#logoUrl#</code> in mail templates.</p>
            </header>

            <div class="fcp-branding-logo">
                <div class="fcp-branding-previews" aria-live="polite">
                    <figure class="fcp-branding-preview is-dark">
                        <div class="fcp-branding-canvas"><img class="fcp-branding-img" alt="Logo on dark background" /><span class="fcp-branding-empty">Image could not be loaded</span></div>
                        <figcaption>Sidebar (dark)</figcaption>
                    </figure>
                    <figure class="fcp-branding-preview is-light">
                        <div class="fcp-branding-canvas"><img class="fcp-branding-img" alt="Logo on light background" /><span class="fcp-branding-empty">Image could not be loaded</span></div>
                        <figcaption>Emails and light pages</figcaption>
                    </figure>
                </div>

                <div class="fcp-branding-controls">
                    <label class="fcp-branding-drop" for="<%= fileLogo.ClientID %>">
                        <i class="bi bi-cloud-arrow-up"></i>
                        <span class="fcp-branding-drop-title">Upload a logo</span>
                        <span class="fcp-branding-drop-hint">Drag an image here or click to choose · PNG, JPG, GIF or WebP · up to 1 MB · about 320 × 80 px works best</span>
                        <span class="fcp-branding-file" hidden></span>
                        <asp:FileUpload ID="fileLogo" runat="server" CssClass="fcp-branding-input" accept=".png,.jpg,.jpeg,.gif,.webp,image/png,image/jpeg,image/gif,image/webp" />
                    </label>
                    <div class="fcp-branding-error" role="alert" hidden></div>

                    <div class="fcp-branding-url">
                        <label for="<%= txtLogoImageURL.ClientID %>">Or use an image URL</label>
                        <div class="input-group">
                            <asp:TextBox ID="txtLogoImageURL" runat="server" CssClass="form-control" placeholder="https://example.com/logo.png"></asp:TextBox>
                            <button type="button" class="btn btn-secondary fcp-btn-neutral fcp-branding-clear" title="Use the default FuseCP logo"><i class="bi bi-arrow-counterclockwise"></i>&nbsp;Use default</button>
                        </div>
                        <small>Uploading a file replaces this address when you save.</small>
                    </div>
                </div>
            </div>
        </section>

        <%-- Demo message ---------------------------------------------------------- --%>
        <section class="fcp-branding-section">
            <header class="fcp-branding-head">
                <h4><i class="bi bi-chat-square-text"></i> <asp:Label ID="lblDemoMessage" runat="server" Text="Demo Message"></asp:Label></h4>
                <p>Shown to users whose account is in demo mode, where most changes are disabled.</p>
            </header>
            <asp:TextBox ID="txtDemoMessage" runat="server" Rows="6" TextMode="MultiLine" CssClass="form-control fcp-branding-demo"></asp:TextBox>
        </section>
    </div>
</asp:Panel>

<script type="text/javascript">
(function () {
    var root = document.currentScript && document.currentScript.previousElementSibling;
    root = root ? root.querySelector('.fcp-branding') : document.querySelector('.fcp-branding');
    if (!root || root.getAttribute('data-ready')) return;
    root.setAttribute('data-ready', '1');

    var input = root.querySelector('input[type="file"]');
    var url = root.querySelector('.fcp-branding-url input[type="text"]');
    var drop = root.querySelector('.fcp-branding-drop');
    var fileLabel = root.querySelector('.fcp-branding-file');
    var err = root.querySelector('.fcp-branding-error');
    var imgs = root.querySelectorAll('.fcp-branding-img');
    var maxBytes = +root.getAttribute('data-max-bytes');
    var OK = /^image\/(png|jpeg|gif|webp)$/;
    var objectUrl = null;

    var defaultLogo = root.getAttribute('data-default-logo');
    // empty = the portal falls back to the theme logo, so preview exactly that
    function show(src) {
        src = src || defaultLogo;
        for (var i = 0; i < imgs.length; i++) {
            if (src) { imgs[i].src = src; imgs[i].parentNode.classList.add('has-img'); }
            else { imgs[i].removeAttribute('src'); imgs[i].parentNode.classList.remove('has-img'); }
        }
    }
    function fail(msg) {
        err.textContent = msg; err.hidden = !msg;
    }
    function useFile(f) {
        fail('');
        if (!f) return;
        if (!OK.test(f.type)) { fail('Please choose a PNG, JPG, GIF or WebP image.'); input.value = ''; return; }
        if (f.size > maxBytes) { fail('That image is ' + (f.size / 1048576).toFixed(1) + ' MB. The limit is 1 MB.'); input.value = ''; return; }
        if (objectUrl) URL.revokeObjectURL(objectUrl);
        objectUrl = URL.createObjectURL(f);
        show(objectUrl);
        fileLabel.textContent = f.name + ' · ' + Math.max(1, Math.round(f.size / 1024)) + ' KB · saves when you click Save';
        fileLabel.hidden = false;
        drop.classList.add('has-file');
    }

    input.addEventListener('change', function () { useFile(input.files[0]); });
    url.addEventListener('input', function () {
        if (input.files.length) return; // a chosen file wins
        show(url.value.trim());
    });
    root.querySelector('.fcp-branding-clear').addEventListener('click', function () {
        url.value = ''; input.value = '';
        fileLabel.hidden = true; drop.classList.remove('has-file'); fail('');
        show('');
    });
    ['dragenter', 'dragover'].forEach(function (t) {
        drop.addEventListener(t, function (e) { e.preventDefault(); drop.classList.add('is-over'); });
    });
    ['dragleave', 'drop'].forEach(function (t) {
        drop.addEventListener(t, function (e) { e.preventDefault(); drop.classList.remove('is-over'); });
    });
    drop.addEventListener('drop', function (e) {
        var f = e.dataTransfer && e.dataTransfer.files[0];
        if (!f) return;
        try { var dt = new DataTransfer(); dt.items.add(f); input.files = dt.files; } catch (x) { }
        useFile(f);
    });
    for (var i = 0; i < imgs.length; i++) {
        imgs[i].addEventListener('error', function () { this.parentNode.classList.remove('has-img'); });
    }
    show(url.value.trim());
})();
</script>
