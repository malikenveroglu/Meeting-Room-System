(function () {
    'use strict';

    // Ləğv etmə təsdiqi
    document.querySelectorAll('form[data-confirm]').forEach(function (f) {
        f.addEventListener('submit', function (e) {
            if (!window.confirm(f.getAttribute('data-confirm'))) e.preventDefault();
        });
    });

    // Ödəniş geri sayımı
    var timers = document.querySelectorAll('[data-pf-timer]');
    if (!timers.length) return;

    function pad(n) { return (n < 10 ? '0' : '') + n; }

    timers.forEach(function (el) {
        var left = parseInt(el.getAttribute('data-seconds'), 10) || 0;
        (function tick() {
            if (left <= 0) {
                el.textContent = '00:00';
                setTimeout(function () { window.location.reload(); }, 3000);
                return;
            }
            el.textContent = pad(Math.floor(left / 60)) + ':' + pad(left % 60);
            left--;
            setTimeout(tick, 1000);
        })();
    });
})();
