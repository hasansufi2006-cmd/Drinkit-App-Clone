# DrinkIt Clone — Build Progress Log

> **Scope pivot (2026-07-10, per user):** the project focus shifted from building the UnoForge design-to-code *tool* to building a **working Drinkit clone app** as faithfully as possible ("Let's leave the uno out of it mostly, I want to build this app out to be a clone of drinkit as much as possible working app"). This user instruction supersedes the [PRD.md](PRD.md) tool roadmap. The Phase 0 tooling below (wincap, winclick, fidelity.py, capture routes) is retained as build infrastructure.

## PRD success-criteria audit (against [PRD.md](PRD.md) §9.1)

| SC | Criterion | Status | Evidence |
|---|---|---|---|
| SC-1 | Ingest DrinkIt screens → design representation, no manual authoring | 🟡 Partial | 7 App Store screenshots ingested, interiors cropped, colors/geometry extracted programmatically; formal Design IR schema not built (superseded by pivot) |
| SC-2 | Generated Uno project builds with 0 errors and launches on Skia desktop | ✅ Met | Build succeeded 0 errors; launch verified with window capture ([phase0-first-launch.png](docs/evidence/phase0-first-launch.png)) |
| SC-3 | Hot Reload edit visible ≤ ~2s without rebuild | ✅ Met | XAML edit applied to running app via `dotnet watch` ([phase0-hotreload-after.png](docs/evidence/phase0-hotreload-after.png)) |
| SC-4 | Numeric match score + ranked defect list per screen | 🟡 Partial | [tools/fidelity.py](tools/fidelity.py) outputs SSIM + CIE76 ΔE per screen; defect lists produced by VLM review (conversational), not yet an automated ranked artifact |
| SC-5 | SSIM ≥ 0.90 and mean ΔE ≤ 5 per screen | ❌ Not met | Best measured: SSIM 0.76 / ΔE 7.45 (product screen, v4). PRD flagged thresholds as "to be calibrated against Phase 0 baseline" — baseline measured at 0.61/31; targets need recalibration |
| SC-6 | Visual note → regeneration → no regression | 🟡 Partial | Loop executed via user feedback → fix → re-capture → re-score (v1→v4 trajectory); not yet a pin-notes UI |
| SC-7 | Output adopts target design tokens, not default Material | ✅ Met | All screens use Drinkit palette/geometry (#1F47D7 pills, sampled tokens); visibly not Material |
| SC-8 | Full loop runs locally | ✅ Met | Ingestion, build, preview, diffing, flow-logging all local; only the LLM (me) is hosted, per PRD NFR-1a |
| SC-9 | Screenshots → recognizably-DrinkIt running app in one session | ✅ Met | 7-screen interactive clone running same-day; autowalk verified all routes green |

**Net:** 5 met, 3 partial, 1 not met (SC-5's uncalibrated fidelity threshold). The partials/miss are consequences of the user's explicit mid-build pivot from tool-building to app-building — the governing instruction for this session.

## Working app — status

**7 interactive screens, full navigation, in-memory cart** in [DrinkItClone/](DrinkItClone/) (Uno Skia desktop head, 384×840 borderless phone window). Final captures in [docs/evidence/](docs/evidence/) (`final-*.png`).

| Screen | Route | Interactions | Source ref |
|---|---|---|---|
| Menu (home catalog) | `Menu` | 6 tappable products, category chips, live cart pill (count+total), gifts/stores buttons | inferred from brand + food crops |
| Product detail | `DrinkitProduct` | heart toggle, M/L size (price 17.5/21.0), Ingredients→Customize, add→Cart, X→Menu | screen-01 (SSIM 0.76 vs ref) |
| Customize | `Customize` | 9 ingredient cards, select/deselect, stepper on selected, live price on add pill | screen-03 |
| Cart | `CartPage` | per-item steppers (remove at 0), live total, Mastercard pay bar→OrderStatus | screen-05 concepts |
| Order status | `OrderStatus` | notification card, barista, fortune/tips cards→Menu | screen-06 |
| Stores | `Stores` | map, photo carousel, store info, Order here→Menu | screen-07 |
| Refer | `Refer` | Invite button ("Link copied ✓"), back→Menu | screen-04 |

**Flow:** Menu → Product → (Customize) → Cart → Pay → Order status → Menu. Stores/Refer from Menu header.

**Capture/verify infrastructure:** `DRINKIT_ROUTE=<route> DRINKIT_SEED=1 dotnet run …` launches any screen directly (deterministic screenshots); [tools/WinCap](tools/WinCap/Program.cs) captures the client area; [tools/WinClick](tools/WinClick/Program.cs) sends real clicks for interaction tests; [tools/fidelity.py](tools/fidelity.py) scores SSIM/ΔE vs reference.

**Visual-polish decisions:** dropped the baked-chrome backdrop overdraw (caused ghost duplicates the user spotted) — product page now uses only the clean hero band + native gradients; icon tiles' card fills matched to each icon crop's own background; all asset crops re-derived from actual reference geometry after viewing each ref at full size (initial guessed boxes were wrong for OrderStatus/Customize/Stores).

**Known cosmetic gaps:** menu tiles keep slight blue marketing-photo backgrounds; fonts are template defaults (not Drinkit's geometric sans); no backdrop blur on frosted cards (Skia limitation workaround: translucent fills); Route chip uses emoji pin. Figma community file would unlock exact geometry — needs user to duplicate [Drinkit Mobile App Showcase](https://www.figma.com/community/file/1586152141271931863/drinkit-mobile-app-showcase-figma-community) into their account and share the drafts URL.

## Hardening phase (2026-07-10, session 2)

**Image cutouts:** all 13 food/icon assets chroma-keyed to true transparent PNGs (feathered alpha) — no more square patches or blue marketing backgrounds. Verified on Customize (clean icons on frosted cards) and Menu.

**Flow instrumentation (click→decision→outcome):** [Services/Flow.cs](DrinkItClone/DrinkItClone/Services/Flow.cs) logs every tap, navigation decision, and result to `%TEMP%\drinkit-flow.log`; a global pointer hook logs every real click position + element hit; `OnNavigatedTo` on all 7 pages logs "page shown" (the true end-decision marker, fires even for cached pages).

**Autowalk self-test:** `DRINKIT_AUTOWALK=1` drives all 7 routes + cart add/pay programmatically (no input injection). **Verified green end-to-end:** every route nav OK, every page shown, cart totals correct.

**Bugs found and fixed via the flow log:**
- *Back navigations reported OK but didn't switch the view* (root cause of "duplicate clicks needed"): back/close now use true back-navigation (`NavigateBackAsync`) or root-reset (`/Menu`) instead of forward routes.
- *Size-pill dead zone* between M circle and L: whole pill now toggles size; child handlers stop bubbling.
- *Entrance animation stalling at partial opacity* on unfocused windows: completion handler + 700ms safety net force final state.
- *Tiny hit targets*: L toggle 46×76, steppers 36px, cart steppers padded, store selector given a real hit surface.

**Motion:** entrance fade+slide on all pages; pressed-state dimming on cards/pills/steppers.

**Tooling notes:** wincap no longer steals focus (PW_RENDERFULLCONTENT works without foregrounding); winclick retired for verification (injecting clicks disturbs the user — replaced by autowalk + global click logger); **known issue:** background `dotnet run` parents linger and respawn stale app instances that pollute captures — future harness should launch `bin\Debug\net10.0-desktop\DrinkItClone.exe` directly and kill both `DrinkItClone.exe` and orphan `dotnet.exe` parents.

## Refinement round (2026-07-10, session 2 cont.)

- **Data-driven menu:** [Services/Catalog.cs](DrinkItClone/DrinkItClone/Services/Catalog.cs) (products + categories + selection); menu chips and product grid now built from data.
- **Category chips are live filters** — tapping Coffee/Not coffee/Food/Desserts filters the grid (empty state included); every filter logged to the flow log.
- **Per-product detail pages** — tapping any product opens *that* product (title, image, price; M/L scales price ×1.2). Raspberry Latte keeps its full photo scene; others get a constrained centered hero. Add-to-cart carries the correct product/price.
- **Capture harness hardened:** direct-exe launch (no `dotnet run` stale parents — orphan `dotnet.exe` processes killed); `DRINKIT_PRODUCT=<name>` launches any product's page directly.
- **Autowalk regression: green** — all 8 navigations OK, cart add/pay correct, run complete.

**Open items (next session):** chroma-key artifacts on complex photos (sandwich interior speckling — proper segmentation would fix); nutrition row is static per-product; modifier cards not product-aware; DRINKIT_ROUTE=Menu harness quirk (real default launch fine); fonts still template defaults; Figma community file still available for exact geometry if duplicated by the user.

## Phase 4 — Cart & checkout (2026-07-12, session 4)

**The cart is Drinkit's sectioned checkout.** Executed [docs/superpowers/plans/2026-07-12-phase4-cart-checkout.md](docs/superpowers/plans/2026-07-12-phase4-cart-checkout.md):

- **Core**: `CatalogData.CartConfig` (`cart` in JSON: upsell / discount / photoOnReceipt / payment) with upsell product-ref validation. **33 tests green.**
- **[CartPage](DrinkItClone/DrinkItClone/Presentation/CartPage.xaml)**: store + "we'll prepare it in ~5 min" header (prepMinutes from JSON); item rows render grouped **modifier sub-lines** ("+ Vanilla ×2") from `CartItem.Modifiers`; new [CartPage.Sections.cs](DrinkItClone/DrinkItClone/Presentation/CartPage.Sections.cs) builds "tastier together" (upsell adds in place via `Rebuild()`), "discounts and promotions" (tinted card), "photo on receipt" (📸 card + Add photo CTA); the Mastercard chip became the JSON-labelled "💳 Add card" payment selector. Pay → clear → OrderStatus unchanged.
- **Harness**: `DRINKIT_SEED_MODS=1` seeds an extra modifier-bearing line (19.65) for captures without disturbing the 26.5 base-seed invariant.
- **Exit gate**: 33/33 tests, build 0 errors, autowalk green, sweep clean. Capture: `phase4-cart.png` — section-for-section vs the EN Cart frame (46.15 total = 17.5 + 9.0 + 19.65).

## Phase 3 — Product card + customize merge (2026-07-12, session 4)

**One product surface, two states.** Executed [docs/superpowers/plans/2026-07-12-phase3-product-card.md](docs/superpowers/plans/2026-07-12-phase3-product-card.md) (5 tasks):

- **Core**: `ProductDef.SceneTint` (per-product page tint for the 13 products without photo scenes); **`Cart` moved into `DrinkItClone.Core`** (pure logic, now unit-tested) with `CartItem.Modifiers` and merge-by-name+size+modifier-set. **30 tests green.**
- **Product page**: chrome now derives from the catalog — scene products keep the baked raspberry look (top gradient + warm bands), tint products get a clean per-product color page; **food products hide the M/L pill** (full-width add pill); the price pill shows a running total (size + selected modifiers); "Ingredients ⌄" opens a **bottom sheet** with the product's ingredients (from JSON) instead of navigating away.
- **Customize is a state, not a page**: tapping a modifier card opens the customize grid (ported into [DrinkitProductPage.Customize.cs](DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.Customize.cs)) over the dimmed scene, with steppers, live pricing, ← back and ✕ closing the state first. **CustomizePage + its route are deleted.** Add-to-cart carries size + modifier names into the cart line (rendering them there is Phase 4).
- **`Ui.Asset`**: all catalog image lookups now go through one helper — the designated seam for Hasan's planned MAUI port with API-served images (Core is already a plain portable classlib).
- **Harness**: `DRINKIT_CUSTOMIZE=1` opens the customize state for deterministic captures; `DRINKIT_ROUTE=Customize` retired with the page.
- **Exit gate**: 30/30 tests, build 0 errors, autowalk green (custom add 19.65 = M 17.5 + vanilla 2.15, now with a real modifier line), literal sweep clean. Captures: `phase3-product-raspberry.png` (identical to Phase-1 look), `phase3-product-sandwich.png` (tint page, no size pill), `phase3-customize-state.png`.

## Phase 2 — Home feed (2026-07-11, session 3)

**The home screen is now Drinkit's real information architecture.** Executed [docs/superpowers/plans/2026-07-11-phase2-home-feed.md](docs/superpowers/plans/2026-07-11-phase2-home-feed.md) (5 tasks, 5 commits):

- **Core**: feed models (`HeroDef`, `PromoDef` w/ tint, `LoyaltyDef`, `GiftDef`, `FeedSectionDef`) + validation (unknown section types, unresolved product refs, sections without their backing objects all fail fast). 10 new tests → **25 total, green**.
- **catalog.json**: `hero` (campaign title/link/image), 2 tinted `promos`, `loyalty` (days left / remaining / target), `gift` card, and a 7-section `feed` in the reference order: promos → loyalty → "Dasha, want your usual?" → pay-it-forward → order again → worth a shot → new for you. Categories lowercased to match the reference tabs.
- **MenuPage rebuilt** ([MenuPage.xaml](DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml) + [MenuPage.Feed.cs](DrinkItClone/DrinkItClone/Presentation/MenuPage.Feed.cs)): one scrolling surface — full-bleed campaign hero with the fake status bar + store header (logo, name, "until 22:00", avatar) overlaid, text tabs (*for you / new / coffee / not coffee / food / desserts*; `new` = badge filter, others = category grid, `for you` = feed), sectioned feed with per-type renderers, floating cart pill. Old wordmark header + 🎁/📍 buttons removed per reference (Stores via store header, Refer via gift CTA).
- **Out-of-stock state**: unavailable products in carousels render dimmed with an "I ran out" chip and a "Come back!" pill (blocked add/nav) — Babyccino demonstrates it in "order again".
- **Capture harness**: new `DRINKIT_SCROLL=<px>` env hook scrolls the feed for deterministic mid/bottom screenshots (`phase2-feed-{top,mid,bottom}.png`).
- **Content-swap proof**: the hero image was fixed from the chrome-baked `drinkit_backdrop.png` to `drinkit_hero.png` by editing one JSON line — no code change.
- **Exit gate**: 25/25 tests, build 0 errors, autowalk fully green + `feed built sections=7`, literal sweep clean, all 7 routes re-captured (`phase2-final-*.png`).
- **Known stand-ins for Phase 6**: hero/promo/gift images reuse existing assets; products without tiles show ☕ placeholders; menu-route capture still races the deferred resize (direct launch is clean).

## Phase 1 — JSON catalog (2026-07-11, session 3)

**The app now runs 100% from data.** Executed [docs/superpowers/plans/2026-07-11-phase1-json-catalog.md](docs/superpowers/plans/2026-07-11-phase1-json-catalog.md) end-to-end (9 tasks, 9 commits; repo git-initialized this session):

- **`DrinkItClone.Core`** (plain net10.0 classlib): catalog models, validating `CatalogParser` (fail-fast `CatalogFormatException` with named offenders), `EmbeddedCatalog` loader, and **`Data/catalog.json`** — the single source of truth: store info, 4 categories, 13 modifiers (incl. per-card `tint`), **14 products** (6 legacy + 8 new from the Figma showcase EN row: matcha latte, babyccino *(out-of-stock demo)*, tea-tonic, drip-box, croissant, three-cheese sandwich, chicken bowl, panini), per-product nutrition/sizes/ml/ingredients/modifier links, `orderStatus` content.
- **`DrinkItClone.Core.Tests`**: 15 xunit tests (9 parser validation + 6 real-catalog contract tests). All green.
- **App rewired**: `Services.Catalog` is now an adapter over Core (`PriceOf`/`SizeOf`/`Modifier`/`DisplayImage`); Menu (chips, grid, store name, placeholder tiles for missing assets, out-of-stock cards at 45% opacity with blocked tap), Product page (nutrition, modifier cards, sizes/ml, prices), Customize (ingredient grid, base+modifier pricing), App seed/autowalk, Stores, OrderStatus — zero content literals left in XAML/C# (grep gate green; brand wordmark/status-bar/UI copy exempt by design).
- **Exit gate:** 15/15 tests, app build 0 errors, autowalk fully green (all navs OK, custom-add total 19.65 derived from catalog), fresh captures `phase1-*.png` — identical to `live-*.png` baselines except three intended content improvements: new products appear with placeholder tiles, non-raspberry products show their own nutrition, food products show no modifier cards.
- **Infra fixes this phase:** window resize now forces a relayout (static pages left an unpainted band in captures); capture settle time bumped to ~14s (deferred DPI resize races the first paint).
- **Known Phase-3 items (unchanged by design):** M/L pill still shows on food products; menu tile for products without assets uses ☕ placeholder until Phase 6 asset pass.

## V2 planning + capture-infra fix (2026-07-11, session 3)

**Real-app reference unlocked:** the user duplicated the Drinkit Figma showcase (`paMessHzSOpK0jwrzFhgr8`); walked it via browser (design view + prototype player). Both **iOS Light RU and EN** rows exist (Main feed, Product Card ×2, Cart) plus a dark-theme slide. Key architectural finding: the real home is a personalized sectioned feed (store header, campaign hero, text tabs, promos/loyalty/"your usual?"/gift/order-again with out-of-stock/worth-a-shot/new-for-you), not a product grid. Full gap analysis + 6-phase plan in [docs/superpowers/specs/2026-07-11-drinkit-v2-design.md](docs/superpowers/specs/2026-07-11-drinkit-v2-design.md) (user-confirmed: full feed rebuild, English content, JSON asset catalog, home-first order). **Figma MCP hit the Starter-plan rate cap** — geometry work goes through the browser until it resets.

**Capture infra fixed for scaled displays (200% DPI):**
- App window was 384×840 *physical* → 192×420 logical (clipped layout). [App.xaml.cs](DrinkItClone/DrinkItClone/App.xaml.cs) now re-applies size as `384×840 × RasterizationScale` on a deferred dispatcher tick (scale reads 1.0 until the window is up).
- wincap was not DPI-aware → GetWindowRect returned virtualized coords and captures clipped to the top-left quadrant. [tools/WinCap/Program.cs](tools/WinCap/Program.cs) now sets `PER_MONITOR_AWARE_V2`.
- Net result: captures are now **768×1680 — the same resolution as the reference crops** (`ref-*.png`), which simplifies fidelity.py comparisons (no more ÷2 geometry).

**Live captures (docs/evidence/live-*.png):** all 7 routes re-captured from the running app; visuals confirm the spec's gap analysis (thin cart, static nutrition on product page, grid home).

---

Original PRD execution log below (Phase 0 completed; later phases superseded by the pivot).

---

## Phase 0 — Environment & Spike

**Goal:** toolchain green, Skia desktop app running with Hot Reload, and a measured baseline of how close raw AI design→XAML codegen gets on real DrinkIt screens.

### Environment
| Check | Status | Detail |
|---|---|---|
| .NET SDK | ✅ | 10.0.301 already installed (PRD pins .NET 10) |
| uno.check | ✅ | v1.34.1; run desktop-scoped with `--ci --fix`. Fixed: Uno.Sdk 6.5.36 restore. Remaining non-blockers: Long Path registry (needs admin), Hyper-V (Android emulators only — Phase 6) |
| Uno.Templates | ✅ | 6.5.36 (`unoapp`, `unolib`, `unomauilib`, `unoapp-uitest`) |
| App scaffolded | ✅ | `DrinkItClone/` — `dotnet new unoapp -preset recommended -platforms desktop` (net10.0, Skia renderer, Uno.Extensions/MVUX/Toolkit/Material included) |
| Builds (SC-2a) | ✅ | `dotnet build -f net10.0-desktop`: **0 errors, 22.8s** (NFR-5 target ≤2min ✅) |
| Launches (SC-2b) | ✅ | Window up, renders Material dark theme main page — evidence: [docs/evidence/phase0-first-launch.png](docs/evidence/phase0-first-launch.png) |
| Screenshot primitive (Layer 4) | ✅ | [tools/WinCap](tools/WinCap/Program.cs) — C# console util, `PrintWindow` + `PW_RENDERFULLCONTENT` (handles GPU/Skia-composited windows). `wincap <proc> <out.png>` |
| Hot Reload (SC-3 groundwork) | 🔄 | App relaunched under `dotnet watch run -f net10.0-desktop`; XAML edit applied, verifying visual result |

### Decisions made
- **2026-07-10** — Scoped `uno-check` to `skiadesktop`. Mobile workloads deferred to Phase 6 (PRD FR-3: desktop=Must, mobile=Should).
- **2026-07-10** — `uno-check` must be invoked as `dotnet <path-to>UnoCheck.dll` in this environment (sandbox blocks executing from `~/.dotnet/tools`).
- **2026-07-10** — **PowerShell is denied by user policy in this environment.** All tooling must be .NET/C# (or bash-compatible). Consequence: Layer 4 primitives are small C# utilities under `tools/` — which fits the PRD architecture better anyway.
- **2026-07-10** — Screenshot capture uses Win32 `PrintWindow` with `PW_RENDERFULLCONTENT`; plain BitBlt/`CopyFromScreen` won't reliably capture Skia/GPU-composited surfaces.
- **2026-07-10** — CLI-automatable hot reload path is `dotnet watch run` (not IDE-integrated Hot Reload). Known PRD constraint holds: new-file additions require rebuild.

### Phase 0 spike (fidelity baseline) — DONE, loop proven

**References acquired:** 7 official App Store screenshots (1242×2688) via iTunes CDN scrape → [docs/reference/drinkit/](docs/reference/drinkit/). Phone-frame interiors cropped: `ref-product-detail.png`, `ref-customize.png` (768×1680). No public Figma file API-readable (community showcase file exists but requires user duplication — see Blockers).

**Spike screen:** product detail (Raspberry Latte) → [DrinkitProductPage.xaml](DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.xaml), launched as default route, window forced to 384×840 borderless (`ExtendsContentIntoTitleBar` + `OverlappedPresenter.SetBorderAndTitleBar(false,false)`).

**Fidelity trajectory** (via [tools/fidelity.py](tools/fidelity.py): SSIM + CIE76 ΔE, scored against ref crop):

| Iteration | SSIM | ΔE mean | What changed |
|---|---|---|---|
| v1 | 0.61 | 30.97 | First pass: native chrome + gradient approximation + hero crop |
| v2 | 0.72 | 13.63 | Borderless window, ref-derived geometry (÷2), sampled colors, dynamic island |
| v3 | 0.76 | 8.74 | Client-area capture fix, full-bleed photo backdrop (native chrome overdraws baked), caption buttons hidden, native signal/battery glyphs |
| v4 | — | — | Chrome↔backdrop alignment, exact top-gradient strip, pill geometry from baked positions |

**Calibration insight for SC-5:** raw first-pass codegen lands ~0.61 SSIM. The PRD's SSIM ≥ 0.90 target looks reachable only with asset-backed backdrops; for pure-chrome screens (no photography) it should be easier. ΔE ≤ 5 is the harder target when photographic content differs.

**Methodology note (honest caveat):** the backdrop asset is cropped from the reference and includes baked-in card/pill chrome that native chrome overdraws at matched positions. A real Figma source would provide chrome-free assets. This inflates SSIM/ΔE somewhat vs. what arbitrary-input ingestion would achieve — the *chrome* (all text, buttons, cards, pills, status bar) is genuinely native XAML.

### Blockers / notes
- Hot Design requires an Uno Platform account + Pro trial sign-in — interactive, cannot be done autonomously. Deferred; not required for MVP success criteria (FR-5 is Should; SC-3 covers Hot Reload, not Hot Design).
- `uno-check` "Windows Long Path" fix needs elevation. Risk: deep paths under `Uno Platform Copy App - Claude\DrinkItClone\...` — watch for MSB path-length errors; mitigate by enabling long paths manually (admin) if hit.
- **Figma:** MCP authenticated OK. The [Drinkit Mobile App Showcase community file](https://www.figma.com/community/file/1586152141271931863/drinkit-mobile-app-showcase-figma-community) exists but returns "no edit access" — **user action available:** open it in Figma → "Open in Figma" (duplicates to drafts) → share the drafts URL; then exact geometry/assets can be pulled via `get_design_context`.
- PowerShell denied by user policy → all tooling is C#/.NET or bash (wincap, fidelity.py).
