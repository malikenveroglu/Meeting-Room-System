(function () {
    'use strict';

    var modal = document.getElementById('evLoginModal');
    var toast = document.getElementById('evToast');
    var toastTimer = null;

    function showToast(text) {
        if (!toast) return;
        toast.textContent = text;
        toast.hidden = false;
        toast.classList.add('is-on');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () {
            toast.classList.remove('is-on');
            toast.hidden = true;
        }, 3600);
    }

    function openLogin(returnUrl) {
        if (!modal) { window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(returnUrl); return; }
        var go = document.getElementById('evLoginGo');
        if (go) go.href = '/Account/Login?returnUrl=' + encodeURIComponent(returnUrl);
        if (typeof modal.showModal === 'function') modal.showModal();
        else modal.setAttribute('open', '');
    }

    function closeLogin() {
        if (!modal) return;
        if (typeof modal.close === 'function') modal.close();
        else modal.removeAttribute('open');
    }

    // «Bilet al» düymələri (kartlarda və details səhifəsində)
    document.addEventListener('click', function (e) {
        var buy = e.target.closest ? e.target.closest('[data-ev-buy]') : null;
        if (buy) {
            e.preventDefault();
            var id = buy.getAttribute('data-id');
            var auth = buy.getAttribute('data-auth') === '1';
            var full = buy.getAttribute('data-full') === '1';
            var back = '/Events/' + id;

            if (!auth) { openLogin(back + '/Seats'); return; }

            if (full) {
                var inline = document.getElementById('evFullMsg');
                if (inline) { inline.hidden = false; inline.focus && inline.focus(); }
                showToast('Bütün yerlər tutulub.');
                return;
            }
            window.location.href = back + '/Seats';
            return;
        }

        if (e.target.closest && e.target.closest('[data-ev-close]')) { closeLogin(); return; }

        if (modal && e.target === modal) closeLogin(); // kənara klik
    });

    // Profil: Gələcək / Keçmiş
    var tabs = document.querySelectorAll('[data-ev-tab]');
    tabs.forEach(function (tab) {
        tab.addEventListener('click', function () {
            var key = tab.getAttribute('data-ev-tab');
            tabs.forEach(function (t) {
                var on = t === tab;
                t.classList.toggle('on', on);
                t.setAttribute('aria-selected', on ? 'true' : 'false');
            });
            document.querySelectorAll('[data-ev-panel]').forEach(function (p) {
                p.hidden = p.getAttribute('data-ev-panel') !== key;
            });
        });
    });

    // Profil: sifariş detalları
    document.querySelectorAll('[data-ev-more]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            var block = btn.closest('.ev-order');
            var more = block && block.querySelector('.ev-order-more');
            if (!more) return;
            var open = more.hidden;
            more.hidden = !open;
            btn.setAttribute('aria-expanded', open ? 'true' : 'false');
            btn.textContent = open ? 'Bağla' : 'Detallar';
        });
    });

    // ?open={orderId}: həmin sifarişi aç
    var root = document.getElementById('evTickets');
    var openId = root ? root.getAttribute('data-open') : null;
    if (openId && openId !== '0') {
        var target = document.getElementById('order-' + openId);
        if (target) {
            var panel = target.closest('[data-ev-panel]');
            if (panel && panel.hidden) {
                var t = document.querySelector('[data-ev-tab="' + panel.getAttribute('data-ev-panel') + '"]');
                if (t) t.click();
            }
            var btn = target.querySelector('[data-ev-more]');
            if (btn) btn.click();
            target.classList.add('is-flash');
            setTimeout(function () { target.scrollIntoView({ behavior: 'smooth', block: 'start' }); }, 80);
        }
    }
})();
