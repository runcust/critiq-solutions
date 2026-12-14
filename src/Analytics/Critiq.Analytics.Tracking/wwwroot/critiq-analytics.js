/*!
 * Critiq Solutions analytics loader for Matomo.
 *
 * One script tag, no inline JavaScript, so it works with a strict Content-Security-Policy:
 *
 *   <script src="/js/critiq-analytics.js" defer
 *           data-tracker-url="https://analytics.critiqsolutions.com/"
 *           data-site-id="1"></script>
 *
 * Optional attributes:
 *   data-cookies="true"      allow Matomo cookies (default: cookieless, no consent banner needed)
 *   data-dnt="false"         also track visitors who send Do Not Track (default: respect it)
 *   data-heartbeat="false"   don't measure time on the last page (default: on)
 *   data-domains="*.example.org,example.com"   extra domains treated as internal
 *
 * Click tracking: add data-track-* attributes to any link or button.
 *
 *   <a href="/tickets" data-track-category="Tickets" data-track-action="Click"
 *      data-track-name="Header">Tickets</a>
 *
 * From your own code (e.g. after a form posts successfully):
 *
 *   window.critiqTrack('Forms', 'Vendor application submitted', 'Vendors page');
 *
 * CSP: allow the Matomo host in script-src, connect-src and img-src.
 */
(function (window, document) {
  'use strict';

  var paq = window._paq = window._paq || [];

  function track(category, action, name, value) {
    if (!category || !action) { return; }
    var cmd = ['trackEvent', String(category), String(action)];
    if (name !== undefined && name !== null && name !== '') {
      cmd.push(String(name));
      var n = Number(value);
      if (value !== undefined && value !== null && value !== '' && isFinite(n)) { cmd.push(n); }
    }
    window._paq.push(cmd);
  }

  window.critiqTrack = track;

  document.addEventListener('click', function (e) {
    var el = e.target && e.target.closest ? e.target.closest('[data-track-category]') : null;
    if (!el) { return; }
    track(
      el.getAttribute('data-track-category'),
      el.getAttribute('data-track-action') || 'Click',
      el.getAttribute('data-track-name') || (el.textContent || '').trim().slice(0, 100),
      el.getAttribute('data-track-value')
    );
  }, true);

  // Configure and load Matomo from this script tag's data attributes.
  var me = document.currentScript;
  if (!me) { return; }
  var url = me.getAttribute('data-tracker-url');
  var siteId = me.getAttribute('data-site-id');
  if (!url || !siteId) { return; } // events-only mode: the page sets up Matomo itself
  if (url.charAt(url.length - 1) !== '/') { url += '/'; }

  if (me.getAttribute('data-cookies') !== 'true') { paq.push(['disableCookies']); }
  if (me.getAttribute('data-dnt') !== 'false') { paq.push(['setDoNotTrack', true]); }
  var domains = me.getAttribute('data-domains');
  if (domains) { paq.push(['setDomains', domains.split(',').map(function (d) { return d.trim(); })]); }
  paq.push(['trackPageView']);
  paq.push(['enableLinkTracking']);
  if (me.getAttribute('data-heartbeat') !== 'false') { paq.push(['enableHeartBeatTimer']); }
  paq.push(['setTrackerUrl', url + 'matomo.php']);
  paq.push(['setSiteId', String(siteId)]);

  var g = document.createElement('script');
  g.async = true;
  g.src = url + 'matomo.js';
  (document.head || document.body).appendChild(g);
})(window, document);
