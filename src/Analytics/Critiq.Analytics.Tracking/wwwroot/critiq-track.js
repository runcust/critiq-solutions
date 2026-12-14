/*!
 * Critiq Solutions event tracking for Matomo.
 *
 * Mark anything clickable with data attributes and clicks are sent as Matomo events:
 *
 *   <a href="https://tickets.example.com" data-track-category="Tickets"
 *      data-track-action="Click" data-track-name="Header - Buy Tickets">Buy tickets</a>
 *
 *   <button data-track-category="Donations" data-track-action="Click"
 *           data-track-name="Donate $25" data-track-value="25">Donate $25</button>
 *
 * Or call it from your own code:  window.critiqTrack('Donations', 'Submit', 'Footer form', 50);
 *
 * Works with or without the <critiq-analytics /> tag helper, as long as the Matomo
 * snippet (which defines window._paq) is on the page.
 */
(function (window, document) {
  'use strict';

  function push(category, action, name, value) {
    if (!category || !action) { return; }
    var paq = window._paq = window._paq || [];
    var cmd = ['trackEvent', String(category), String(action)];
    if (name !== undefined && name !== null && name !== '') {
      cmd.push(String(name));
      var n = Number(value);
      if (value !== undefined && value !== null && value !== '' && isFinite(n)) {
        cmd.push(n);
      }
    }
    paq.push(cmd);
  }

  window.critiqTrack = push;

  document.addEventListener('click', function (e) {
    var el = e.target && e.target.closest ? e.target.closest('[data-track-category]') : null;
    if (!el) { return; }
    push(
      el.getAttribute('data-track-category'),
      el.getAttribute('data-track-action') || 'Click',
      el.getAttribute('data-track-name') || (el.textContent || '').trim().slice(0, 100),
      el.getAttribute('data-track-value')
    );
  }, true);
})(window, document);
