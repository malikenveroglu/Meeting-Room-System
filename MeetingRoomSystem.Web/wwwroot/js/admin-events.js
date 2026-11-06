(function () {
    'use strict';

    var form = document.getElementById('evForm');
    if (!form) return;

    var locked = form.getAttribute('data-locked') === '1';
    var capEl = document.getElementById('evCapacity');
    var catsEl = document.getElementById('evRowCats');
    var rowsEl = document.getElementById('evRows');
    var sumEl = document.getElementById('evSummary');
    var sumSeatsEl = document.getElementById('evSumSeats');
    var sumRevEl = document.getElementById('evSumRevenue');
    var hallEl = document.getElementById('evHall');
    var capHint = document.getElementById('evCapHint');
    var priceEls = { V: document.getElementById('evVip'), P: document.getElementById('evPremium'), S: document.getElementById('evStandard') };
    var NAMES = { V: 'VIP', P: 'Premium', S: 'Standart' };

    // Backend-dəki SeatLayout.Rows ilə eyni hesab
    function seatRows(capacity) {
        capacity = Math.max(10, Math.min(400, capacity | 0));
        var rc = Math.min(24, Math.max(2, Math.round(capacity / 15)));
        var w = [], sum = 0, i;
        for (i = 0; i < rc; i++) { w[i] = 1 + 0.9 * i / (rc - 1); sum += w[i]; }
        var counts = [], fr = [], assigned = 0;
        for (i = 0; i < rc; i++) {
            var exact = capacity * w[i] / sum;
            counts[i] = Math.floor(exact); fr[i] = exact - counts[i]; assigned += counts[i];
        }
        var remaining = capacity - assigned;
        var order = [];
        for (i = 0; i < rc; i++) order.push(i);
        order.sort(function (a, b) { return (fr[b] - fr[a]) || (b - a); });
        for (i = 0; i < remaining; i++) counts[order[i]]++;
        return counts;
    }

    function defaultCats(rc) {
        var vip = Math.max(1, Math.round(rc * 0.25));
        var premium = Math.max(1, Math.round(rc * 0.375));
        if (vip + premium >= rc) premium = Math.max(0, rc - vip - 1);
        return rep('V', vip) + rep('P', premium) + rep('S', rc - vip - premium);
    }
    function rep(ch, n) { var s = ''; for (var i = 0; i < n; i++) s += ch; return s; }
    function letter(i) { return String.fromCharCode(65 + i); }
    function price(key) {
        var el = priceEls[key];
        var v = parseFloat(((el && el.value) || '').replace(',', '.'));
        return isFinite(v) && v > 0 ? v : 0;
    }
    function money(n) { return n.toFixed(2) + ' ₼'; }

    var cats = (catsEl.value || '').toUpperCase();
    var counts = [];

    function ensure() {
        var cap = parseInt(capEl.value, 10) || 0;
        counts = seatRows(cap);
        if (cats.length !== counts.length || /[^VPS]/.test(cats)) cats = defaultCats(counts.length);
        catsEl.value = cats;
    }

    function render() {
        ensure();
        rowsEl.innerHTML = '';
        counts.forEach(function (n, i) {
            var row = document.createElement('div');
            row.className = 'ev-row';
            var lbl = document.createElement('div'); lbl.className = 'lbl'; lbl.textContent = letter(i);
            var cnt = document.createElement('div'); cnt.className = 'cnt'; cnt.textContent = n + ' yer';
            var grp = document.createElement('div'); grp.className = 'btn-group btn-group-sm'; grp.setAttribute('role', 'group');
            ['V', 'P', 'S'].forEach(function (k) {
                var b = document.createElement('button');
                b.type = 'button'; b.textContent = NAMES[k];
                b.className = 'btn btn-outline-secondary' + (cats.charAt(i) === k ? ' on-' + k : '');
                b.setAttribute('aria-pressed', cats.charAt(i) === k ? 'true' : 'false');
                if (locked) b.disabled = true;
                b.addEventListener('click', function () {
                    cats = cats.substring(0, i) + k + cats.substring(i + 1);
                    catsEl.value = cats; render();
                });
                grp.appendChild(b);
            });
            row.appendChild(lbl); row.appendChild(cnt); row.appendChild(grp);
            rowsEl.appendChild(row);
        });
        summary();
    }

    function summary() {
        var seats = { V: 0, P: 0, S: 0 };
        counts.forEach(function (n, i) { seats[cats.charAt(i)] += n; });
        var totalSeats = 0, totalRev = 0;
        sumEl.innerHTML = '';
        ['V', 'P', 'S'].forEach(function (k) {
            if (!seats[k]) return;
            var p = price(k), rev = seats[k] * p;
            totalSeats += seats[k]; totalRev += rev;
            var tr = document.createElement('tr');
            var colors = { V: '#C2478B', P: '#F2C14E', S: '#5FA8D3' };
            tr.innerHTML = '<td><span class="ev-dot" style="background:' + colors[k] + '"></span>' + NAMES[k] + '</td>' +
                '<td class="text-end">' + seats[k] + '</td>' +
                '<td class="text-end">' + (p > 0 ? money(p) : '<span class="text-danger">qiymət təyin edin</span>') + '</td>' +
                '<td class="text-end">' + money(rev) + '</td>';
            sumEl.appendChild(tr);
        });
        sumSeatsEl.textContent = totalSeats;
        sumRevEl.textContent = money(totalRev);
    }

    function hallInfo() {
        if (!hallEl || !capHint) return;
        var opt = hallEl.options[hallEl.selectedIndex];
        var hallCap = opt ? parseInt(opt.getAttribute('data-capacity'), 10) : 0;
        if (hallCap > 0) {
            capEl.max = Math.min(400, hallCap);
            var over = (parseInt(capEl.value, 10) || 0) > hallCap;
            capHint.textContent = 'Seçilmiş zalın tutumu: ' + hallCap + ' yer.' + (over ? ' Yer sayı bundan çox ola bilməz.' : '');
            capHint.className = 'form-text' + (over ? ' text-danger' : '');
        } else {
            capHint.textContent = '10–400 yer, zalın tutumunu aşa bilməz.';
            capHint.className = 'form-text';
        }
    }

    document.querySelectorAll('[data-ev-preset]').forEach(function (b) {
        b.addEventListener('click', function () {
            if (locked) return;
            var p = b.getAttribute('data-ev-preset');
            cats = p === 'default' ? defaultCats(counts.length) : rep(p, counts.length);
            catsEl.value = cats; render();
        });
    });

    if (!locked) {
        capEl.addEventListener('input', function () { render(); hallInfo(); });
        if (hallEl) hallEl.addEventListener('change', function () {
            var opt = hallEl.options[hallEl.selectedIndex];
            var hallCap = opt ? parseInt(opt.getAttribute('data-capacity'), 10) : 0;
            if (hallCap > 0 && (parseInt(capEl.value, 10) || 0) > hallCap) { capEl.value = hallCap; render(); }
            hallInfo();
        });
        Object.keys(priceEls).forEach(function (k) { if (priceEls[k]) priceEls[k].addEventListener('input', summary); });
    }

    var imgInput = document.getElementById('evImage');
    var imgPrev = document.getElementById('evImagePreview');
    if (imgInput && imgPrev) {
        imgInput.addEventListener('change', function () {
            var f = imgInput.files && imgInput.files[0];
            if (!f) { imgPrev.hidden = true; return; }
            imgPrev.src = URL.createObjectURL(f); imgPrev.hidden = false;
        });
    }

    render();
    hallInfo();
})();
