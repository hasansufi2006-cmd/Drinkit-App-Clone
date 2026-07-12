# DrinkIt Clone v2 — "Feels like Drinkit" Design

**Date:** 2026-07-11
**Status:** Draft for user review
**Supersedes:** the v1.1 flat-grid app described in [PROGRESS.md](../../../PROGRESS.md) (7 screens, static grid home, thin catalog)
**Reference source of truth:** the duplicated Figma community file *Drinkit Mobile App Showcase* (`paMessHzSOpK0jwrzFhgr8`), specifically the **iOS Light EN** row (Main, Product Card ×2, Cart), plus the existing App Store reference crops in [docs/reference/drinkit/](../../reference/drinkit/). A dark-theme slide exists in the same file (stretch goal).

## 1. Goal

Evolve the working v1.1 clone into an app that **runs and feels like the real Drinkit app** — same information architecture, same surfaces, same tone — while becoming **less hardcoded than today**: all content (products, feed sections, promos, modifiers, store info) lives in a JSON catalog asset, so the menu and home feed can be changed without touching XAML or C#.

**Decisions locked with the user (2026-07-11):**
- Full home-feed rebuild (all sections, not a subset)
- English content, matching the "iOS Light EN" reference row
- JSON asset catalog as the content store
- Phase order: data foundation → home feed → product card → cart → feel → fidelity

### Non-goals
- Real backend, accounts, payments, or push notifications (all simulated locally, as today)
- Pixel-perfect SSIM ≥ 0.90 on photographic screens (tracked, not gating)
- iOS/Android heads (desktop Skia head remains the target; window 384×840)

## 2. What the real app is (gap analysis)

| Surface | Real Drinkit (from Figma showcase) | Our v1.1 today | Gap |
|---|---|---|---|
| Home | Personalized sectioned **feed**: store header (logo, store name, "open till HH:MM", avatar) → full-bleed seasonal campaign hero + "More" → text category tabs (*for you / new / coffee / not coffee*) → promo cards with Apply → kitbox loyalty progress card → "Dasha, want your usual?" carousel → "pay it forward" gift card → "order again" (incl. out-of-stock "I ran out" / "Come back!") → "worth a shot" compact cards → "new for you" big photo cards | Static 2-col grid, pill chips, wordmark header | **Architectural** |
| Product card | Full-bleed photo scene; name top-center, ✕ close; per-product nutrition row (caffeine/kcal/protein/fats/carbs); "Ingredients ⌄" chip; frosted modifier carousel; M (350 ml) / L pill + `+ 460 ₽` price pill. **Customize is the same card** with a modifier grid + steppers over the same scene | One-off page; static nutrition (sandwich claims 100 mg caffeine); modifiers not product-aware; M/L on food; separate green Customize page | **Structural** |
| Cart | Store + prep-time header ("~5 min"); items with size/ml and per-item modifier lines; "tastier together" upsell carousel; "discounts and promotions" section; "photo on receipt" card; payment method selector ("Add card"); Pay button with total | Items + steppers + Mastercard pay bar | **Missing sections** |
| Feel | Geometric sans typography; frosted glass; soft motion; dark theme exists | Template default fonts; translucent fills (no blur); basic fade/slide | **Polish layer** |
| Content | Everything data-driven per store/user | 6 products in a C# array; nutrition/modifiers baked into XAML | **Hardcoding** |

Screens we keep that the showcase doesn't cover (from App Store refs): Order Status, Stores, Refer. They stay, restyled to match the new visual system in later phases.

## 3. Architecture

### 3.1 Content: JSON asset catalog

One embedded asset `Assets/data/catalog.json`, deserialized once at startup by `CatalogService`. Everything the UI shows comes from it:

