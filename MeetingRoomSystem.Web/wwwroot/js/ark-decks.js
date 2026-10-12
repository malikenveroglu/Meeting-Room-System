(function () {
    var stage = document.querySelector('.ark-stage');
    if (!stage) return;

    var slide = 0;
    var look = 'a';
    var floor = 1;
    var order = ['1', '0'];
    var slideNames = ['Uzununa kəsik', 'Eninə kəsik'];

    function render() {
        stage.querySelectorAll('.ship').forEach(function (el) {
            el.classList.toggle('is-on', el.dataset.ship === look + order[slide]);
        });
        stage.querySelectorAll('.floor').forEach(function (g) {
            g.classList.toggle('is-active', Number(g.dataset.floor) === floor);
        });
        stage.querySelectorAll('.floor-tab').forEach(function (b) {
            b.setAttribute('aria-pressed', Number(b.dataset.floor) === floor ? 'true' : 'false');
        });
        stage.querySelectorAll('.info-card').forEach(function (c) {
            c.hidden = Number(c.dataset.floor) !== floor;
        });
        var lookBtn = stage.querySelector('.look-btn');
        if (lookBtn) lookBtn.setAttribute('aria-pressed', look === 'b' ? 'true' : 'false');
        var cap = stage.querySelector('.stage-caption');
        if (cap) cap.textContent = slideNames[slide];
    }

    stage.addEventListener('click', function (e) {
        var dir = e.target.closest('[data-dir]');
        if (dir) {
            slide = (slide + Number(dir.dataset.dir) + 2) % 2;
            return render();
        }
        if (e.target.closest('.look-btn')) {
            look = look === 'a' ? 'b' : 'a';
            return render();
        }
        var f = e.target.closest('[data-floor]');
        if (f && (f.classList.contains('floor') || f.classList.contains('floor-tab'))) {
            floor = Number(f.dataset.floor);
            render();
        }
    });

    stage.addEventListener('keydown', function (e) {
        var g = e.target.closest && e.target.closest('.floor');
        if (g && (e.key === 'Enter' || e.key === ' ')) {
            e.preventDefault();
            floor = Number(g.dataset.floor);
            render();
        }
    });

    render();
})();
