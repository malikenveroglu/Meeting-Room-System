(function () {
    var root = document.getElementById('cwViewport');
    if (!root) return;

    var slides = [].slice.call(root.querySelectorAll('.cw-slide'));
    var count = slides.length;
    if (!count) return;

    var bars = [].slice.call(root.querySelectorAll('.cw-bar'));
    var counter = document.getElementById('cwCount');
    var lb = document.getElementById('lb');
    var lbImg = document.getElementById('lbImg');
    var lbCount = document.getElementById('lbCount');
    var DELAY = 6500;
    var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var current = 0, lbOpen = false, timer = null, hovering = false;

    root.style.setProperty('--cw-delay', DELAY + 'ms');

    function srcOf(i) { return slides[i].querySelector('img').getAttribute('src'); }

    function show(i) {
        current = (i + count) % count;
        slides.forEach(function (s, k) { s.classList.toggle('is-on', k === current); });
        bars.forEach(function (b, k) {
            b.classList.remove('is-on');
            b.classList.toggle('is-done', k < current);
        });
        if (bars[current]) {
            void bars[current].offsetWidth; // animasiyanı yenidən başlat
            bars[current].classList.add('is-on');
        }
        if (counter) counter.textContent = (current + 1) + ' / ' + count;
        if (lbOpen) {
            lbImg.src = srcOf(current);
            lbCount.textContent = count > 1 ? (current + 1) + ' / ' + count : '';
        }
        restart();
    }

    function stop() { if (timer) { clearTimeout(timer); timer = null; } root.classList.add('is-paused'); }

    function restart() {
        if (timer) clearTimeout(timer);
        timer = null;
        if (count < 2 || reduce || hovering || lbOpen || document.hidden) { root.classList.add('is-paused'); return; }
        root.classList.remove('is-paused');
        timer = setTimeout(function () { show(current + 1); }, DELAY);
    }

    function openLb() {
        if (!lb) return;
        lbOpen = true;
        lb.hidden = false;
        document.body.classList.add('lb-lock');
        show(current);
        lb.querySelector('.lb-close').focus();
    }

    function closeLb() {
        if (!lb) return;
        lbOpen = false;
        lb.hidden = true;
        document.body.classList.remove('lb-lock');
        restart();
    }

    // Düymələr
    root.addEventListener('click', function (e) {
        if (e.target.closest('.cw-prev')) return show(current - 1);
        if (e.target.closest('.cw-next')) return show(current + 1);
        var bar = e.target.closest('.cw-bar');
        if (bar) return show(Number(bar.dataset.index));
        if (e.target.closest('.cw-expand')) return openLb();
    });

    // Sürüşdürmə; sürüşdürmə olmayan klik şəkli tam ekranda açır.
    var startX = null, dx = 0, moved = false;
    root.addEventListener('pointerdown', function (e) {
        if (e.target.closest('button')) return;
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
        if (e.target.closest('button')) return;
        if (moved) { moved = false; return; }
        openLb();
    });

    root.addEventListener('mouseenter', function () { hovering = true; restart(); });
    root.addEventListener('mouseleave', function () { hovering = false; restart(); });
    document.addEventListener('visibilitychange', restart);

    if (lb) {
        lb.addEventListener('click', function (e) {
            if (e.target.closest('.lb-prev')) return show(current - 1);
            if (e.target.closest('.lb-next')) return show(current + 1);
            if (e.target.closest('.lb-close') || !e.target.closest('.lb-img')) closeLb();
        });
    }

    document.addEventListener('keydown', function (e) {
        if (lbOpen) {
            if (e.key === 'Escape') closeLb();
            else if (e.key === 'ArrowLeft') show(current - 1);
            else if (e.key === 'ArrowRight') show(current + 1);
        }
    });

    show(0);
})();
