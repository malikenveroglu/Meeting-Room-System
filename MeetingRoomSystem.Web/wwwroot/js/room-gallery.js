(function () {
    var gal = document.getElementById('gal');
    if (!gal) return;

    var track = document.getElementById('galTrack');
    var view = document.getElementById('galView');
    var slides = track ? track.querySelectorAll('.gal-slide') : [];
    var count = slides.length;
    if (!count) return;

    var dots = document.querySelectorAll('#galDots button');
    var counter = document.getElementById('galCount');
    var lb = document.getElementById('lb');
    var lbImg = document.getElementById('lbImg');
    var lbCount = document.getElementById('lbCount');
    var current = 0;
    var lbOpen = false;

    function srcOf(i) { return slides[i].querySelector('img').getAttribute('src'); }

    function go(i) {
        current = (i + count) % count;
        track.style.transform = 'translateX(' + (-current * 100) + '%)';
        if (counter) counter.textContent = (current + 1) + ' / ' + count;
        dots.forEach(function (d, k) { d.classList.toggle('is-on', k === current); });
        if (lbOpen) {
            lbImg.src = srcOf(current);
            lbCount.textContent = count > 1 ? (current + 1) + ' / ' + count : '';
        }
    }

    function openLb() {
        if (!lb) return;
        lbOpen = true;
        lb.hidden = false;
        document.body.classList.add('lb-lock');
        go(current);
        lb.querySelector('.lb-close').focus();
    }

    function closeLb() {
        if (!lb) return;
        lbOpen = false;
        lb.hidden = true;
        document.body.classList.remove('lb-lock');
    }

    gal.addEventListener('click', function (e) {
        if (e.target.closest('.gal-prev')) return go(current - 1);
        if (e.target.closest('.gal-next')) return go(current + 1);
        var dot = e.target.closest('#galDots button');
        if (dot) return go(Number(dot.dataset.index));
    });

    // Barmaqla / siçanla sürüşdürmə; sürüşdürmə olmayan klik şəkli tam ekranda açır.
    var startX = null, dx = 0, moved = false;
    view.addEventListener('pointerdown', function (e) {
        if (e.target.closest('.gal-nav')) return;
        startX = e.clientX; dx = 0; moved = false;
        track.style.transition = 'none';
    });
    view.addEventListener('pointermove', function (e) {
        if (startX === null) return;
        dx = e.clientX - startX;
        if (Math.abs(dx) > 6) moved = true;
        track.style.transform = 'translateX(calc(' + (-current * 100) + '% + ' + dx + 'px))';
    });
    function endDrag() {
        if (startX === null) return;
        track.style.transition = '';
        if (moved && Math.abs(dx) > 50) go(current + (dx < 0 ? 1 : -1)); else go(current);
        startX = null;
    }
    view.addEventListener('pointerup', endDrag);
    view.addEventListener('pointerleave', endDrag);
    view.addEventListener('pointercancel', endDrag);

    view.addEventListener('click', function (e) {
        if (e.target.closest('.gal-nav')) return;
        if (moved) { moved = false; return; }
        openLb();
    });

    if (lb) {
        lb.addEventListener('click', function (e) {
            if (e.target.closest('.lb-prev')) return go(current - 1);
            if (e.target.closest('.lb-next')) return go(current + 1);
            if (e.target.closest('.lb-close') || !e.target.closest('.lb-img')) closeLb();
        });
    }

    document.addEventListener('keydown', function (e) {
        if (!lbOpen) return;
        if (e.key === 'Escape') closeLb();
        else if (e.key === 'ArrowLeft') go(current - 1);
        else if (e.key === 'ArrowRight') go(current + 1);
    });

    go(0);
})();
