# Product Requirements Document — "UnoForge" → DrinkIt Clone

## ⚠ Scope Amendment v1.1 (2026-07-10) — governing version

Mid-execution, the product owner redirected scope: *"leave the uno out of it mostly, I want to build this app out to be a clone of drinkit as much as possible, working app."* The v1 deliverable is therefore a **working, interactive DrinkIt clone app** (Uno Skia desktop, local-first), not the design-to-code tool. The tool concept and its original SC-1…SC-9 move to the v2 backlog (§9.1, superseded; post-hoc audit in [PROGRESS.md](PROGRESS.md): 5 met / 3 partial / 1 pending recalibration).

### v1.1 success criteria (amended) — status as of 2026-07-10

| # | Criterion | Status |
|---|---|---|
| A | All core DrinkIt screens built (menu, product detail, customization, cart, order status, stores, refer) | ✅ 7 screens |
| B | Full navigable flow: browse → product → customize → cart → pay → order status, plus stores/refer | ✅ autowalk-verified green |
| C | Working state: cart with quantities/totals, size selection with price scaling, ingredient selection with live pricing | ✅ verified via flow log |
| D | Visual language faithful to DrinkIt references (palette, geometry, assets) — measured where references exist | ✅/🟡 product screen SSIM 0.76 vs ref; brand tokens throughout |
| E | Runs entirely locally, launches to a usable app in one command | ✅ direct-exe launch |
| F | Interaction instrumentation: every click → decision → outcome traceable | ✅ flow log + autowalk |
| G | Progress documented continuously | ✅ PROGRESS.md |
| H | Motion/smoothness: page transitions + press feedback | ✅ (further polish backlogged) |

**v2 backlog (original tool scope):** Design IR schema, automated ranked defect lists, pin-notes annotation UI, SSIM ≥ 0.90 / ΔE ≤ 5 after threshold recalibration, Figma MCP ingestion pipeline.

---

### Original PRD v1.0 below (superseded by v1.1 for execution; retained for the tool-vision reference)

| | |
|---|---|
| **Status** | ~~Draft v1.0~~ Superseded by v1.1 amendment above |
| **Last updated** | 2026-07-10 |
| **Author** | Project owner (Hasan) |
| **Working title** | UnoForge (rename freely) |
| **Reference app / fidelity target** | DrinkIt (quick-commerce grocery/drinks delivery app) |
| **Grounding** | Deep-research report, run `wf_8fe8a66b-e2b` (2026-07-10): 6 angles, 26 sources, 25 claims adversarially fact-checked (22 confirmed, 3 refuted) |

---

## 1. Overview

### 1.1 Problem statement
Building a native, cross-platform .NET app that faithfully reproduces an existing mobile app's UI (e.g. DrinkIt) is slow and imprecise. Existing design-to-code tools (Builder.io, Locofy, Anima) **do not target .NET/XAML** at all — they emit React/Vue/Flutter/Kotlin. Uno's own tooling (Figma plugin, Hot Design) is powerful but **Material-Design-anchored, XAML-only, and does not close the "does it actually look right?" loop.** There is no tool that ingests arbitrary visual/code inputs, generates idiomatic Uno code, *measures* how far the result is from the source, and lets a human drive that gap to zero through visual review.

### 1.2 Product vision
**UnoForge is an iterative, fidelity-instrumented studio — not a one-click converter.** It automates ~70% of design-to-native conversion, then quantifies the remaining gap and gives the user a fast visual loop (generate → see live → scored defect list → annotate → regenerate → hand-polish) to close it. The output is a real, compiling, cross-platform Uno app.

### 1.3 Mental model (critical framing)
The research **refuted (0-3)** the common assumption that AI screenshot-to-code reliably reproduces a source design. UnoForge therefore treats the LLM as a *refiner sandwiched between deterministic stages* (a structural mapper before it, a measurable visual diff after it) — never as an autonomous end-to-end converter. The human stays in the loop by design; the product's real skill is **measuring and closing the gap**, not eliminating judgment.

---

## 2. Goals & Non-Goals

