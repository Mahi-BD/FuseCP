<%@ Control Language="C#" AutoEventWireup="true" %>
<script runat="server">
    // Cache busting: theme files are served without an expiry, so browsers can keep an
    // old main.css / fcp-shell.js after a deploy. Stamp them with the file's write time.
    protected string V(string themeRelative)
    {
        string url = ResolveUrl("~/App_Themes/" + Page.Theme + "/" + themeRelative);
        try
        {
            string path = Server.MapPath("~/App_Themes/" + Page.Theme + "/" + themeRelative);
            if (System.IO.File.Exists(path))
                url += "?v=" + System.IO.File.GetLastWriteTimeUtc(path).Ticks.ToString("x");
        }
        catch { }
        return url;
    }

    protected override void OnPreRender(EventArgs e)
    {
        base.OnPreRender(e);
        if (Page.Header == null) return;
        foreach (Control c in Page.Header.Controls)
        {
            var link = c as System.Web.UI.HtmlControls.HtmlLink;
            if (link == null || string.IsNullOrEmpty(link.Href) || link.Href.Contains("?")) continue;
            string href = link.Href;
            int i = href.IndexOf("App_Themes/", StringComparison.OrdinalIgnoreCase);
            if (i < 0 || !href.EndsWith(".css", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                string path = Server.MapPath("~/" + href.Substring(i));
                if (System.IO.File.Exists(path))
                    link.Href = href + "?v=" + System.IO.File.GetLastWriteTimeUtc(path).Ticks.ToString("x");
            }
            catch { }
        }
    }
</script>
<!-- Shared runtime script stack for default portal skins. -->
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/jquery/jquery-2.1.0.min.js") %>'></script>
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/bootstrap/bootstrap.js") %>'></script>
<script src='<%= V("js/fcp-common.js") %>'></script>
<script src='<%= V("js/fcp-shell.js") %>'></script>
<script src='<%= V("js/fcp-mailtemplates.js") %>'></script>
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/fcp-charts.js") %>'></script>
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/fcp-elements.js") %>'></script>
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/plugin/plugins.js") %>'></script>
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/jquery-ui/jquery-ui-1.10.4.custom.min.js") %>'></script>
<script src='<%= ResolveUrl("~/App_Themes/" + Page.Theme + "/js/jquery/jquery.matchHeight.js") %>'></script>

<style type="text/css">
  #fcp-global-busy-banner {
    position: fixed;
    top: 12px;
    right: 12px;
    z-index: 50000;
    display: none;
    max-width: 420px;
    box-shadow: 0 4px 14px rgba(0, 0, 0, 0.2);
  }
</style>

<div id="fcp-global-busy-banner" class="alert alert-info" role="status" aria-live="polite">
  Processing your request. Please wait...
</div>

<script type="text/javascript">
  (function () {
    if (window.fcpGlobalBusy) {
      return;
    }

    var busy = false;
    var disabledControls = [];

    function getBanner() {
      return document.getElementById('fcp-global-busy-banner');
    }

    function setBanner(message) {
      var banner = getBanner();
      if (!banner) return;
      banner.innerHTML = message || 'Processing your request. Please wait...';
      banner.style.display = 'block';
    }

    function hideBanner() {
      var banner = getBanner();
      if (!banner) return;
      banner.style.display = 'none';
    }

    function shouldSkipControl(control) {
      if (!control) return true;
      if (control.getAttribute('data-busy-ignore') === 'true') return true;
      if ((control.className || '').indexOf('no-busy-lock') >= 0) return true;

      var text = ((control.value || '') + ' ' + (control.innerText || '')).toLowerCase();
      if (text.indexOf('cancel') >= 0 || text.indexOf('close') >= 0 || text.indexOf('back') >= 0) {
        return true;
      }

      return false;
    }

    function disableControl(control) {
      if (!control || shouldSkipControl(control) || control.disabled) return;
      disabledControls.push(control);
      control.disabled = true;
      control.setAttribute('aria-disabled', 'true');
      if (!control.classList.contains('disabled')) {
        control.classList.add('disabled');
        control.setAttribute('data-busy-added-class', 'true');
      }
    }

    function disableActionControls() {
      disabledControls = [];

      var actionControls = document.querySelectorAll('input[type="submit"], input[type="button"], button, a.btn, a[role="button"]');
      for (var i = 0; i < actionControls.length; i++) {
        disableControl(actionControls[i]);
      }
    }

    function restoreControls() {
      for (var i = 0; i < disabledControls.length; i++) {
        var control = disabledControls[i];
        if (!control) continue;
        control.disabled = false;
        control.removeAttribute('aria-disabled');
        // Only remove the class we added; controls that were disabled by the page stay disabled.
        if (control.getAttribute('data-busy-added-class') === 'true') {
          control.classList.remove('disabled');
          control.removeAttribute('data-busy-added-class');
        }
      }
      disabledControls = [];
    }

    function beginBusy(message) {
      if (busy) return false;
      busy = true;
      disableActionControls();
      setBanner(message);
      return true;
    }

    function endBusy() {
      busy = false;
      hideBanner();
      restoreControls();
    }

    window.fcpGlobalBusy = {
      start: beginBusy,
      stop: endBusy
    };

    document.addEventListener('click', function (evt) {
      if (busy) {
        evt.preventDefault();
        evt.stopPropagation();
      }
    }, true);

    document.addEventListener('submit', function (evt) {
      if (busy) {
        evt.preventDefault();
        return;
      }

      var message = 'Processing your request. Please wait...';
      if (evt.submitter && evt.submitter.getAttribute) {
        var custom = evt.submitter.getAttribute('data-busy-message');
        if (custom) message = custom;
      }

      beginBusy(message);
    }, true);

    if (window.Sys && window.Sys.WebForms && window.Sys.WebForms.PageRequestManager) {
      var prm = window.Sys.WebForms.PageRequestManager.getInstance();
      prm.add_initializeRequest(function () {
        beginBusy('Loading updated content...');
      });
      prm.add_endRequest(function () {
        endBusy();
      });
    }
  })();
</script>
