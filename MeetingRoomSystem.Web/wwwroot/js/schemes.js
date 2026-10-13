(function () {
    var root = document.querySelector('[data-sx]');
    if (!root) return;

    var svgBase = root.getAttribute('data-svg-base');
    var tabs = [].slice.call(root.querySelectorAll('.sx-tab'));
    var panels = [].slice.call(root.querySelectorAll('[data-panel]'));
    var api = null, threeLoading = false;

    function loadSvg(vp) {
        if (!vp || vp.dataset.loaded) return;
        vp.dataset.loaded = '1';
        var c = vp.querySelector('.sx-pzc');
        fetch(svgBase + vp.getAttribute('data-svg') + '.svg', { credentials: 'same-origin' })
            .then(function (r) { if (!r.ok) throw new Error(r.status); return r.text(); })
            .then(function (t) { c.innerHTML = t; })
            .catch(function () { c.innerHTML = '<p class="sx-load">Sxem yüklənmədi. Səhifəni yeniləyin.</p>'; vp.dataset.loaded = ''; });
    }

    function loadScript(src) {
        return new Promise(function (res, rej) {
            var s = document.createElement('script');
            s.src = src; s.onload = res; s.onerror = rej;
            document.head.appendChild(s);
        });
    }

    function start3d() {
        var note = document.getElementById('sx3dLoad');
        if (api) { api.start(); return; }
        if (threeLoading) return;
        threeLoading = true;
        loadScript(root.getAttribute('data-three'))
            .then(function () { return loadScript(root.getAttribute('data-ship')); })
            .then(function () {
                api = window.ArkShip3D.init(document.getElementById('sxStage'));
                if (note) note.hidden = true;
                api.start();
            })
            .catch(function () { threeLoading = false; if (note) note.textContent = '3D model yüklənmədi. Səhifəni yeniləyin.'; });
    }

    function activeVp(panel) {
        if (panel.dataset.panel === 'plans') return panel.querySelector('.sx-sub:not([hidden]) .sx-vp');
        return panel.querySelector('.sx-vp');
    }

    function show(k, skipUrl) {
        tabs.forEach(function (t) { t.setAttribute('aria-selected', t.dataset.tab === k ? 'true' : 'false'); });
        panels.forEach(function (p) {
            p.hidden = p.dataset.panel !== k;
            if (!p.hidden) loadSvg(activeVp(p));
        });
        if (k === 'model') start3d(); else if (api) api.stop();
        if (!skipUrl) {
            try { history.replaceState(null, '', location.pathname + '?tab=' + k); } catch (e) { }
        }
    }

    tabs.forEach(function (t) { t.addEventListener('click', function () { show(t.dataset.tab); }); });

    var chips = [].slice.call(root.querySelectorAll('[data-plan]'));
    function showPlan(n) {
        chips.forEach(function (c) { c.setAttribute('aria-pressed', c.dataset.plan === String(n) ? 'true' : 'false'); });
        [].forEach.call(root.querySelectorAll('.sx-sub'), function (s) {
            s.hidden = s.dataset.sub !== String(n);
            if (!s.hidden) loadSvg(s.querySelector('.sx-vp'));
        });
    }
    chips.forEach(function (b) { b.addEventListener('click', function () { showPlan(b.dataset.plan); }); });

    /* pan-zoom */
    [].forEach.call(root.querySelectorAll('[data-pz]'), function (vp) {
        var c = vp.querySelector('.sx-pzc'), s = 1, x = 0, y = 0, dr = null;
        function ap() { c.style.transform = 'translate(' + x + 'px,' + y + 'px) scale(' + s + ')'; vp.classList.toggle('is-zoomed', s > 1.01); }
        function reset() { s = 1; x = 0; y = 0; ap(); }
        function zoom(f, cx, cy) {
            var ns = Math.min(Math.max(s * f, 1), 6); f = ns / s;
            x = cx - (cx - x) * f; y = cy - (cy - y) * f; s = ns;
            if (s === 1) { x = 0; y = 0; }
            ap();
        }
        vp.addEventListener('wheel', function (e) {
            if (!(e.ctrlKey || e.metaKey)) return;
            e.preventDefault();
            var r = vp.getBoundingClientRect();
            zoom(Math.exp(-e.deltaY * .0025), e.clientX - r.left, e.clientY - r.top);
        }, { passive: false });
        vp.addEventListener('pointerdown', function (e) {
            if (e.target.closest('.sx-tools') || s <= 1.01) return;
            dr = { x: e.clientX - x, y: e.clientY - y };
            vp.setPointerCapture(e.pointerId);
        });
        vp.addEventListener('pointermove', function (e) { if (!dr) return; x = e.clientX - dr.x; y = e.clientY - dr.y; ap(); });
        vp.addEventListener('pointerup', function () { dr = null; });
        vp.addEventListener('dblclick', function (e) { var r = vp.getBoundingClientRect(); zoom(s > 1.5 ? 1 / s : 2, e.clientX - r.left, e.clientY - r.top); });
        vp.querySelector('.sx-tools').addEventListener('click', function (e) {
            var b = e.target.closest('button'); if (!b) return;
            var r = vp.getBoundingClientRect(), m = b.dataset.z;
            if (m === 'in') zoom(1.4, r.width / 2, r.height / 2);
            else if (m === 'out') zoom(1 / 1.4, r.width / 2, r.height / 2);
            else if (m === 'reset') reset();
            else if (m === 'full') { vp.classList.toggle('is-full'); document.body.classList.toggle('sx-lock', vp.classList.contains('is-full')); reset(); }
        });
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && vp.classList.contains('is-full')) { vp.classList.remove('is-full'); document.body.classList.remove('sx-lock'); reset(); }
        });
    });

    /* 3D düymələri */
    var t3 = document.getElementById('sxTools3');
    var autoBtn = document.getElementById('sxAuto');
    if (t3) t3.addEventListener('click', function (e) {
        var b = e.target.closest('button'); if (!b || !api) return;
        if (b.dataset.v) { api.view(b.dataset.v); api.setAuto(false); autoBtn.setAttribute('aria-pressed', 'false'); }
        else if (b.id === 'sxAuto') { var on = b.getAttribute('aria-pressed') !== 'true'; b.setAttribute('aria-pressed', on); api.setAuto(on); }
        else if (b.id === 'sxCut') {
            var on2 = b.getAttribute('aria-pressed') !== 'true';
            b.setAttribute('aria-pressed', on2); api.setCut(on2);
            if (on2) autoBtn.setAttribute('aria-pressed', 'false');
        }
    });

    /* ilkin vəziyyət: ?tab=...&plan=... */
    var q = new URLSearchParams(location.search);
    var p = parseInt(q.get('plan') || '1', 10);
    if (p >= 1 && p <= 4) showPlan(p);
    var k = q.get('tab');
    show(['cross', 'long', 'plans', 'model'].indexOf(k) > -1 ? k : 'cross', true);
})();
