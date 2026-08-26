(function ($) {
  'use strict';

  // Touch devices: keep product actions visible
  if ('ontouchstart' in window || navigator.maxTouchPoints > 0) {
    document.body.classList.add('lw-touch');
  }

  function toast(message, isError) {
    if (!message) return;
    var host = document.getElementById('lwToastHost');
    if (!host) return;
    var el = document.createElement('div');
    el.className = 'lw-toast' + (isError ? ' is-error' : '');
    el.textContent = message;
    host.appendChild(el);
    setTimeout(function () {
      el.style.opacity = '0';
      el.style.transition = 'opacity .3s';
      setTimeout(function () { el.remove(); }, 320);
    }, 3200);
  }

  window.lwToast = toast;

  // Account dropdown
  $(document).on('click', '[data-account-toggle]', function (e) {
    e.preventDefault();
    e.stopPropagation();
    var $panel = $(this).closest('.lw-account-dropdown').find('[data-account-panel]');
    var open = $panel.prop('hidden');
    $('[data-account-panel]').prop('hidden', true);
    $('[data-account-toggle]').attr('aria-expanded', 'false');
    $panel.prop('hidden', !open);
    $(this).attr('aria-expanded', open ? 'true' : 'false');
  });
  $(document).on('click', function () {
    $('[data-account-panel]').prop('hidden', true);
    $('[data-account-toggle]').attr('aria-expanded', 'false');
  });
  $(document).on('click', '.lw-account-panel', function (e) {
    e.stopPropagation();
  });

  // Theme toggle
  var root = document.documentElement;
  var savedTheme = localStorage.getItem('lw-theme');
  if (savedTheme) root.setAttribute('data-theme', savedTheme);
  if (savedTheme === 'dark') {
    $('[data-theme-toggle] i').removeClass('fa-moon').addClass('fa-sun');
  }

  $('[data-theme-toggle]').on('click', function () {
    var next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
    root.setAttribute('data-theme', next);
    localStorage.setItem('lw-theme', next);
    $(this).find('i').toggleClass('fa-moon fa-sun');
  });

  // Sticky header
  var header = document.getElementById('lwHeader');
  function onScroll() {
    if (!header) return;
    header.classList.toggle('is-scrolled', window.scrollY > 12);
  }
  window.addEventListener('scroll', onScroll, { passive: true });
  onScroll();

  // Mobile menu
  $('[data-lw-menu-toggle]').on('click', function () {
    var menu = document.querySelector('[data-lw-mobile-menu]');
    if (!menu) return;
    var open = menu.hidden;
    menu.hidden = !open;
    this.setAttribute('aria-expanded', open ? 'true' : 'false');
    document.body.classList.toggle('lw-nav-open', open);
  });

  $(document).on('click', '[data-lw-mobile-menu] a', function () {
    var menu = document.querySelector('[data-lw-mobile-menu]');
    if (menu) menu.hidden = true;
    document.body.classList.remove('lw-nav-open');
    $('[data-lw-menu-toggle]').attr('aria-expanded', 'false');
  });

  // Filter drawer
  function setFiltersOpen(open) {
    var filters = document.querySelector('[data-filters]');
    var backdrop = document.querySelector('[data-filter-backdrop]');
    if (!filters) return;
    filters.classList.toggle('is-open', open);
    if (backdrop) {
      backdrop.classList.toggle('is-open', open);
      backdrop.hidden = !open;
    }
    document.body.style.overflow = open ? 'hidden' : '';
  }

  $('[data-filter-open]').on('click', function () { setFiltersOpen(true); });
  $('[data-filter-close], [data-filter-backdrop]').on('click', function () { setFiltersOpen(false); });
  $(document).on('keydown', function (e) {
    if (e.key === 'Escape') setFiltersOpen(false);
  });

  // Sort sync + auto submit
  $('[data-sort-control]').on('change', function () {
    var val = $(this).val();
    $('#filterSortValue').val(val);
    var form = document.getElementById('shopFilterForm');
    if (form) form.submit();
  });

  // Reveal on scroll
  var reveals = document.querySelectorAll('.lw-reveal');
  if ('IntersectionObserver' in window && reveals.length) {
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          io.unobserve(entry.target);
        }
      });
    }, { threshold: 0.12 });
    reveals.forEach(function (el) { io.observe(el); });
  } else {
    reveals.forEach(function (el) { el.classList.add('is-visible'); });
  }

  // Quantity steppers (generic forms, not Zepto ATC)
  $(document).on('click', '[data-qty-dec]', function () {
    var $wrap = $(this).closest('[data-qty], .lw-qty');
    if ($wrap.closest('[data-atc]').length) return;
    var $input = $wrap.find('input[type="number"]');
    var min = parseInt($input.attr('min') || '1', 10);
    var val = parseInt($input.val() || '1', 10) - 1;
    $input.val(Math.max(min, val)).trigger('change');
  });

  $(document).on('click', '[data-qty-inc]', function () {
    var $wrap = $(this).closest('[data-qty], .lw-qty');
    if ($wrap.closest('[data-atc]').length) return;
    var $input = $wrap.find('input[type="number"]');
    var max = parseInt($input.attr('max') || '99', 10);
    var val = parseInt($input.val() || '1', 10) + 1;
    $input.val(Math.min(max, val)).trigger('change');
  });

  // —— Blinkit / Zepto style ADD + qty stepper ——
  var cartState = {
    canShop: window.lwCanShop !== false,
    items: {}, // key -> { id, productId, productVariantId, quantity, lineTotal, unitPrice }
    busy: false
  };
  var cartPending = 0;

  function cartKey(productId, variantId) {
    return String(productId) + '::' + (variantId || '');
  }

  function findCartEntryById(cartItemId) {
    if (!cartItemId) return null;
    var entry = null;
    Object.keys(cartState.items).some(function (k) {
      if (String(cartState.items[k].id) === String(cartItemId)) {
        entry = cartState.items[k];
        return true;
      }
      return false;
    });
    return entry;
  }

  function money(n) {
    return '₹' + Number(n || 0).toLocaleString('en-IN', { maximumFractionDigits: 0 });
  }

  function tokenFrom($el) {
    return $el.find('input[name="__RequestVerificationToken"]').val()
      || $('input[name="__RequestVerificationToken"]').first().val()
      || '';
  }

  function updateBadge(count) {
    var $badge = $('[data-cart-count]');
    if (!$badge.length) return;
    $badge.text(count).prop('hidden', count <= 0).toggleClass('is-empty', count <= 0);
  }

  function applyCartPayload(res) {
    if (!res) return;
    if (res.canShop === false) cartState.canShop = false;

    // Failed mutations return no cart snapshot — resync instead of wiping UI state.
    if (res.success === false) {
      loadCartSummary();
      return;
    }

    updateBadge(res.itemCount || 0);

    cartState.items = {};
    (res.items || []).forEach(function (item) {
      cartState.items[cartKey(item.productId, item.productVariantId)] = item;
    });

    hydrateAtcWidgets();
    syncCartPage(res);
  }

  function hydrateAtcWidgets() {
    $('[data-atc]').each(function () {
      var $root = $(this);
      if (!cartState.canShop) {
        $root.hide();
        return;
      }
      $root.show();
      var productId = $root.data('product-id');
      var variantId = resolveVariantId($root);
      var cartItemId = $root.data('cart-item-id');
      var entry = null;

      if (cartItemId) {
        entry = findCartEntryById(cartItemId);
      }
      if (!entry && productId) {
        entry = cartState.items[cartKey(productId, variantId)] || null;
      }

      var qty = entry ? entry.quantity : 0;
      if (entry) {
        $root.attr('data-cart-item-id', entry.id);
      } else {
        $root.removeAttr('data-cart-item-id');
      }

      $root.removeClass('is-busy').find('button').prop('disabled', false);
      $root.find('[data-atc-qty]').text(qty);
      var $add = $root.find('[data-atc-add]');
      var $stepper = $root.find('[data-atc-stepper]');
      if ($add.length) {
        if (qty > 0) {
          $add.attr('hidden', true);
          $stepper.prop('hidden', false);
        } else {
          $add.attr('hidden', false);
          $stepper.prop('hidden', true);
        }
      } else if ($stepper.length) {
        $stepper.prop('hidden', qty <= 0);
      }
    });
  }

  function resolveVariantId($root) {
    var selector = $root.data('variant-input');
    if (selector) {
      var val = $(selector).val();
      return val || null;
    }
    var embedded = $root.find('input[name="ProductVariantId"]').val();
    return embedded || null;
  }

  function syncCartPage(res) {
    if (!$('[data-cart-summary]').length) return;

    if (!res.success && !(res.items && res.items.length)) return;

    $('[data-sum-subtotal]').text(money(res.subTotal));
    $('[data-sum-discount]').text('−' + money(res.discount).replace('₹', '₹'));
    $('[data-sum-tax]').text(money(res.tax));
    $('[data-sum-shipping]').text(!res.shipping ? 'Complimentary' : money(res.shipping));
    $('[data-sum-total]').text(money(res.total));

    var byId = {};
    (res.items || []).forEach(function (i) { byId[String(i.id)] = i; });

    $('[data-cart-line]').each(function () {
      var $line = $(this);
      var id = String($line.data('cart-item-id'));
      var item = byId[id];
      if (!item) {
        $line.remove();
        return;
      }
      $line.find('[data-atc-qty]').text(item.quantity);
      $line.find('[data-line-total]').text(money(item.lineTotal));
    });

    if (!(res.items || []).length) {
      location.reload();
    }
  }

  function postCart(url, data) {
    return $.ajax({
      url: url,
      method: 'POST',
      data: data,
      headers: { 'X-Requested-With': 'XMLHttpRequest' }
    });
  }

  function setBusy($root, busy) {
    if (busy) {
      cartPending += 1;
      cartState.busy = true;
      if ($root && $root.length) {
        $root.addClass('is-busy');
        $root.find('button').prop('disabled', true);
      }
      return;
    }

    cartPending = Math.max(0, cartPending - 1);
    if ($root && $root.length) {
      $root.removeClass('is-busy');
      $root.find('button').prop('disabled', false);
    }
    if (cartPending === 0) {
      cartState.busy = false;
      $('[data-atc].is-busy').removeClass('is-busy').find('button').prop('disabled', false);
    }
  }

  function addOne($root) {
    if (!cartState.canShop) {
      toast('Staff accounts cannot add items to the bag.', true);
      return;
    }
    var productId = $root.data('product-id');
    var variantId = resolveVariantId($root);
    var token = tokenFrom($root);
    setBusy($root, true);
    postCart('/Cart/Add', {
      __RequestVerificationToken: token,
      ProductId: productId,
      ProductVariantId: variantId || '',
      Quantity: 1
    }).done(function (res) {
      if (!res.success) toast(res.message || 'Unable to add.', true);
      applyCartPayload(res);
    }).fail(function () {
      toast('Something went wrong.', true);
      loadCartSummary();
    }).always(function () {
      setBusy($root, false);
    });
  }

  function setQuantity($root, nextQty) {
    if (!cartState.canShop) {
      toast('Staff accounts cannot update the bag.', true);
      return;
    }
    var cartItemId = $root.data('cart-item-id');
    var productId = $root.data('product-id');
    var variantId = resolveVariantId($root);
    var max = parseInt($root.data('max') || '20', 10);
    nextQty = Math.max(0, Math.min(max, nextQty));
    var token = tokenFrom($root);

    if (cartItemId && !findCartEntryById(cartItemId)) {
      $root.removeAttr('data-cart-item-id');
      cartItemId = null;
    }

    // No line yet → add
    if (!cartItemId) {
      if (nextQty <= 0) return;
      addOne($root);
      return;
    }

    setBusy($root, true);
    var req = nextQty <= 0
      ? postCart('/Cart/Remove', { __RequestVerificationToken: token, cartItemId: cartItemId })
      : postCart('/Cart/Update', {
          __RequestVerificationToken: token,
          CartItemId: cartItemId,
          Quantity: nextQty
        });

    req.done(function (res) {
      if (!res.success) toast(res.message || 'Unable to update.', true);
      applyCartPayload(res);
    }).fail(function () {
      toast('Something went wrong.', true);
      loadCartSummary();
    }).always(function () {
      setBusy($root, false);
    });
  }

  function currentQty($root) {
    return parseInt($root.find('[data-atc-qty]').text() || '0', 10) || 0;
  }

  $(document).on('click', '[data-atc-add]', function (e) {
    e.preventDefault();
    e.stopPropagation();
    if (cartState.busy) return;
    addOne($(this).closest('[data-atc]'));
  });

  $(document).on('click', '[data-atc-inc]', function (e) {
    e.preventDefault();
    e.stopPropagation();
    if (cartState.busy) return;
    var $root = $(this).closest('[data-atc]');
    setQuantity($root, currentQty($root) + 1);
  });

  $(document).on('click', '[data-atc-dec]', function (e) {
    e.preventDefault();
    e.stopPropagation();
    if (cartState.busy) return;
    var $root = $(this).closest('[data-atc]');
    setQuantity($root, currentQty($root) - 1);
  });

  $(document).on('click', '[data-cart-remove]', function (e) {
    e.preventDefault();
    if (cartState.busy) return;
    var id = $(this).data('cart-item-id');
    var $line = $(this).closest('[data-cart-line]');
    var $atc = $line.find('[data-atc]');
    var $busyRoot = $atc.length ? $atc : $line;
    var token = tokenFrom($busyRoot);
    setBusy($busyRoot, true);
    postCart('/Cart/Remove', { __RequestVerificationToken: token, cartItemId: id })
      .done(function (res) {
        if (!res.success) toast(res.message || 'Unable to remove.', true);
        applyCartPayload(res);
      })
      .fail(function () {
        toast('Something went wrong.', true);
        loadCartSummary();
      })
      .always(function () { setBusy($busyRoot, false); });
  });

  // When PDP variant changes, re-hydrate qty for that variant
  $(document).on('change', '#variantId', function () {
    hydrateAtcWidgets();
  });

  // Load cart summary so cards show existing qty
  function loadCartSummary() {
    $.getJSON('/Cart/Summary')
      .done(function (res) { applyCartPayload(res); })
      .fail(function () { /* ignore */ });
  }

  if (cartState.canShop) loadCartSummary();
  else $('[data-atc]').hide();

  // Legacy form ATC (fallback)
  $(document).on('submit', '[data-add-to-cart]', function (e) {
    e.preventDefault();
    if (!cartState.canShop) {
      toast('Staff accounts cannot add items to the bag.', true);
      return;
    }
    var $form = $(this);
    var $btn = $form.find('button[type="submit"]').first();
    $btn.prop('disabled', true);
    $.ajax({
      url: $form.attr('action'),
      method: 'POST',
      data: $form.serialize(),
      headers: { 'X-Requested-With': 'XMLHttpRequest' }
    }).done(function (res) {
      toast(res.message || (res.success ? 'Added to bag.' : 'Unable to add.'), !res.success);
      applyCartPayload(res);
    }).fail(function () {
      toast('Something went wrong.', true);
      loadCartSummary();
    }).always(function () {
      $btn.prop('disabled', false);
    });
  });

  // PDP tabs
  $(document).on('click', '.lw-tab', function () {
    var tab = $(this).data('tab');
    var $root = $(this).closest('.lw-pdp-info, .lw-page, section');
    $root.find('.lw-tab').removeClass('is-active');
    $(this).addClass('is-active');
    $root.find('[data-tab-panel]').prop('hidden', true);
    $root.find('[data-tab-panel="' + tab + '"]').prop('hidden', false);
  });

  // Payment / delivery option cards
  $(document).on('change', '.lw-pay-option input', function () {
    $(this).closest('.lw-pay-options').find('.lw-pay-option').removeClass('is-selected');
    $(this).closest('.lw-pay-option').addClass('is-selected');
  });

  $(document).on('click', '[data-quick-view]', function (e) {
    e.preventDefault();
    var slug = $(this).data('quick-view');
    var $modal = $('[data-lw-qv-modal]');
    if (!$modal.length) {
      toast('Unable to open quick view.', true);
      return;
    }
    $.get('/Shop/QuickView', { slug: slug }).done(function (html) {
      var $mount = $modal.find('[data-lw-qv-mount]');
      $mount.html(html);
      // jQuery html() does not execute scripts — hydrate variants from JSON text.
      hydrateQuickView($mount);
      $modal.prop('hidden', false);
      requestAnimationFrame(function () {
        $modal.addClass('is-open');
      });
      document.body.classList.add('lw-scroll-locked');
      hydrateAtcWidgets();
    }).fail(function () {
      toast('Unable to load quick view.', true);
    });
  });

  function closeQuickView() {
    var $modal = $('[data-lw-qv-modal]');
    if (!$modal.length || $modal.prop('hidden')) return;
    $modal.removeClass('is-open');
    window.setTimeout(function () {
      if (!$modal.hasClass('is-open')) {
        $modal.prop('hidden', true);
        $modal.find('[data-lw-qv-mount]').empty();
      }
      if (typeof window.lwUnlockIfIdle === 'function') window.lwUnlockIfIdle();
      else if (!$('[data-lw-search-overlay].is-open').length) {
        document.body.classList.remove('lw-scroll-locked');
      }
    }, 280);
  }

  $(document).on('click', '[data-lw-qv-close]', function (e) {
    e.preventDefault();
    closeQuickView();
  });

  function hydrateQuickView($root) {
    var raw = $root.find('script[data-qv-variants]').text();
    var variants = [];
    try { variants = raw ? JSON.parse(raw) : []; } catch (err) { variants = []; }

    function sync() {
      var size = $root.find('[data-qv-size].is-active').data('qv-size');
      var color = $root.find('[data-qv-color].is-active').data('qv-color');
      var match = variants.find(function (v) {
        return (!size || v.Size === size) && (!color || v.Color === color);
      });
      var $err = $root.find('[data-qv-error]');
      if (match) {
        $root.find('#qvVariantId').val(match.Id).trigger('change');
        $err.prop('hidden', true);
      } else if (size || color) {
        $err.prop('hidden', false);
      }
    }

    $root.find('[data-qv-size], [data-qv-color]').on('click', function () {
      var $btn = $(this);
      var group = $btn.is('[data-qv-size]') ? '[data-qv-size]' : '[data-qv-color]';
      $btn.closest('.lw-variant-row').find(group).removeClass('is-active');
      $btn.addClass('is-active');
      sync();
    });

    $root.find('[data-qv-size]').first().addClass('is-active');
    $root.find('[data-qv-color]').first().addClass('is-active');
    sync();
  }

  $(document).on('change', '#qvVariantId', function () {
    hydrateAtcWidgets();
  });

  $(document).on('click', '[data-pdp-sticky-add]', function (e) {
    e.preventDefault();
    var $add = $('.lw-pdp-info [data-atc-add]').filter(function () {
      return !this.hasAttribute('hidden');
    }).first();
    if ($add.length) {
      $add.trigger('click');
      return;
    }
    var $inc = $('.lw-pdp-info [data-atc-inc]').first();
    if ($inc.length && !$inc.closest('[data-atc-stepper]').prop('hidden')) {
      $inc.trigger('click');
      return;
    }
    toast('Choose options above to add to bag.', true);
  });

  window.lwCloseQuickView = closeQuickView;

  // Gallery zoom
  $(document).on('click', '.lw-gallery-main', function () {
    $(this).toggleClass('is-zoomed');
  });

  $(document).on('click', '[data-gallery-thumb]', function () {
    var src = $(this).data('gallery-thumb');
    $('.lw-gallery-main img').attr('src', src);
    $('[data-gallery-thumb]').removeClass('is-active');
    $(this).addClass('is-active');
    $('.lw-gallery-main').removeClass('is-zoomed');
  });

  // Coupon AJAX
  $(document).on('submit', '[data-apply-coupon]', function (e) {
    e.preventDefault();
    var $form = $(this);
    $.ajax({
      url: $form.attr('action'),
      method: 'POST',
      data: $form.serialize(),
      headers: { 'X-Requested-With': 'XMLHttpRequest' }
    }).done(function (res) {
      toast(res.message || 'Updated.', !res.success);
      if (res.success) location.reload();
    }).fail(function () {
      toast('Unable to apply coupon.', true);
    });
  });

})(jQuery);
