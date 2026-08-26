(function () {
  'use strict';

  function initHpSlider(root) {
    if (!root || root.dataset.hpReady === '1') return;
    root.dataset.hpReady = '1';

    var track = root.querySelector('.hp-slider-track, .lw-screen-slider-track');
    if (!track) return;

    var autoplay = root.getAttribute('data-autoplay') === 'true';
    var interval = parseInt(root.getAttribute('data-interval') || '0', 10);
    var pauseHover = root.getAttribute('data-pause-hover') !== 'false';
    var timer = null;

    function step(dir) {
      var card = track.children[0];
      var amount = card ? card.getBoundingClientRect().width : root.clientWidth * 0.8;
      root.scrollBy({ left: dir * amount, behavior: 'smooth' });
    }

    var prev = root.querySelector('[data-hp-prev]');
    var next = root.querySelector('[data-hp-next]');
    if (prev) prev.addEventListener('click', function () { step(-1); });
    if (next) next.addEventListener('click', function () { step(1); });

    function stop() {
      if (timer) {
        clearInterval(timer);
        timer = null;
      }
    }

    function start() {
      stop();
      if (!autoplay || interval < 800) return;
      timer = setInterval(function () {
        var max = root.scrollWidth - root.clientWidth - 4;
        if (root.scrollLeft >= max) root.scrollTo({ left: 0, behavior: 'smooth' });
        else step(1);
      }, interval);
    }

    if (pauseHover) {
      root.addEventListener('mouseenter', stop);
      root.addEventListener('mouseleave', start);
      root.addEventListener('touchstart', stop, { passive: true });
    }

    start();
  }

  function boot() {
    document.querySelectorAll('[data-hp-slider]').forEach(initHpSlider);
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot);
  else boot();
})();
