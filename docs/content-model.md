# Clean Bean, Umbraco 18 Content Models Plan (End State)

> This is the Clean Bean content model I planned before building the site: every document type, element type, data type and field. Where this and the code disagree, the code wins. I wrote it for Umbraco 18, before the site moved to 19, so you will see 18 mentioned in places.

Status: approved plan, the target content-model architecture for the finished site
Companion reference: Umbraco default Data Types
Last updated: 2026-08-02

This document is the **end-state** content-model architecture for carrying the Tier 0
site (`00-html-css-js/`) into Umbraco 18: every document type,
composition, element type, custom data type, and media-type change the finished build
contains. This doc answers "what does the schema look like when the site is done",
it doesn't sequence how the build gets there.

The architecture is **block-grid-first**: composed pages, Home included, are built
from one shared Block Grid vocabulary, while genuinely structured content (the menu,
gallery photos, site-wide settings) stays modeled as real fields, nodes, and, for
menu items, **Umbraco 18 Library Elements**.

**How to read this doc:** every content type is defined by two tables, a
**definition table** (alias, kind, children, compositions, template) and a
**properties table** (own properties only; composed properties are defined once, on
the composition's own table, so nothing is specified twice). Every custom data type
gets a **settings table**. Icons are indicative, verify against the installed icon
set when building.

## 1. Conventions (mandatory)

These are the project's document-type conventions; every type in this plan follows
them, and future additions should too:

- **Routable pages** end in `Page` (`HomePage`, `MenuPage`) and sit at the **root
  of the Document Types tree**, never in folders.
- **Compositions** end in `Composition` and live in a `Compositions/` folder.
- **Element types** are plain nouns (`FeatureItem`, `Cta`) in an `Elements/` folder;
  block settings types are noun + `Settings` (`MediaOverlapSettings`) in
  `Elements/Settings/`; compositions used only by elements go in
  `Elements/Compositions/`.
- **Non-routable data types** (here: `SiteSettings`) live in a `Data/` folder.
- Composition properties use **hundred-based sort indexes** (100, 200, 300) so
  page-specific properties can slot between without renumbering. Own properties use
  hundred-based indexes within their own groups.
- Every routable page gets a **template named exactly after its alias**
  (`MenuPage` → `MenuPage.cshtml`), created with the type.
- Page kinds: **Root** (allowed at root, allows most children), **Listing** (lists one
  child type), **Content** (everyday page), **Programmatic** (routable but code-driven,
  no children).
- Nothing varies by culture, single-language site (en-GB, see §10).

## 2. Guiding decisions

- **One Block Grid, everywhere pages are composed.** `HomePage`, `AboutPage`,
  `ContentPage`, `MemberPerksPage`, and `NotFoundPage` all carry a single
  `pageContent` property, added by one shared `PageContentComposition` (§5.5)
  rather than declared by hand on each type, pointing at the **Page Builder Grid**
  data type (§8) and drawing on one shared block vocabulary (§7). The home page's
  six bands are blocks in that vocabulary, not fixed properties, Home is composed
  exactly like every other composed page, right down to sharing
  `PageHeaderComposition` (§5.3) for its intro-trio header fields instead of
  carrying a header property of its own: every block-grid page has exactly two
  composed concerns, a header (`PageHeaderComposition`) and a body
  (`PageContentComposition`). Its opening `Hero` band is simply the first block in
  `pageContent`, the same as any other block.
- **Structured content stays structured, and menu items are Library Elements.**
  Menu items are data, priced, tagged, searchable, pickable, not layout, and they
  are **not pages**: Tier 0 renders the whole menu inline on one page, and the model
  matches that. Items are `MenuItem` element instances ("allow in Library" switched
  on) living in Umbraco 18's new **Library** section, organised in folders that
  mirror the menu: Menu → Food / Drinks / Specials → category folder → item.
- **Variants are settings, never duplicate blocks.** Every flip / center / ink
  variant in the Tier 0 section vocabulary is a toggle on a noun+`Settings` element,
  mirroring how the Tier 0 CSS models variants as modifier classes.
- **Everything repeated across Tier 0 pages lives once on a `SiteSettings` node**
  (§6): opening hours (rendered on two pages, in a map popup, in JSON-LD, and
  paraphrased in prose), the address (five pages), the phone number (three formats
  today), the tagline (four usages), the newsletter panel copy, and the footer/
  extra-nav link lists. Blocks that show this data (`VisitPanel`, `Newsletter`)
  render **from** `SiteSettings` rather than carrying copies, placing the block
  places the single source.
- **Compositions carry cross-cutting page concerns only** (SEO, Open Graph, the
  intro-trio page header, navigation flags). Heroes and CTA banners are **blocks**,
  not compositions, on a block-grid-first site they're part of the composed body.

## 3. Structure overview

**Content tree (end state):**

```
Home (HomePage)
├── Site Settings          (SiteSettings, no template, hidden from nav)
├── Menu (MenuPage)
├── Gallery (ContentPage, full gallery, built from the `Gallery` block)
├── About (AboutPage)
├── Contact (ContactPage)
├── Privacy / Cookies / Terms / Accessibility (4 × ContentPage, hidden from nav)
├── Sections (ContentPage)
├── Search (SearchPage, hidden)
├── Page Not Found (NotFoundPage, hidden)
├── Log in (LoginPage, hidden) · Register (RegisterPage, hidden)
├── Member Perks (MemberPerksPage)
└── Dashboard / Messages / Your Usual (member pages, hidden)
```

**Elements Library (end state):** menu items live here, not in the content tree,
in folders mirroring the menu:

```
Library
└── Menu/
    ├── Food/
    │   ├── Bakery/                 (6 × MenuItem, Cinnamon Swirl … Pain au Chocolat)
    │   ├── Breakfast & Brunch/     (16 × MenuItem)
    │   ├── Bagels/  ├── Sourdough & Bread/  ├── Jacket Potatoes/  └── Melts/
    ├── Drinks/
    │   ├── Coffee/  ├── Smoothies/  ├── Teas/  ├── Milkshakes/  └── Protein Shakes/
    └── Specials/                   (n × MenuItem, daily specials on publish windows)
```

Library folders are **organisational only**, the *rendered* category structure
(order, icons, intro notes, item order) is authored on `MenuPage` (§4.2).

**Daily specials are `MenuItem` elements too**, no `Special` type, no routable
specials pages. A barista creates the item in `Specials/` with a publish window
(live at opening, scheduled to unpublish at close); because pickers only resolve
published elements, an expired special drops out of every surface that shows it
(the menu page's specials band, home blocks, the "Today's Menu" API) with no manual
step (§11 Q9).

`logo-variations.html` ("Brand" in the nav) is deliberately **not modeled**, it is an
internal brand-lab page, not site content. It remains a static file under `wwwroot`,
linked from `SiteSettings.additionalNavLinks` (§11 Q6).

## 4. Document types (routable pages)

All at the Document Types root. Unless a definition table says otherwise: allowed at
root **No**, allowed children **none**, vary by culture **No**, template =
`{Alias}.cshtml` (default and only).

### 4.1 `HomePage`

| Setting | Value |
|---|---|
| Name | Home Page |
| Alias | `homePage` |
| Icon | `icon-home` |
| Kind | Root (routable) |
| Allowed at root | Yes, the only type that is |
| Allowed children | `MenuPage`, `AboutPage`, `ContactPage`, `ContentPage`, `SearchPage`, `NotFoundPage`, `LoginPage`, `RegisterPage`, `MemberPerksPage`, `MemberDashboardPage`, `MessagesPage`, `UsualOrderPage`, `SiteSettings` |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `PageContentComposition`, `NavigationComposition`, same set as every other composed page |
| Templates | `HomePage.cshtml` |
| Notes | No own properties, `pageContent` comes from `PageContentComposition` (§5.5). Launch composition: `Hero` → `Intro` → `MenuTeaser` → `AboutBand` → `Gallery` (teaser) → `VisitPanel` (6 cols) + `Newsletter` (6 cols), the whole page, opening hero included. |

### 4.2 `MenuPage`

| Setting | Value |
|---|---|
| Name | Menu Page |
| Alias | `menuPage` |
| Icon | `icon-food` |
| Kind | Content (leaf) |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `NavigationComposition` |
| Templates | `MenuPage.cshtml` |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| Content | Menu | Food Categories | `foodCategories` | Menu Categories Block List | Yes | 100 | The Food group. Category order here is the order on the page; each category picks its items from the Library. |
| Content | Menu | Drinks Categories | `drinksCategories` | Menu Categories Block List | Yes | 200 | The Drinks group, same rules as Food. |
| Content | Specials | Today's Specials | `specials` | Menu Item Picker (multiple) | No | 300 | Pick from Library → Menu → Specials. The band only shows while a picked item is published, scheduled unpublish clears it automatically. |

The two category properties map straight onto Tier 0's `#food-heading` /
`#drinks-heading` anchors; the `01`/`02` row index derives from picker order at
render, never authored.

### 4.3 `AboutPage`

| Setting | Value |
|---|---|
| Name | About Page |
| Alias | `aboutPage` |
| Icon | `icon-info` |
| Kind | Content (leaf) |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `PageContentComposition`, `NavigationComposition` |
| Templates | `AboutPage.cshtml` |
| Notes | Structurally a `ContentPage`; kept as its own type for the AboutPage JSON-LD identity. No own properties, `pageContent` comes from `PageContentComposition` (§5.5). Launch composition: Statement split → Feature grid ("How we work") → Media overlap ("The room") → Media overlap, flipped + ink ("The coffee") → Timeline ("The shape of a day") → Team → CTA. |

### 4.4 `ContactPage`

| Setting | Value |
|---|---|
| Name | Contact Page |
| Alias | `contactPage` |
| Icon | `icon-phone` |
| Kind | Content (leaf) |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `NavigationComposition` |
| Templates | `ContactPage.cshtml` |
| Notes | Structured, not composed: the get-in-touch cards, address, hours, and map all render from `SiteSettings`. ContactPage JSON-LD with `CafeOrCoffeeShop` + `openingHoursSpecification`. |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| Content | Form | Contact Form | `contactForm` | Form Picker (Umbraco Forms) | No | 100 | The "Send a message" form. |
| Content | Location | Directions | `directionsBody` | Richtext Editor | No | 200 | The how-to-find-us paragraphs under the address. The address itself comes from Site Settings. |

### 4.5 `ContentPage`

| Setting | Value |
|---|---|
| Name | Content Page |
| Alias | `contentPage` |
| Icon | `icon-layout` |
| Kind | Content |
| Allowed children | `ContentPage` |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `PageContentComposition`, `NavigationComposition` |
| Templates | `ContentPage.cshtml` |
| Notes | The general composed page (formerly `LandingPage`, renamed here since the old Block-List `ContentPage` was folded into it, one Block Grid type, not two competing editors, per §11 decision 3). The Tier 0 sections showcase becomes a `ContentPage` node named "Sections" (static `sections.html` retires); the four legal pages and the Gallery page also use this type now instead of a separate Block List type. Gallery is no longer its own routable type (§7.3's `Gallery` block replaces the old `GalleryPage`/`photos` model), the Gallery node is an ordinary `ContentPage` whose `pageContent` holds a single `Gallery` block. |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| Content | Meta | Last Updated | `lastUpdated` | Date Picker | No | 100 | Drives both the visible "Last updated" line and the page's `dateModified` structured data on the four legal pages, set it whenever the copy changes. Left empty on the Gallery/Sections nodes, which don't show a "Last updated" line. |

`pageContent` itself comes from `PageContentComposition` (§5.5), same as every
other block-grid page, it isn't redeclared here.

### 4.6 `SearchPage`

| Setting | Value |
|---|---|
| Name | Search Page |
| Alias | `searchPage` |
| Icon | `icon-search` |
| Kind | Programmatic |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `NavigationComposition` |
| Templates | `SearchPage.cshtml` |
| Notes | Examine-driven menu search over the Library's `MenuItem` elements; results deep-link to `MenuPage`'s category anchors (there are no item URLs). No own properties, the search UI and results are code-driven; `PageHeaderComposition` supplies the intro. |

### 4.7 `NotFoundPage`

| Setting | Value |
|---|---|
| Name | Not Found Page |
| Alias | `notFoundPage` |
| Icon | `icon-alert` |
| Kind | Programmatic |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `PageContentComposition`, `NavigationComposition` |
| Templates | `NotFoundPage.cshtml` |
| Notes | Wired via error-404 config / `IContentLastChanceFinder`. No own properties, `pageContent` comes from `PageContentComposition` (§5.5); typically one `ContentSection` block (ways back into the site) plus a `Cta` block home. |

### 4.8 `LoginPage` · `RegisterPage`

Two types, identical shape (the six Tier 0 auth mockups collapse into these two
routable shells plus code-driven flows). No own properties, forms and flows are
code-driven; `PageHeaderComposition` supplies the intro.

| Setting | `LoginPage` | `RegisterPage` |
|---|---|---|
| Name | Login Page | Register Page |
| Alias | `loginPage` | `registerPage` |
| Icon | `icon-lock` | `icon-user` |
| Kind | Programmatic | Programmatic |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `NavigationComposition` | same |
| Templates | `LoginPage.cshtml` | `RegisterPage.cshtml` |

### 4.9 `MemberPerksPage`

| Setting | Value |
|---|---|
| Name | Member Perks Page |
| Alias | `memberPerksPage` |
| Icon | `icon-gift` |
| Kind | Content (leaf) |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `PageContentComposition`, `NavigationComposition` |
| Templates | `MemberPerksPage.cshtml` |
| Notes | Public access restricted to the Customers member group. No own properties, `pageContent` comes from `PageContentComposition` (§5.5). |

### 4.10 `MemberDashboardPage` · `MessagesPage` · `UsualOrderPage`

Three types, identical shape, controller-driven member features (ordering,
messaging). No own properties; `PageHeaderComposition` supplies the intro.

| Setting | `MemberDashboardPage` | `MessagesPage` | `UsualOrderPage` |
|---|---|---|---|
| Name | Member Dashboard Page | Messages Page | Usual Order Page |
| Alias | `memberDashboardPage` | `messagesPage` | `usualOrderPage` |
| Icon | `icon-dashboard` | `icon-chat` | `icon-coffee` |
| Kind | Programmatic | Programmatic | Programmatic |
| Compositions | `SeoComposition`, `OpenGraphComposition`, `PageHeaderComposition`, `NavigationComposition` | same | same |
| Templates | `MemberDashboardPage.cshtml` | `MessagesPage.cshtml` | `UsualOrderPage.cshtml` |

## 5. Compositions (`Compositions/` folder)

### 5.1 `SeoComposition`

| Setting | Value |
|---|---|
| Name | SEO Composition |
| Alias | `seoComposition` |
| Icon | `icon-search` |
| Kind | Composition (folder: `Compositions/`) |
| Used by | every routable page |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| SEO | SEO | Meta Title | `metaTitle` | Textstring | No | 100 | Overrides the page name in the browser tab and search results. Falls back to "{Page name}, Clean Bean". |
| SEO | SEO | Meta Description | `metaDescription` | Textarea | No | 200 | The summary search engines show. Aim for under 160 characters. |

### 5.2 `OpenGraphComposition`

| Setting | Value |
|---|---|
| Name | Open Graph Composition |
| Alias | `openGraphComposition` |
| Icon | `icon-share` |
| Kind | Composition (folder: `Compositions/`) |
| Used by | every routable page (shares the SEO tab with `SeoComposition`, two compositions, one tab, each with one focused job) |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| SEO | Open Graph | OG Title | `ogTitle` | Textstring | No | 100 | Title used when the page is shared. Falls back to the meta title, then the page name. |
| SEO | Open Graph | OG Image | `ogImage` | Single Image Media Picker | No | 200 | The share-card image. 1200×630 works best. |

### 5.3 `PageHeaderComposition`

| Setting | Value |
|---|---|
| Name | Page Header Composition |
| Alias | `pageHeaderComposition` |
| Icon | `icon-tag` |
| Kind | Composition (folder: `Compositions/`) |
| Used by | every routable page, `HomePage` included, this is the intro trio every composed page shares. On Home the eyebrow/title/subtitle back the page's SEO/meta fallback and heading structure; the visual opening band is still the `Hero` block, first in `pageContent`. |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| Content | Page Header | Eyebrow | `eyebrow` | Textstring | No | 100 | The small uppercase line above the title (e.g. "The full menu"). |
| Content | Page Header | Page Title | `pageTitle` | Textstring | No | 200 | The page's H1. Leave empty to use the page name. |
| Content | Page Header | Subtitle | `subtitle` | Textarea | No | 300 | The short intro paragraph under the title. |

### 5.4 `NavigationComposition`

| Setting | Value |
|---|---|
| Name | Navigation Composition |
| Alias | `navigationComposition` |
| Icon | `icon-nodes` |
| Kind | Composition (folder: `Compositions/`) |
| Used by | every routable page |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| Content | Navigation | Hide from Navigation | `umbracoNaviHide` | True/False | No | 100 | Keeps this page out of the top navigation (legal pages, 404, search, auth/member utility pages). |
| Content | Navigation | Sub-menu Links | `subMenuLinks` | URL Picker | No | 200 | Dropdown entries under this page's nav item. Internal links may carry anchors, e.g. Menu → #food-heading / #drinks-heading, Contact → #location-heading / #opening-times-heading. |

### 5.5 `PageContentComposition`

| Setting | Value |
|---|---|
| Name | Page Content Composition |
| Alias | `pageContentComposition` |
| Icon | `icon-layout` |
| Kind | Composition (folder: `Compositions/`) |
| Used by | every block-grid-composed page, `HomePage`, `AboutPage`, `ContentPage`, `MemberPerksPage`, `NotFoundPage`, paired with `PageHeaderComposition` (§5.3) as the two composed concerns every one of those pages has: a header and a body. |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| Content | Page | Page Content | `pageContent` | Page Builder Grid | Yes | 100 | Build the page from blocks, the shared Block Grid vocabulary (§7.3) used identically on every page that carries this composition. |

## 6. `SiteSettings` (`Data/` folder, the one non-routable type)

One content node under Home; nav and sitemap code skip it by type alias.

| Setting | Value |
|---|---|
| Name | Site Settings |
| Alias | `siteSettings` |
| Icon | `icon-settings` |
| Kind | Data (non-routable, folder: `Data/`) |
| Allowed children | none |
| Templates | none |
| Notes | Single instance. The one source for everything Tier 0 repeats: hours (two pages + map popup + JSON-LD + prose), address (five pages), phone (three formats today), tagline (four usages). |

| Tab | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| Settings | Brand | Tagline | `tagline` | Textstring | Yes | 100 | "Simple coffee, done properly.", footer, hero eyebrow fallback, about H1, home title. |
| Settings | Contact | Email Address | `emailAddress` | Contact Email | Yes | 100 | Display and mailto: are both derived from this one value. |
| Settings | Contact | Phone Number | `phoneNumber` | Textstring | Yes | 200 | Display format (e.g. "020 7946 0857"); the tel: link is derived by stripping spaces. |
| Settings | Contact | Street Address | `streetAddress` | Textstring | Yes | 300 | e.g. "8 Stoney Street, Borough Market". |
| Settings | Contact | Locality | `addressLocality` | Textstring | Yes | 400 | e.g. "London". |
| Settings | Contact | Postcode | `postalCode` | Textstring | No | 500 | Used in structured data. |
| Settings | Opening Hours | Opening Hours | `openingHours` | Opening Hours Block List | Yes | 100 | One row per span (Mon to Fri / Sat / Sun). Feeds the hours lists, the map popup, and `openingHoursSpecification`. |
| Settings | Opening Hours | Hours Footnote | `hoursFootnote` | Textstring | No | 200 | The bank-holidays / kitchen-close line on the contact page. |
| Settings | Map | Latitude | `latitude` | Textstring | Yes | 100 | 51.5056 |
| Settings | Map | Longitude | `longitude` | Textstring | Yes | 200 | -0.0908 |
| Settings | Map | Larger Map Link | `largerMapLink` | Link Picker (single) | No | 300 | The "View larger map" link. |
| Settings | Newsletter | Newsletter Heading | `newsletterHeading` | Textstring | Yes | 100 | Rendered by the Newsletter block wherever it's placed. |
| Settings | Newsletter | Newsletter Body | `newsletterBody` | Textarea | No | 200 | The input placeholder and button label are dictionary items (§10), not properties. |
| Settings | Banner | Show Closed Banner | `showClosedBanner` | True/False | No | 100 | Shows the "Currently closed" site banner; the banner text is the `General.CurrentlyClosed` dictionary item (§10). |
| Settings | Navigation | Additional Nav Links | `additionalNavLinks` | URL Picker | No | 100 | Appended after the tree-driven nav items, e.g. Brand (the static brand-lab page). |
| Settings | Navigation | Legal Links | `legalLinks` | URL Picker | Yes | 200 | The footer legal nav (Privacy · Cookies · Terms · Accessibility), in this exact order. |

## 7. Element types

All in `Elements/`; settings types in `Elements/Settings/`; the shared composition in
`Elements/Compositions/`. The Page Builder Grid exposes the whole block vocabulary
(§7.3), the one block editor every composed page, prose included, now uses.

Element definition tables omit rows that are always the same: not routable, no
template, no children, vary by culture No, **allow in Library: No**, except
`MenuItem`, the one Library element.

Version note: in v18, Library elements reach pages via **Element Picker** properties,
exactly how this model wires them (`MenuCategory`, `MenuTeaser`, and `MenuCards`
all pick `MenuItem`s). Direct mixing of Library elements *inside* block editors
arrives in v19; nothing here depends on it, and the model picks it up for free when
it lands.

### 7.1 `MenuItem`, the Library element

| Setting | Value |
|---|---|
| Name | Menu Item |
| Alias | `menuItem` |
| Icon | `icon-coffee` |
| Kind | Element (folder: `Elements/`) |
| Allow in Library | **Yes, the only element type that does** |
| Notes | Element name = item name. Instances live in Library → Menu folders (§3). Daily specials are ordinary `MenuItem`s in `Specials/` with a publish window. Deliberately minimal, every property here has a real, visible counterpart on Tier 0's `menu.html` rows; no photo, description, or allergen data, since Tier 0 shows none (§11 decision 7). |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Item | Price | `price` | Price | Yes | 100 | Number only, rendered as 0.00 everywhere (fixes Tier 0's inconsistent 5.5 / 3.20 formatting). |
| Item | Kilocalories | `kilocalories` | Numeric | No | 200 | Number only; the "kcal" suffix is a dictionary item. |
| Item | Kilocalorie Note | `kilocalorieNote` | Textstring | No | 300 | Rare suffix after the kcal value, e.g. "whole loaf". |
| Item | Dietary Tag | `dietaryTag` | Dietary Tag Dropdown | No | 400 | V or VE, shown as a chip after the name. |

### 7.2 Item elements (used inside blocks and Block Lists)

#### `MenuCategory`

| Setting | Value |
|---|---|
| Name | Menu Category |
| Alias | `menuCategory` |
| Icon | `icon-list` |
| Used in | Menu Categories Block List (`MenuPage.foodCategories` / `drinksCategories`) |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Category | Title | `title` | Textstring | Yes | 100 | e.g. "Bakery". |
| Category | Icon | `icon` | Icon Dropdown | Yes | 200 | The hand-drawn category mark. |
| Category | Note | `note` | Textstring | No | 300 | The one-liner under the title, e.g. "Baked in-house each morning, from the pastry case." |
| Category | Items | `items` | Menu Item Picker (multiple) | Yes | 400 | Pick from the Library; pick order = row order. |

#### `OpeningHoursItem`

| Setting | Value |
|---|---|
| Name | Opening Hours Item |
| Alias | `openingHoursItem` |
| Icon | `icon-time` |
| Used in | Opening Hours Block List (`SiteSettings.openingHours`) |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Hours | Day Label | `dayLabel` | Textstring | Yes | 100 | As displayed, e.g. "Mon to Fri". |
| Hours | Display Text | `displayText` | Textstring | Yes | 200 | As displayed, e.g. "7am til 4pm" (was "7 to 16" until 2026-12-06). |
| Hours | Opens At | `opensAt` | Textstring | Yes | 300 | Machine value, 24h HH:mm (e.g. 07:00), feeds `openingHoursSpecification`. |
| Hours | Closes At | `closesAt` | Textstring | Yes | 400 | Machine value, 24h HH:mm (e.g. 16:00). |

#### `ContentSection`

| Setting | Value |
|---|---|
| Name | Content Section |
| Alias | `contentSection` |
| Icon | `icon-document` |
| Used in | the Page Builder Grid, the simple label + title + prose block for linear content (legal pages, `NotFoundPage`'s "ways back" copy), placed one after another for a linear read the same way it always was in the retired Content Sections Block List (§11 decision 3) |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Section | Section Label | `sectionLabel` | Textstring | No | 100 | The small uppercase label above the section. |
| Section | Title | `title` | Textstring | Yes | 200 | The short punchy summary line. |
| Section | Body | `body` | Richtext Editor | Yes | 300 | The prose: paragraphs, sub-headings, lists, links. |

#### `FaqItem`

| Setting | Value |
|---|---|
| Name | FAQ Item |
| Alias | `faqItem` |
| Icon | `icon-help-alt` |
| Used in | the `Faq` block's area |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| FAQ | Question | `question` | Textstring | Yes | 100 | |
| FAQ | Answer | `answer` | Richtext Editor | Yes | 200 | |

#### `FeatureItem`

| Setting | Value |
|---|---|
| Name | Feature Item |
| Alias | `featureItem` |
| Icon | `icon-star` |
| Used in | the `FeatureGrid` block's area |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Feature | Icon | `icon` | Icon Dropdown | Yes | 100 | |
| Feature | Title | `title` | Textstring | Yes | 200 | e.g. "Dialed by 6:30". |
| Feature | Body | `body` | Textarea | Yes | 300 | |

#### `TimelineItem`

| Setting | Value |
|---|---|
| Name | Timeline Item |
| Alias | `timelineItem` |
| Icon | `icon-time` |
| Used in | the `Timeline` block's area |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Row | Time | `time` | Textstring | Yes | 100 | e.g. "05:45". |
| Row | Event | `event` | Textstring | Yes | 200 | e.g. "Ovens on". |
| Row | Note | `note` | Textstring | No | 300 | e.g. "The bake list is chalked the night before." Hidden in the compact variant. |

#### `StatItem`

| Setting | Value |
|---|---|
| Name | Stat Item |
| Alias | `statItem` |
| Icon | `icon-chart` |
| Used in | the `StatsBand` and `AboutBand` blocks' areas |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Stat | Number | `number` | Textstring | Yes | 100 | e.g. "100%" or "5yr". |
| Stat | Label | `label` | Textstring | Yes | 200 | e.g. "baked in-house". |

#### `BaristaBio`

| Setting | Value |
|---|---|
| Name | Barista Bio |
| Alias | `baristaBio` |
| Icon | `icon-user` |
| Used in | the `Team` block's area |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Bio | Photo | `photo` | Single Image Media Picker | No | 100 | |
| Bio | Name | `name` | Textstring | Yes | 200 | |
| Bio | Role | `role` | Textstring | No | 300 | |
| Bio | Bio | `bio` | Textarea | No | 400 | |

#### `GalleryItem`

| Setting | Value |
|---|---|
| Name | Gallery Item |
| Alias | `galleryItem` |
| Icon | `icon-picture` |
| Used in | Gallery Items Grid (`Gallery.items`, §7.3/§8) |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Item | Photo | `photo` | Single Image Media Picker | Yes | 100 | Alt text and caption come from the media item itself (§9); a full-page `Gallery` instance's ImageGallery structured data enumerates this same list. |

### 7.3 Grid blocks (the Page Builder Grid vocabulary)

The Tier 0 section vocabulary (15 catalog blocks) plus the six home bands. Every
flip / center / ink variant is a toggle on the block's `…Settings` element (§7.4),
**never a separate block**. "Area" rows mean the block hosts child blocks via Block
Grid areas.

#### `Hero`, the Tier 0 home hero band

| Setting | Value |
|---|---|
| Name | Hero |
| Alias | `hero` |
| Icon | `icon-picture` |
| Settings element | none |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Hero | Image | `image` | Single Image Media Picker | Yes | 100 | Covers the right of the band; set the focal point rather than cropping. |
| Hero | Eyebrow | `eyebrow` | Textstring | No | 200 | Leave empty to use the Site Settings tagline. |
| Hero | Heading | `heading` | Textstring | Yes | 300 | e.g. "Sit down, stay a while." |

#### `Intro`, the home intro row

| Setting | Value |
|---|---|
| Name | Intro |
| Alias | `intro` |
| Icon | `icon-quote` |
| Settings element | none |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Intro | Statement | `statement` | Textarea | Yes | 100 | The large statement line. |
| Intro | Body | `body` | Textarea | No | 200 | The smaller supporting line. |

#### `MenuTeaser`, list-row menu teaser

| Setting | Value |
|---|---|
| Name | Menu Teaser |
| Alias | `menuTeaser` |
| Icon | `icon-food` |
| Settings element | none |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Teaser | Label | `label` | Textstring | Yes | 100 | e.g. "The Menu". |
| Teaser | Items | `items` | Menu Item Picker (multiple) | Yes | 200 | Real Library items, names and prices can never drift from the menu. |
| Teaser | Link | `link` | Link Picker (single) | No | 300 | e.g. "View full menu →". |

#### `AboutBand`, the on-ink home about band

| Setting | Value |
|---|---|
| Name | About Band |
| Alias | `aboutBand` |
| Icon | `icon-info` |
| Settings element | none |
| Areas | stats, allows `StatItem` |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Band | Eyebrow | `eyebrow` | Textstring | No | 100 | e.g. "About". |
| Band | Heading | `heading` | Textstring | Yes | 200 | |
| Band | Body | `body` | Textarea | Yes | 300 | |

#### `Gallery`, the one gallery block, teaser and full page alike

| Setting | Value |
|---|---|
| Name | Gallery |
| Alias | `gallery` |
| Icon | `icon-pictures` |
| Settings element | none |
| Notes | Renders identically wherever it's placed, a tight four-photo row on `HomePage` (as the teaser), the full mosaic on the Gallery `ContentPage` (§4.5), driven entirely by how many `GalleryItem`s an editor adds and what span each one is given. Replaces the old `GalleryTeaser` block and the old `GalleryPage.photos` field; there is no separate teaser block or gallery document type. |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Gallery | Title | `title` | Textstring | Yes | 100 | e.g. "From the room" on the home teaser, "Gallery" on the full gallery page. |
| Gallery | Items | `items` | Gallery Items Grid | Yes | 200 | The photos, each its own `GalleryItem` block sized 1 to 12 columns × 1 to 2 rows (§8), a handful of same-size items reads as a plain teaser row, a full set of mixed spans reads as a mosaic, all from the same property. Rendered with CSS grid. |
| Gallery | Link | `link` | Link Picker (single) | No | 300 | Optional "View full gallery →" link, set on the home teaser instance, left empty on the full gallery page instance. |

#### `Newsletter` · `VisitPanel`, settings-driven blocks

Neither block has content properties: both render entirely from `SiteSettings`
(§6) so that placing the block places the single source, no per-instance drift.

| Setting | `Newsletter` | `VisitPanel` |
|---|---|---|
| Name | Newsletter | Visit Panel |
| Alias | `newsletter` | `visitPanel` |
| Icon | `icon-message` | `icon-map-location` |
| Settings element | none | `VisitPanelSettings` (flip) |
| Renders | newsletter heading/body from Site Settings + dictionary form microcopy | address, hours, and map from Site Settings |

#### `HeroStack` · `HeroSplit` · `HeroStatement` · `HeroBento`, catalog heroes

| Setting | `HeroStack` | `HeroSplit` | `HeroStatement` | `HeroBento` |
|---|---|---|---|---|
| Alias | `heroStack` | `heroSplit` | `heroStatement` | `heroBento` |
| Icon | `icon-picture` | `icon-picture` | `icon-quote` | `icon-thumbnails` |
| Settings element | `HeroStackSettings` (centered) | `HeroSplitSettings` (flip) | `HeroStatementSettings` (leftAligned) | `HeroBentoSettings` (flip) |

| Block | Group | Name | Alias | Data Type | Mandatory | Sort |
|---|---|---|---|---|---|---|
| `HeroStack` | Hero | Images | `images` | Image Media Picker | Yes | 100 |
| `HeroStack` | Hero | Heading | `heading` | Textstring | Yes | 200 |
| `HeroStack` | Hero | Copy | `copy` | Textarea | No | 300 |
| `HeroSplit` | Hero | Image | `image` | Single Image Media Picker | Yes | 100 |
| `HeroSplit` | Hero | Heading | `heading` | Textstring | Yes | 200 |
| `HeroSplit` | Hero | Copy | `copy` | Textarea | No | 300 |
| `HeroStatement` | Hero | Heading | `heading` | Textstring | Yes | 100 |
| `HeroStatement` | Hero | Copy | `copy` | Textarea | No | 200 |
| `HeroBento` | Hero | Images | `images` | Image Media Picker | Yes | 100 |
| `HeroBento` | Hero | Heading | `heading` | Textstring | Yes | 200 |
| `HeroBento` | Hero | Copy | `copy` | Textarea | No | 300 |

#### `StatementSplit`

| Setting | Value |
|---|---|
| Name | Statement Split |
| Alias | `statementSplit` |
| Icon | `icon-quote` |
| Settings element | `StatementSplitSettings` (flip) |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Statement | Claim | `claim` | Textarea | Yes | 100 | The big claim line. |
| Statement | Body | `body` | Textarea | Yes | 200 | The supporting paragraph. |

#### `FeatureGrid`

| Setting | Value |
|---|---|
| Name | Feature Grid |
| Alias | `featureGrid` |
| Icon | `icon-grid` |
| Settings element | `FeatureGridSettings` (rowCards) |
| Areas | features, allows `FeatureItem` |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Grid | Label | `label` | Textstring | No | 100 | The section label above the cards, e.g. "How we work". |

#### `MediaOverlap`

| Setting | Value |
|---|---|
| Name | Media Overlap |
| Alias | `mediaOverlap` |
| Icon | `icon-picture` |
| Settings element | `MediaOverlapSettings` (flip, inkCard) |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Media | Image | `image` | Single Image Media Picker | Yes | 100 | |
| Media | Card Title | `cardTitle` | Textstring | Yes | 200 | |
| Media | Card Body | `cardBody` | Textarea | Yes | 300 | |

#### `StatsBand` · `Timeline` · `Team` · `Faq`, area-only blocks

| Setting | `StatsBand` | `Timeline` | `Team` | `Faq` |
|---|---|---|---|---|
| Alias | `statsBand` | `timeline` | `team` | `faq` |
| Icon | `icon-chart` | `icon-time` | `icon-users` | `icon-help-alt` |
| Settings element | `StatsBandSettings` (centered) | `TimelineSettings` (compact) | none | `FaqSettings` (singleColumn) |
| Areas | stats, `StatItem` | rows, `TimelineItem` | people, `BaristaBio` | questions, `FaqItem` |
| Own properties | none | none | `heading` (Textstring, No, 100) | `headline` (Textstring, No, 100) |
| Notes | on-ink band | `display: contents` rows | barista bios | carries FAQPage structured data |

#### `MenuCards` · `Mosaic` · `Pullquote`

| Setting | `MenuCards` | `Mosaic` | `Pullquote` |
|---|---|---|---|
| Alias | `menuCards` | `mosaic` | `pullquote` |
| Icon | `icon-food` | `icon-thumbnails` | `icon-quote` |
| Settings element | `MenuCardsSettings` (ink) | `MosaicSettings` (flip) | `PullquoteSettings` (leftAligned) |

| Block | Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|---|
| `MenuCards` | Cards | Items | `items` | Menu Item Picker (multiple) | Yes | 100 | Card layout; real Library items. |
| `Mosaic` | Photos | Photos | `photos` | Image Media Picker | Yes | 100 | Bento photo wall; first pick is the feature cell. |
| `Pullquote` | Quote | Quote | `quote` | Textarea | Yes | 100 | Self-voiced, no invented external attribution (Tier 0 precedent). |
| `Pullquote` | Quote | Attribution | `attribution` | Textstring | No | 200 | e.g. "the Clean Bean counter". |

#### `Cta`

| Setting | Value |
|---|---|
| Name | CTA |
| Alias | `cta` |
| Icon | `icon-megaphone` |
| Settings element | `CtaSettings` (centered) |
| Used in | the Page Builder Grid, the legal pages' and `NotFoundPage`'s closing CTA, alongside every other composed page |

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| CTA | Heading | `heading` | Textstring | Yes | 100 | e.g. "Come and find us." |
| CTA | Body | `body` | Textarea | No | 200 | |
| CTA | Link | `link` | Link Picker (single) | Yes | 300 | The button. |

### 7.4 Settings elements (`Elements/Settings/`)

All settings elements are uniform: one or two True/False toggles, sort 100/200, no
other properties. The shared `flip` toggle comes from `FlipSettingsComposition`
(`Elements/Compositions/`, one property: Flip, `flip`, True/False, sort 100),
composed into every settings type marked *(comp)* below. Each settings element's
own (non-composed) toggle is a real property of that element, Name/Data
Type/Sort given per row, not just an alias, the same as any other Element Type
property (§7.1 to 7.3), even though there's only ever one or two of them.

| Settings element | Alias | Toggles |
|---|---|---|
| `HeroStackSettings` | `heroStackSettings` | `centered` |
| `HeroSplitSettings` | `heroSplitSettings` | `flip` *(comp)* |
| `HeroStatementSettings` | `heroStatementSettings` | `leftAligned` |
| `HeroBentoSettings` | `heroBentoSettings` | `flip` *(comp)* |
| `StatementSplitSettings` | `statementSplitSettings` | `flip` *(comp)* |
| `FeatureGridSettings` | `featureGridSettings` | `rowCards` |
| `MediaOverlapSettings` | `mediaOverlapSettings` | `flip` *(comp)*, `inkCard` |
| `StatsBandSettings` | `statsBandSettings` | `centered` |
| `MenuCardsSettings` | `menuCardsSettings` | `ink` |
| `MosaicSettings` | `mosaicSettings` | `flip` *(comp)* |
| `PullquoteSettings` | `pullquoteSettings` | `leftAligned` |
| `VisitPanelSettings` | `visitPanelSettings` | `flip` *(comp)* |
| `TimelineSettings` | `timelineSettings` | `compact` |
| `FaqSettings` | `faqSettings` | `singleColumn` |
| `CtaSettings` | `ctaSettings` | `centered` |

**Toggle property definitions** (own, non-composed toggle per settings element;
the composed `flip` toggle's own definition lives on `FlipSettingsComposition`
above and isn't repeated here):

| Settings element | Name | Alias | Data Type | Sort |
|---|---|---|---|---|
| `HeroStackSettings` | Centered | `centered` | True/False | 100 |
| `HeroStatementSettings` | Left Aligned | `leftAligned` | True/False | 100 |
| `FeatureGridSettings` | Row Cards | `rowCards` | True/False | 100 |
| `MediaOverlapSettings` | Ink Card | `inkCard` | True/False | 200 |
| `StatsBandSettings` | Centered | `centered` | True/False | 100 |
| `MenuCardsSettings` | Ink | `ink` | True/False | 100 |
| `PullquoteSettings` | Left Aligned | `leftAligned` | True/False | 100 |
| `TimelineSettings` | Compact | `compact` | True/False | 100 |
| `FaqSettings` | Single Column | `singleColumn` | True/False | 100 |
| `CtaSettings` | Centered | `centered` | True/False | 100 |

## 8. Custom Data Types

Prefer the 37 default Data Types everywhere; a
named custom instance exists only where the configuration genuinely differs.
Defaults used as-is (Umbraco 19 names): Textstring, Textarea, Richtext editor, Numeric,
True/false, Date Picker, Single Image Media Picker, Image Media Picker (multiple), URL
Picker, Image Cropper. Custom Data Types are named `Name (constraint)` and filed under
`Clean Bean/<Family>`; the built-ins under `Umbraco Defaults/<Family>` (see
`umbraco-19-native-rebuild-plan.md`). (`ContactPage.contactForm` uses the form picker that ships with the
Umbraco Forms package.)

### Price

| Setting | Value |
|---|---|
| Property editor | Decimal |
| Editor alias | `Umbraco.Decimal` |
| Minimum | 0 |
| Step size | 0.01 |

### Dietary Tag Dropdown

| Setting | Value |
|---|---|
| Property editor | Single Dropdown |
| Editor alias | `Umbraco.DropDown.Single` (was `DropDown.Flexible` with multiple off on 18) |
| Options | V, VE |
| Storage | still a JSON array (`["V"]`) on 19.0.0-rc1, a plain string is silently dropped |

### Icon Dropdown

| Setting | Value |
|---|---|
| Property editor | Single Dropdown |
| Editor alias | `Umbraco.DropDown.Single` (was `DropDown.Flexible` on 18) |
| Options | one value per hand-drawn SVG partial: bakery-swirl, egg, bagel-ring, loaf, potato, melt, cup, smoothie, teapot, shake, shaker, envelope, handset, … |
| Rendering | templates render `Partials/Icons/{value}.cshtml`, keeps the SVGs inline (palette classes and aria-hidden intact) and editors out of raw SVG |

### Menu Item Picker (multiple)

| Setting | Value |
|---|---|
| Property editor | Element Picker (new in Umbraco 18) |
| Accepted types | `MenuItem` only (`allowedContentTypes`, an Element Picker setting since Umbraco 19; 18 had none) |
| Start node | none set (the Library has no category folders yet, Phase 3 of the content-model improvements plan) |
| Amount | no maximum (categories need up to 16 items; teasers just pick fewer) |
| Notes | stores element keys (`Guid[]`); resolves to `IEnumerable<IPublishedElement>`; only published elements render, which is what makes scheduled specials self-cleaning |

### Link Picker (single)

| Setting | Value |
|---|---|
| Property editor | Single URL Picker |
| Editor alias | `Umbraco.UrlPicker.Single` (was `Umbraco.MultiUrlPicker` with maximum 1 on 18) |
| Rendering | `Value<Link>()`, a single `Link`, not a collection |

### Contact Email

| Setting | Value |
|---|---|
| Property editor | Email Address |
| Editor alias | `Umbraco.EmailAddress` |

### Page Builder Grid

| Setting | Value |
|---|---|
| Property editor | Block Grid |
| Editor alias | `Umbraco.BlockGrid` |
| Grid columns | 12 |
| Blocks | `Hero`, `Intro`, `MenuTeaser`, `AboutBand`, `Gallery`, `Newsletter`, `VisitPanel`, `HeroStack`, `HeroSplit`, `HeroStatement`, `HeroBento`, `StatementSplit`, `FeatureGrid`, `MediaOverlap`, `StatsBand`, `MenuCards`, `Mosaic`, `Pullquote`, `Timeline`, `Faq`, `Team`, `Cta`, `ContentSection`, each paired with its settings element per §7.4 |
| Everything else | editor defaults |

### Gallery Items Grid

| Setting | Value |
|---|---|
| Property editor | Block Grid |
| Editor alias | `Umbraco.BlockGrid` |
| Grid columns | 12 |
| Blocks | `GalleryItem`, column span options 1 to 12, row span options 1 to 2 |
| Notes | powers the `Gallery` block's `items` property (§7.3); a nested grid, not an area of the parent Page Builder Grid, so `Gallery` renders identically wherever the `Gallery` block itself is placed, `HomePage`/`AboutPage`/`ContentPage`/`MemberPerksPage`/`NotFoundPage`'s shared `pageContent` Block Grid. Rendered with CSS grid, giving editors free column/row placement, a same-size row of items reads as a teaser, mixed spans read as a mosaic. |

### Menu Categories Block List

| Setting | Value |
|---|---|
| Property editor | Block List |
| Editor alias | `Umbraco.BlockList` |
| Blocks | `MenuCategory` |

### Opening Hours Block List

| Setting | Value |
|---|---|
| Property editor | Block List |
| Editor alias | `Umbraco.BlockList` |
| Blocks | `OpeningHoursItem` |
| Label | `{=dayLabel}: {=displayText}` (added 2026-12-05, so each row reads "Mon to Fri: 7am til 4pm" in the editor) |

## 9. Media types & crops

- **Extend the built-in `Image` media type**, no custom `GalleryImage` type;
  alt/caption are read site-wide (`Gallery` and `Mosaic` blocks, ImageGallery
  JSON-LD), so they belong on the media item:

| Group | Name | Alias | Data Type | Mandatory | Sort | Editor description |
|---|---|---|---|---|---|---|
| Details | Alt Text | `altText` | Textstring | Yes | 100 | Describes the photo for screen readers and search, different from the caption. |
| Details | Caption | `caption` | Textstring | No | 200 | The visible caption, e.g. "The shopfront on Stoney Street". |

- **No named crops.** Every image in the model, hero, gallery, mosaic, uses
  **focal point only**, matching Tier 0's own approach: its images are served as
  same-ratio responsive WebP variants at different widths (§ file map), never a
  server-cropped different aspect ratio. `MenuItem` carries no photo at all (§11
  decision 7), which was the one property that would have wanted a fixed 1:1/3:2
  crop, so the default Image Cropper data type needs no named crops defined.
- Delivery format: ImageSharp's `?format=webp` at the responsive widths Tier 0
  already tuned (480/800/1168+). This is exactly why Tier 0 standardized on WebP,
  its numbers carry straight over to `GetCropUrl()` markup.
- Media tree folders: `Gallery/`, `Heroes/`.

## 10. Dictionary (UI text, en-GB)

Interface microcopy, the strings that aren't page content and aren't site facts,
and would otherwise be hardcoded in templates, lives in the **Dictionary**.

**Conventions:**

- Top-level dictionary items are **valueless parent namespaces** (`General`,
  `Navigation`, `Forms`, …), they exist purely to group their children and hold no
  value themselves.
- Child items are keyed **parent + dot + name**: `General.SiteName`,
  `Forms.EmailPlaceholder`.
- **One language: en-GB.** The install's default language is set to English (United
  Kingdom), replacing the out-of-the-box en-US, and every dictionary value is
  authored against it. Using the dictionary from day one means the Tier 7
  multi-language track only adds translations; no template changes.

**Starter set** (grounded in the actual Tier 0 strings):

```
General
├── General.SiteName          Clean Bean
├── General.SkipToContent     Skip to main content
└── General.CurrentlyClosed   the closed-banner message (shown when SiteSettings.showClosedBanner is on)
Navigation
├── Navigation.Menu           Menu        (mobile nav toggle, closed state)
├── Navigation.Close          Close       (mobile nav toggle, open state)
└── Navigation.Legal          Legal       (footer legal-nav aria-label)
Menu
├── Menu.Kcal                 kcal        (unit suffix after kilocalories)
├── Menu.Vegetarian           Vegetarian  (accessible label behind the V chip)
├── Menu.Vegan                Vegan       (accessible label behind the VE chip)
└── Menu.OrderForPickup       Order for pickup   (ordering CTA)
Forms
├── Forms.EmailPlaceholder    you@email.com
├── Forms.Join                Join        (newsletter submit)
└── Forms.Sending             Sending…    (async status region)
Search
├── Search.Placeholder        Search the menu…
├── Search.Action             Search
└── Search.NoResults          No results for "{0}".
Members
├── Members.LogIn             Log in
└── Members.LogOut            Log out
```

Templates read values with `Umbraco.GetDictionaryValue("General.SiteName")` (or the
localization service in code). Grow the tree by adding a new namespace parent the
same way, never a flat key without one.

**What does *not* go in the dictionary:** page content (document type properties),
site facts (`SiteSettings`, hours, address, contact details, tagline are data, not
microcopy), link text (Multi URL Picker / Single Link items carry their own names),
and Umbraco Forms labels and messages (managed per-form in the Forms designer).

## 11. Decisions & rationale

1. **Menu shape: one page + Library Elements, no routable item pages.** Tier 0
   renders the entire menu inline on `menu.html`, there are no per-item pages, and
   the model matches that instead of inventing them. `MenuItem` is the site's one
   "allow in Library" element type; item instances live in the Library under folders
   mirroring the menu (Menu → Food / Drinks / Specials → category folder). Library
   folders are organisational only, so the *rendered* structure, category order,
   icons, intro notes, item order, is authored on `MenuPage` as two Block Lists of
   `MenuCategory` blocks whose Element Picker references the Library items. One
   item, referenced everywhere it appears (menu page, `MenuTeaser`/`MenuCards`
   blocks, the pickup-ordering feature, the "Today's Menu" Delivery API) with zero
   duplication, and full first-class content behavior (reference tracking,
   scheduling, rollback, permissions) because Library elements are content nodes
   without routing. Tier 0's `#food-heading`/`#drinks-heading` anchors map onto the
   two lists; menu search results deep-link to those category anchors.
2. **Block-grid-first, one vocabulary, and one composition that grants it.**
   Home, About, Content (the general composed page, covering Sections/legal/
   Gallery), Member Perks, and Not Found all compose the same Page Builder Grid,
   via one shared `PageContentComposition` (§5.5) rather than a hand-declared
   property per type, per the repo owner's direction, Home is not a special case
   with fixed bands, and it shares `PageHeaderComposition` with every other
   composed page rather than carrying a header property of its own: every
   block-grid page has exactly the same two composed concerns, a header and a
   body. The home bands (`Hero`, `Intro`, `MenuTeaser`, `AboutBand`, `Gallery`,
   `Newsletter`) therefore join the vocabulary as first-class blocks, and the
   visit/newsletter pairing falls out of the grid naturally (two 6-column blocks)
   instead of needing a combined block. Heroes and CTA banners are blocks, not
   compositions, for the same reason.
3. **Where blocks are the wrong tool, and where consistency wins anyway.**
   `ContactPage` stays structured because its content *is* structured (form,
   directions, settings-driven cards/hours/map, a grid would just be ceremony
   around fixed sections). Legal prose and the gallery/sections/404 pages were
   originally modeled on a separate Block **List** (`contentSections`), the
   argument was that linear prose wants a list, not a grid. Per the repo owner's
   direction that split is folded away: there is now one `ContentPage` type
   (renamed from `LandingPage` once the old Block-List `ContentPage` retired),
   composed on the same shared `pageContent` Block Grid as every other composed
   page via `PageContentComposition` (§5.5), and `NotFoundPage` joined it too. A
   block-grid page reads perfectly well as linear prose, sections are simply
   placed one after another at full (12-column) width, and one Block Grid
   vocabulary across every composed page, legal and 404 pages included, beats the
   marginal editing-experience benefit of a second editor. The `ContentSection`
   element (§7.2) that powered prose in the old Block List now lives directly in
   the Page Builder Grid's vocabulary (§8), alongside `Faq` and `Cta` which were
   already shared between the two editors before this change. The Content
   Sections Block List data type itself is retired, it had no consumers left
   once `ContentPage` and `NotFoundPage` both moved to the grid. `Gallery`'s own
   `items` property stays a nested Block **Grid** of its own regardless of where
   the `Gallery` block itself is placed, which is what gives its photos
   column/row spans a plain list never could.
4. **Icons.** A single **Icon dropdown mapping to icon partials**: keeps the
   hand-drawn SVGs inline (palette classes and `aria-hidden` intact), keeps editors
   out of raw SVG, and the icon set is a closed, designed set. Not media picks (loses
   inline styling), not raw SVG strings (unsafe, uneditable).
5. **Media.** Extend the built-in `Image` type rather than adding a custom media
   type; focal point only, no named crops anywhere in the model, Tier 0's own
   images are same-ratio responsive WebP variants, never server-cropped to a
   different aspect (§9).
6. **Navigation.** The top nav is tree-driven from Home's children.
   `NavigationComposition` gives every page `umbracoNaviHide` (legal pages, 404,
   Search, auth/member utility pages, Site Settings are hidden) and `subMenuLinks`,
   a Multi URL Picker whose internal links carry **anchor support**, covering
   Menu → `#food-heading` / `#drinks-heading` and Contact → `#location-heading` /
   `#opening-times-heading`. Brand (the static brand-lab file) survives via
   `SiteSettings.additionalNavLinks` appended after the tree items; the footer legal
   nav is `SiteSettings.legalLinks` so its order stays explicit. "Log in" renders
   from the membership state (log in / account), not the nav model.
7. **`MenuItem` carries nothing Tier 0 doesn't render.** An earlier pass gave
   `MenuItem` a photo, a rich-text description, and an allergen-tags property (plus
   the page-level `Allergen Key` legend they implied), on the theory that a real
   menu would eventually want them. Per the repo owner's direction, that's gone:
   `MenuItem` now mirrors Tier 0's `menu.html` rows exactly, name (the element
   name itself), `price`, `kilocalories`, `kilocalorieNote`, `dietaryTag`, and
   nothing else. If a genuine future need for item photos/descriptions/allergens
   shows up, add it then; don't model it speculatively. Not every field Tier 0
   lacks gets this treatment, though, **barista bios** and **daily specials** stay
   as deliberate additions beyond Tier 0 (they model real content the site
   conceptually needs, About's team, a specials band, that Tier 0 just never
   built out), modeled here as ordinary fields/blocks, this doc models the end
   state only, not how the build gets sequenced to reach it.
8. **Where text lives.** Four homes, checked in this order: page content →
   document type properties; site-wide *facts* (hours, address, contact details,
   tagline) → `SiteSettings`; interface *microcopy* that would otherwise be
   hardcoded in templates (labels, toggles, aria text, unit suffixes, placeholders,
   status messages) → the Dictionary under the §10 convention (valueless parent
   namespaces, dot-prefixed child keys, en-GB); genuinely structural markup (the
   cup-mark SVG, layout) → templates and partials. If a string fails the "would an
   editor ever change this per-page?" test but an editor might still change it
   site-wide, it's dictionary, not hardcode.
9. **Daily specials are scheduled menu items, not a content type.** A special *is* a
   menu item, priced, kcal'd, tagged, so it reuses `MenuItem` wholesale: instances
   live in the Library's `Specials/` folder and carry a **publish window** (native
   scheduled publish/unpublish, live at opening, gone at close). No `Special`
   element type, no `SpecialPage`/`SpecialsListingPage` routable types, and
   deliberately **no Umbraco Workflow**, scheduling is the editorial feature this
   site showcases, and pickers resolving only published elements means an expired
   special disappears from the menu band, home blocks, and the Delivery API feed
   automatically. If a dedicated `/specials/` URL is ever wanted, it's a
   `ContentPage` node with a `MenuCards` block, still no new types.
10. **Gallery is a block, not a page type.** The original model gave the gallery its
    own `GalleryPage` document type with a fixed `photos` Multiple Image Media
    Picker, a special case that only existed because Tier 0's gallery happened to
    be a whole page. That page is really just a photo grid, and a photo grid is
    exactly what a block is for: the `Gallery` block (§7.3) carries a title, an
    optional "view full gallery" link, and an `items` property of `GalleryItem`
    blocks (§7.2) each spanning 1 to 12 columns and 1 to 2 rows, rendered with CSS grid.
    The same block, unchanged, is the home page's four-photo teaser (a same-size
    row of items, `link` set) and the Gallery page's full mosaic (mixed spans, no
    `link`), one definition instead of a `GalleryTeaser` block plus a
    `GalleryPage` type duplicating the same photo-grid idea two different ways.
    The Gallery *page* itself is now an ordinary `ContentPage` (§4.5) holding one
    `Gallery` block, the same as any other prose page, removing a routable type
    and its template entirely.

