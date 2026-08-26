(function (window, $) {
  'use strict';

  function setStatus($root, message, isError) {
    var $status = $root.find('[data-location-status]');
    if (!$status.length) return;
    $status.text(message || '').toggleClass('is-error', !!isError);
  }

  function fillAddress($root, data) {
    if (!data) return;
    $root.find('[data-address-line1]').val(data.addressLine1 || data.AddressLine1 || '');
    $root.find('[data-address-line2]').val(data.addressLine2 || data.AddressLine2 || '');
    $root.find('[data-address-city]').val(data.city || data.City || '');
    $root.find('[data-address-state]').val(data.state || data.State || '');
    $root.find('[data-address-postal]').val(data.postalCode || data.PostalCode || '');
    $root.find('[data-address-country]').val(data.country || data.Country || 'India');
    if (data.latitude != null || data.Latitude != null) {
      $root.find('[data-address-lat]').val(data.latitude != null ? data.latitude : data.Latitude);
    }
    if (data.longitude != null || data.Longitude != null) {
      $root.find('[data-address-lng]').val(data.longitude != null ? data.longitude : data.Longitude);
    }
    if (data.fullName || data.FullName) {
      $root.find('[data-address-fullname]').val(data.fullName || data.FullName);
    }
    if (data.phone || data.Phone) {
      $root.find('[data-address-phone]').val(data.phone || data.Phone);
    }
  }

  function useCurrentLocation($root) {
    if (!navigator.geolocation) {
      setStatus($root, 'Location is not supported in this browser.', true);
      return;
    }

    setStatus($root, 'Detecting your location…');
    $root.find('[data-use-location]').prop('disabled', true);

    navigator.geolocation.getCurrentPosition(function (pos) {
      var lat = pos.coords.latitude;
      var lng = pos.coords.longitude;
      $.getJSON('/Location/ReverseGeocode', { lat: lat, lng: lng })
        .done(function (res) {
          if (!res || !res.success) {
            setStatus($root, (res && res.message) || 'Could not resolve address.', true);
            return;
          }
          fillAddress($root, res);
          setStatus($root, 'Address filled from your current location. Adjust if needed.');
          $(document).trigger('lw:address-filled');
        })
        .fail(function () {
          setStatus($root, 'Location lookup failed. Please enter the address manually.', true);
        })
        .always(function () {
          $root.find('[data-use-location]').prop('disabled', false);
        });
    }, function (err) {
      var msg = 'Unable to access location.';
      if (err && err.code === 1) msg = 'Location permission denied. Enable location and try again.';
      if (err && err.code === 3) msg = 'Location request timed out. Try again.';
      setStatus($root, msg, true);
      $root.find('[data-use-location]').prop('disabled', false);
    }, {
      enableHighAccuracy: true,
      timeout: 15000,
      maximumAge: 60000
    });
  }

  $(document).on('click', '[data-use-location]', function (e) {
    e.preventDefault();
    var $root = $(this).closest('[data-address-root], form, .lw-checkout-panel, section');
    useCurrentLocation($root);
  });

  window.lwAddressLocation = {
    fillAddress: fillAddress,
    useCurrentLocation: useCurrentLocation
  };
})(window, jQuery);
