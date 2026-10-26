(function () {
    'use strict';

    var section = document.getElementById('faSection');
    var stage = document.getElementById('faStage');
    var canvas = document.getElementById('faRain');
    if (!section || !stage || !canvas) return;

    var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var ctx = canvas.getContext('2d');
    var bolt = document.getElementById('faBolt');
    var W = 0, H = 0, dpr = 1;
    var drops = [], splashes = [];
    var running = false, raf = 0, last = 0;
    var flashTimer = 0;

    function resize() {
        var r = stage.getBoundingClientRect();
        dpr = Math.min(window.devicePixelRatio || 1, 2);
        W = Math.max(1, Math.round(r.width));
        H = Math.max(1, Math.round(r.height));
        canvas.width = W * dpr;
        canvas.height = H * dpr;
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        var n = Math.min(320, Math.round(W / 5));
        drops = [];
        for (var i = 0; i < n; i++) drops.push(makeDrop(true));
    }

    function makeDrop(anywhere) {
        var layer = Math.random();
        return {
            x: Math.random() * (W + 120) - 60,
            y: anywhere ? Math.random() * H : -20,
            len: 10 + layer * 18,
            v: 620 + layer * 520,
            a: 0.16 + layer * 0.34,
            w: 0.6 + layer * 0.7
        };
    }

    var WIND = 0.28;

    function draw(dt) {
        ctx.clearRect(0, 0, W, H);
        ctx.lineCap = 'round';
        var groundY = H * 0.78;
        for (var i = 0; i < drops.length; i++) {
            var d = drops[i];
            d.y += d.v * dt;
            d.x -= d.v * dt * WIND;
            if (d.y > H) {
                if (Math.random() < 0.35 && d.y < H * 1.2) splashes.push({ x: d.x, y: H * (0.8 + Math.random() * 0.17), r: 0, a: d.a + 0.2 });
                drops[i] = makeDrop(false);
                continue;
            }
            ctx.strokeStyle = 'rgba(196,222,244,' + d.a.toFixed(3) + ')';
            ctx.lineWidth = d.w;
            ctx.beginPath();
            ctx.moveTo(d.x, d.y);
            ctx.lineTo(d.x + d.len * WIND, d.y - d.len);
            ctx.stroke();
        }
        for (var s = splashes.length - 1; s >= 0; s--) {
            var p = splashes[s];
            p.r += dt * 22;
            p.a -= dt * 1.6;
            if (p.a <= 0) { splashes.splice(s, 1); continue; }
            ctx.strokeStyle = 'rgba(200,225,245,' + p.a.toFixed(3) + ')';
            ctx.lineWidth = 1;
            ctx.beginPath();
            ctx.ellipse(p.x, p.y, p.r, p.r * 0.32, 0, 0, Math.PI * 2);
            ctx.stroke();
        }
        if (splashes.length > 90) splashes.splice(0, splashes.length - 90);
    }

    function frame(t) {
        if (!running) return;
        var dt = Math.min(0.05, (t - last) / 1000 || 0.016);
        last = t;
        draw(dt);
        raf = requestAnimationFrame(frame);
    }

    function start() {
        if (running || reduce) return;
        running = true;
        last = performance.now();
        raf = requestAnimationFrame(frame);
        scheduleFlash();
        section.classList.remove('fa-paused');
    }

    function stop() {
        running = false;
        cancelAnimationFrame(raf);
        clearTimeout(flashTimer);
        section.classList.add('fa-paused');
    }

    function makeBolt() {
        if (!bolt) return;
        var x = 120 + Math.random() * 520, y = 0, d = 'M' + x.toFixed(0) + ' 0';
        while (y < 330) {
            y += 22 + Math.random() * 30;
            x += (Math.random() - 0.5) * 60;
            d += 'L' + x.toFixed(0) + ' ' + y.toFixed(0);
            if (Math.random() < 0.18) {
                var bx = x, by = y;
                for (var k = 0; k < 3; k++) { bx += 14 + Math.random() * 18; by += 14 + Math.random() * 20; d += 'M' + bx.toFixed(0) + ' ' + by.toFixed(0); }
            }
        }
        bolt.setAttribute('d', d);
    }

    function flash() {
        makeBolt();
        section.classList.add('fa-flash');
        setTimeout(function () { section.classList.remove('fa-flash'); }, 110);
        setTimeout(function () { section.classList.add('fa-flash'); }, 210);
        setTimeout(function () { section.classList.remove('fa-flash'); }, 380);
    }

    function scheduleFlash() {
        clearTimeout(flashTimer);
        flashTimer = setTimeout(function () {
            if (running) flash();
            scheduleFlash();
        }, 6000 + Math.random() * 9000);
    }

    resize();
    window.addEventListener('resize', function () { resize(); if (reduce) draw(0.016); });

    if (reduce) {
        draw(0.016);
        return;
    }

    if ('IntersectionObserver' in window) {
        new IntersectionObserver(function (entries) {
            entries.forEach(function (e) { e.isIntersecting ? start() : stop(); });
        }, { threshold: 0.05 }).observe(section);
    } else {
        start();
    }

    document.addEventListener('visibilitychange', function () {
        if (document.hidden) stop();
        else if (section.getBoundingClientRect().top < window.innerHeight) start();
    });
})();
