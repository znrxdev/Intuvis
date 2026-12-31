# Ivory Violet and motion refinement

## Scope and baseline

The second experimental build starts at f552589. Obsidian Violet, the v1 contract and the local player remain the foundation. The baseline already had a finite frame callback, shared progress, reversible session state and authored emphasis. On an actual Windows software-rendered window, the enumerator cursor was at 192 logical units when navigation began. At roughly 137 ms the old ease-out had already completed 60 percent of the change, and at 247 ms it had completed 97 percent. A shallow 14 percent slide fade and 20 percent reveal were easy to miss. The elapsed timer also began before the first frame, so layout or renderer startup could consume part of the effect. The baseline tests passed, establishing state correctness without proving perceptible motion.

## Ivory Violet

The desktop host owns all theme choices. System follows the effective native Avalonia theme. Light selects Ivory Violet and Dark selects Obsidian Violet. Dark is the default. The theme and the independent ambient preferences are stored in the [player's settings file](COGNITIVE-EXPERIENCE-DESIGN.md#preferences-and-contract-boundaries). Older files with animations off initialize ambience off, and subsequent changes apply independently.

| Token | Obsidian Violet | Ivory Violet |
| --- | --- | --- |
| Canvas | #0C0E14 | #F6F5FB |
| Surface | #141720 | #FFFFFF |
| Elevated | #1A1E29 | #EEECF5 |
| Border | #292D3A | #DDD9E8 |
| Accent | #B3A3FF | #6C4BC1 |
| Primary text | #E8EAF2 | #252334 |
| Secondary text | #959BAC | #545166 |
| Code surface | #10131B | #FBFAFE |
| Diagram canvas | #121421 | #F2F0F8 |

A coordinated palette update runs on the UI thread. Shell controls and drawing pens share the same mutable palette brushes. Native Fluent light and dark palettes address inherited controls, scrollbars, popup chrome and input states. Source tokenization is refreshed against a dedicated light or dark TextMate color table inside the existing editor. The lesson tree, selected state, editor and scroll surfaces stay in place. A color crossfade was evaluated as an option and omitted because intermediate palettes can lose contrast or briefly show a mismatched editor. A single palette commit provides immediate, consistent feedback.

The active note uses a darker violet than the initial Ivory proposal. The annotation foreground and surface remain coherent across themes. Error, runtime-warning and note colors have separate tints, and text is never suppressed by a secondary surface. Code-line emphasis uses a lighter tint in Ivory and a stronger rail in both themes.

Selected solid-color pairs, calculated from sRGB relative luminance using the WCAG contrast formula, exceed 4.5:1 for ordinary text. Dark and light primary text on canvas measure approximately 16.06 and 14.15. Secondary text on canvas measures 6.95 and 7.06. The revised Ivory active note measures approximately 4.84. Code colors were also checked over the stronger Guided Focus line fill. The minimum among the checked tokens is approximately 4.93 in Dark and 4.69 in Light. These are palette calculations, with full filter, alpha, text anti-aliasing, disabled states and assistive technology conformance outside this calculation. [WCAG contrast](https://www.w3.org/TR/WCAG22/#contrast-minimum)

## Ambient and semantic clocks

Diagram ambience and workspace ambience are separately configurable from each other and from semantic motion. A window-owned visibility policy starts and stops retained compositor layers. Avalonia's compositor supplies timestamps and schedules background redraws. The UI thread handles only visibility, preferences, palette changes and geometry. Frame intervals are bounded to approximately 22 ms for the diagram and 30 ms for the workspace. The period follows elapsed time, so missed samples do not cause catch-up redraws.

Each visible diagram has a retained base grid and a compositor layer below its instructional foreground. Dot centers and radius are calculated once from the existing logical grid and its bounded spacing. A stronger, rounded crest moves diagonally across the fixed dots:

```
phase = 2π × elapsed / 5.6 seconds
offset = 2π × (x / 310 + y / 470)
crest opacity = 0.725 × (0.5 + 0.5 × cos(phase − offset))²
```

Cached immutable alpha brushes approximate the curve. The crest color has more contrast in both themes. Updates affect only the grid layer and leave text, nodes, edges and dot geometry in place. The policy enables only attached, intersecting regions within the reading viewport. The static grid remains visible on pause. Closing or replacing a lesson releases its former compositor layers. Both effects stop when the window is minimized. Native occlusion by overlapping windows is outside the visibility policy. Windows client-area animation preference is checked on activation and through native settings notifications, without altering system settings.

The reading workspace has two broad radial lights at fixed relative positions, behind the title and authored content in both window modes. The upper violet light follows a 5.8-second opacity cycle and the lower cool light a 7.1-second cycle. Dark uses a maximum upper opacity of 14.5 percent and Ivory 9.4 percent. The layer precomputes immutable gradient brushes with opacity baked into the stops and limits the shaded rectangles to the washes. Opaque code and diagram panels remain foreground surfaces. Workspace ambience can be disabled independently of diagram ambience. Text, points and gradient centers remain stationary.

Semantic motion remains driven by Avalonia 12 TopLevel.RequestAnimationFrame. On the first eligible callback, the finite monotonic timer begins. The blend of an ease-out and a smoothstep makes the transition react sooner and land smoothly. The logical session changes immediately. One transition samples all code, note, diagram and reveal effects. Motion has a 430 ms budget for diagram changes, 320 ms for emphasis, 300 ms for reveals and 260 ms for a slide fade. Repeated navigation settles and disposes the previous presentation. Non-adjacent selection snaps to the authored target. Refocus replay respects the semantic preference and Windows animation preference.

Node position, ports, routes and arrowheads continue to derive from the same interpolated rectangles. Changed endpoint emphasis or geometry receives a restrained, temporary edge wash. The v1 document does not declare a traversed edge, so a traveling light pulse would imply an invented execution direction. The finite wash signals change on an existing authored connector. The grid animation has no instructional meaning.

Avalonia exposes UI-thread animation callbacks for the finite instructional motion and custom visual handlers for compositor-thread drawing. Ambient uses the latter with lower redraw rates than a high-refresh display to conserve resources and limit peripheral motion. [Avalonia animation frame API](https://api-docs.avaloniaui.net/docs/M_Avalonia_Controls_TopLevel_RequestAnimationFrame) · [Avalonia custom rendering](https://docs.avaloniaui.net/docs/graphics-animation/custom-rendering)

## Attention, annotations and composition

Line notes receive stable ordinal identifiers in authored order. The source gutter aligns the same number to its actual visual line, recalculating with wrapped text and scrolling. A plus indicates overlapping annotated ranges; their complete line ranges remain visible in the cards. Each card heading is a keyboard-accessible action that scrolls its own source line into view. It preserves the selected lesson state and source text. The colors of source highlights, related notes and diagram nodes share the step emphasis. Semantic categories remain labeled. All text remains readable with Guided Focus off or on.

Single-step pages center within tall reading viewports, including short comparisons and code explanations. Multi-step pages preserve a top anchor to reduce jumps when new elements are revealed; immersive mode adds a bounded upper margin. The existing content-aware width limits and authored stack/split order remain. The diagram height policy reserves panel chrome plus an estimate of the authored prose in the same stack. Each logical graph remains uniformly scaled with the 72 percent readability floor. A long explanation or very tall graph can require scrolling. The reserve is a bounded estimate based on line lengths and explicit line breaks, rather than a claim to know educational importance. Reading density continues to control type scale and spacing. The immersive mode keeps the timeline, context, Refocus and exit action available.

## Progressive storytelling and future proposals

In v1, multiple steps can reveal authored text leaves in a stack and emphasize source lines or diagram nodes together. The author's script can arrange source plus an expected-output text block and a state description, with one complete visibility set per step. Distinct text elements can represent each declared value or output snapshot. Explicit node position overrides provide optional animated indicators. Pre-authored comparisons can use a split, and a short caption can identify which state representation is being viewed. No execution, source interpretation or new schema is needed.

The contract has no stable state-variable identity, output delta, rich inline emphasis or link between a particular source range and a particular graph edge. If these are needed, the following are proposals for a later contract review.

| Proposed primitive | Possible declarative semantics | Validation and compatibility considerations |
| --- | --- | --- |
| Console output | Ordered authored lines, optional per-step complete snapshot | Bounds on line count, length and total bytes; preserve copy and reading order. |
| State inspector | Named, ordered fields with author-supplied values and stable IDs | Unique field identities, bounded text, exact restoration across direct jumps. |
| Variable watch | A state inspector with a scoped link to explicitly declared source ranges | Validate target types and visibility; no evaluation or runtime values. |
| Rich text spans | Bounded text runs with semantic roles and emphasis | Limit depth, supported roles and lengths; accessibility and plain-text copy. |
| Comparison blocks | Authored peers with labels and explicit correspondence | Preserve reading order and responsive fallback; existing split remains valid. |
| Execution trace | Complete declarative step snapshots linking already-authored targets including edge IDs | Referential integrity, deterministic reversal, declared rather than inferred motion. |

A versioned contract extension or compatible optional field requires user approval, schema and semantic parity checks, migration rules, authoring examples and limits. This iteration implements none of these primitives. Pinveil remains outside the runtime.