```jsonc
{
  "store": { "name": "Poklonka Place", "openUntil": "19:00", "prepMinutes": 5 },
  "hero":  { "title": "Warming you up", "linkText": "More", "image": "hero_winter.png" },
  "categories": ["for you", "new", "coffee", "not coffee", "food", "desserts"],
  "modifiers": [
    { "id": "raspberry-topping", "name": "Raspberry topping", "price": 0.5, "icon": "mod_raspberry.png" }
  ],
  "products": [
    {
      "id": "raspberry-latte",
      "name": "Raspberry Latte with Cheese Foam",
      "categories": ["coffee", "for you"],
      "kind": "drink",                          // drink | food — drives size row visibility
      "sizes": [ { "id": "M", "ml": 350, "price": 17.5 }, { "id": "L", "ml": 450, "price": 21.0 } ],
      "nutrition": { "caffeineMg": 100, "kcal": 395, "proteinG": 11.1, "fatsG": 27.4, "carbsG": 22.7 },
      "ingredients": "milk, espresso, raspberry purée, cheese foam",
      "tileImage": "tile_raspberry_latte.png",   // transparent cutout for cards
      "sceneImage": "scene_raspberry_latte.png", // full-bleed product-page scene (optional)
      "sceneTint": "#4A5A3A",                    // fallback hero band color when no scene
      "modifierIds": ["raspberry-topping", "cheese-foam", "espresso-shot"],
      "available": true,
      "badges": ["new"]
    }
  ],
  "promos": [
    { "id": "friend-drink", "title": "Any drink for 1 ₽ for an invited friend", "image": "promo_hand.png", "cta": "Apply" }
  ],
  "loyalty": { "title": "kitbox with gifts", "daysLeft": 29, "remaining": 2396, "target": 5000 },
  "feed": [
    { "type": "promos" },
    { "type": "loyalty" },
    { "type": "productCarousel", "title": "Dasha, want your usual?", "productIds": ["matcha-latte", "syrniki", "latte", "croissant"] },
    { "type": "gift", "title": "pay it forward", "cardTitle": "Gift for a friend", "cta": "Give a gift" },
    { "type": "productCarousel", "title": "order again", "productIds": ["babyccino", "croissant", "three-cheese-sandwich"] },
    { "type": "compactList", "title": "worth a shot", "productIds": ["drip-box", "tea-tonic"] },
    { "type": "bigCards", "title": "new for you", "productIds": ["chicken-bowl", "panini"] }
  ],
  "cartUpsell": { "title": "tastier together", "productIds": ["croissant", "syrniki", "sandwich"] }
}
```

Rules:
- **No prices, nutrition, names, section titles, or product-modifier mappings anywhere in XAML or C#.** If it's content, it's in the JSON.
- `kind: "food"` products get no size row and no caffeine stat (nutrition entries with null are hidden).
- `available: false` renders the out-of-stock card state ("I ran out" / "Come back!") and blocks add-to-cart.
- Prices are **explicit per size** (no ×1.2 multiplier hack).
- The personalized greeting name ("Dasha") is a `user.name` field — one place to change.

### 3.2 Services (keep the existing static-service pattern)

- `CatalogService` — loads/validates JSON at startup; exposes `Store`, `Feed`, `Products` (by id), `Promos`, `Loyalty`. A malformed catalog fails fast at launch with a clear exception message (no silent fallback).
- `Cart` (existing) — extended: line items carry `productId + sizeId + modifierIds[]`; total computed from catalog prices.
- `Flow` (existing) — unchanged; every new interactive element logs tap → decision → outcome.
- `Ui` (existing) — helper extensions stay.

### 3.3 Pages

| Page | Change |
|---|---|
| `MenuPage` → home feed | Rebuilt: `ScrollViewer` + `ItemsControl` over `Feed`, with a `DataTemplateSelector` mapping section `type` → template (`PromosTemplate`, `LoyaltyTemplate`, `ProductCarouselTemplate`, `GiftTemplate`, `CompactListTemplate`, `BigCardsTemplate`). Header + hero + tabs scroll as part of the feed (hero is full-bleed behind the status bar, as in the reference). Category tabs filter to a category grid view; "for you" returns to the feed. |
| `DrinkitProductPage` | Becomes the single product surface: scene or tinted hero, per-product nutrition, Ingredients bottom sheet, modifier carousel; **Customize = expanded modifier grid state on the same page** (visual state swap, not navigation). `CustomizePage` is deleted after migration. |
| `CartPage` | Rebuilt with sections: store/prep header, item rows (size, ml, modifier lines), upsell carousel, discounts row, photo-on-receipt card, payment selector, Pay. |
| `OrderStatusPage`, `StoresPage`, `ReferPage` | Kept; restyled (typography/tokens) in Phase 5; content moved to JSON where applicable. |