### 2.1 Goals
- G1 — Ingest multiple input types (Figma, HTML/URL, screenshots of a live app, existing codebases) into one normalized representation.
- G2 — Generate a **compiling, runnable** Uno (.NET/C#/XAML) app that targets iOS, Android, desktop, and web from one codebase.
- G3 — Provide a **live preview** of the running app with hot reload.
- G4 — Provide **automated fidelity scoring** (source vs rendered) with a concrete, ranked defect list.
- G5 — Provide a **visual annotation/review loop** where pinned notes become regeneration instructions.
- G6 — Provide a **theming/token layer** so output escapes the default Material look and adopts the target app's visual language.
- G7 — **Run the pipeline and tooling entirely on the local machine** (see §7 for the one bounded exception).

### 2.2 Non-Goals (v1)
- NG1 — Fully autonomous "clone this app with zero human input." Explicitly rejected by the evidence.
- NG2 — Reproducing **interaction/behavior** (animations, gestures, business logic, backend/data) at parity. v1 targets *visual* fidelity; behavior is conventional app-building on top of the generated scaffold.
- NG3 — Independently beating Flutter/SwiftUI on performance. Parity is a **vendor claim only** (no independent benchmark exists); v1 will *measure its own* build, not promise parity.
- NG4 — Supporting C# Markup output in v1 (Hot Design is XAML-only — see §6.2).
- NG5 — A hosted/multi-tenant SaaS. v1 is a single-user local tool.

---

## 3. Users & Personas

| Persona | Need | How UnoForge serves them |
|---|---|---|
| **Solo .NET developer** (primary) | Clone/replicate an app UI natively without hand-writing every screen | Automated first pass + fidelity loop |
| **Designer-developer hybrid** | Tweak visuals without living in XAML | Hot Design canvas + visual notes |
| **Reviewer / stakeholder** | Point at what looks wrong | Annotation layer + auto-diagnosis |

---

## 4. Functional Requirements

Mapped to the original 10 capability requests. **MoSCoW**: M=Must, S=Should, C=Could (v1 scope).

| # | Capability | Requirement | Priority |
|---|---|---|---|
| FR-1 | Multi-input ingestion | Accept Figma (via local MCP), HTML/URL, screenshots, and code repos; normalize all to a Design IR | **M** |
| FR-2 | Native codegen | Emit a compile-ready Uno project (`<Page>` root + `x:Class` wiring — the plugin's *confirmed* gap) | **M** |
| FR-3 | Cross-platform output | One codebase → iOS/Android/desktop/web via Uno Skia heads | **M** (desktop **M**, mobile **S** for v1) |
| FR-4 | Live preview | Run the app with XAML Hot Reload; edits reflect without rebuild | **M** |
| FR-5 | Visual editor | Figma-like drag/resize/restyle on the running app, code written back | **S** (via Hot Design, Pro-licensed) |
| FR-6 | Fidelity scoring | Screenshot the running app, diff vs source, output a match score | **M** |
| FR-7 | Defect diagnosis | Produce a ranked, concrete discrepancy list ("radius 4px not 8px…") | **M** |
| FR-8 | Spot-diagnosis | User points at an element → tool explains what's lacking & the fix | **S** |
| FR-9 | Annotation loop | Pin notes on a screenshot → structured regeneration instructions | **M** |
| FR-10 | Theming layer | Design-token override so output isn't visibly "Material" | **M** |
| FR-11 | Regeneration loop | note+defects → regenerate affected XAML → re-score | **M** |

---

## 5. Technical Architecture

Five layers; a local pipeline with a human-in-the-loop review gate.

```
1. INGESTION      Figma→MCP(localhost:3845) | HTML→headless DOM | Code→Roslyn/tree-sitter
                  → normalize to Design IR (nodes, tokens, layout, text, color, images)
2. MAPPING/CODEGEN Deterministic IR→Uno control mapper + token/theme dictionary
                  → LLM refiner (idiomize XAML, wire x:Class/Page, pick Uno.Toolkit controls)
                  → compilable Uno project (XAML — required for Hot Design)
3. LIVE PREVIEW   Uno app via Ctrl+F5 (Skia/Desktop head) + XAML Hot Reload; Hot Design (Pro)
4. EVALUATION     Screenshot render → diff vs source (SSIM + CIE76 ΔE + block-match + CLIP)
                  → VLM judge (Claude) → ranked defect list + fidelity score
5. REVIEW         Screenshot overlay + pinned visual notes → structured instructions → back to L2
```

### 5.1 Design decisions forced by the research
- **Commit to XAML output** — Hot Design (the FR-5 enabler) is XAML-only; C# Markup locks you out of the runtime designer. ([Hot Design get-started](https://platform.uno/docs/articles/studio/Hot%20Design/hot-design-getstarted-guide.html))
- **Target the Skia Desktop head for the inner loop** — fastest local build/run; same rendering as mobile.
- **LLM is a refiner, not the pipeline** — deterministic mapper before, deterministic diff after.
- **Layer 4 is what makes "DrinkIt fidelity" tractable** — you don't prompt your way to a pixel-match; you *measure* ΔE/SSIM/block-match and iterate against a falling number.
- **DrinkIt ingestion is screenshot/HTML reverse-engineering**, not a clean Figma import (you won't have its Figma file) — the harder path; leans hardest on Layers 4–5.

---

## 6. Technical Specifications

### 6.1 Core stack & pinned versions
| Component | Version / spec | Notes |
|---|---|---|
| .NET SDK | **.NET 10** (GA; recommended as of Uno 6.4). .NET 9 = minimum for Hot Design | [Uno 6.4](https://platform.uno/blog/uno-platform-6-4/) |
| Uno.Sdk | **6.4+** (6.0 minimum) | Skia-default renderer + Hot Design require 6.0+ |
| Renderer | **Skia** (default since Uno.Sdk 6.0; native opt-in via `-renderer native`, WinAppSDK excepted) | [Skia docs](https://platform.uno/docs/articles/features/using-skia-rendering.html) |
| Env check | `uno.check` global tool | Audits/repairs workloads, SDKs, emulators |
| IDE | VS 2022 **17.9+** *or* VS Code (+Uno ext +C# Dev Kit) *or* Rider | [get-started](https://platform.uno/docs/articles/get-started.html) |
| Component libs | Uno.Toolkit.UI, Uno Material Toolkit, Uno.Extensions (MVUX/nav/DI) | Theme-override layer sits on top of Material Toolkit |
| Design ingest | Figma **Dev Mode MCP** (`127.0.0.1:3845/mcp`) | Outputs React/Tailwind → custom Uno mapping is our work. [Figma MCP](https://www.figma.com/blog/introducing-figma-mcp-server/) |
| LLM refiner / VLM judge | Claude (via MCP/agent) | Figma MCP tools live in this environment |
| Diff/eval libs | SSIM, CIE76 ΔE, CLIP embeddings, block-match | Python sidecar acceptable (scikit-image / CLIP) |
| Code ingestion | Roslyn (C#/XAML), tree-sitter or Playwright (HTML/other) | |

### 6.2 Hard platform constraints (from verified findings)
- **Hot Design**: XAML only (no C# Markup); requires Uno.Sdk 6.0+/.NET 9+; **Pro-tier paid license** (15-day trial); **public beta**; no WinAppSDK target; depends on Hot Reload; Desktop head most stable. ([overview](https://platform.uno/docs/articles/studio/Hot%20Design/hot-design-overview.html))
- **XAML Hot Reload**: in VS Code/Rider **cannot add new files**; **not supported under the debugger** — launch with **Ctrl+F5**. An external generator emitting new files **must trigger a rebuild**. ([Hot Reload docs](https://platform.uno/docs/articles/features/working-with-xaml-hot-reload.html))
- **Uno Figma plugin**: exports XAML *or* C# Markup, ships Material Toolkit (M3), but output is **not compile-ready** (needs `<Page>`/`x:Class` wiring — confirmed) and is **Material-anchored**. ([unofigma](https://platform.uno/unofigma/))

### 6.3 Design IR schema (v1 sketch)
```jsonc
{
  "screen": "home",
  "nodes": [{
    "id": "cta_button",
    "type": "Button",              // maps to an Uno control
    "layout": { "x": 24, "y": 640, "w": 327, "h": 52, "constraints": "…" },
    "style": { "bg": "#FF5A00", "radius": 8, "elevation": 2 },
    "text": { "value": "Add to cart", "font": "Inter", "weight": 600, "size": 16 },
    "tokens": ["color.primary", "radius.md"],
    "children": []
  }],
  "tokens": { "color.primary": "#FF5A00", "radius.md": 8 }
}
```

---

## 7. Performance Constraints & Non-Functional Requirements

| ID | Constraint | Target |
|---|---|---|
| **NFR-1** | **Runs entirely local.** All ingestion, codegen, build, preview, diffing, and review run on the local machine. Figma MCP is `localhost`; Uno builds locally; diff/eval are local processes. | **Hard requirement** |
| **NFR-1a** | *The one bounded exception:* the LLM refiner / VLM judge calls a hosted Claude model over the network. For a fully air-gapped mode, a **local model** may be substituted (e.g. via Ollama/LM Studio) at a **quality cost** — this is a documented tradeoff, configurable, off by default. | Configurable |
| **NFR-2** | Live-preview inner loop (hot-reload edit → visible) | ≤ ~2 s for XAML edits |
| **NFR-3** | Full regeneration of one screen (map → refine → build → run) | ≤ ~60 s |
| **NFR-4** | Fidelity diff pass per screen (screenshot → score+defects) | ≤ ~15 s |
| **NFR-5** | Cold build of generated Uno desktop head | ≤ ~2 min on target dev machine |
| **NFR-6** | Output rendering fidelity | Skia-based; pixel-consistent across heads |
| **NFR-7** | Runtime performance of generated app | **Measured, not promised** — benchmark own build vs Flutter/SwiftUI (parity is vendor claim only) |
| **NFR-8** | No cloud storage of source designs/screenshots | Local filesystem only |

---

## 8. Milestones / Phased Roadmap

Ordered to prove the riskiest assumption first. Each phase ships a working artifact.

- **Phase 0 — Env & spike.** `uno-check` green; Skia desktop app runs via Ctrl+F5 with Hot Reload; Hot Design Pro trial round-trips one edit; **manually** run Figma-MCP→Claude→Uno on 2-3 DrinkIt screens and **measure the raw fidelity gap**. *Exit: you can state, with a number, how far raw AI codegen lands.*
- **Phase 1 — Design IR + one clean ingestion path.** Define IR; Figma→IR via MCP; deterministic IR→Uno mapper for the ~15 commonest node types, emitting **compile-ready** XAML. *Exit: a Figma frame → a compiling Uno page, no manual wiring.*
- **Phase 2 — LLM refiner + token/theme layer.** Claude refiner between mapper and output; theme-override layer over Material Toolkit; MVUX/Uno.Extensions app shell. *Exit: output uses your tokens, not stock Material.*
- **Phase 3 — Evaluation loop (the fidelity engine).** Auto-screenshot; SSIM + ΔE + block-match + CLIP; VLM judge → ranked defect list + score; gate regen on score improving. *Exit: "87% match, here are the 6 differences" for any screen.*
- **Phase 4 — Review & annotation (novel piece).** Screenshot overlay + pinned notes → structured instructions → refiner; close the loop (note→regen→re-diff→re-review). *Exit: a human drives fidelity up via visual notes.*
- **Phase 5 — Additional ingestion.** HTML→IR (headless DOM); Code→IR (Roslyn/tree-sitter). *Exit: three input types converge on one pipeline.*
- **Phase 6 — DrinkIt reference build & hardening.** Full clone to a fidelity threshold per screen; validate on iOS/Android Skia heads; **benchmark performance** vs Flutter/SwiftUI. *Exit: a running DrinkIt-alike with quantified per-screen fidelity.*

---

## 9. Success Criteria — "What constitutes a functional version"

A build is **functional (v1 / MVP)** when **all** of the following are demonstrably true. These are acceptance tests, not aspirations.

### 9.1 MVP acceptance criteria (must all pass)
- [ ] **SC-1 (Ingestion):** Given a folder of DrinkIt screenshots (≥5 screens), the tool produces a Design IR for each without manual authoring.
- [ ] **SC-2 (Compiles):** The generated Uno project **builds with zero errors** and **launches** on the Skia **desktop** head.
- [ ] **SC-3 (Runs live):** A XAML edit to a generated screen reflects in the running app via Hot Reload in **≤ ~2 s**, without a full rebuild.
- [ ] **SC-4 (Scores fidelity):** For each screen, the tool outputs a numeric match score **and** a ranked defect list of **≥3 concrete, correct discrepancies** (verified by manual spot-check).
- [ ] **SC-5 (Fidelity threshold):** After the iterate loop, **each target screen reaches SSIM ≥ 0.90 and mean CIE76 ΔE ≤ 5** vs its source *(thresholds to be calibrated against the Phase 0 baseline — treat as starting targets, not gospel).*
- [ ] **SC-6 (Annotation loop):** A user can pin a visual note on a screenshot; the tool regenerates the affected element; the re-scored fidelity **does not regress** and addresses the note (manual verification).
- [ ] **SC-7 (Theming):** Output visibly adopts DrinkIt's palette/type/radius tokens — a reviewer confirms it does **not** read as default Material.
- [ ] **SC-8 (Local):** With the network disconnected *except* for the LLM endpoint (or with a local model), the full generate→preview→diff→annotate loop still completes (NFR-1).
- [ ] **SC-9 (End-to-end):** A user unfamiliar with the internals can take DrinkIt screenshots → a running, recognizably-DrinkIt desktop app through the tool's UI in **one session**, without hand-editing XAML outside the tool.

### 9.2 Stretch criteria (v1.1+, not required for "functional")
- [ ] SS-1: Mobile heads (iOS/Android) build and run the same generated app.
- [ ] SS-2: HTML/URL and codebase ingestion paths pass SC-1–SC-5.
- [ ] SS-3: Hot Design canvas edits round-trip and persist to the generated XAML.
- [ ] SS-4: Fully air-gapped mode (local model) reaches SC-5 thresholds.
- [ ] SS-5: Measured runtime performance benchmark vs a Flutter/SwiftUI reference published.

---

## 10. Risks & Mitigations

| Risk | Evidence | Mitigation |
|---|---|---|
| AI codegen won't hit fidelity autonomously | 64% claim **refuted 0-3** | Layers 4–5 (measure + human loop) are core, not polish |
| Hot Design may not be scriptable/headless | Unresolved in research (open question) | Test in Phase 0; fall back to human-driven Hot Design if API-less |
| Performance parity unproven | Vendor claim, passed only 2-1; Xamarin-anachronistic | Benchmark own build (NFR-7); don't promise parity |
| Licensing/beta drift | Hot Design = Pro + public beta; Figma Dev Mode = paid seat; Uno 6.x/Figma MCP fast-moving | Re-verify against current docs before each phase; budget for licenses |
| No annotation prior art | No source found any such tool | Phase 4 is greenfield — budget accordingly |
| Plugin output not compile-ready | Confirmed (1-2 against "production-ready") | Mapper emits `<Page>`/`x:Class` itself (FR-2) |
| Hot Reload can't add files / no debugger | Confirmed 3-0 | External generator triggers rebuild; launch via Ctrl+F5 |

---

## 11. Open Questions (resolve before over-investing)
1. Can Hot Design's XAML generation & two-way sync be driven **programmatically/headlessly**, or only via its interactive UI? *(Decides automate-vs-orchestrate — test in Phase 0.)*
2. What is the **real measured** performance of Skia-rendered Uno vs Flutter/SwiftUI? *(No independent benchmark exists.)*
3. How reliably can an LLM translate Figma's React/Tailwind MCP output (or raw screenshots) into idiomatic, compilable Uno XAML **at full-app scale**? What custom component/mapping layer closes the gap?
4. Which component/design-package ecosystem best satisfies "richer design packages" beyond Material Toolkit + Uno.Toolkit?

---

## 12. Out of Scope (v1)
Behavior/animation/gesture parity; backend & data integration; app-store publishing pipeline; multi-user collaboration; C# Markup output; WinAppSDK-specific rendering path; autonomous zero-human conversion.

---

## 13. Appendix — Source grounding
Primary sources (verified in research run `wf_8fe8a66b-e2b`):
- Uno architecture / Skia: [how-it-works](https://platform.uno/how-it-works/), [Skia renderer](https://platform.uno/docs/articles/features/using-skia-rendering.html), [Uno 6.0](https://nicksnettravels.builttoroam.com/uno-platform-6-0), [Uno 6.4](https://platform.uno/blog/uno-platform-6-4/)
- Hot Reload: [working-with-xaml-hot-reload](https://platform.uno/docs/articles/features/working-with-xaml-hot-reload.html)
- Hot Design: [hot-design](https://platform.uno/hot-design/), [overview](https://platform.uno/docs/articles/studio/Hot%20Design/hot-design-overview.html), [get-started](https://platform.uno/docs/articles/studio/Hot%20Design/hot-design-getstarted-guide.html)
- Figma plugin / Material Toolkit: [unofigma](https://platform.uno/unofigma/), [plugin](https://www.figma.com/community/plugin/1045528009520465828/uno-platform-figma-to-c-or-xaml)
- Figma MCP: [announcement](https://www.figma.com/blog/introducing-figma-mcp-server/), [local install](https://developers.figma.com/docs/figma-mcp-server/local-server-installation/)
- Eval frameworks: [Design2Code](https://github.com/NoviScl/Design2Code) ([paper](https://arxiv.org/pdf/2403.03163)), [FigmaBench](https://figma.solerno.ai/)
- Local setup: [get-started](https://platform.uno/docs/articles/get-started.html), [VS 2022](https://platform.uno/docs/articles/get-started-vs-2022.html), [VS Code](https://platform.uno/docs/articles/get-started-vscode.html)

**Refuted claims (do not build on these):** (1) Uno "runs UWP/WinUI apps unmodified" (1-2); (2) Figma plugin emits fully compile-ready XAML (1-2); (3) GPT-4V pages beat originals 64% / screenshot-to-code meets source fidelity (0-3).
