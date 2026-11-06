(function () {
    var roots = [].slice.call(document.querySelectorAll('[data-notif]'));
    if (!roots.length) return;

    var POLL_MS = 60000;

    function el(tag, cls, text) {
        var e = document.createElement(tag);
        if (cls) e.className = cls;
        if (text != null) e.textContent = text;
        return e;
    }

    function render(root, data) {
        var admin = root.getAttribute('data-notif-variant') === 'admin';
        var badge = root.querySelector('[data-notif-badge]');
        var list = root.querySelector('[data-notif-list]');
        var unread = data.unread || 0;

        if (badge) {
            badge.textContent = unread > 99 ? '99+' : String(unread);
            badge.hidden = unread === 0;
        }
        root.classList.toggle('has-unread', unread > 0);

        if (!list) return;
        list.textContent = '';

        if (!data.items || !data.items.length) {
            list.appendChild(el('div', admin ? 'dropdown-item-text text-muted small py-3 text-center' : 'nt-empty', 'Bildiriş yoxdur.'));
            return;
        }

        data.items.forEach(function (n) {
            var a = el('a', admin ? 'dropdown-item nt-item-a' + (n.isRead ? '' : ' fw-semibold') : 'nt-item' + (n.isRead ? '' : ' is-new'));
            a.href = n.href;
            var t = el('span', 'nt-t', n.title);
            a.appendChild(t);
            if (n.body) a.appendChild(el('span', 'nt-b', n.body));
            a.appendChild(el('span', 'nt-w', n.when));
            list.appendChild(a);
        });
    }

    function load() {
        fetch('/Notifications/Summary', { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (data) {
                if (!data) return;
                roots.forEach(function (root) { render(root, data); });
            })
            .catch(function () { });
    }

    load();
    setInterval(function () { if (!document.hidden) load(); }, POLL_MS);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) load(); });
})();