## 12. Sources

- [Umbraco 18 Release, the Elements feature & Library section](https://umbraco.com/blog/umbraco-18-release/)
- [Umbraco 18 Release Candidate, Elements, Element Picker](https://umbraco.com/blog/umbraco-18-release-candidate/)
- [Content Types and Structure, Umbraco Docs](https://docs.umbraco.com/umbraco-cms/model-your-content/content-types-and-structure)
- [Default Data Types, Umbraco Docs](https://docs.umbraco.com/umbraco-cms/model-your-content/content-types-and-structure/data/data-types/default-data-types)
- [Built-in Property Editors, Umbraco Docs](https://docs.umbraco.com/umbraco-cms/model-your-content/property-editors/built-in-umbraco-property-editors)
- [Block Editors, Umbraco Docs](https://docs.umbraco.com/umbraco-cms/fundamentals/backoffice/property-editors/built-in-umbraco-property-editors/block-editor)
- [Block Grid, Umbraco Docs](https://docs.umbraco.com/umbraco-cms/fundamentals/backoffice/property-editors/built-in-umbraco-property-editors/block-editor/block-grid-editor)
- [Image Cropper, Umbraco Docs](https://docs.umbraco.com/umbraco-cms/fundamentals/backoffice/property-editors/built-in-umbraco-property-editors/image-cropper)
- Default Data Types reference
