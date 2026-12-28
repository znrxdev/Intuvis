# Intuvis — Architecture

**Status:** Author-approved architectural baseline implemented on feature/mvp-implementation. See the acceptance report for actual implementation choices and verification limits.

## Principles and solution structure

Use a single-process modular monolith and Data-Driven Design. A document declares what to show; trusted code controls how. Neither the educational subject nor the producer belongs in the runtime model.

```text
Intuvis.slnx (or .sln)      [planned only]
src/
  Intuvis.Core/            net10.0; no Avalonia
    Documents/
    Serialization/
    Validation/
    Presentation/
  Intuvis.Desktop/         net10.0; Avalonia
    Import/
    Views/
    ViewModels/
    Rendering/
tests/
  Intuvis.Core.Tests/      headless model/contract/session tests
docs/                      reviewed technical documentation
schemas/
  presentation.v1.schema.json   formal MVP output after contract spike
```

C# 14, .NET 10, System.Text.Json, Avalonia and explicit constructor-based composition form the baseline. Two production projects and one Core test project; add UI test tooling only when a proven test seam warrants it. No network services, database, mandatory DI container, subject-specific class hierarchy, mediator or speculative repositories/factories. A separate CLI project is not necessary.

| Boundary | Responsibility |
|---|---|
| Core / Documents | Versioned typed DTOs and validated immutable presentation models, scoped IDs, composition tree and base diagram geometry. |
| Core / Serialization | Strict bounded UTF-8 parse, version gating, explicit discriminator dispatch to known DTOs; no arbitrary type resolution or content-selected reflection. |
| Core / Validation | Structural conformance with the versioned schema plus semantic checks (identities, references, bounds, aggregate limits). Produce stable diagnostics and construct trusted model only on success. |
| Core / Presentation | Pure navigation and projection of complete resolved state; compare targets by stable identity if useful, but no time, animation clock, pixel geometry, Avalonia controls or cancellation of visual effects. |
| Desktop / Import | File picker, explicit clipboard, startup path and bounded IO; coordinate asynchronous validation/cancellation, replace on success only. |
| Desktop / Views + ViewModels | Window, theme, input commands, readable layout, selected slide/step and global preferences including animations. |
| Desktop / Rendering | Native composition from stack/split, reusable element views, code and diagram display, renderer-owned transient interpolation, cancellation and disposal. |

```mermaid
flowchart LR
  subgraph Desktop
    CMD["play path"]
    Open["Open/Paste JSON"]
    Import["Import coordinator"]
    Player["Player view + settings"]
    Layout["Composition renderer"]
    Text["Text / code / diagrams"]
    Motion["Finite visual transition coordinator"]
    CMD --> Import
    Open --> Import
    Player --> Layout --> Text
    Motion --> Text
  end
  subgraph Core
    Parse["Strict parse / version dispatch"]
    Validate["Structural + semantic validation"]
    Document["Immutable validated document"]
    State["Deterministic session projection"]
    Parse --> Validate --> Document --> State
  end
  Import --> Parse
  Validate -->|"diagnostics on failure"| Import
  State --> Player
  Player --> Motion
```

Compile-time direction: Desktop → Core; Core.Tests → Core. Runtime data flows through typed results/commands. Renderer consumes validated models, never parses raw JSON or interprets educational meaning. No direct calls to the user interface from Core.

## Document lifecycle and Windows entry point

The desktop app has one main window. No args → empty shell. `play <path>` → parse exactly permitted startup arguments, resolve relative paths at invocation working directory, and invoke the same import coordinator as Open. Use the named published apphost Intuvis.exe and document opt-in PATH setup. Invalid args/missing files get a visible actionable message; a WinExe does not promise terminal output or CLI exit-code semantics. A dedicated headless `validate` executable can be considered later against the same Core.

Explicitly select or pass a file, or choose Paste. Read at most the size budget plus one byte (not only file metadata); clipboard has the same encoded byte policy. Do not automatically fetch or modify resources or write the original file. Request identity and cancellation prevent a late import from overwriting a newer selection. Parse/validate off UI thread when needed; Avalonia objects belong to their UI thread.

```mermaid
stateDiagram-v2
  [*] --> Empty
  Empty --> Importing
  Playing --> Importing: Open / Paste / startup
  Importing --> Playing: valid, reset to step 0
  Importing --> Playing: invalid, preserve old state
  Importing --> Empty: invalid, no prior deck
  Playing --> Playing: next / previous / restart
  Playing --> Empty: close deck
  Empty --> [*]
  Playing --> [*]
```