Navigation stays on the existing Uno.Extensions routes; back/close semantics keep the fixes from the hardening session (true back-navigation, root-reset to home).

## 4. Phases

Each phase ends with: build green → autowalk green (extended to cover the new surface) → captures in docs/evidence → PROGRESS.md entry.

### Phase 1 — Data foundation
Create `catalog.json` (full EN content transcribed from the showcase: ~14 products incl. matcha latte, babyccino, drip-box, tea-tonic, chicken bowl, panini, croissant, three-cheese sandwich + today's six), models, `CatalogService`. Rewire existing pages so today's UI runs 100% from JSON (visuals unchanged). Delete dead constants. **Exit:** grep shows no product names/prices in XAML/C#; app runs identically from JSON.

### Phase 2 — Home feed rebuild
Store header, campaign hero, text tabs, feed sections per §3.3, out-of-stock state, badges. Category tap → filtered grid; "for you" → feed. Cart pill overlays feed as today. **Exit:** home visually matches the EN Main frame section-for-section; every section's content changes when catalog.json changes.

### Phase 3 — Product card + customize merge
Per-product scene/tint, nutrition, ingredients sheet, product-aware modifier carousel, M/L with ml labels and explicit prices, food products show no size row; customize state with modifier grid + steppers; add-to-cart carries size + modifiers. **Exit:** raspberry latte page matches ref screen-01 crop; sandwich page shows food-correct data; CustomizePage deleted.

### Phase 4 — Cart & checkout
Sectioned cart per §3.3; upsell adds items in place; payment selector (visual); Pay → OrderStatus as today. **Exit:** cart matches EN Cart frame section-for-section; totals include modifiers.

### Phase 5 — Feel: typography, motion, dark theme (stretch)
Bundle an OFL geometric sans evaluated against the reference (candidates: Onest, Golos Text, Manrope — pick closest by side-by-side capture); apply as default font family via resource. Motion: sheet slide-up for ingredients/customize, pressed-scale on cards, existing entrance polish. Dark theme from the showcase's dark slide as a resource-dictionary swap (stretch — only if phases 1–4 land cleanly). **Exit:** no template-default type anywhere; motion feels app-like, not web-like.

### Phase 6 — Fidelity pass
Re-crop assets from the duplicated Figma file where browser zoom permits; extend `tools/fidelity.py` scoring against the EN frames; ranked defect list per screen; fix top defects. **Exit:** measured SSIM/ΔE per screen recorded in PROGRESS.md with a before/after table.

## 5. Error & edge handling
- Malformed/missing catalog.json → fail fast at startup with the JSON path/parse error (never a blank app).
- Product referenced in a feed section but missing from `products` → skipped + Flow-logged warning (feed still renders).
- Out-of-stock product: card state per reference; add-to-cart blocked; cart items whose product becomes unavailable stay purchasable (local sim — no restock logic).
- Empty cart → existing empty state kept.
- Missing image asset → tinted placeholder card, Flow-logged, never a crash.

## 6. Testing & verification
- **Autowalk** extended each phase: feed section taps, category filtering, out-of-stock tap (asserts no nav), modifier add/remove affecting price, upsell add, full order loop.
- **Flow log** remains the truth for click → decision → outcome on every new element.
- **Capture harness**: direct-exe launch (per hardening notes — no `dotnet run` parents); `DRINKIT_ROUTE`/`DRINKIT_PRODUCT` env hooks kept and extended with `DRINKIT_FEED_SECTION` for deterministic section screenshots.
- **Fidelity**: `tools/fidelity.py` runs against EN reference frames in Phase 6; scores are tracked, not gating (photography differences dominate ΔE).

## 7. Known constraints & risks
- **Figma MCP is rate-limited** (Starter plan cap hit 2026-07-11); exact-geometry extraction must go through browser eyeballing or wait for limit reset. Mitigation: the EN frames were captured at readable resolution; geometry within ±2 px is acceptable.
- **Skia head has no backdrop blur** — frosted glass stays approximated with translucent fills (existing decision).
- **Drinkit's brand font is proprietary** — we ship the closest OFL match, documented in Phase 5.
- **Marketing App Store screenshots ≠ UI truth** — the Figma showcase file wins wherever they disagree.
- Long-path risk on deep folders (Windows Long Path registry fix still unapplied) — watch for MSB errors when adding `Assets/data/`.
