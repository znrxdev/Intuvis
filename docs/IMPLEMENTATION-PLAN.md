# Intuvis — MVP Implementation Plan

**Status:** Author-approved staged implementation plan; implementation checkpoints and remaining verification limits are recorded in the acceptance report.

## Goal and constraints

Implement the approved personal, local-first, origin-agnostic player with Core/Desktop separation and one Core test project. C# 14, .NET 10 and Avalonia; no runtime AI, code execution, network services, external assets or speculative infrastructure. The delivery must include three element primitives, composition, deterministic steps, four basic motion effects with opt-out, a formal v1 JSON Schema and English authoring guide. The design is not complete until these are consistent and verified.

See [MVP specification](MVP-SPECIFICATION.md) for FR/AC identifiers and [contract](PRESENTATION-CONTRACT.md) for the proposed vocabulary. The stages are order-dependent, not release milestones or a speculative long-term roadmap.

## Stage 0 — Technical and visual spikes (after implementation authorization)

In a disposable development branch/checkout only:
- Verify .NET 10 SDK/C# 14, selected compatible stable Avalonia + AvaloniaEdit/TextMate versions. Review package licenses, local C# grammar installation, and Windows apphost startup arguments. Restore/compile/run a small read-only code control with numbered lines, marker layer, scroll/copy and keyboard focus; native text fallback is temporary, not an accepted replacement for highlighting.
- Prove stack/split native layout at varying widths/DPI. Confirm viewport scaling with bounded native shapes and arrow placement.
- Prove finite slide fade, element appearance, emphasis transition, one shared diagram progress value for node motion with arrows tracking, cancellation/reversal and the global Off switch. Prefer native mechanisms. Record any fallback, choose exact behavior: crossfade or incoming fade, editor marker integration, resize handling.
- Investigate structural parity: use local Draft 2020-12 schema evaluator in tests; compare typed structural checker with formal schema after freeze. Decide if an offline runtime schema validator is justified (JsonSchema.Net candidate, verify selected release/license/performance and isolated registry). No network schema resolution.
- Review four visual storyboard screens: introductory text, annotated code, moving diagram, authored error. Use UI/UX Pro Max as a read-only reviewed design reference, not an installed runtime library. Keep Avalonia style/conventions. Author reviews theme direction, split breakpoint and motion durations.

**Gate:** concrete smoke evidence, supported package combination recorded, all four basic effects deemed technically implementable or a specific alternative; no public product launch. A blocker changes the plan explicitly rather than silently dropping requirements.

## Stage 1 — First end-to-end vertical slice

- Create only the agreed Core/Desktop and Core.Tests projects.
- Define initial typed document models for text and code, strict bounded parser + version gate, actionable diagnostics, immutable valid model, pure session projection.
- Desktop startup `play <path>`, file picker and open without args. First load a two-slide JSON from CMD; implement import cancellation/atomic replacement, previous/next/restart, text and read-only code, and visible diagnostics. Paste reuses same importer (finish in this stage or before Stage 4).
- Unit tests cover valid/invalid syntax, unsupported version/kind, unknown/missing/duplicate members, boundaries, and failed import state. Establish an internal golden fixture used for subsequent stages.

**Gate:** change an external file and see the view change without rebuilding; two different topics render using same pipeline. No lesson-specific renderer, no schema published prematurely. Supports the fundamental data-driven principle. This gate proves a slice, not MVP acceptance.

## Stage 2 — Composition, diagrams and steps

Depends on Stage 1. Extend closed typed vocabulary with explicit bounded stack/split/layout leaves; schema and validation surface considered but not frozen yet. Add validation of exact one reference per element, depth/group limits; native flow, responsive fallback and collapse behavior. Add local diagram with labeled nodes, edges, bounds, and local-arrow geometry.

Implement full-state step projection (visibility IDs, code/diagram emphasis, absolute node-position overrides resolved against immutable base). Read-only editor line markers and annotations include author-supplied diagnostic labels. Validate references, bounds, duplicates and ranges before UI. Test navigation with motion disabled: first→last→first repeatedly produces identical resolved models, including omitted override reset to baseline. Use the trace and a second diagram topic, no content-specific runtime code.

**Gate:** native code/diagram split works wide and narrow, malformed compositions cannot instantiate views, all static/progressive information is understandable without motion.

## Stage 3 — Basic animations and accessibility

Depends on stable Stage 2 semantics, and uses Stage 0 spikes. Implement renderer-owned finite changes:
1. Page transition.
2. Newly visible element appearance after composition.
3. Emphasis fade/brush interpolation.
4. Node-position interpolation with a shared progress scalar; edges computed from the same geometry.

Commit target logically before animation begins; cancel/version old transitions, settle prior target on rapid navigation and apply new target. No content-defined times/curves/scripts, no queued motion or blocking navigation. Implement global Off preference; turning Off mid-transition snaps to final state and disables all effects. On resize changing layout structure, cancel/snap; within unchanged diagram viewport mapping recompute scale. Verify cancellation/disposal on replacement, focus ownership, keyboard and copy/scroll. Test rapid reversal, repeated import/close, nodes connected throughout motion. Host-owned durations are bounded and validated visually (proposed 150–250 ms).

**Gate:** AC-03 to AC-05 pass on representative fixtures with animations On and Off; exact settled state parity asserted. No new animation framework or runtime executable JSON.

## Stage 4 — Contract freeze and formal schema (MVP requirement)