## Contract ownership and formal schema

Before stabilizing v1, prototype representative documents and the consumption path. At the formalization gate, ship the Draft 2020-12 schema with a version-specific identity and instance `schemaVersion: 1`. Structural rules in Core must agree with this schema; Core is separately responsible for cross-reference and resource semantics. Prefer a hand-authored closed schema and explicit STJ DTOs rather than relying on automatic JSON Schema export alone: exporter output describes serialization shape but cannot replace semantic validation or a formal contract review.

For MVP prefer no additional runtime dependency for purely structural checking **if** strict parsing and typed validation can be proven equivalent to the schema with a parity corpus. A test-only standards-compliant validator can assess fixtures and the entire published schema. Alternatively consider an offline bundled validator inside Core if the parity burden warrants the dependency; evaluate compatibility, license, performance and no external fetch at the technical spike. Never resolve lesson-supplied schema URLs. See [contract](PRESENTATION-CONTRACT.md).

## Composition and rendering

Define a closed layout vocabulary:
- Default or explicit **stack**: ordered vertical children.
- **split**: exactly two children; side-by-side when the available width permits, otherwise ordered vertical fallback. A small ratio preset (equal / wide-left / wide-right) is sufficient.
- **element reference**: leaf pointing to a unique slide-local ID.

A bounded layout tree contains each slide element exactly once; it is not a second XAML language, has no code bindings, arbitrary properties, free positioning or styling. Native Avalonia panels measure/arrange text and code. Hidden whole elements collapse for comfortable reading; empty group layouts collapse. When content is revealed, recompute layout, then fade its new view in; no animation of global layout reflow is required. Diagram geometry stays local to its own logical viewport, independent of the global arrangement. Split falls back to stack at a host-controlled readable-width breakpoint; the renderer preserves source reading and keyboard traversal order.

Each element is mapped to a native view via an explicit known-kind switch or data template. Text is plain. Code is selectable read-only AvaloniaEdit with internally installed offline C# TextMate grammar, line numbers and bounded scroll. Markers map one-based source ranges to current editor geometry (not pixels in JSON); adjacent annotations include line labels. No untrusted syntax themes/grammars or Roslyn integration. Native shapes / Canvas and text provide bounded diagrams; specialized connector rendering using DrawingContext is permitted where useful. Uniform diagram scaling (Viewbox), scrolling or minimum-readable-size fallback prevents distortion. Device-independent layout avoids manual DPI multiplication.

## Complete states and renderer-owned motion

The authored step resolves from immutable slide data: visibility set, emphasis set, absolute diagram position overrides with baseline defaults for omitted nodes. No incremental reveal commands, relative motion delta, script, interpolation curve or timer is authored. A step is independent of previous states. Core applies the navigation index immediately. The Desktop overlay interpolates a representation from the previous target to the selected target, not the underlying document or state. The settled target must be identical with animations On and Off.

```mermaid
sequenceDiagram
  participant L as Learner
  participant C as Core session
  participant R as Desktop renderer
  L->>C: Next / Previous
  C-->>R: Complete authoritative target
  R->>R: Cancel prior transition, settle prior target
  alt Animations enabled and adjacent transition
    R->>R: Apply finite host-owned effects to new target
    R->>R: Settle exactly to new target
  else Animations disabled / jump / import
    R->>R: Snap immediately
  end
```

### Motion mechanisms

| Required capability | Proposed mechanism |
|---|---|
| Slide transition | Native TransitioningContentControl + CrossFade, or a host-owned finite incoming fade when that suffices. Keep no more than the current and transient outgoing slide; disable outgoing interaction/focus and release it. Directional PageSlide optional only if robust. |
| Progressive appearance | Native opacity animation for newly visible elements after target composition/layout has been computed. Hide removes/collapses; no delayed semantic visibility. |
| Highlight transition | Brush/opacity transitions for native text/diagram emphasis and an editor-layer redraw/fade for code. Labels immediately reflect target, even while emphasis is fading. |
| Diagram node motion | Interpolate one shared progress scalar between prior and target positions for stable node identities in the same visible diagram. Recompute node bounds, edges and arrowheads from the same intermediate geometry. No separate independent position animations that detach arrows. |
| Animations setting | One app-level On/Off preference outside the document. Off cancels all effects and snaps to selected target immediately; no per-document override. |

