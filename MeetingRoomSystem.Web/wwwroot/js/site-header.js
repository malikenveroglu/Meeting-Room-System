/* Başlama/bitmə tarixi cütü: bitmə tarixi başlama tarixindən əvvəl ola bilməz.
   Sahələr data-date-range olan formda name="date" və name="endDate" ilə tapılır. */
(function () {
    [].slice.call(document.querySelectorAll('form[data-date-range]')).forEach(function (form) {
        var start = form.querySelector('input[name="date"]');
        var end = form.querySelector('input[name="endDate"]');
        if (!start || !end) return;

        function sync(fromStart) {
            if (start.value) {
                end.min = start.value;
                if (!end.value || end.value < start.value || (fromStart && end.dataset.auto === '1')) {
                    end.value = start.value;
                    end.dataset.auto = '1';
                }
            }
        }

        var baseMin = end.getAttribute('min');

        end.addEventListener('input', function () { end.dataset.auto = '0'; });
        start.addEventListener('input', function () { sync(true); });
        if (!end.value) end.dataset.auto = '1';
        sync(false);

        /* "Sahələri təmizlə" düyməsi (type="reset"): yalnız bir şey doldurulanda görünür */
        var resets = [].slice.call(form.querySelectorAll('[data-reset]'));
        if (resets.length) {
            var showReset = function () {
                var filled = [].slice.call(form.elements).some(function (el) {
                    if (el.type === 'submit' || el.type === 'reset' || el.type === 'button') return false;
                    return el.value !== '';
                });
                resets.forEach(function (b) { b.hidden = !filled; });
            };
            form.addEventListener('input', showReset);
            form.addEventListener('change', showReset);
            form.addEventListener('reset', function () {
                setTimeout(function () {
                    if (baseMin) end.min = baseMin; else end.removeAttribute('min');
                    end.dataset.auto = '1';
                    showReset();
                }, 0);
            });
            showReset();
        }
    });
})();

(function () {
    var hd = document.getElementById('siteHeader');
    if (!hd) return;

    var hoverable = window.matchMedia('(hover: hover) and (pointer: fine)');
    var drops = [].slice.call(hd.querySelectorAll('[data-dd]'));

    function toggleBtn(it) {
        return it.querySelector('.hd-t, .hd-av-btn');
    }

    function open(it) {
        drops.forEach(function (o) { if (o !== it) close(o); });
        clearTimeout(it._t);
        it.classList.add('is-open');
        var b = toggleBtn(it);
        if (b) b.setAttribute('aria-expanded', 'true');
    }

    function close(it) {
        clearTimeout(it._t);
        it.classList.remove('is-open');
        var b = toggleBtn(it);
        if (b) b.setAttribute('aria-expanded', 'false');
    }

    function closeAll() { drops.forEach(close); }

    drops.forEach(function (it) {
        it.addEventListener('mouseenter', function () {
            if (hoverable.matches) open(it);
        });
        it.addEventListener('mouseleave', function () {
            if (!hoverable.matches) return;
            clearTimeout(it._t);
            it._t = setTimeout(function () { close(it); }, 150);
        });

        var b = toggleBtn(it);
        if (b) {
            b.addEventListener('click', function (e) {
                e.stopPropagation();
                if (it.classList.contains('is-open')) close(it); else open(it);
            });
        }

        it.addEventListener('focusout', function (e) {
            if (!it.contains(e.relatedTarget)) close(it);
        });
    });

    document.addEventListener('click', function (e) {
        if (!hd.contains(e.target)) closeAll();
    });

    document.addEventListener('keydown', function (e) {
        if (e.key !== 'Escape') return;
        var openOne = drops.filter(function (d) { return d.classList.contains('is-open'); })[0];
        closeAll();
        closeMobile();
        if (openOne) {
            var b = toggleBtn(openOne);
            if (b) b.focus();
        }
    });

    /* Scroll zamanı kiçilmə (histerezis: 120px-dən aşağı kiçilir, 30px-dən yuxarı qayıdır) */
    var small = false, ticking = false;
    function onScroll() {
        ticking = false;
        var y = window.scrollY || document.documentElement.scrollTop;
        if (!small && y > 120) {
            small = true;
            hd.classList.add('is-small');
            closeAll();
        } else if (small && y < 30) {
            small = false;
            hd.classList.remove('is-small');
            closeAll();
        }
    }
    window.addEventListener('scroll', function () {
        if (!ticking) { ticking = true; requestAnimationFrame(onScroll); }
    }, { passive: true });
    onScroll();

    /* Mobil menyu */
    var burger = document.getElementById('hdBurger');
    var mobile = document.getElementById('hdMobile');

    function closeMobile() {
        if (!burger || !mobile) return;
        mobile.hidden = true;
        burger.setAttribute('aria-expanded', 'false');
        burger.setAttribute('aria-label', 'Menyunu aç');
        hd.classList.remove('is-m-open');
    }

    if (burger && mobile) {
        burger.addEventListener('click', function () {
            var isOpen = !mobile.hidden;
            if (isOpen) { closeMobile(); return; }
            closeAll();
            mobile.hidden = false;
            burger.setAttribute('aria-expanded', 'true');
            burger.setAttribute('aria-label', 'Menyunu bağla');
            hd.classList.add('is-m-open');
        });

        [].slice.call(mobile.querySelectorAll('.hd-m-acc')).forEach(function (btn) {
            btn.addEventListener('click', function () {
                var sub = btn.parentElement.nextElementSibling;
                var expanded = btn.getAttribute('aria-expanded') === 'true';
                btn.setAttribute('aria-expanded', expanded ? 'false' : 'true');
                if (sub) sub.hidden = expanded;
            });
        });

        window.matchMedia('(min-width: 1101px)').addEventListener('change', function (e) {
            if (e.matches) closeMobile();
        });
    }
})();
