(function () {
    'use strict';

    var form = document.getElementById('ciForm');
    if (!form) return;

    var url = form.getAttribute('action');
    var eventId = form.getAttribute('data-event');
    var sold = parseInt(form.getAttribute('data-sold'), 10) || 0;
    var inCount = parseInt(form.getAttribute('data-in'), 10) || 0;
    var csrf = form.querySelector('input[name="__RequestVerificationToken"]');

    var tokenEl = document.getElementById('ciToken');
    var resultEl = document.getElementById('ciResult');
    var logEl = document.getElementById('ciLog');
    var inEl = document.getElementById('ciIn');
    var leftEl = document.getElementById('ciLeft');
    var video = document.getElementById('ciVideo');
    var startBtn = document.getElementById('ciStart');
    var stopBtn = document.getElementById('ciStop');
    var noCam = document.getElementById('ciNoCam');

    var busy = false, lastValue = '', lastAt = 0, stream = null, timer = null, logCount = 0;

    function esc(s) { var d = document.createElement('div'); d.textContent = s == null ? '' : String(s); return d.innerHTML; }

    function beep(ok) {
        try {
            var C = window.AudioContext || window.webkitAudioContext; if (!C) return;
            var ctx = new C(), o = ctx.createOscillator(), g = ctx.createGain();
            o.frequency.value = ok ? 880 : 220; g.gain.value = .08;
            o.connect(g); g.connect(ctx.destination); o.start(); o.stop(ctx.currentTime + (ok ? .12 : .35));
            setTimeout(function () { ctx.close(); }, 600);
        } catch (e) { }
    }

    var TITLES = {
        ok: 'Giriş təsdiqləndi',
        used: 'Artıq istifadə olunub',
        invalid: 'Etibarsız QR',
        cancelled: 'Bilet etibarsızdır',
        'wrong-event': 'Başqa tədbirin biletidir',
        error: 'Xəta'
    };

    function show(r) {
        var cls = r.state === 'ok' ? 'is-ok' : (r.state === 'used' ? 'is-used' : 'is-bad');
        var html = '<div class="ci-state">' + esc(TITLES[r.state] || r.state) + '</div><div>' + esc(r.message) + '</div>';
        if (r.seat) {
            html += '<div class="mt-2 fs-5"><strong>' + esc(r.seat) + '</strong> · ' + esc(r.category) + '</div>' +
                '<div>' + esc(r.holder) + (r.ticketNo ? ' · ' + esc(r.ticketNo) : '') + '</div>';
            if (r.state === 'used' && r.checkedInAt) html += '<div class="small text-muted">Giriş: ' + esc(r.checkedInAt) + '</div>';
        }
        resultEl.className = 'ci-result ' + cls;
        resultEl.innerHTML = html;

        if (r.state === 'ok') { inCount++; inEl.textContent = inCount; leftEl.textContent = Math.max(0, sold - inCount); }
        beep(r.state === 'ok');

        if (logCount === 0) logEl.innerHTML = '';
        logCount++;
        var li = document.createElement('li');
        li.className = 'list-group-item';
        var now = new Date();
        var hh = ('0' + now.getHours()).slice(-2) + ':' + ('0' + now.getMinutes()).slice(-2) + ':' + ('0' + now.getSeconds()).slice(-2);
        li.innerHTML = '<span>' + esc(r.seat || '—') + ' · ' + esc(TITLES[r.state] || r.state) + '</span><small class="text-muted">' + hh + '</small>';
        logEl.insertBefore(li, logEl.firstChild);
        while (logEl.children.length > 8) logEl.removeChild(logEl.lastChild);
    }

    function send(raw) {
        raw = (raw || '').trim();
        if (!raw || busy) return;
        busy = true;
        var body = new URLSearchParams();
        body.set('id', eventId);
        body.set('token', raw);

        fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': csrf ? csrf.value : '' },
            body: body.toString(),
            credentials: 'same-origin'
        }).then(function (res) {
            if (!res.ok) throw new Error('HTTP ' + res.status);
            return res.json();
        }).then(show).catch(function () {
            show({ state: 'error', message: 'Sorğu alınmadı. Bağlantını yoxlayın və yenidən cəhd edin.' });
        }).then(function () {
            setTimeout(function () { busy = false; }, 900);
        });
    }

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        send(tokenEl.value);
        tokenEl.value = '';
        tokenEl.focus();
    });

    // Kamera ilə skan
    function stopCam() {
        if (timer) { clearInterval(timer); timer = null; }
        if (stream) { stream.getTracks().forEach(function (t) { t.stop(); }); stream = null; }
        video.hidden = true; stopBtn.hidden = true; startBtn.hidden = false;
    }

    startBtn.addEventListener('click', function () {
        if (!('BarcodeDetector' in window)) {
            noCam.hidden = false;
            noCam.textContent = 'Bu brauzer kamera ilə QR oxumağı dəstəkləmir (Chrome, Edge və ya Android brauzeri lazımdır). Aşağıdakı xanadan istifadə edin.';
            return;
        }
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            noCam.hidden = false;
            noCam.textContent = 'Kamera yalnız HTTPS və ya localhost ünvanında işləyir.';
            return;
        }
        var detector;
        try { detector = new BarcodeDetector({ formats: ['qr_code'] }); } catch (e) { detector = null; }
        if (!detector) { noCam.hidden = false; noCam.textContent = 'QR oxuyucu işə düşmədi.'; return; }

        navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' }, audio: false }).then(function (s) {
            stream = s; video.srcObject = s; video.hidden = false; noCam.hidden = true;
            return video.play();
        }).then(function () {
            startBtn.hidden = true; stopBtn.hidden = false;
            timer = setInterval(function () {
                if (busy || video.readyState < 2) return;
                detector.detect(video).then(function (codes) {
                    if (!codes.length) return;
                    var v = codes[0].rawValue, now = Date.now();
                    if (v === lastValue && now - lastAt < 3500) return;
                    lastValue = v; lastAt = now;
                    send(v);
                }).catch(function () { });
            }, 250);
        }).catch(function () {
            noCam.hidden = false;
            noCam.textContent = 'Kameraya icazə verilmədi və ya kamera tapılmadı.';
            stopCam();
        });
    });

    stopBtn.addEventListener('click', stopCam);
    window.addEventListener('pagehide', stopCam);
    if (tokenEl && !tokenEl.disabled) tokenEl.focus();
})();
