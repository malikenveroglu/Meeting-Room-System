(function () {
    var root = document.getElementById('evsViewport');
    if (!root) return;

    var slides = [].slice.call(root.querySelectorAll('.cw-slide'));
    var caps = [].slice.call(root.querySelectorAll('.evs-cap'));
    var bars = [].slice.call(root.querySelectorAll('.cw-bar'));
    var counter = document.getElementById('evsCount');
    var count = slides.length;
    if (!count) return;

    var DELAY = 6500;
    var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var current = 0, timer = null, hovering = false, focused = false;

    root.style.setProperty('--cw-delay', DELAY + 'ms');

    function show(i) {
        current = (i + count) % count;
        slides.forEach(function (s, k) { s.classList.toggle('is-on', k === current); });
        caps.forEach(function (c, k) {
            var on = k === current;
            c.classList.toggle('is-on', on);
            [].slice.call(c.querySelectorAll('a, button')).forEach(function (el) { el.tabIndex = on ? 0 : -1; });
        });
        bars.forEach(function (b, k) {
            b.classList.remove('is-on');
            b.classList.toggle('is-done', k < current);
        });
        if (bars[current]) {
            void bars[current].offsetWidth; // animasiyanı yenidən başlat
            bars[current].classList.add('is-on');
        }
        if (counter) counter.textContent = (current + 1) + ' / ' + count;
        restart();
    }

    function restart() {
        if (timer) clearTimeout(timer);
        timer = null;
        if (count < 2 || reduce || hovering || focused || document.hidden) { root.classList.add('is-paused'); return; }
        root.classList.remove('is-paused');
        timer = setTimeout(function () { show(current + 1); }, DELAY);
    }

    // Düymələr
    root.addEventListener('click', function (e) {
        if (e.target.closest('.cw-prev')) return show(current - 1);
        if (e.target.closest('.cw-next')) return show(current + 1);
        var bar = e.target.closest('.cw-bar');
        if (bar) return show(Number(bar.dataset.index));
    });

    // Sürüşdürmə; sürüşdürmə olmayan klik tədbirin səhifəsini açır.
    var startX = null, dx = 0, moved = false;
    root.addEventListener('pointerdown', function (e) {
        if (e.target.closest('button, a')) return;
        startX = e.clientX; dx = 0; moved = false;
    });
    root.addEventListener('pointermove', function (e) {
        if (startX === null) return;
        dx = e.clientX - startX;
        if (Math.abs(dx) > 8) moved = true;
    });
    function endDrag() {
        if (startX === null) return;
        if (moved && Math.abs(dx) > 50) show(current + (dx < 0 ? 1 : -1));
        startX = null;
    }
    root.addEventListener('pointerup', endDrag);
    root.addEventListener('pointercancel', endDrag);
    root.addEventListener('pointerleave', endDrag);

    root.addEventListener('click', function (e) {
        if (e.target.closest('button, a')) return;
        if (moved) { moved = false; return; }
        var href = slides[current].getAttribute('data-href');
        if (href) window.location.href = href;
    });

    root.addEventListener('mouseenter', function () { hovering = true; restart(); });
    root.addEventListener('mouseleave', function () { hovering = false; restart(); });
    root.addEventListener('focusin', function () { focused = true; restart(); });
    root.addEventListener('focusout', function () { focused = false; restart(); });
    document.addEventListener('visibilitychange', restart);

    root.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowLeft') { e.preventDefault(); show(current - 1); }
        else if (e.key === 'ArrowRight') { e.preventDefault(); show(current + 1); }
    });

    show(0);
})();
