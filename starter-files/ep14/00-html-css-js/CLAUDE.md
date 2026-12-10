# 00-html-css-js/ — the static site (Tier 0)

Loaded when you work here. Full notes: [`../docs/tier0/`](../docs/tier0/)
(`file-map.md` per page and file, `design-system.md` for tokens and
components, `testing-and-audits.md` for a11y, screenshots and Lighthouse).
Netlify publishes this folder, and `netlify.toml` 404s this file.

## Rules

- Front end only: forms simulate a delay, then say plainly that nothing was sent.
- `style.css` and the seven root `*.js` files are **generated**. Edit
  `css/**` and `js/**`, then `npm run build:css && npm run build:js` from the
  repo root. When `style.css` changes, bump `style.css?v=` on all 21 pages.
- Cascade layers are set in `css/main.css`, and the order matters. `pages`
  beats `blocks`, and `overrides/mobile-nav.css` comes last. Never add
  `layer()` to the vendor imports.
- Every page duplicates its own header and footer (no templating). That's
  expected here.
- Copies to keep in sync: `sections.html`'s last six sections are
  `index.html`'s. The menu teaser rows match `menu.html`. The gallery
  teaser matches `gallery.html`. Address and hours appear on `index.html`,
  `contact.html` and in `js/map.js`.
- The legal pages describe the site truthfully. Don't add a third party,
  cookie or storage without updating `privacy.html` and `cookies.html`.
- Contrast: on-ink tokens never go on paper, and `--accent` never carries
  text on paper (use `--accent-text`).
- Motion only inside `prefers-reduced-motion: no-preference`, using the
  motion tokens.
- Photos: WebP srcset variants (`tools/generate-image-variants.js`), lazy
  except the hero.
- Before pushing: `node tools/a11y-test.js` (CI enforces it). There is no
  commit hook, and the owner doesn't want one.
- `sections.html` should score 100 on all four Lighthouse categories
  (`node tools/lighthouse-test.js`).
- Screenshots in `screenshots/` are refreshed on demand by the "Refresh
  screenshots" workflow, not as part of each change.