Use short finite host-owned durations (proposed 150–250 ms, subject to visual spike), modest easing, and no autoplay. Animations do not gate navigation. On new input during an active transition cancel it, settle the previously selected authoritative target, then animate only the newly selected adjacent transition. Do not queue effects or allow stale callbacks. For non-adjacent direct jumps, initial import, document replacement, or disabled motion, snap. At resize, update scale/slot mapping, not the diagram target; if a responsive layout changes structure during motion, cancel and settle the target rather than animate layout. Whole-slide target always wins. A stable diagram can interpolate coordinates even if its slot moves; connectors use the same projection and clock. If a diagram or node becomes newly visible use appearance, not movement from a fabricated old position. Dispose on slide change, import, window close, and cancel generations.

Avalonia documented animation APIs support native keyframes, cancellation and page transitions. Prefer keyframe animation of one styled double progress property; bounded RequestAnimationFrame callback is the fallback if required, only active during an effect (no perpetual render loop). Direct composition Offset animation is not appropriate for connected nodes because independently moving visuals complicate arrow geometry synchronization. Exact AvaloniaEdit marker behavior, old-slide focus and cancellation, responsive fallback and progress invalidation require an early prototype before locking packages.

## Visual direction and technology choices

Quiet learning surface: generous spacing, readable text, clear headings, distinct monospace code pane, purposeful accent, semantic diagnostics with text labels, visible focus, controls reachable at various Windows scaling. Review visual storyboard for introduction, code annotation, progressive diagram and error. Optional motion supports orientation, not decoration. Use native Avalonia theme/templates, not copied HTML/CSS or external UI dependencies.

Candidate packages: C# 14 / .NET 10 / System.Text.Json; Avalonia UI; Avalonia.AvaloniaEdit and AvaloniaEdit.TextMate 12.0.0 are researched net10.0-compatible candidates (with matching Avalonia family). Select a verified stable compatible combination only after authorized restore/compile/render spike. Pin versions and verify licensing, C# grammar bundling and offline use. UI/UX Pro Max is a reviewed **design-time reference only**, not an application dependency; see [research](RESEARCH-REPORT.md).

| Alternative | Judgment |
|---|---|
| Single project | Simpler scaffold, weaker UI-free testing. Reject in favor of Core/Desktop. |
| Multiple Clean Architecture projects or microservices | Unnecessary project overhead for this personal local app. Rejected. |
| Global fixed slide canvas | Gives predictable authored placement but harms legibility and reflow; rejected for general layout. Local diagram canvas retained. |
| Arbitrary visual tree or layout DSL | Excessive expressiveness, validation and renderer complexity. Rejected. |
| Per-step commands or animation timeline | History-dependent, dangerous and reversibility harder. Rejected. Resolved snapshots and finite renderer motion chosen. |
| External schema retrieval or external asset resolver | Unnecessary and violates local/strict assumptions. Rejected for MVP. |
| Separate CLI | Defer until headless validation is useful; Desktop startup accepts play. |
| Custom GPU rendering engine | Duplicates Avalonia layout, text, input and accessibility. Rejected. |
| Runtime skill/AI coupling | Rejected; guide and schema are producer-independent; future skill optional outside runtime. |

### Primary technical references

[Avalonia application lifetime](https://docs.avaloniaui.net/docs/fundamentals/application-lifetimes), [Grid](https://docs.avaloniaui.net/controls/layout/panels/grid), [Canvas](https://docs.avaloniaui.net/controls/layout/panels/canvas), [Viewbox](https://docs.avaloniaui.net/controls/layout/containers/viewbox), [UI threading](https://docs.avaloniaui.net/docs/app-development/threading), [page transitions](https://docs.avaloniaui.net/docs/graphics-animation/page-transitions), [control transitions](https://docs.avaloniaui.net/docs/graphics-animation/control-transitions), [keyframes](https://docs.avaloniaui.net/docs/graphics-animation/keyframe-animations), [TopLevel](https://docs.avaloniaui.net/docs/fundamentals/top-level), [AvaloniaEdit source](https://github.com/AvaloniaUI/AvaloniaEdit), [Avalonia.AvaloniaEdit](https://www.nuget.org/packages/Avalonia.AvaloniaEdit/12.0.0), [AvaloniaEdit.TextMate](https://www.nuget.org/packages/AvaloniaEdit.TextMate/12.0.0), [System.Text.Json schema export](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/extract-schema), [JSON Schema Draft 2020-12](https://json-schema.org/draft/2020-12).
