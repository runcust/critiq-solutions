# Critiq Solutions brand (v1)

Shared brand assets for every Critiq Solutions app. Created December 2026, and meant to be
replaced or refined if an official identity is commissioned later (swap the files and the copies listed below).

## Logo

![Critiq logo](critiq-logo.svg)

![Brand sheet](brand-sheet.png)

**Idea:** the mark is an open **C** that doubles as a **magnifying glass**: the ring is the lens and
the amber handle is the tail of the **q** in "critiq". It says *we look closely*, which is what
critique and analytics are. The amber dots on the two i's echo the handle in the wordmark.
The wordmark is drawn as strokes (no font needed), so it looks the same everywhere.

| File | Use |
| --- | --- |
| `critiq-logo.svg` | Mark + wordmark on light backgrounds (default) |
| `critiq-logo-reversed.svg` | Mark (without its tile) + white wordmark, for Critiq Navy or dark photos |
| `critiq-wordmark.svg` / `critiq-wordmark-reversed.svg` | Wordmark alone, where the mark is already shown |
| `critiq-mark.svg` | Square mark: favicons, app icons, avatars, anything under 120 px wide |

**Rules:** keep clear space around the logo equal to the height of the "c". Don't recolor,
stretch, outline or add effects. Minimum width: 100 px for the full logo, 16 px for the mark.

## Colors

| Name | Hex | Use |
| --- | --- | --- |
| Critiq Navy | `#0E1B33` | Primary: headers, navigation, headings, primary buttons |
| Navy 700 | `#1B2C4F` | Hover and selected states on navy |
| Insight Amber | `#F5A524` | Accent: highlights, focus rings, call-to-action buttons (with navy text) |
| Amber 600 | `#D98B0F` | Amber hover |
| Signal Blue | `#2E6BE6` | Links and the main data series in charts |
| Ink | `#1F2937` | Body text |
| Muted | `#6B7280` | Secondary text |
| Line | `#E5E7EB` | Borders and dividers |
| Canvas | `#F3F4F6` | Page background |
| Up / Down | `#12805C` / `#C0362C` | Positive and negative change |

Contrast: navy on white 17:1, amber on navy 8.4:1, Signal Blue on white 4.8:1 (all pass WCAG AA).
Amber on white is only 2:1, so never use amber for text on light backgrounds.

**Type:** system UI fonts (Segoe UI on Windows, San Francisco on Apple, Roboto on Android). No web font
to license or load.

## Files

| File | Use |
| --- | --- |
| `tokens.css` | CSS custom properties: colors, font, radius |
| `tokens.json` | The same tokens for non-CSS consumers (mobile apps, build scripts) |

## Where the brand is applied

| App | Location |
| --- | --- |
| Insights portal | `src/Analytics/Critiq.Analytics.Portal/wwwroot/css/insights.css`, `wwwroot/img/`, `wwwroot/favicon.svg` |
| Report emails | Color constants in `src/Analytics/Critiq.Analytics.Portal/Services/ReportEmailRenderer.cs` |
| Matomo admin UI | `deploy/matomo/plugins/CritiqTheme/CritiqTheme.php` and `images/` |
