/* LuxeWear design-system behaviour: drawer, search overlay, accordions, trust.
   Loaded after site.js and takes over the mobile menu so it can animate. */
(function ($) {
  'use strict';

  var body = document.body;
  var scrim = null;

  function getScrim() {
    if (scrim) return scrim;
    scrim = document.createElement('div');
    scrim.className = 'lw-scrim';
    scrim.setAttribute('data-lw-scrim', '');
    body.appendChild(scrim);
    return scrim;
  }

  function lockScroll(locked) {
    body.classList.toggle('lw-scroll-locked', locked);
  }

  function unlockIfIdle() {
    var drawerOpen = drawer && !drawer.hidden && drawer.classList.contains('is-open');
    var searchOpen = searchOverlay && searchOverlay.classList.contains('is-open');
    var trustOpen = document.querySelector('.lw-trust-modal.is-open');
    var qvOpen = document.querySelector('[data-lw-qv-modal].is-open');
    var filtersOpen = document.querySelector('[data-filters].is-open');
    if (!drawerOpen && !searchOpen && !trustOpen && !qvOpen && !filtersOpen) {
      lockScroll(false);
    }
  }

  window.lwUnlockIfIdle = unlockIfIdle;

  /* ---------------------------------------------------------------- drawer */

  var drawer = document.querySelector('[data-lw-mobile-menu]');
  var drawerToggle = document.querySelector('[data-lw-menu-toggle]');
  var lastFocused = null;

  function openDrawer() {
    if (!drawer) return;
    lastFocused = document.activeElement;
    drawer.hidden = false;
    getScrim().classList.add('is-open');
    lockScroll(true);
    if (drawerToggle) drawerToggle.setAttribute('aria-expanded', 'true');
    requestAnimationFrame(function () {
      drawer.classList.add('is-open');
    });
    var closeBtn = drawer.querySelector('[data-lw-drawer-close]');
    if (closeBtn) closeBtn.focus();
  }

  function closeDrawer() {
    if (!drawer || drawer.hidden) return;
    drawer.classList.remove('is-open');
    getScrim().classList.remove('is-open');
    if (drawerToggle) drawerToggle.setAttribute('aria-expanded', 'false');
    window.setTimeout(function () {
      if (!drawer.classList.contains('is-open')) drawer.hidden = true;
      unlockIfIdle();
    }, 320);
    if (lastFocused && typeof lastFocused.focus === 'function') lastFocused.focus();
  }

  if (drawer && drawerToggle) {
    $(drawerToggle).off('click');
    $(drawerToggle).on('click', function (e) {
      e.preventDefault();
      if (drawer.hidden) openDrawer();
      else closeDrawer();
    });

    $(document).on('click', '[data-lw-drawer-close], [data-lw-scrim]', function () {
      closeDrawer();
      setFiltersClosed();
    });

    $(document).on('click', '[data-lw-mobile-menu] a', function () {
      closeDrawer();
    });
  }

  /* --------------------------------------------------------------- filters */

  function setFiltersClosed() {
    var filters = document.querySelector('[data-filters]');
    if (filters) filters.classList.remove('is-open');
  }

  /* -------------------------------------------------------- search overlay */

  var searchOverlay = document.querySelector('[data-lw-search-overlay]');

  function openSearch() {
    if (!searchOverlay) return;
    searchOverlay.classList.add('is-open');
    searchOverlay.removeAttribute('aria-hidden');
    lockScroll(true);
    var input = searchOverlay.querySelector('input[type="search"]');
    if (input) window.setTimeout(function () { input.focus(); }, 60);
  }

  function closeSearch() {
    if (!searchOverlay) return;
    searchOverlay.classList.remove('is-open');
    searchOverlay.setAttribute('aria-hidden', 'true');
    unlockIfIdle();
  }

  $(document).on('click', '[data-lw-search-open]', function (e) {
    e.preventDefault();
    openSearch();
  });

  $(document).on('click', '[data-lw-search-close]', function (e) {
    e.preventDefault();
    closeSearch();
  });

  /* ------------------------------------------------------------- trust bar */

  function openTrustModal(id) {
    if (window.innerWidth >= 768) return;
    var modal = document.getElementById(id);
    if (!modal) return;
    modal.classList.add('is-open');
    modal.setAttribute('aria-hidden', 'false');
    lockScroll(true);
  }

  function closeTrustModals() {
    Array.prototype.slice.call(document.querySelectorAll('[data-trust-modal].is-open'))
      .forEach(function (modal) {
        modal.classList.remove('is-open');
        modal.setAttribute('aria-hidden', 'true');
      });
    unlockIfIdle();
  }

  $(document).on('click', '[data-trust-open]', function (e) {
    e.preventDefault();
    openTrustModal(this.getAttribute('data-trust-open'));
  });

  $(document).on('click', '[data-trust-close]', function (e) {
    e.preventDefault();
    closeTrustModals();
  });

  $(document).on('click', '[data-trust-modal]', function (e) {
    if (e.target === this) closeTrustModals();
  });

  /* ------------------------------------------------------------- accordions */

  $(document).on('click', '.lw-accordion-trigger, .lw-drawer-acc-trigger', function (e) {
    e.preventDefault();
    var expanded = this.getAttribute('aria-expanded') === 'true';
    this.setAttribute('aria-expanded', expanded ? 'false' : 'true');
  });

  /* -------------------------------------------------------- password reveal */

  $(document).on('click', '[data-lw-password-toggle]', function (e) {
    e.preventDefault();
    var input = $(this).closest('.lw-password-wrap').find('input')[0];
    if (!input) return;
    var show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    $(this).find('i').toggleClass('fa-eye fa-eye-slash');
    this.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
  });

  /* --------------------------------------------------------------- marquee */

  function initMarquee(root) {
    var track = root.querySelector('[data-lw-marquee-track]');
    if (!track || track.children.length === 0) return;

    var reduced = window.matchMedia('(prefers-reduced-motion: reduce)');
    if (reduced.matches) return;

    var slow = parseFloat(root.getAttribute('data-marquee-slow')) || 14;
    var fast = parseFloat(root.getAttribute('data-marquee-fast')) || 65;
    var period = (parseFloat(root.getAttribute('data-marquee-period')) || 11) * 1000;

    var originals = Array.prototype.slice.call(track.children);
    var setWidth = 0;
    var offset = 0;
    var paused = false;
    var userPaused = false;
    var lastTime = 0;
    var elapsed = 0;

    function measure() {
      setWidth = 0;
      originals.forEach(function (el) {
        setWidth += el.getBoundingClientRect().width;
      });
      var styles = window.getComputedStyle(track);
      var gap = parseFloat(styles.columnGap || styles.gap) || 0;
      setWidth += gap * originals.length;
    }

    function fill() {
      Array.prototype.slice.call(track.querySelectorAll('[data-marquee-clone]'))
        .forEach(function (el) { el.remove(); });

      measure();
      if (setWidth <= 0) return;

      var viewport = root.querySelector('.lw-marquee-viewport') || root;
      var needed = viewport.getBoundingClientRect().width + setWidth;
      var total = setWidth;
      while (total < needed + setWidth) {
        originals.forEach(function (el) {
          var clone = el.cloneNode(true);
          clone.setAttribute('data-marquee-clone', '');
          clone.setAttribute('aria-hidden', 'true');
          Array.prototype.slice.call(clone.querySelectorAll('a, button, input, select, textarea'))
            .forEach(function (node) { node.setAttribute('tabindex', '-1'); });
          track.appendChild(clone);
        });
        total += setWidth;
      }
    }

    function speedAt(ms) {
      var phase = (ms % period) / period;
      var wave = 0.5 - 0.5 * Math.cos(phase * Math.PI * 2);
      return slow + (fast - slow) * wave;
    }

    function frame(now) {
      if (!lastTime) lastTime = now;
      var dt = Math.min(now - lastTime, 50) / 1000;
      lastTime = now;

      if (!paused && !userPaused && setWidth > 0) {
        elapsed += dt * 1000;
        offset += speedAt(elapsed) * dt;
        if (offset >= setWidth) offset -= setWidth;
        track.style.transform = 'translate3d(' + (-offset) + 'px,0,0)';
      }

      window.requestAnimationFrame(frame);
    }

    function setPaused(value) { paused = value; }

    // Keep scrolling while the pointer is over the strip; only the pause
    // button and a hidden tab should stop motion.
    document.addEventListener('visibilitychange', function () {
      lastTime = 0;
      setPaused(document.hidden);
    });

    var pauseBtn = root.querySelector('[data-lw-marquee-pause]');
    if (pauseBtn) {
      pauseBtn.addEventListener('click', function () {
        userPaused = !userPaused;
        pauseBtn.setAttribute('aria-pressed', userPaused ? 'true' : 'false');
        pauseBtn.setAttribute('aria-label', userPaused ? 'Resume carousel' : 'Pause carousel');
        $(pauseBtn).find('i').toggleClass('fa-pause fa-play');
      });
    }

    function nudge(direction) {
      if (setWidth <= 0) return;
      var step = Math.min(Math.max(window.innerWidth * 0.55, 220), 520);
      offset += direction * step;
      while (offset < 0) offset += setWidth;
      while (offset >= setWidth) offset -= setWidth;
      track.style.transform = 'translate3d(' + (-offset) + 'px,0,0)';
      userPaused = true;
      if (pauseBtn) {
        pauseBtn.setAttribute('aria-pressed', 'true');
        pauseBtn.setAttribute('aria-label', 'Resume carousel');
        $(pauseBtn).find('i').removeClass('fa-pause').addClass('fa-play');
      }
      window.clearTimeout(root._lwMarqueeResume);
      root._lwMarqueeResume = window.setTimeout(function () {
        userPaused = false;
        if (pauseBtn) {
          pauseBtn.setAttribute('aria-pressed', 'false');
          pauseBtn.setAttribute('aria-label', 'Pause carousel');
          $(pauseBtn).find('i').removeClass('fa-play').addClass('fa-pause');
        }
      }, 4500);
    }

    var prevBtn = root.querySelector('[data-lw-marquee-prev]');
    var nextBtn = root.querySelector('[data-lw-marquee-next]');
    if (prevBtn) prevBtn.addEventListener('click', function () { nudge(-1); });
    if (nextBtn) nextBtn.addEventListener('click', function () { nudge(1); });

    var resizeTimer = null;
    window.addEventListener('resize', function () {
      window.clearTimeout(resizeTimer);
      resizeTimer = window.setTimeout(function () {
        offset = 0;
        fill();
      }, 180);
    });

    fill();
    window.requestAnimationFrame(frame);

    Array.prototype.slice.call(track.querySelectorAll('img')).forEach(function (img) {
      if (img.complete) return;
      img.addEventListener('load', function () {
        offset = 0;
        fill();
      }, { once: true });
    });
  }

  /* ---------------------------------------------------- cinema autoplay */

  function playCinemaVideo(video) {
    if (!video) return;
    video.muted = true;
    video.defaultMuted = true;
    video.setAttribute('muted', '');
    video.playsInline = true;
    video.setAttribute('playsinline', '');
    video.setAttribute('webkit-playsinline', '');
    var attempt = function () {
      var result = video.play();
      if (result && typeof result.catch === 'function') {
        result.catch(function () { /* autoplay policy — retry on gesture */ });
      }
    };
    if (video.readyState >= 2) attempt();
    else {
      video.addEventListener('loadeddata', attempt, { once: true });
      video.addEventListener('canplay', attempt, { once: true });
    }
  }

  function kickCinemaVideos() {
    Array.prototype.slice.call(document.querySelectorAll('[data-lw-cinema-video]'))
      .forEach(playCinemaVideo);
  }

  kickCinemaVideos();
  document.addEventListener('visibilitychange', function () {
    if (!document.hidden) kickCinemaVideos();
  });
  window.addEventListener('pageshow', kickCinemaVideos);
  // First gesture unlocks autoplay on strict browsers / low-power mode
  ['touchstart', 'click', 'scroll'].forEach(function (evt) {
    document.addEventListener(evt, kickCinemaVideos, { once: true, passive: true });
  });

  /* ---------------------------------------------- draggable float actions */

  function initDraggableFab(root) {
    if (!root) return;

    var storageKey = 'lw-float-pos-v1';
    var dragging = false;
    var moved = false;
    var startX = 0;
    var startY = 0;
    var originLeft = 0;
    var originTop = 0;
    var activePointer = null;

    function clamp(value, min, max) {
      return Math.min(Math.max(value, min), max);
    }

    function bounds() {
      var pad = 8;
      var w = root.offsetWidth || 56;
      var h = root.offsetHeight || 56;
      var maxX = Math.max(pad, window.innerWidth - w - pad);
      var maxY = Math.max(pad, window.innerHeight - h - pad);
      return { minX: pad, minY: pad, maxX: maxX, maxY: maxY };
    }

    function applyPosition(x, y) {
      var b = bounds();
      var left = clamp(x, b.minX, b.maxX);
      var top = clamp(y, b.minY, b.maxY);
      root.classList.add('is-placed');
      root.style.left = left + 'px';
      root.style.top = top + 'px';
      root.style.right = 'auto';
      root.style.bottom = 'auto';
      return { x: left, y: top };
    }

    function restore() {
      try {
        var raw = window.localStorage.getItem(storageKey);
        if (!raw) return;
        var pos = JSON.parse(raw);
        if (typeof pos.x === 'number' && typeof pos.y === 'number') {
          applyPosition(pos.x, pos.y);
        }
      } catch (err) { /* ignore */ }
    }

    function save() {
      try {
        var left = parseFloat(root.style.left);
        var top = parseFloat(root.style.top);
        if (!isNaN(left) && !isNaN(top)) {
          window.localStorage.setItem(storageKey, JSON.stringify({ x: left, y: top }));
        }
      } catch (err) { /* ignore */ }
    }

    function onPointerMove(e) {
      if (!dragging || e.pointerId !== activePointer) return;
      var dx = e.clientX - startX;
      var dy = e.clientY - startY;
      if (Math.abs(dx) > 5 || Math.abs(dy) > 5) moved = true;
      applyPosition(originLeft + dx, originTop + dy);
    }

    function onPointerUp(e) {
      if (!dragging || e.pointerId !== activePointer) return;
      dragging = false;
      activePointer = null;
      root.classList.remove('is-dragging');
      try { root.releasePointerCapture(e.pointerId); } catch (err) { /* ignore */ }
      window.removeEventListener('pointermove', onPointerMove);
      window.removeEventListener('pointerup', onPointerUp);
      window.removeEventListener('pointercancel', onPointerUp);
      if (moved) {
        save();
        var blockClick = function (ev) {
          ev.preventDefault();
          ev.stopPropagation();
        };
        root.addEventListener('click', blockClick, true);
        window.setTimeout(function () {
          root.removeEventListener('click', blockClick, true);
        }, 0);
      }
    }

    root.addEventListener('pointerdown', function (e) {
      if (e.button !== 0 && e.pointerType === 'mouse') return;
      var rect = root.getBoundingClientRect();
      dragging = true;
      moved = false;
      activePointer = e.pointerId;
      startX = e.clientX;
      startY = e.clientY;
      originLeft = rect.left;
      originTop = rect.top;
      root.classList.add('is-dragging');
      applyPosition(originLeft, originTop);
      try { root.setPointerCapture(e.pointerId); } catch (err) { /* ignore */ }
      window.addEventListener('pointermove', onPointerMove);
      window.addEventListener('pointerup', onPointerUp);
      window.addEventListener('pointercancel', onPointerUp);
    });

    window.addEventListener('resize', function () {
      if (!root.classList.contains('is-placed')) return;
      var left = parseFloat(root.style.left) || 0;
      var top = parseFloat(root.style.top) || 0;
      applyPosition(left, top);
      save();
    });

    restore();
  }

  initDraggableFab(document.querySelector('[data-lw-draggable-fab]'));

  /* -------------------------------------------------------------- dismissal */

  $(document).on('keydown', function (e) {
    if (e.key !== 'Escape') return;
    closeDrawer();
    closeSearch();
    closeTrustModals();
    if (typeof window.lwCloseQuickView === 'function') window.lwCloseQuickView();
  });

  Array.prototype.slice.call(document.querySelectorAll('[data-lw-marquee]'))
    .forEach(initMarquee);

})(jQuery);
