(function () {
    function init(root) {
        var track = root.querySelector('.ts-track');
        var prev = root.querySelector('.ts-prev');
        var next = root.querySelector('.ts-next');
        if (!track || !prev || !next) return;

        function step() {
            var card = track.querySelector('.ts-card');
            return card ? card.getBoundingClientRect().width + 20 : 300;
        }

        function update() {
            var max = track.scrollWidth - track.clientWidth - 2;
            prev.disabled = track.scrollLeft <= 2;
            next.disabled = track.scrollLeft >= max;
            root.classList.toggle('ts-fits', max <= 0);
        }

        prev.addEventListener('click', function () { track.scrollBy({ left: -step(), behavior: 'smooth' }); });
        next.addEventListener('click', function () { track.scrollBy({ left: step(), behavior: 'smooth' }); });
        track.addEventListener('scroll', update, { passive: true });
        window.addEventListener('resize', update);
        update();
    }

    [].slice.call(document.querySelectorAll('.top-slider')).forEach(init);
})();
