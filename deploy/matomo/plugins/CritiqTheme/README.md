# CritiqTheme (Matomo theme)

Applies Critiq Solutions colors and type to the Matomo admin UI, in light and dark mode.
Requires Matomo 6.

## Install

1. Upload this whole `CritiqTheme` folder to `plugins/CritiqTheme` in the Matomo install.
2. In Matomo, go to **Administration → Plugins → Manage Themes** and activate **CritiqTheme**.
3. Go to **Administration → System → General settings → Branding**, turn on custom logo,
   and upload `images/critiq-logo.svg` (logo) and `images/critiq-mark.svg` (favicon).
   Matomo themes can't set the logo themselves, so this step is manual.

## Change the colors

Edit `CritiqTheme.php` (keep it in step with `/branding/tokens.css`), bump `version`
in `plugin.json`, re-upload, then clear Matomo's caches under
**Administration → System → Diagnostic** or by deleting `tmp/cache`.
