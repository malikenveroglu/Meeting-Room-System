(function () {
    var stage = document.querySelector('.ark-stage');
    if (!stage) return;

    var pop = document.getElementById('floorPop');
    var dataEl = document.getElementById('floorData');
    var data = {};
    try {
        (JSON.parse(dataEl.textContent) || []).forEach(function (d) { data[d.n] = d; });
    } catch (err) { /* məlumat oxunmasa balon açılmır */ }

    var slide = 0;
    var look = 'a';
    var floor = 0;
    var order = ['1', '0'];
    var slideNames = ['Uzununa kəsik', 'Eninə kəsik'];

    function render() {
        stage.querySelectorAll('.ship').forEach(function (el) {
            el.classList.toggle('is-on', el.dataset.ship === look + order[slide]);
        });
        stage.querySelectorAll('.floor').forEach(function (g) {
            g.classList.toggle('is-active', Number(g.dataset.floor) === floor);
        });
        var lookBtn = stage.querySelector('.look-btn');
        if (lookBtn) lookBtn.setAttribute('aria-pressed', look === 'b' ? 'true' : 'false');
        var cap = stage.querySelector('.stage-caption');
        if (cap) cap.textContent = slideNames[slide];
    }

    function closePop() {
        floor = 0;
        if (pop) pop.hidden = true;
        render();
    }

    function overlapsHeading(left, top, w, h) {
        var items = document.querySelectorAll('#decks .eyebrow, #decks .section-title, #decks .section-sub');
        for (var i = 0; i < items.length; i++) {
            // Blok elementlərin eni səhifə boyudur, ona görə yalnız yazının özünün sahəsi yoxlanır.
            var range = document.createRange();
            range.selectNodeContents(items[i]);
            var r = range.getBoundingClientRect();
            if (left < r.right && left + w > r.left && top < r.bottom && top + h > r.top) return true;
        }
        return false;
    }

    function place(g) {
        if (window.innerWidth <= 700) { pop.style.left = ''; pop.style.top = ''; return; }

        var texts = g.querySelectorAll('text');
        if (!texts.length) return;

        var t1 = texts[0].getBoundingClientRect();
        var t2 = texts[texts.length - 1].getBoundingClientRect();
        var st = stage.getBoundingClientRect();
        var w = pop.offsetWidth, h = pop.offsetHeight;
        var cx = t1.left + t1.width / 2;

        // Balon yazının üstündən başlayır, ekranın kənarından çıxmır.
        var absLeft = Math.min(Math.max(16, t1.left - 8), window.innerWidth - w - 16);

        // 1–2-ci mərtəbə yazılarının üstündə, 3–4-cünün altında açılır.
        var side = floor <= 2 ? 'above' : 'below';
        var top = side === 'above' ? t1.top - st.top - h - 16 : t2.bottom - st.top + 16;

        // Üstdə açılan balon başlığa toxunursa, yazının altına keçir.
        if (side === 'above' && overlapsHeading(absLeft, st.top + top, w, h)) {
            side = 'below';
            top = t2.bottom - st.top + 16;
        }

        pop.dataset.side = side;
        pop.style.left = (absLeft - st.left) + 'px';
        pop.style.top = top + 'px';
        pop.style.setProperty('--ax', Math.min(Math.max(cx - absLeft, 24), w - 24) + 'px');
    }

    function openPop(n, g) {
        var d = data[n];
        if (!d || !pop) return;
        floor = n;

        document.getElementById('popChip').textContent = d.chip;
        document.getElementById('popTitle').textContent = d.title;
        document.getElementById('popText').textContent = d.text;
        var list = document.getElementById('popList');
        list.innerHTML = '';
        d.list.forEach(function (x) {
            var li = document.createElement('li');
            li.textContent = x;
            list.appendChild(li);
        });
        document.getElementById('popLink').href = d.href;
        document.getElementById('popGo').textContent = d.go + ' →';

        pop.hidden = false;
        render();
        place(g);
    }

    stage.addEventListener('click', function (e) {
        var dir = e.target.closest('[data-dir]');
        if (dir) {
            slide = (slide + Number(dir.dataset.dir) + 2) % 2;
            closePop();
            return;
        }
        if (e.target.closest('.look-btn')) {
            look = look === 'a' ? 'b' : 'a';
            closePop();
            return;
        }
        if (e.target.closest('.pop-close')) { closePop(); return; }

        var g = e.target.closest('.floor');
        if (g) {
            var n = Number(g.dataset.floor);
            if (floor === n) closePop(); else openPop(n, g);
            e.stopPropagation();
        }
    });

    stage.addEventListener('keydown', function (e) {
        var g = e.target.closest && e.target.closest('.floor');
        if (g && (e.key === 'Enter' || e.key === ' ')) {
            e.preventDefault();
            var n = Number(g.dataset.floor);
            if (floor === n) closePop(); else openPop(n, g);
        }
    });

    document.addEventListener('click', function (e) {
        if (pop && !pop.hidden && !e.target.closest('#floorPop') && !e.target.closest('.floor')) closePop();
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && pop && !pop.hidden) closePop();
    });

    window.addEventListener('resize', function () {
        if (pop && !pop.hidden) {
            var g = stage.querySelector('.ship.is-on .floor[data-floor="' + floor + '"]');
            if (g) place(g);
        }
    });

    render();
})();
