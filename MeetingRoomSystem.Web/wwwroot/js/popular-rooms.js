(function () {
    var root = document.getElementById('popRooms');
    if (!root) return;

    var cards = [].slice.call(root.querySelectorAll('.cf-card'));
    var dots = [].slice.call(root.querySelectorAll('.cf-dots button'));
    var n = cards.length;
    var cur = 0;

    if (n < 2) { root.classList.add('cf-single'); }

    function offset(i) {
        var d = (((i - cur) % n) + n) % n;
        if (d > n / 2) d -= n;
        return d;
    }

    function render() {
        cards.forEach(function (c, i) {
            var d = offset(i);
            var p = Math.abs(d) > 1 ? (d < 0 ? '-2' : '2') : String(d);
            c.setAttribute('data-pos', p);
            c.setAttribute('aria-hidden', p === '0' || p === '1' || p === '-1' ? 'false' : 'true');
            c.tabIndex = d === 0 ? 0 : -1;
        });
        dots.forEach(function (b, i) { b.classList.toggle('is-on', i === cur); });
    }

    function go(i) {
        cur = ((i % n) + n) % n;
        render();
    }

    cards.forEach(function (c, i) {
        c.addEventListener('click', function (e) {
            if (offset(i) !== 0) {
                e.preventDefault();
                go(i);
            }
        });
    });

    dots.forEach(function (b, i) { b.addEventListener('click', function () { go(i); }); });

    var prev = root.querySelector('.cf-prev');
    var next = root.querySelector('.cf-next');
    if (prev) prev.addEventListener('click', function () { go(cur - 1); });
    if (next) next.addEventListener('click', function () { go(cur + 1); });

    root.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowLeft') { go(cur - 1); e.preventDefault(); }
        else if (e.key === 'ArrowRight') { go(cur + 1); e.preventDefault(); }
    });

    var startX = null;
    var stage = root.querySelector('.cf-stage');
    stage.addEventListener('touchstart', function (e) { startX = e.touches[0].clientX; }, { passive: true });
    stage.addEventListener('touchend', function (e) {
        if (startX === null) return;
        var dx = e.changedTouches[0].clientX - startX;
        startX = null;
        if (Math.abs(dx) > 40) go(dx < 0 ? cur + 1 : cur - 1);
    }, { passive: true });

    render();
})();
