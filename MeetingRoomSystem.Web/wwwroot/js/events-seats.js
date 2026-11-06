(function () {
    'use strict';

    var dataEl = document.getElementById('evSeatData');
    var mapEl = document.getElementById('evMap');
    if (!dataEl || !mapEl) return;

    var d = JSON.parse(dataEl.textContent);
    var NS = 'http://www.w3.org/2000/svg';
    var NAMES = { V: 'VIP', P: 'Premium', S: 'Standart' };
    var PRICES = { V: d.vip, P: d.premium, S: d.standard };
    var taken = {};
    (d.taken || []).forEach(function (l) { taken[l] = true; });

    var infoEl = document.getElementById('evSeatInfo');
    var pickedEl = document.getElementById('evPicked');
    var noPickEl = document.getElementById('evNoPick');
    var totalEl = document.getElementById('evTotal');
    var submitEl = document.getElementById('evSubmit');
    var formEl = document.getElementById('evOrderForm');
    var errEl = document.getElementById('evFormErr');
    var defaultInfo = infoEl.textContent;

    var selected = []; // { label, cat, price, name }
    var seatNodes = {}; // label -> <g>

    function money(n) { return Number(n).toFixed(2) + ' ₼'; }
    function rad(deg) { return deg * Math.PI / 180; }
    function el(name, attrs) {
        var n = document.createElementNS(NS, name);
        if (attrs) for (var k in attrs) n.setAttribute(k, attrs[k]);
        return n;
    }
    function catOf(rowIndex) {
        var c = d.cats.charAt(rowIndex);
        return c === 'V' || c === 'P' ? c : 'S';
    }
    function rowLetter(i) { return String.fromCharCode(65 + i); }

    // ---------- Xəritənin çəkilməsi ----------
    function build() {
        var rows = d.rows;
        var rc = rows.length;
        var a0 = 24, a1 = 156;
        var r0 = 118;
        var gap = Math.min(40, 330 / Math.max(1, rc - 1));
        var rMax = r0 + (rc - 1) * gap;
        var span = rad(a1 - a0);
        var cy = 62;
        var W = Math.round(2 * rMax * Math.cos(rad(a0)) + 110);
        var H = Math.round(cy + rMax + 52);
        var cx = W / 2;

        var svg = el('svg', { viewBox: '0 0 ' + W + ' ' + H, role: 'group', 'class': 'ev-svg' });
        svg.style.maxWidth = Math.max(420, Math.round(W * 1.5)) + 'px';

        // Səhnə
        var sw = Math.min(W * 0.5, 360);
        var stage = el('g', { 'class': 'ev-stage-shape' });
        stage.appendChild(el('path', {
            d: 'M' + (cx - sw / 2) + ' 12 H' + (cx + sw / 2) + ' L' + (cx + sw / 2 - 18) + ' 50 H' + (cx - sw / 2 + 18) + ' Z',
            'class': 'ev-stage-fill'
        }));
        var st = el('text', { x: cx, y: 37, 'text-anchor': 'middle', 'class': 'ev-stage-txt' });
        st.textContent = 'SƏHNƏ';
        stage.appendChild(st);
        svg.appendChild(stage);

        function pt(r, deg) { return [cx + r * Math.cos(rad(deg)), cy + r * Math.sin(rad(deg))]; }

        for (var i = 0; i < rc; i++) {
            var r = r0 + i * gap;
            var n = rows[i];
            var cat = catOf(i);

            // Sıranın yer döşəməsi
            var p1 = pt(r, a1), p2 = pt(r, a0);
            svg.appendChild(el('path', {
                d: 'M' + p1[0].toFixed(1) + ' ' + p1[1].toFixed(1) + ' A' + r + ' ' + r + ' 0 0 0 ' + p2[0].toFixed(1) + ' ' + p2[1].toFixed(1),
                'class': 'ev-row-guide'
            }));

            var pitch = n > 1 ? (r * span) / (n - 1) : r * span;
            var seatW = Math.max(7, Math.min(pitch * 0.78, gap * 0.8, 22));
            var seatH = seatW * 0.92;

            // Sıra hərfi (sol və sağ)
            var off = (seatW * 0.9 + 9) / r * 180 / Math.PI;
            [[a1 + off, 'end'], [a0 - off, 'start']].forEach(function (cfg) {
                var q = pt(r, cfg[0]);
                var t = el('text', { x: q[0].toFixed(1), y: (q[1] + 4).toFixed(1), 'text-anchor': 'middle', 'class': 'ev-row-lbl' });
                t.textContent = rowLetter(i);
                svg.appendChild(t);
            });

            for (var k = 0; k < n; k++) {
                var deg = n === 1 ? 90 : a1 - (a1 - a0) * k / (n - 1);
                var q = pt(r, deg);
                var label = rowLetter(i) + (k + 1);
                var g = el('g', {
                    transform: 'translate(' + q[0].toFixed(1) + ' ' + q[1].toFixed(1) + ') rotate(' + (deg - 90).toFixed(1) + ')',
                    'class': 'ev-seat cat-' + cat + (taken[label] ? ' is-taken' : ''),
                    'data-label': label,
                    'data-row': i,
                    'data-num': k + 1
                });
                g.appendChild(el('rect', { x: -seatW / 2, y: -seatH / 2, width: seatW, height: seatH, rx: seatW * 0.3, 'class': 's' }));
                g.appendChild(el('rect', { x: -seatW / 2, y: seatH / 2 - seatH * 0.3, width: seatW, height: seatH * 0.3, rx: seatW * 0.2, 'class': 'b' }));
                // Daha rahat toxunuş sahəsi
                g.appendChild(el('rect', { x: -seatW / 2 - 2, y: -seatH / 2 - 2, width: seatW + 4, height: seatH + 4, fill: 'transparent' }));

                if (!taken[label]) {
                    g.setAttribute('tabindex', '0');
                    g.setAttribute('role', 'button');
                    g.setAttribute('aria-pressed', 'false');
                }
                g.setAttribute('aria-label', describe(label, i, k + 1, cat));
                seatNodes[label] = g;
                svg.appendChild(g);
            }
        }

        mapEl.appendChild(svg);

        svg.addEventListener('click', function (e) {
            var g = e.target.closest ? e.target.closest('.ev-seat') : null;
            if (g) onSeat(g.getAttribute('data-label'));
        });
        svg.addEventListener('keydown', function (e) {
            if (e.key !== 'Enter' && e.key !== ' ') return;
            var g = e.target.closest ? e.target.closest('.ev-seat') : null;
            if (!g) return;
            e.preventDefault();
            onSeat(g.getAttribute('data-label'));
        });
        svg.addEventListener('mouseover', function (e) {
            var g = e.target.closest ? e.target.closest('.ev-seat') : null;
            if (g) showInfo(g.getAttribute('data-label'));
        });
        svg.addEventListener('focusin', function (e) {
            var g = e.target.closest ? e.target.closest('.ev-seat') : null;
            if (g) showInfo(g.getAttribute('data-label'));
        });
        svg.addEventListener('mouseleave', function () { showInfo(null); });
    }

    function parse(label) {
        var row = label.charCodeAt(0) - 65;
        var num = parseInt(label.substring(1), 10);
        return { row: row, num: num, cat: catOf(row) };
    }

    function describe(label, row, num, cat) {
        return 'Sıra ' + rowLetter(row) + ', yer ' + num + ', ' + NAMES[cat] + ', ' + money(PRICES[cat]) +
            (taken[label] ? ', tutulub' : '');
    }

    function findSel(label) {
        for (var i = 0; i < selected.length; i++) if (selected[i].label === label) return i;
        return -1;
    }

    function showInfo(label, msg) {
        if (msg) { infoEl.textContent = msg; infoEl.classList.add('is-warn'); return; }
        infoEl.classList.remove('is-warn');
        if (!label) { infoEl.textContent = selected.length ? 'Seçilmiş yerlər: ' + selected.map(function (s) { return s.label; }).join(', ') : defaultInfo; return; }
        var p = parse(label);
        var state = taken[label] ? 'tutulub' : (findSel(label) >= 0 ? 'seçilib' : 'boşdur');
        infoEl.textContent = 'Sıra ' + rowLetter(p.row) + ' · yer ' + p.num + ' · ' + NAMES[p.cat] + ' · ' + money(PRICES[p.cat]) + ' · ' + state;
    }

    // ---------- Seçim ----------
    function onSeat(label) {
        if (taken[label]) { showInfo(label); return; }
        var idx = findSel(label);
        if (idx >= 0) {
            selected.splice(idx, 1);
        } else {
            if (selected.length >= d.max) {
                showInfo(null, 'Bir sifarişdə ən çox ' + d.max + ' bilet ala bilərsiniz.');
                return;
            }
            var p = parse(label);
            selected.push({ label: label, cat: p.cat, price: PRICES[p.cat], name: selected.length === 0 ? (d.fullName || '') : '' });
        }
        syncSeats();
        renderPicked();
        showInfo(label);
    }

    function syncSeats() {
        for (var l in seatNodes) {
            var on = findSel(l) >= 0;
            seatNodes[l].classList.toggle('is-sel', on);
            if (!taken[l]) seatNodes[l].setAttribute('aria-pressed', on ? 'true' : 'false');
        }
    }

    function renderPicked() {
        pickedEl.innerHTML = '';
        selected.forEach(function (s) {
            var li = document.createElement('li');
            li.setAttribute('data-seat', s.label);

            var top = document.createElement('div');
            top.className = 'ev-pk-top';
            top.innerHTML = '<span class="dot cat-' + s.cat + '"></span><b></b><small></small>';
            top.querySelector('b').textContent = s.label;
            top.querySelector('small').textContent = NAMES[s.cat] + ' · ' + money(s.price);

            var x = document.createElement('button');
            x.type = 'button';
            x.className = 'ev-pk-x';
            x.setAttribute('aria-label', s.label + ' yerini sil');
            x.innerHTML = '<svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"/></svg>';
            x.addEventListener('click', function () { onSeat(s.label); });
            top.appendChild(x);

            var hid = document.createElement('input');
            hid.type = 'hidden'; hid.name = 'seats'; hid.value = s.label;

            var inp = document.createElement('input');
            inp.type = 'text'; inp.name = 'holders'; inp.className = 'ev-pk-name';
            inp.placeholder = 'Ad və soyad'; inp.maxLength = 150; inp.autocomplete = 'off';
            inp.setAttribute('aria-label', s.label + ' yeri üçün bilet sahibinin ad və soyadı');
            inp.value = s.name;
            inp.addEventListener('input', function () {
                s.name = inp.value;
                inp.classList.remove('is-bad');
                errEl.hidden = true;
            });

            li.appendChild(top);
            li.appendChild(hid);
            li.appendChild(inp);
            pickedEl.appendChild(li);
        });

        var total = selected.reduce(function (a, s) { return a + s.price; }, 0);
        totalEl.textContent = money(total);
        noPickEl.hidden = selected.length > 0;
        submitEl.disabled = selected.length === 0;
        submitEl.textContent = selected.length ? 'Ödənişə keç · ' + money(total) : 'Ödənişə keç';
    }

    function normalize(v) { return (v || '').trim().replace(/\s+/g, ' '); }
    function validName(v) {
        if (v.length < 5 || v.length > 150) return false;
        var w = v.split(' ');
        if (w.length < 2) return false;
        return w.every(function (x) { return x.length >= 2; });
    }

    formEl.addEventListener('submit', function (e) {
        if (selected.length === 0) { e.preventDefault(); return; }
        var bad = null;
        var inputs = pickedEl.querySelectorAll('.ev-pk-name');
        selected.forEach(function (s, i) {
            s.name = normalize(s.name);
            inputs[i].value = s.name;
            if (!validName(s.name)) {
                inputs[i].classList.add('is-bad');
                if (!bad) bad = inputs[i];
            }
        });
        if (bad) {
            e.preventDefault();
            errEl.textContent = 'Hər yer üçün bilet sahibinin ad və soyadını (ən azı iki söz) yazın.';
            errEl.hidden = false;
            bad.focus();
            return;
        }
        submitEl.disabled = true;
        submitEl.textContent = 'Yerlər saxlanılır…';
    });

    build();
    renderPicked();
})();
