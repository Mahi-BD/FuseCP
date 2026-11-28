/*
 * FuseCP mail template editor (Configuration > Mail Templates > any letter).
 *
 * Progressive enhancement of the legacy Settings*Letter.ascx tables: the server
 * controls are moved (never recreated), so their names, view state and postback
 * stay exactly as before. Without this script the plain table still works.
 *
 * Layout:  settings (enable switch, From / CC / Subject / Priority / extra fields)
 *          editor tabs (HTML / Text / SMS / ...)  |  live preview (desktop / mobile)
 *          template variables as click-to-insert chips
 *
 * The preview renders the FuseCP template syntax with sample data:
 *   #expr#                      -> sample value (unknown expressions are highlighted)
 *   ##                          -> literal #
 *   <ad:if test="#..#">a<ad:else>b</ad:if>   -> a   (the "true" branch)
 *   <ad:foreach collection=".." var="x">..</ad:foreach>  -> body once
 *   any other <ad:*> tag        -> removed, content kept
 */
(function () {
    'use strict';

    var doc = document;

    // ------------------------------------------------------------ sample data --
    var SAMPLE = {
        firstname: 'John', lastname: 'Smith', fullname: 'John Smith',
        username: 'john.smith', loginname: 'john.smith', password: 'Xr7#pL2q',
        email: 'john.smith@example.com', secondaryemail: 'john@example.org', primaryemailaddress: 'john.smith@example.com',
        companyname: 'Example Ltd', address: '12 Market Street', city: 'Rajshahi', country: 'Bangladesh', zip: '6000',
        phone: '+880 1700 000000', primaryphone: '+880 1700 000000', fax: '', instantmessenger: '',
        packagename: 'Business Unlimited', spacename: 'Business Unlimited', planname: 'Business Unlimited',
        purchasedate: '27 Nov 2026', created: '27 Nov 2026', expirationdate: '27 Nov 2027', date: '27 Nov 2026',
        domain: 'example.com', domainname: 'example.com', itemname: 'example.com', name: 'example.com',
        organizationname: 'Example Organization', organizationid: 'example-org',
        displayname: 'John Smith', accountname: 'john.smith', samaccountname: 'john.smith',
        userprincipalname: 'john.smith@example.com', mailboxname: 'john.smith@example.com',
        url: 'https://panel.example.com', logourl: 'https://panel.example.com/logo.png',
        passwordresetlink: 'https://panel.example.com/reset?token=sample', resetlink: 'https://panel.example.com/reset?token=sample',
        pincode: '482913', code: '482913', verificationcode: '482913',
        hostname: 'vps01.example.com', ipaddress: '203.0.113.10', externalips: '203.0.113.10',
        quotaallocatedvalue: 'Unlimited', quotausedvalue: '0', quotaname: 'Disk space, MB',
        status: 'Active', role: 'User', roleid: 'User',
        smtpserver: 'mail.example.com', smtpservers: 'mail.example.com', activesyncserver: 'mail.example.com',
        owaurl: 'https://mail.example.com/owa', samdomain: 'EXAMPLE', samusername: 'EXAMPLE\\john.smith',
        pswreseturl: 'https://panel.example.com/reset?token=sample', user: 'John Smith',
        ftpip: '203.0.113.21', previewdomain: 'preview.hostingcompany.com', packagerootfolder: 'C:\\HostingSpaces\\john.smith',
        nameserver: 'ns1.hostingcompany.com', externalip: '203.0.113.25', folder: '\\', autodiscoverdomain: 'autodiscover.example.com',
        cpucores: '2', ramsize: '4096', hddsize: '80', operatingsystemtemplate: 'Windows Server 2022', administratorpassword: 'Vx9!mQ4z',
        dnsserver: '8.8.8.8', type: 'NS', value: 'ns1.hostingcompany.com', customer: 'John Smith', registrar: 'Namecheap',
        passwordexpirationdatetime: '05 Dec 2026', passwordresetpincode: '482913', defaultdomain: 'example.com', accountdomain: 'example.com'
    };

    // Sample allocation per quota for <ad:NumericQuota quota=".."/> calls (-1 = Unlimited)
    var QUOTA_SAMPLE = { 'OS.Diskspace': '10240', 'OS.Bandwidth': 'Unlimited', 'OS.Domains': '10', 'OS.SubDomains': '50',
        'Web.Sites': '10', 'FTP.Accounts': '10', 'Mail.Accounts': '25', 'Mail.Forwardings': '25', 'Mail.Groups': '10', 'Mail.Lists': '5',
        'Stats.Sites': '10' };
    function quotaSample(q) {
        if (Object.prototype.hasOwnProperty.call(QUOTA_SAMPLE, q)) return QUOTA_SAMPLE[q];
        if (/\.(Databases|Users)$/.test(q)) return '5';
        if (/CpuNumber$/.test(q)) return '2';
        if (/\.Ram$/.test(q)) return '4096';
        if (/\.Hdd$/.test(q)) return '80';
        return '10';
    }

    // <ad:template name="X">body</ad:template> definitions are removed; calls like
    // <ad:X quota="OS.Diskspace" /> are replaced by the body, with quota lookups
    // answered from QUOTA_SAMPLE and other attributes substituted by name.
    function expandTemplates(src) {
        var defs = {};
        src = src.replace(/<ad:template\s+name="([^"]+)"[^>]*>([\s\S]*?)<\/ad:template>/gi, function (all, name, body) {
            defs[name.toLowerCase()] = body; return '';
        });
        return src.replace(/<ad:([A-Za-z]+)\b([^>]*?)\/>/g, function (all, name, attrs) {
            var body = defs[name.toLowerCase()];
            if (body === undefined) return all;
            var a = {}; attrs.replace(/([A-Za-z_]+)="([^"]*)"/g, function (m, k, v) { a[k] = v; return m; });
            if (a.quota !== undefined) {
                // the quota helpers just print the allocation (or Enabled / Unlimited)
                if (/BooleanQuota/i.test(name)) return /Php|AspNet40/i.test(a.quota) ? 'Enabled' : 'Disabled';
                return quotaSample(a.quota);
            }
            return body.replace(/#([A-Za-z_]+)#/g, function (m, k) { return a[k] !== undefined ? a[k] : m; });
        });
    }

    // Shown for #logoUrl# when the template's Logo Url field is empty.
    var LOGO_PLACEHOLDER = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(
        '<svg xmlns="http://www.w3.org/2000/svg" width="160" height="40" viewBox="0 0 160 40">' +
        '<rect width="160" height="40" rx="6" fill="#e8eef9"/>' +
        '<text x="80" y="25" text-anchor="middle" font-family="Segoe UI,Arial,sans-serif" font-size="13" font-weight="600" fill="#4b5d7a">Your logo</text></svg>');

    function sampleFor(expr) {
        var e = expr.trim();
        if (/^signup$/i.test(e)) return 'true';
        if (/^logourl$/i.test(e)) {
            var lf = doc.querySelector('input[id$="_txtLogoUrl"]');
            return lf && lf.value.trim() ? lf.value.trim() : LOGO_PLACEHOLDER;
        }
        // last identifier of a dotted / indexed path: user.FirstName -> firstname
        var iif = /^iif\((.*)\)$/i.exec(e);           // iif(cond, a, b) -> sample of b
        if (iif) e = iif[1].split(',').pop().trim();
        e = e.replace(/\.ToString\([^)]*\)$/i, '').replace(/\.To(Upper|Lower)\(\)$/i, '');
        if (/Address$/.test(e) && !/\./.test(e)) return 'sql.hostingcompany.com';
        var m = e.replace(/\[[^\]]*\]/g, '').replace(/\(.*\)/g, '').split('.');
        var key = (m[m.length - 1] || '').toLowerCase().replace(/[^a-z0-9]/g, '');
        if (Object.prototype.hasOwnProperty.call(SAMPLE, key)) return SAMPLE[key];
        return null;
    }

    function esc(s) {
        return String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    // ------------------------------------------------- template -> sample text --
    // Resolve <ad:*> control tags with a small stack machine: keep the "then" branch
    // of an if, drop its else branch, render foreach bodies once.
    function resolveTags(src) {
        var out = '';
        var re = /<(\/?)ad:([a-zA-Z]+)\b[^>]*?(\/?)>/g;
        var stack = []; // each: { tag, skipping }
        var last = 0, m;
        function skipping() { for (var i = 0; i < stack.length; i++) if (stack[i].skip) return true; return false; }
        while ((m = re.exec(src))) {
            if (!skipping()) out += src.slice(last, m.index);
            last = re.lastIndex;
            var closing = m[1] === '/', name = m[2].toLowerCase(), selfClose = m[3] === '/';
            if (selfClose) continue;
            if (!closing) {
                if (name === 'else' || name === 'elseif') {
                    // flip the innermost if: show the other branch until its closing tag
                    for (var j = stack.length - 1; j >= 0; j--) {
                        if (stack[j].tag === 'if') { stack[j].skip = !stack[j].neg; break; }
                    }
                } else {
                    // "isnull(x)" / "isempty(x)" tests read better with their else branch
                    var neg = name === 'if' && /test="#\s*(isnull|isempty)\(/i.test(m[0]);
                    stack.push({ tag: name, skip: neg, neg: neg });
                }
            } else {
                for (var k = stack.length - 1; k >= 0; k--) {
                    if (stack[k].tag === name) { stack.splice(k); break; }
                }
            }
        }
        if (!skipping()) out += src.slice(last);
        return out;
    }

    // Replace #expr# outside and inside HTML tags. In text we can highlight unknown
    // variables; inside a tag (e.g. href="#url#") only a plain value is safe.
    function fillVars(src, html) {
        var PH = '\u0000';
        src = src.replace(/##/g, PH);
        var fill = function (seg, inTag) {
            return seg.replace(/#([^#\r\n<>]{1,120})#/g, function (all, expr) {
                var v = sampleFor(expr);
                if (v !== null) return html ? esc(v) : v;
                if (!html) return '[' + expr.trim() + ']';
                if (inTag) return 'sample';
                return '<span style="background:#fff4d6;color:#8a5a00;border-radius:3px;padding:0 3px;font-family:Consolas,monospace;font-size:.9em">' + esc(expr.trim()) + '</span>';
            });
        };
        var res;
        if (html) {
            res = src.replace(/(<[^>]*>)|([^<]+)/g, function (all, tag, text) {
                return tag ? fill(tag, true) : fill(text, false);
            });
        } else {
            res = fill(src, false);
        }
        return res.split(PH).join('#');
    }

    function renderHtml(src) { return fillVars(resolveTags(expandTemplates(src || '')), true); }
    function renderText(src) { return fillVars(resolveTags(expandTemplates(src || '')), false); }

    function looksLikeHtml(s) { return /<\s*(html|body|table|div|p|br|h[1-6]|span|a)\b/i.test(s || ''); }

    // ------------------------------------------------------------- utilities ---
    function el(tag, cls, html) {
        var e = doc.createElement(tag);
        if (cls) e.className = cls;
        if (html != null) e.innerHTML = html;
        return e;
    }
    function rowLabelText(tr) {
        var lab = tr.querySelector('.SubHead, label, span[id*="lbl"]');
        return lab ? lab.textContent.replace(/\s+/g, ' ').trim().replace(/:$/, '') : '';
    }
    function debounce(fn, ms) {
        var t; return function () { clearTimeout(t); t = setTimeout(fn, ms); };
    }
    function prettyName(settingsName) {
        return (settingsName || '').replace(/([a-z])([A-Z])/g, '$1 $2').replace(/Soluiton/g, 'Solution').trim();
    }
    function qs(name) {
        var m = new RegExp('[?&]' + name + '=([^&#]*)', 'i').exec(location.search);
        return m ? decodeURIComponent(m[1]) : '';
    }

    // ------------------------------------------------------------- enhancer ----
    function enhance() {
        var html = doc.querySelector('textarea[id$="_txtHtmlBody"]');
        if (!html) return;
        var table = html.closest('table');
        if (!table || table.getAttribute('data-fcp-mt') === '1') return;
        table.setAttribute('data-fcp-mt', '1');

        var root = el('div', 'fcp-mt');
        var settings = el('section', 'fcp-mt-settings');
        var grid = el('div', 'fcp-mt-fields');
        var bodies = []; // { label, textarea, kind }
        var enable = null;

        var rows = table.querySelectorAll(':scope > tbody > tr, :scope > tr');
        var pendingLabel = '';
        for (var i = 0; i < rows.length; i++) {
            var tr = rows[i];
            var ta = tr.querySelector('textarea');
            var field = tr.querySelector('input[type="text"], input:not([type]), select');
            var chk = tr.querySelector('input[type="checkbox"]');
            if (ta) {
                var lbl = rowLabelText(tr) || pendingLabel || 'Body';
                bodies.push({ label: lbl, textarea: ta });
                pendingLabel = '';
            } else if (field) {
                var f = el('div', 'fcp-mt-field');
                var lab = el('label', 'fcp-mt-label', esc(rowLabelText(tr)));
                lab.setAttribute('for', field.id);
                f.appendChild(lab);
                f.appendChild(field);
                var key = (field.id || '').toLowerCase();
                if (/txtsubject|logourl/.test(key)) f.classList.add('fcp-mt-wide');
                if (/txtsubject/.test(key)) f.classList.add('fcp-mt-subject');
                grid.appendChild(f);
            } else if (chk && !enable) {
                enable = chk;
            } else {
                // label-only row that introduces the textarea in the next row
                var t = rowLabelText(tr);
                if (t) pendingLabel = t;
            }
        }
        if (!bodies.length) return;

        // ---- settings section
        var head = el('div', 'fcp-mt-section-head');
        head.appendChild(el('h4', 'fcp-mt-section-title', '<i class="bi bi-envelope-paper"></i> Message settings'));
        if (enable) {
            var sw = el('div', 'fcp-mt-enable form-check form-switch');
            var cb = enable;
            var cbl = doc.querySelector('label[for="' + cb.id + '"]');
            cb.classList.add('form-check-input');
            cb.setAttribute('role', 'switch');
            sw.appendChild(cb);
            if (cbl) { cbl.classList.add('form-check-label'); sw.appendChild(cbl); }
            head.appendChild(sw);
        }
        settings.appendChild(head);
        settings.appendChild(grid);

        // ---- editor + preview
        var work = el('section', 'fcp-mt-work');
        var editor = el('div', 'fcp-mt-editor');
        var tabs = el('div', 'fcp-mt-tabs');
        tabs.setAttribute('role', 'tablist');
        var tools = el('div', 'fcp-mt-tools');
        var wrapBtn = el('button', 'fcp-mt-tool', '<i class="bi bi-text-wrap"></i><span>Wrap</span>');
        wrapBtn.type = 'button'; wrapBtn.title = 'Wrap long lines';
        tools.appendChild(wrapBtn);
        var tabbar = el('div', 'fcp-mt-tabbar');
        tabbar.appendChild(tabs); tabbar.appendChild(tools);
        var panes = el('div', 'fcp-mt-panes');
        editor.appendChild(tabbar); editor.appendChild(panes);

        var preview = el('div', 'fcp-mt-preview');
        var pbar = el('div', 'fcp-mt-tabbar fcp-mt-pbar');
        pbar.appendChild(el('div', 'fcp-mt-ptitle', '<i class="bi bi-eye"></i> Preview <span class="fcp-mt-pnote">sample data</span>'));
        var devices = el('div', 'fcp-mt-devices');
        devices.innerHTML = '<button type="button" class="fcp-mt-tool is-active" data-dev="desktop" title="Desktop width"><i class="bi bi-display"></i></button>' +
            '<button type="button" class="fcp-mt-tool" data-dev="mobile" title="Phone width"><i class="bi bi-phone"></i></button>';
        pbar.appendChild(devices);
        var envelope = el('div', 'fcp-mt-envelope');
        var stage = el('div', 'fcp-mt-stage');
        var frame = el('iframe', 'fcp-mt-frame');
        frame.setAttribute('sandbox', '');
        frame.setAttribute('title', 'Email preview');
        var textOut = el('pre', 'fcp-mt-textout');
        stage.appendChild(frame); stage.appendChild(textOut);
        preview.appendChild(pbar); preview.appendChild(envelope); preview.appendChild(stage);

        work.appendChild(editor); work.appendChild(preview);

        var vars = el('section', 'fcp-mt-vars');
        vars.appendChild(el('div', 'fcp-mt-vars-head', '<i class="bi bi-braces"></i> Variables in this template <span>click to insert at the cursor</span>'));
        var chips = el('div', 'fcp-mt-chips');
        vars.appendChild(chips);

        root.appendChild(settings);
        root.appendChild(work);
        root.appendChild(vars);
        table.parentNode.insertBefore(root, table);
        table.style.display = 'none';

        // ---- tabs
        var active = 0;
        bodies.forEach(function (b, idx) {
            var kindHtml = /html/i.test(b.textarea.id) || looksLikeHtml(b.textarea.value);
            b.kind = /sms/i.test(b.textarea.id) ? 'sms' : (kindHtml ? 'html' : 'text');
            var icon = b.kind === 'html' ? 'bi-filetype-html' : (b.kind === 'sms' ? 'bi-chat-left-text' : 'bi-file-text');
            var t = el('button', 'fcp-mt-tab', '<i class="bi ' + icon + '"></i><span>' + esc(b.label.replace(/\s*Body$/i, '') || b.label) + '</span>');
            t.type = 'button';
            t.setAttribute('role', 'tab');
            t.addEventListener('click', function () { select(idx); });
            tabs.appendChild(t);
            b.tab = t;
            var pane = el('div', 'fcp-mt-pane');
            b.textarea.classList.add('fcp-mt-code');
            b.textarea.setAttribute('spellcheck', 'false');
            b.textarea.removeAttribute('rows');
            pane.appendChild(b.textarea);
            panes.appendChild(pane);
            b.pane = pane;
            b.textarea.addEventListener('input', debounce(update, 250));
            b.textarea.addEventListener('focus', function () { lastFocus = b.textarea; });
            b.textarea.addEventListener('keydown', function (e) {
                if (e.key === 'Tab' && !e.shiftKey && !e.ctrlKey && !e.altKey) {
                    e.preventDefault();
                    insertAt(b.textarea, '    ');
                }
            });
        });
        var subject = doc.querySelector('input[id$="_txtSubject"]');
        var from = doc.querySelector('input[id$="_txtFrom"]');
        var cc = doc.querySelector('input[id$="_txtCC"]');
        [subject, from, cc, doc.querySelector('input[id$="_txtLogoUrl"]')].forEach(function (x) { if (x) x.addEventListener('input', debounce(update, 250)); });
        if (subject) subject.addEventListener('focus', function () { lastFocus = subject; });

        var lastFocus = bodies[0].textarea;
        function select(idx) {
            active = idx;
            bodies.forEach(function (b, i) {
                var on = i === idx;
                b.tab.classList.toggle('is-active', on);
                b.tab.setAttribute('aria-selected', on ? 'true' : 'false');
                b.pane.classList.toggle('is-active', on);
            });
            lastFocus = bodies[idx].textarea;
            update();
        }

        wrapBtn.addEventListener('click', function () {
            root.classList.toggle('fcp-mt-wrap');
            wrapBtn.classList.toggle('is-active', root.classList.contains('fcp-mt-wrap'));
        });
        devices.addEventListener('click', function (e) {
            var b = e.target.closest('[data-dev]');
            if (!b) return;
            [].forEach.call(devices.children, function (c) { c.classList.toggle('is-active', c === b); });
            stage.classList.toggle('is-mobile', b.getAttribute('data-dev') === 'mobile');
        });

        function insertAt(input, text) {
            var s = input.selectionStart, e = input.selectionEnd, v = input.value;
            if (typeof s !== 'number') { input.value += text; }
            else {
                input.value = v.slice(0, s) + text + v.slice(e);
                input.selectionStart = input.selectionEnd = s + text.length;
            }
            input.focus();
            input.dispatchEvent(new Event('input'));
        }

        // ---- variables
        function collectVars() {
            var all = bodies.map(function (b) { return b.textarea.value; }).join('\n') + '\n' + (subject ? subject.value : '');
            all = all.replace(/##/g, '');
            var seen = {}, list = [];
            var re = /#([A-Za-z_][A-Za-z0-9_.]*(?:\[[^\]#]*\])?(?:\.[A-Za-z0-9_]+)*)#/g, m;
            while ((m = re.exec(all))) {
                if (!seen[m[1]]) { seen[m[1]] = 1; list.push(m[1]); }
            }
            return list.sort(function (a, b) { return a.localeCompare(b); });
        }
        function renderChips() {
            var list = collectVars();
            chips.innerHTML = '';
            if (!list.length) { chips.appendChild(el('span', 'fcp-mt-novars', 'No variables used yet.')); return; }
            list.forEach(function (v) {
                var c = el('button', 'fcp-mt-chip', '#' + esc(v) + '#');
                c.type = 'button';
                c.title = 'Insert #' + v + '#';
                c.addEventListener('mousedown', function (e) { e.preventDefault(); });
                c.addEventListener('click', function () { insertAt(lastFocus || bodies[active].textarea, '#' + v + '#'); });
                chips.appendChild(c);
            });
        }

        // ---- preview
        function update() {
            var b = bodies[active];
            var subj = subject ? renderText(subject.value) : '';
            envelope.innerHTML =
                '<div class="fcp-mt-env-row"><span>From</span><b>' + esc(from && from.value ? from.value : '—') + '</b></div>' +
                '<div class="fcp-mt-env-row"><span>To</span><b>John Smith &lt;john.smith@example.com&gt;</b></div>' +
                (cc && cc.value ? '<div class="fcp-mt-env-row"><span>CC</span><b>' + esc(cc.value) + '</b></div>' : '') +
                '<div class="fcp-mt-env-subject">' + esc(subj || '(no subject)') + '</div>';
            if (b.kind === 'html') {
                stage.classList.remove('is-text');
                var body = renderHtml(b.textarea.value);
                if (!/<html|<body/i.test(body)) body = '<body style="font-family:Segoe UI,Arial,sans-serif;font-size:14px;color:#1f2937;margin:16px">' + body + '</body>';
                frame.srcdoc = body;
            } else {
                stage.classList.add('is-text');
                textOut.textContent = renderText(b.textarea.value) || '(empty)';
            }
            renderChips();
        }

        // page title: "Edit Settings" -> template name
        var title = doc.querySelector('.card > .card-header .card-title span[id$="lblModuleTitle"]');
        var name = prettyName(qs('SettingsName'));
        if (title && name && !title.getAttribute('data-fcp-mt')) {
            title.setAttribute('data-fcp-mt', '1');
            title.innerHTML = esc(name) + ' <span class="fcp-mt-crumb">Mail template</span>';
        }

        select(0);
    }

    // expose the renderer for tests / other pages
    window.fcpMailTemplate = { renderHtml: renderHtml, renderText: renderText };

    if (doc.readyState === 'loading') doc.addEventListener('DOMContentLoaded', enhance);
    else enhance();
    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(enhance);
    }
})();
