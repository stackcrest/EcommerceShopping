(function ($) {
  'use strict';

  var $steps = $('.lw-checkout-panel');
  var $nav = $('.lw-step');
  if (!$steps.length) return;

  var saved = window.lwSavedAddresses || [];

  function go(step) {
    if (step > 1 && !validateAddressStep()) return;
    if (step === 4) updateReview();
    $steps.attr('hidden', true);
    $steps.filter('[data-step="' + step + '"]').removeAttr('hidden');
    $nav.removeClass('is-active is-done');
    $nav.each(function () {
      var s = Number($(this).data('step-nav'));
      if (s === step) $(this).addClass('is-active');
      if (s < step) $(this).addClass('is-done');
    });
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  function fieldVal(sel) {
    return String($(sel).val() || '').trim();
  }

  function validateAddressStep() {
    var required = [
      '[name="ShippingAddress.FullName"]',
      '[name="ShippingAddress.Phone"]',
      '[data-address-line1]',
      '[data-address-city]',
      '[data-address-state]',
      '[data-address-postal]',
      '[data-address-country]'
    ];
    for (var i = 0; i < required.length; i++) {
      var $el = $(required[i]);
      if (!$el.length || !String($el.val() || '').trim()) {
        if (window.lwToast) window.lwToast('Please complete your shipping address.', true);
        $el.trigger('focus');
        return false;
      }
    }
    return true;
  }

  function updateReview() {
    $('[data-review-name]').text(fieldVal('[name="ShippingAddress.FullName"]'));
    $('[data-review-phone]').text(fieldVal('[name="ShippingAddress.Phone"]'));
    var parts = [
      fieldVal('[data-address-line1]'),
      fieldVal('[data-address-line2]'),
      [fieldVal('[data-address-city]'), fieldVal('[data-address-state]'), fieldVal('[data-address-postal]')].filter(Boolean).join(', '),
      fieldVal('[data-address-country]')
    ].filter(Boolean);
    $('[data-review-address]').text(parts.join(' · '));
  }

  function selectSaved(id) {
    var addr = saved.find(function (a) { return String(a.Id) === String(id); });
    if (!addr) return;
    $('.lw-address-card').removeClass('is-selected');
    $('.lw-address-card[data-address-id="' + id + '"]').addClass('is-selected');
    if (window.lwAddressLocation) {
      window.lwAddressLocation.fillAddress($('[data-checkout-form]'), {
        fullName: addr.FullName,
        phone: addr.Phone,
        addressLine1: addr.AddressLine1,
        addressLine2: addr.AddressLine2,
        city: addr.City,
        state: addr.State,
        postalCode: addr.PostalCode,
        country: addr.Country,
        latitude: addr.Latitude,
        longitude: addr.Longitude
      });
    }
  }

  $(document).on('click', '[data-checkout-next]', function () {
    var next = Number($(this).data('checkout-next'));
    go(next);
  });

  $(document).on('click', '[data-checkout-prev]', function () {
    var prev = Number($(this).data('checkout-prev'));
    go(prev);
  });

  $(document).on('click', '[data-use-saved-address]', function () {
    selectSaved($(this).data('address-id'));
  });

  // Prefer default saved address on load
  var preferred = saved.find(function (a) { return a.IsDefault; }) || saved[0];
  if (preferred && !fieldVal('[data-address-line1]')) {
    selectSaved(preferred.Id);
  }

  go(1);
})(jQuery);
