/* Qaydalar: tablar, ağsaqqalın sözü */
(function () {
    var tabsEl = document.getElementById('rlTabs');
    if (!tabsEl) return;
    var tabs = [].slice.call(tabsEl.querySelectorAll('.rl-tab'));
    var scroll = document.getElementById('rlScroll');
    var title = document.getElementById('rlTitle');
    var quote = document.getElementById('rlQuote');
    var elder = document.getElementById('rlElder');
    var current = 0;

    function select(i, opts) {
        opts = opts || {};
        current = i;
        tabs.forEach(function (b, j) {
            var on = j === i;
            b.setAttribute('aria-selected', on ? 'true' : 'false');
            b.tabIndex = on ? 0 : -1;
            var p = document.getElementById(b.getAttribute('aria-controls'));
            if (p) p.hidden = !on;
            if (on && opts.focus) b.focus({ preventScroll: true });
        });
        var t = tabs[i];
        if (t.scrollIntoView) t.scrollIntoView({ inline: 'center', block: 'nearest' });

        scroll.classList.add('is-changing');
        setTimeout(function () {
            title.textContent = t.getAttribute('data-title');
            quote.textContent = '\u201C' + t.getAttribute('data-quote') + '\u201D';
            scroll.classList.remove('is-changing');
        }, opts.instant ? 0 : 180);

        elder.classList.remove('rl-talk');
        void elder.offsetWidth;
        elder.classList.add('rl-talk');

        if (opts.updateHash && history.replaceState) history.replaceState(null, '', '#' + t.getAttribute('data-id'));
    }

    tabsEl.addEventListener('click', function (e) {
        var b = e.target.closest('.rl-tab');
        if (b) select(tabs.indexOf(b), { updateHash: true });
    });
    tabsEl.addEventListener('keydown', function (e) {
        var n = tabs.length, k = e.key;
        if (k === 'ArrowRight') select((current + 1) % n, { focus: true, updateHash: true });
        else if (k === 'ArrowLeft') select((current - 1 + n) % n, { focus: true, updateHash: true });
        else if (k === 'Home') select(0, { focus: true, updateHash: true });
        else if (k === 'End') select(n - 1, { focus: true, updateHash: true });
        else return;
        e.preventDefault();
    });

    var h = (location.hash || '').replace('#', '');
    var idx = tabs.findIndex(function (b) { return b.getAttribute('data-id') === h; });
    if (idx > 0) select(idx, { instant: true });
})();
