/*
 * FuseCP modern shell behaviour (no dependencies; works with or without jQuery).
 * - Sidebar: off-canvas drawer below 992px, collapsible icon rail above.
 * - Theme switch (light / dark / system) using the existing UserThemeMode cookie.
 * - Mobile search reveal, breadcrumb separators, neutral "Cancel" buttons,
 *   and card-style grid rows on phones (re-applied after UpdatePanel refreshes).
 */
(function () {
    'use strict';

    var doc = document;
    var html = doc.documentElement;
    var DRAWER_MAX = 991.98;
    var COLLAPSE_KEY = 'fcp-nav-collapsed';
    var THEME_COOKIE = 'UserThemeMode';

    // Only move focus programmatically when the user is navigating with the keyboard.
    var keyboardNav = false;
    doc.addEventListener('keydown', function (e) { if (e.key === 'Tab' || e.key === 'Enter' || e.key === ' ') keyboardNav = true; }, true);
    doc.addEventListener('pointerdown', function () { keyboardNav = false; }, true);

    function isDrawer() {
        return window.matchMedia('(max-width: ' + DRAWER_MAX + 'px)').matches;
    }

    function store(key, value) {
        try {
            if (value === null) window.localStorage.removeItem(key);
            else window.localStorage.setItem(key, value);
        } catch (e) { /* storage blocked: state just won't persist */ }
    }

    function setExpanded(selector, value) {
        var els = doc.querySelectorAll(selector);
        for (var i = 0; i < els.length; i++) els[i].setAttribute('aria-expanded', value ? 'true' : 'false');
    }

    // ------------------------------------------------------------- sidebar --
    function openDrawer(open) {
        html.classList.toggle('fcp-nav-open', open);
        setExpanded('.fcp-nav-toggle', open);
        if (open) {
            closeSearch();
            var first = doc.querySelector('#fcpSidebar a[href]');
            if (first && keyboardNav) setTimeout(function () { first.focus({ preventScroll: true }); }, 180);
        }
    }

    function setCollapsed(collapsed) {
        html.classList.toggle('fcp-nav-collapsed', collapsed);
        store(COLLAPSE_KEY, collapsed ? '1' : null);
        var btn = doc.querySelector('.fcp-collapse-btn');
        if (btn) {
            var label = collapsed ? (btn.getAttribute('data-label-expand') || 'Expand menu') : (btn.getAttribute('data-label-collapse') || 'Collapse menu');
            btn.setAttribute('title', label);
            btn.setAttribute('aria-label', label);
        }
        setExpanded('.fcp-nav-toggle', !collapsed);
    }

    function toggleNav() {
        if (isDrawer()) openDrawer(!html.classList.contains('fcp-nav-open'));
        else setCollapsed(!html.classList.contains('fcp-nav-collapsed'));
    }

    // -------------------------------------------------------------- search --
    function closeSearch() {
        if (!html.classList.contains('fcp-search-open')) return;
        html.classList.remove('fcp-search-open');
        setExpanded('.fcp-search-toggle', false);
    }

    function toggleSearch() {
        var open = !html.classList.contains('fcp-search-open');
        html.classList.toggle('fcp-search-open', open);
        setExpanded('.fcp-search-toggle', open);
        if (open) {
            if (html.classList.contains('fcp-nav-open')) openDrawer(false);
            var input = doc.querySelector('.fcp-topbar-search input[type="text"]:not([type="hidden"])');
            if (input) setTimeout(function () { input.focus(); }, 30);
        }
    }

    // --------------------------------------------------------------- theme --
    function prefersDark() {
        return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
    }

    function currentMode() {
        if (html.classList.contains('dark-theme')) return 'dark';
        if (html.classList.contains('light-theme')) return 'light';
        return 'system';
    }

    function setMode(mode) {
        html.classList.remove('light-theme', 'dark-theme');
        var expires = new Date(Date.now() + 365 * 864e5).toUTCString();
        if (mode === 'light' || mode === 'dark') {
            html.classList.add(mode + '-theme');
            doc.cookie = THEME_COOKIE + '=' + mode + '-theme; expires=' + expires + '; path=/; SameSite=Lax';
        } else {
            doc.cookie = THEME_COOKIE + '=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/; SameSite=Lax';
        }
        syncThemeButtons();
    }

    function syncThemeButtons() {
        var mode = currentMode();
        var btns = doc.querySelectorAll('[data-fcp-theme]');
        for (var i = 0; i < btns.length; i++) {
            var on = btns[i].getAttribute('data-fcp-theme') === mode;
            btns[i].classList.toggle('active', on);
            btns[i].setAttribute('aria-pressed', on ? 'true' : 'false');
        }
    }

    function quickToggleTheme() {
        var effectiveDark = currentMode() === 'dark' || (currentMode() === 'system' && prefersDark());
        setMode(effectiveDark ? 'light' : 'dark');
    }

    // ----------------------------------------------------------- user menu --
    function userMenu(open) {
        var btn = doc.querySelector('.fcp-user-btn');
        var menu = doc.getElementById('fcpUserMenu');
        if (!btn || !menu) return;
        if (typeof open !== 'boolean') open = !menu.classList.contains('show');
        menu.classList.toggle('show', open);
        btn.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (open) {
            syncThemeButtons();
            var first = menu.querySelector('a[href], button');
            if (first && keyboardNav) first.focus({ preventScroll: true });
        }
    }

    // ---------------------------------------------------------- breadcrumb --
    function enhanceBreadcrumb() {
        var imgs = doc.querySelectorAll('#Breadcrumb .Path img');
        for (var i = 0; i < imgs.length; i++) {
            var img = imgs[i];
            if (img.getAttribute('data-fcp-done')) continue;
            img.setAttribute('data-fcp-done', '1');
            var src = (img.getAttribute('src') || '').toLowerCase();
            if (src.indexOf('separator') >= 0 || src.indexOf('path_sep') >= 0 || src.indexOf('arrow') >= 0) {
                var sep = doc.createElement('i');
                sep.className = 'bi bi-chevron-right fcp-crumb-sep';
                sep.setAttribute('aria-hidden', 'true');
                img.parentNode.insertBefore(sep, img);
                img.style.display = 'none';
            }
        }
    }

    // ------------------------------------------------------------- buttons --
    var NEUTRAL = /^(cancel|back|close|abbrechen|zur(ü|u)ck|schlie(ß|ss)en|annuler|retour|fermer|cancelar|volver|annulla|indietro|отмена|назад|закрыть|إلغاء|رجوع|إغلاق|iptal|geri|kapat)\b/i;

    function neutralizeCancelButtons(root) {
        var btns = (root || doc).querySelectorAll('.btn-warning, .btn-secondary');
        for (var i = 0; i < btns.length; i++) {
            var b = btns[i];
            var text = (b.value || b.textContent || '').replace(/\s+/g, ' ').trim();
            if (NEUTRAL.test(text)) b.classList.add('fcp-btn-neutral');
        }
    }

    // --------------------------------------------------------------- grids --
    function headerTexts(table) {
        var ths = table.querySelectorAll(':scope > thead > tr:last-child > th');
        if (!ths.length) {
            var first = table.querySelector(':scope > tbody > tr:first-child');
            if (first && first.querySelector(':scope > th')) ths = first.querySelectorAll(':scope > th');
        }
        var out = [];
        for (var i = 0; i < ths.length; i++) {
            var span = parseInt(ths[i].getAttribute('colspan') || '1', 10) || 1;
            var t = (ths[i].textContent || '').replace(/\s+/g, ' ').trim();
            for (var s = 0; s < span; s++) out.push(t);
        }
        return out;
    }

    function stackGrids(root) {
        var tables = (root || doc).querySelectorAll(
            '.NormalGridView table, table.NormalGridView, .AspNet-GridView > table, table.AspNet-GridView, .LightGridView table, table.LightGridView');
        for (var i = 0; i < tables.length; i++) {
            var table = tables[i];
            if (table.closest('.fcp-home-hosting-spaces-grid')) continue;
            var heads = headerTexts(table);
            if (heads.length < 2) continue;
            var rows = table.querySelectorAll(':scope > tbody > tr');
            for (var r = 0; r < rows.length; r++) {
                var cells = rows[r].children;
                if (cells.length === 1 && cells[0].colSpan > 1) { rows[r].classList.add('fcp-row-full'); continue; }
                var col = 0;
                for (var c = 0; c < cells.length; c++) {
                    var cell = cells[c];
                    if (cell.tagName !== 'TD') { col += cell.colSpan || 1; continue; }
                    if (!cell.hasAttribute('data-label')) cell.setAttribute('data-label', heads[col] || '');
                    col += cell.colSpan || 1;
                }
            }
            table.classList.add('fcp-stack');
        }
    }


    // -------------------------------------------------------------- modals --
    // ModalPopupExtender panels come in several legacy markups. Tag the panel and
    // its header / close / footer so one set of styles gives every modal the same chrome.
    var CLOSE_TEXT = /^(close|schlie(ß|ss)en|fermer|cerrar|chiudi|fechar|sluiten|закрыть|إغلاق|×|x)$/i;

    function modalPanels() {
        var list = [], seen = [];
        function add(el) { if (el && seen.indexOf(el) < 0) { seen.push(el); list.push(el); } }
        if (window.Sys && Sys.Application && Sys.Application.getComponents) {
            var comps = Sys.Application.getComponents();
            for (var i = 0; i < comps.length; i++) {
                var c = comps[i];
                if (c && typeof c.get_PopupControlID === 'function' && typeof c.get_BackgroundCssClass === 'function') {
                    add(doc.getElementById(c.get_PopupControlID()));
                }
            }
        }
        var legacy = doc.querySelectorAll('.PopupContainer');
        for (var j = 0; j < legacy.length; j++) add(legacy[j]);
        return list;
    }

    function enhanceModals() {
        var panels = modalPanels();
        for (var i = 0; i < panels.length; i++) {
            var m = panels[i];
            m.classList.add('fcp-modal');
            if (m.querySelector('.NormalGridView, .AspNet-GridView, textarea[rows]') &&
                (m.querySelector('.NormalGridView, .AspNet-GridView') || +(m.querySelector('textarea[rows]').getAttribute('rows')) >= 10)) {
                m.classList.add('fcp-modal-wide');
            }
            var head = m.querySelector('.fcp-modal-header') ||
                m.querySelector('.widget-content.Popup > .d-flex.border-bottom, .widget-content.Popup > .d-flex:first-child, table.Popup-Header, .popup-header, .Popup-Header, .widget-header');
            if (head) {
                head.classList.add('fcp-modal-header');
                var btns = head.querySelectorAll('button, a.btn, input[type="button"], input[type="submit"]');
                for (var b = 0; b < btns.length; b++) {
                    var txt = (btns[b].textContent || btns[b].value || '').replace(/\s+/g, ' ').trim();
                    if (CLOSE_TEXT.test(txt) || btns[b].querySelector('.bi-x-lg, .bi-x')) {
                        btns[b].classList.add('fcp-modal-close');
                        if (!btns[b].getAttribute('aria-label')) btns[b].setAttribute('aria-label', txt || 'Close');
                        btns[b].setAttribute('title', txt || 'Close');
                    }
                }
            }
            var foot = m.querySelector('.popup-buttons, .Popup-Footer, .modal-footer, .FormFooter, .popup-footer');
            if (foot) foot.classList.add('fcp-modal-footer');
        }
    }

    // ------------------------------------------------------------ enhance --
    function enhance(root) {
        enhanceBreadcrumb();
        neutralizeCancelButtons(root);
        enhanceModals();
        stackGrids(root);
        syncThemeButtons();
    }

    // ------------------------------------------------------- modal close --
    // Closes a legacy popup panel (ModalPopupExtender or plain .PopupContainer)
    // together with its grey background. Header "X / Close" buttons used to call
    // $find(this), which returns null for a plain element, so they did nothing.
    function closeModal(el) {
        if (!el || !el.closest) return false;
        var panel = el.closest('.PopupContainer') || el.closest('.fcp-modal') || el.closest('.modalPopup');
        if (!panel) return false;
        var done = false;
        if (window.Sys && Sys.Application && Sys.Application.getComponents) {
            var comps = Sys.Application.getComponents();
            for (var i = 0; i < comps.length; i++) {
                var c = comps[i];
                if (c && typeof c.get_PopupControlID === 'function' && c.get_PopupControlID() === panel.id && typeof c.hide === 'function') {
                    c.hide();
                    done = true;
                }
            }
        }
        if (!done) {
            panel.style.display = 'none';
            var bg = doc.getElementById(panel.id + '_backgroundElement') || doc.querySelector('.modalBackground');
            if (bg && panel.id && bg.id.indexOf(panel.id) === 0) bg.style.display = 'none';
            else {
                var bgs = doc.querySelectorAll('.modalBackground');
                for (var b = 0; b < bgs.length; b++) bgs[b].style.display = 'none';
            }
        }
        return false;
    }
    window.fcpCloseModal = closeModal;

    // Safety net for any other client-side close button in a modal header: run
    // before broken inline handlers. Server-side (postback) buttons are left alone.
    doc.addEventListener('click', function (e) {
        var t = e.target;
        if (!t || !t.closest) return;
        var btn = t.closest('.fcp-modal-header .fcp-modal-close');
        if (!btn) return;
        var href = btn.getAttribute('href') || '';
        var isPostback = /__doPostBack|WebForm_/.test(href) || btn.type === 'submit' || (btn.tagName === 'INPUT' && btn.type !== 'button');
        if (isPostback) return;
        e.preventDefault();
        e.stopPropagation();
        closeModal(btn);
    }, true);

    // -------------------------------------------------------------- events --
    doc.addEventListener('click', function (e) {
        var t = e.target;
        if (!t || !t.closest) return;

        if (t.closest('.fcp-nav-toggle')) { e.preventDefault(); toggleNav(); return; }
        if (t.closest('.fcp-collapse-btn')) { e.preventDefault(); setCollapsed(!html.classList.contains('fcp-nav-collapsed')); return; }
        if (t.closest('.fcp-backdrop')) { openDrawer(false); return; }
        if (t.closest('.fcp-search-toggle')) { e.preventDefault(); toggleSearch(); return; }
        if (t.closest('.fcp-theme-toggle')) { e.preventDefault(); quickToggleTheme(); return; }
        if (t.closest('.fcp-user-btn')) { e.preventDefault(); userMenu(); return; }
        if (!t.closest('#fcpUserMenu')) userMenu(false);

        var themeBtn = t.closest('[data-fcp-theme]');
        if (themeBtn) { e.preventDefault(); e.stopPropagation(); setMode(themeBtn.getAttribute('data-fcp-theme')); return; }

        // In rail mode a click on a group expands the sidebar so the sub menu is reachable.
        var groupToggle = t.closest('#fcpSidebar .submenu-toggle');
        if (groupToggle && !isDrawer() && html.classList.contains('fcp-nav-collapsed')) {
            setCollapsed(false);
            return;
        }

        // Leaf link in the drawer: close it so the next page starts clean.
        var leaf = t.closest('#fcpSidebar a[href]:not(.submenu-toggle)');
        if (leaf && isDrawer() && leaf.getAttribute('href').charAt(0) !== '#') openDrawer(false);

        // Tap outside the mobile search row closes it.
        if (html.classList.contains('fcp-search-open') && !t.closest('.fcp-topbar-search, .ui-autocomplete')) closeSearch();
    });

    doc.addEventListener('keydown', function (e) {
        if (e.key !== 'Escape') return;
        var menu = doc.getElementById('fcpUserMenu');
        if (menu && menu.classList.contains('show')) { userMenu(false); var ub = doc.querySelector('.fcp-user-btn'); if (ub) ub.focus(); return; }
        if (html.classList.contains('fcp-nav-open')) { openDrawer(false); var b = doc.querySelector('.fcp-nav-toggle'); if (b) b.focus(); }
        closeSearch();
    });

    var lastDrawer = isDrawer();
    window.addEventListener('resize', function () {
        var nowDrawer = isDrawer();
        if (nowDrawer !== lastDrawer) {
            lastDrawer = nowDrawer;
            html.classList.remove('fcp-nav-open');
            closeSearch();
            setExpanded('.fcp-nav-toggle', !nowDrawer && !html.classList.contains('fcp-nav-collapsed'));
        }
    });

    if (window.matchMedia) {
        var mq = window.matchMedia('(prefers-color-scheme: dark)');
        if (mq.addEventListener) mq.addEventListener('change', syncThemeButtons);
    }

    function init() {
        setExpanded('.fcp-nav-toggle', !isDrawer() && !html.classList.contains('fcp-nav-collapsed'));
        if (html.classList.contains('fcp-nav-collapsed')) setCollapsed(true);
        enhance(doc);

        // Bring the active menu item into view inside the scrolling sidebar.
        var active = doc.querySelector('#fcpSidebar li.active:not(.has-submenu) > a, #fcpSidebar a.active');
        var scroller = doc.querySelector('.fcp-sidebar-scroll');
        if (active && scroller) {
            var r = active.getBoundingClientRect(), s = scroller.getBoundingClientRect();
            if (r.bottom > s.bottom - 40) scroller.scrollTop += r.bottom - s.bottom + 80;
        }

        if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            var prm = Sys.WebForms.PageRequestManager.getInstance();
            if (prm && !prm._fcpShellHooked) {
                prm._fcpShellHooked = true;
                prm.add_endRequest(function () { enhance(doc); });
            }
        }
        // ACT behaviours are created during Sys.Application init, after DOMContentLoaded.
        if (window.Sys && Sys.Application && Sys.Application.add_load) Sys.Application.add_load(enhanceModals);
    }

    if (doc.readyState === 'loading') doc.addEventListener('DOMContentLoaded', init);
    else init();

    window.fcpShell = { toggleNav: toggleNav, setTheme: setMode, refresh: function () { enhance(doc); } };
})();