After the representative slice plus composition/motion have validated the state vocabulary, freeze reviewed v1:
- Author and validate `schemas/presentation.v1.schema.json` as Draft 2020-12, stable version-specific ID, explicit discriminator unions, closed objects/required fields and structural limits. Check all examples against it, including invalid structural cases. Use trusted local meta-schema + an actual standards-compliant evaluation step (not generated schema output as proof).
- Verify Core equivalent structural checks or chosen local runtime validator. Independently verify semantic rejection of schema-valid duplicate IDs, invalid references, invalid ranges, numeric geometry, depth/aggregate limits and hidden targets. No URL resolution or custom vocabulary. Add parity/contract regression fixture suite.
- Write the formal version and compatibility policy; finalize terminology, required/default values, layout rules, diagnostics and limits. Align the authoring guide and reference fixtures so future producers see only supported fields.
- Author can veto or refine exact format **before release of v1**. Do not postpone the actual schema artifact beyond MVP.

**Gate:** Draft 2020-12 valid schema, schema+Core agreement for structural corpus, clear semantic-only checks, and deterministic local behavior. Acceptance requires machine-readable schema, not merely prose.

## Stage 5 — Full reference lesson and Authoring Guide

Author external fixture with all eleven IEnumerator<T>/foreach beats including authored compiler/runtime examples and correct alternative. Produce a second unrelated example by hand. Use actual released schema draft and English guide to generate content from a human and an optional AI producer; both use the same importer and no editor-specific markers. Verify all samples in the guide schema+semantic-valid where labeled valid; invalid examples explicitly labeled and expected failure asserted. Finish `docs/AUTHORING-GUIDE.md` using exact schema location/version, quick-start, layouts, absolute states, motion opt-out, troubleshooting, and AI prompt template. No new runtime skill; optional producer skill after stable contract.

**Gate:** all 11 beats and second topic work with no recompilation/subject-specific classes; program runs offline; authoring guide makes a beginner capable of writing a small lesson or generating one with AI.

## Stage 6 — Acceptance and handoff

Run the full [MVP acceptance checklist](MVP-SPECIFICATION.md#acceptance-criteria) against a Windows build in an isolated/test environment. Record commit, package versions, environment/DPI, fixtures, observed results and known limitations. Review screenshots or short recorded walkthrough (only if separately authorized) to assess legibility, motion and keyboard behavior. Verify no unwanted writes/downloads/network calls, file and clipboard paths, canceled/failed imports preserve selected deck, layout and animations stable with repeated operations. Manual launch from Windows CMD using relative and quoted absolute path. Measure typical import time and behavior across ten imports; proposed under-one-second warm target is an estimate, not evidence. If a requirement fails, do not represent it as done; repair or return explicitly for author scope decision.

No Microsoft Store, CI/CD workflows or public release are part of this design task. No speculative issues/milestones, commercial scalability, extra projects or implementation before approval.

## Test strategy

| Layer | Main assertions |
|---|---|
| Core unit + fixtures | JSON syntax/UTF-8/depth/size, duplicate names and IDs, shape/version, every reference once, local geometry and counts, line ranges, visible targets, exact step projection independent of order/reversal, omitted positions reset to baseline. |
| Contract conformance | Validate formal schema against Draft 2020-12; compare sample structure with Core structural checks, separately assert semantic rejections. Known valid minimal/trace/second-subject corpus, deliberately invalid cases, schema version match. Use local evaluator and no automatic fetch. |
| Desktop integration | Startup args, Open/Paste, cancellation with overlapping imports, state preserved on invalid input, renderer failure panel, focus/scroll, layout. Add minimal headless Avalonia testing only if it provides true coverage; do not claim that headless tests prove Windows DPI or real animation. |
| Motion-specific | Record authoritative state/position before and after direct, repeated and reverse navigation; verify shared-progress edge behavior and no stale callbacks, hidden/outgoing no focus, Off mid effect settles. Test resize/reflow and disposal. |
| Windows manual | 1280×720 and 1920×1080, 100/125/150% display scaling, offline, keyboard/copy/scroll, transition screenshots or observation, repeated imports. |

## Risks and controls

| Risk | Mitigation / decision gate |
|---|---|
| Syntax grammar/marker packages incompatible | Version and source/license review, spike with read-only C# before full build; do not substitute plain text as final accepted syntax rendering. |
| Contract becomes mini-XAML or DSL | Closed bounded stack/split/refs, local diagram coordinates only, immutable full snapshots, no authored animation timing or actions. Reject feature requests that violate this boundary; add a new element kind only with explicit reason. |
| Visibility/reflow causes jumps during animations | Collapse hidden leaves, apply target layout then fade new views; cancel/snap when responsive structure changes; do not animate global measurement. |
| Motion state conflicts with navigation | Authoritative Core target immediately, renderer cancellation/version guard, exact final assignment, Off. No queued actions. |
| Schema and DTO drift | Freeze after prototype; automated parity corpus and schema-valid semantic-invalid fixtures; review schema+docs+models as one change. |
| Untrusted input exhausts resources | Bounded read/parse/count before renderer, no assets/remote retrieval/code execution, limited diagnostics and cleanup. |
| MVP scope creeps | Acceptance checklist and staged gates; no advanced animations, authoring GUI, quizzes, media, general simulation, dedicated CLI, cloud services or product launch. |

Primary references: [Avalonia testing](https://docs.avaloniaui.net/docs/testing/), [headless platform](https://docs.avaloniaui.net/docs/testing/setting-up-the-headless-platform), [Avalonia file dialogs](https://docs.avaloniaui.net/docs/services/file-dialogs), [clipboard](https://docs.avaloniaui.net/docs/services/clipboard), [Microsoft .NET test](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test), [JSON Schema validation](https://json-schema.org/draft/2020-12/json-schema-validation).
