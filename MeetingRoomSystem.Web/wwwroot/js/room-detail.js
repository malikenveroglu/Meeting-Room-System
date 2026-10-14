/* Otaq detalları: (1) arxa fon rəngi şəkildən, (2) giriş etmiş istifadəçi üçün şəkil böyütmə, (3) ofis müddəti. */
(function () {
    /* ---------- 1. Şəkildən rəng ---------- */
    var wrap = document.getElementById('detailWrap');

    // Şəkil oxunmasa, otaq növünə görə ehtiyat çalar: 1 konfrans, 2 görüş, 3 ofis (enum dəyərləri fərqli ola bilər, default dəniz).
    var FALLBACK = { 0: [205, 40], 1: [205, 40], 2: [205, 40], 3: [205, 40] };

    function apply(h, s) {
        if (!wrap) return;
        s = Math.max(22, Math.min(52, s));
        wrap.style.setProperty('--t-h', Math.round(h));
        wrap.style.setProperty('--t-s', Math.round(s) + '%');
        wrap.classList.add('is-tinted');
    }

    function fromPixels(data) {
        var sx = 0, sy = 0, wsum = 0, ss = 0, n = 0;
        for (var i = 0; i < data.length; i += 4) {
            var r = data[i] / 255, g = data[i + 1] / 255, b = data[i + 2] / 255;
            var mx = Math.max(r, g, b), mn = Math.min(r, g, b), d = mx - mn;
            var l = (mx + mn) / 2;
            if (l < 0.08 || l > 0.94 || d < 0.05) continue;   // qara, ağ və boz pikselləri say
            var sat = d / (1 - Math.abs(2 * l - 1));
            var h;
            if (mx === r) h = ((g - b) / d) % 6; else if (mx === g) h = (b - r) / d + 2; else h = (r - g) / d + 4;
            h *= 60; if (h < 0) h += 360;
            var w = sat * (1 - Math.abs(2 * l - 1));
            sx += Math.cos(h * Math.PI / 180) * w; sy += Math.sin(h * Math.PI / 180) * w;
            wsum += w; ss += sat * w; n++;
        }
        if (n < 20 || wsum <= 0) return null;
        var hue = Math.atan2(sy, sx) * 180 / Math.PI; if (hue < 0) hue += 360;
        return [hue, (ss / wsum) * 100 * 0.7];
    }

    function tint() {
        if (!wrap) return;
        var type = parseInt(wrap.getAttribute('data-type'), 10);
        var fb = FALLBACK[type] || FALLBACK[0];
        var src = wrap.getAttribute('data-tint-src');
        if (!src) { apply(fb[0], fb[1]); return; }
        var img = new Image();
        img.crossOrigin = 'anonymous';
        img.onload = function () {
            try {
                var c = document.createElement('canvas'); c.width = 48; c.height = 32;
                var x = c.getContext('2d', { willReadFrequently: true });
                x.drawImage(img, 0, 0, 48, 32);
                var res = fromPixels(x.getImageData(0, 0, 48, 32).data);
                if (res) apply(res[0], res[1]); else apply(fb[0], fb[1]);
            } catch (e) { apply(fb[0], fb[1]); }   // canvas "tainted" (CORS) olarsa
        };
        img.onerror = function () { apply(fb[0], fb[1]); };
        img.src = src;
    }
    tint();

    /* ---------- 2. Böyük şəkli aç (giriş etmiş istifadəçi) ---------- */
    var gm = document.getElementById('galleryMain');
    var lb = document.getElementById('lb');
    if (gm && lb && gm.classList.contains('is-zoom')) {
        var lbImg = document.getElementById('lbImg'), lbCount = document.getElementById('lbCount');
        var thumbs = [].slice.call(document.querySelectorAll('.gallery-thumbs button'));
        var main = document.getElementById('galleryImg');
        var srcs = thumbs.length ? thumbs.map(function (b) { return b.getAttribute('data-src'); }) : [main.getAttribute('src')];
        var cur = 0, open = false;

        function show(i) {
            cur = (i + srcs.length) % srcs.length;
            lbImg.src = srcs[cur];
            lbCount.textContent = srcs.length > 1 ? (cur + 1) + ' / ' + srcs.length : '';
        }
        function openLb() {
            var on = thumbs.findIndex(function (b) { return b.classList.contains('is-on'); });
            open = true; lb.hidden = false; document.body.classList.add('lb-lock');
            show(on < 0 ? 0 : on);
            lb.querySelector('.lb-close').focus();
        }
        function closeLb() { open = false; lb.hidden = true; document.body.classList.remove('lb-lock'); gm.focus(); }

        gm.addEventListener('click', openLb);
        gm.addEventListener('keydown', function (e) { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); openLb(); } });
        lb.addEventListener('click', function (e) {
            if (e.target.closest('.lb-prev')) return show(cur - 1);
            if (e.target.closest('.lb-next')) return show(cur + 1);
            if (e.target.closest('.lb-close') || !e.target.closest('.lb-img')) closeLb();
        });
        document.addEventListener('keydown', function (e) {
            if (!open) return;
            if (e.key === 'Escape') closeLb();
            else if (e.key === 'ArrowLeft') show(cur - 1);
            else if (e.key === 'ArrowRight') show(cur + 1);
        });
    }

    /* ---------- 3. Ofis: müddət ---------- */
    var od = document.getElementById('od'), oe = document.getElementById('oe'), span = document.getElementById('ofSpan');
    if (od && oe && span) {
        function dn(v) { var p = v.split('-'); return Math.round(Date.UTC(+p[0], +p[1] - 1, +p[2]) / 86400000); }
        function upd() {
            if (!od.value || !oe.value) { span.textContent = '—'; return; }
            var days = dn(oe.value) - dn(od.value) + 1;
            if (days < 1) { span.textContent = '—'; return; }
            var m = Math.floor(days / 30), rest = days % 30;
            span.textContent = days + ' gün' + (m > 0 ? ' (≈ ' + (rest > 0 ? m + ' ay ' + rest + ' gün' : m + ' ay') + ')' : '');
        }
        ['input', 'change'].forEach(function (ev) { od.addEventListener(ev, upd); oe.addEventListener(ev, upd); });
        upd();

        /* ---------- 4. Ofis: aylıq cədvəldə seçilmiş müddət ---------- */
        var strip = document.getElementById('monthStrip'), sel = document.getElementById('monthSel');
        if (strip && sel) {
            var ms = dn(strip.getAttribute('data-month-start')), md = parseInt(strip.getAttribute('data-days'), 10);
            function drawSel() {
                if (!od.value || !oe.value) { sel.hidden = true; return; }
                var a = dn(od.value) - ms, b = dn(oe.value) - ms + 1;   // bitmə günü daxil
                if (b <= a || b <= 0 || a >= md) { sel.hidden = true; return; }
                a = Math.max(a, 0); b = Math.min(b, md);
                sel.style.left = (a / md * 100) + '%';
                sel.style.width = ((b - a) / md * 100) + '%';
                sel.hidden = false;
            }
            ['input', 'change'].forEach(function (ev) { od.addEventListener(ev, drawSel); oe.addEventListener(ev, drawSel); });
            drawSel();
        }
    }
})();
