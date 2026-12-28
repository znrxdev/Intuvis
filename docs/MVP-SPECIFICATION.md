# Intuvis — MVP Specification

**Revision:** 2 (author-approved direction, December 28, 2026)  
**Status:** Author-approved requirements baseline for the implemented MVP development branch. See the acceptance report for actual verification results; no release or merge is implied.

## Purpose

Intuvis is a personal, experimental, open-source visual learning engine. A learner imports a structured presentation document, then navigates a readable, interactive desktop experience. The engine interprets reusable presentation data, not the educational subject itself.

**AI-assisted content generation is the original motivation behind Intuvis, not an architectural dependency.**

An AI, human author, script, or external application may produce a document. All producers use the same supported versioned contract. Intuvis runs locally and offline without AI providers, API keys, external services, telemetry, or executable lesson content. It is not a commercial product; Microsoft Store publication is outside the project.

## Scope and requirements

| ID | Requirement |
|---|---|
| FR-01 | Import explicitly selected local UTF-8 JSON files and explicitly pasted JSON from the clipboard; both follow the same pipeline. Never monitor the clipboard or silently fetch resources. |
| FR-02 | Windows-first desktop workflow: `intuvis play "lesson.json"` opens the presentation through the desktop executable; no separate CLI project. Relative paths resolve from the launching directory, and quoted paths with spaces work. Opening without arguments shows the empty player. |
| FR-03 | Validate syntax, version, structural shape, references, semantic invariants, and resource bounds before rendering. Failed imports leave the last valid document and its selected position intact. |
| FR-04 | Render text, read-only code, and directed diagrams as the three MVP element types. Code supports C# syntax coloring, numbered lines, selectable/copyable text, annotations and emphasized line ranges. A diagram supports labeled nodes, directed connections and node emphasis. |
| FR-05 | A slide may declare a bounded composition of stack and split groups referencing its elements. A simple ordered stack is the default. Split displays two regions side by side where space permits, vertically otherwise. No custom layout code per lesson. |
| FR-06 | Navigate slides and author-defined steps forward/backward and restart. A complete projected state contains visible element IDs, source/diagram emphasis, and effective node positions. Each target is independent of navigation history. |
| FR-07 | Display educational compiler/runtime examples as authored annotations, visibly distinct from real document-import diagnostics. Never compile or run the sample. |
| FR-08 | With animations enabled, render a short slide transition, progressive element appearance, emphasis transition, and interpolated diagram node movement. These are renderer-owned effects, never executable document instructions. |
| FR-09 | Provide an application-level animation toggle. Changing it to Off immediately settles any running transition; all presentation content and navigation remain usable without motion. |
| FR-10 | Ship a **formal versioned JSON Schema** (Draft 2020-12) and validated examples by MVP completion. Stabilize the contract through the first vertical slice before finalizing and publishing v1. Schema and Core validation must agree on structural invariants; Core additionally enforces semantic constraints. |
| FR-11 | Ship the English `docs/AUTHORING-GUIDE.md` covering the released schema, human and AI authoring, layouts, step semantics, valid examples and diagnostic troubleshooting. |
| FR-12 | Keep the presentation readable: quiet player chrome, obvious slide/step position, accessible keyboard navigation and focus, visual and textual emphasis, and independent scrolling where necessary. |

## Primary workflow

1. Ask an AI for a lesson using the released schema and authoring guide, or author JSON yourself.
2. Save the document locally. In Windows CMD:

   ```cmd
   intuvis play "C:\Lessons\enumerators.json"
   ```

   The published desktop apphost is named Intuvis.exe. The command works from a directory containing the executable or when its location is explicitly on the user's PATH. No silent environment modification is required.
3. Intuvis acquires, validates, and atomically accepts the document.
4. The player shows the first slide/step; the learner explores at their own pace using previous/next/restart. Open and Paste remain alternative entry points.
5. Closing the deck or application does not change the source JSON.

## Learning experience

The player is a single Windows desktop window with a minimal toolbar, title, slide/step counter and reading surface. Use native Avalonia controls and a restrained learning-oriented theme rather than imitating a code editor's full chrome. Prefer generous spacing, readable text, monospace code, visible focus and semantic labels alongside color.

- **Static:** text, inspectable source, diagram, annotations.
- **Progressive:** reveal and highlight complete authored snapshots.
- **Interactive:** the learner advances, reverses and replays an authored visual trace. No execution engine or general-purpose event system.

Next enters the next step, then the following slide's first step; Previous enters the prior step, then the previous slide's last step. Clamp at deck endpoints. Restart selects the document's first slide/step. Controls act on logical state immediately regardless of animation. Ctrl+O opens; Left/Right navigate only outside editing/scrolling contexts; focusable buttons provide equivalent commands. An explicit jump list is optional; if implemented, jumps snap to their target. Code selection, copy and scrolling must not be intercepted by presentation shortcuts.

### Reference acceptance lesson: IEnumerator<T> and foreach

The MVP should represent all eleven requested beats using only generic primitives:

| Beat | Representation |
|---|---|
| Introduction | Heading/body text explaining enumerators. |
| IDE-like example | Read-only C# code. |
| Syntax and line numbers | Editor styling and bundled C# grammar. |
| Relationship to foreach | Illustrative manual enumeration of a List<int>, beside explanatory text. Do not assert all foreach loops lower identically. |
| Annotations | One-based inclusive source ranges and labeled explanations. |
| Collection diagram | Directed labeled nodes and a stable cursor node. |
| MoveNext/Current | Complete snapshots; cursor node moves to absolute logical positions, selected source/collection node emphasized. |
| Compilation error | Authored example of CS0029 assigning int to string. |
| Runtime exception | Authored example: modifying List<T> during enumeration invalidates the enumerator; the next MoveNext throws InvalidOperationException. |
| Correct alternative | Collect additions separately, then modify the original list after enumeration. |
| Summary | Text recap and illustrative state table. |

For List<int> {10,20,30}, the authored trace is before-first (not called, Current undefined), first (true,10), second (true,20), third (true,30), after-end (false, Current undefined). The renderer shows a label such as "Illustrative trace — code is not executed." Replaying a presentation does not invoke IEnumerator.Reset. Animated movement illustrates a transition; the target states are fully meaningful and identical with motion disabled.

A second, unrelated, manually authored lesson (e.g. water cycle) must use the same parser, composition, step projection and diagram renderer, without engine changes.

## Acceptance criteria

| ID | Evidence required at MVP exit |
|---|---|
| AC-01 | Isolated Windows run opens a valid JSON from CMD (relative/quoted absolute path), Open and Paste. With Wi-Fi/network disconnected, each renders the same file. Replace JSON content and reimport without recompilation. |
| AC-02 | Reference and unrelated presentations work through identical generic pipelines. No subject-specific classes, title conditionals, embedded lesson content or document-driven process/network/IO APIs. |
| AC-03 | All reference beats render. Navigate first→last→first→last, restart, check boundaries, compare exact projections. No cumulative mutations. Annotated code remains read-only/copyable and marker labels stay correct under scroll/resize. |
| AC-04 | Stack/split references each element once; invalid layout references fail before UI construction. Test split wide and narrow fallback, hidden/visible child reflow, left-to-right/top-to-bottom order, independent code scrolling, bounded local diagram coordinates. |
| AC-05 | With animations On, observe transitions for slides, element reveal, emphasis and node movement (arrows follow from interpolated geometry). Reverse or navigate rapidly, resize mid-motion, disable mid-motion and close/import during motion; the selected logical state always wins, no stale effects or retained controls. Repeat with Off; no instructional meaning lost. |
| AC-06 | Reject malformed/oversized/deep JSON, duplicate member names/IDs, missing/unknown values, unsupported versions, dangling references, invalid lines/layout/position bounds and aggregate limits. Invalid import does not reset prior deck or step. Diagnostics are actionable and distinct from authored example errors. |
| AC-07 | The shipped v1 schema is valid Draft 2020-12; all guide and reference examples validate structurally against the local schema and semantically through Core. Test schema-invalid fixtures rejected structurally and schema-valid but semantically invalid fixtures rejected by Core. No runtime schema downloads. |
| AC-08 | Review UI on 1280×720 and 1920×1080 at 100%, 125%, 150% Windows scaling (logical viewport differs); no inaccessible or irretrievably clipped content, keyboard focus/copy works, normal text aims for 4.5:1 contrast. No compliance claim without dedicated audit. |
| AC-09 | Ten sequential imports and repeated navigation do not duplicate controls or handlers or retain stale state/animations. Record performance; proposed ordinary warm-import target <1 s on the author's PC, not yet a benchmark. Resource-heavy invalid inputs are bounded before renderer work. |
| AC-10 | English schema, guide, sample documents, exact supported version, play/import instructions, motion-off behavior and semantic diagnostics match the implemented contract. A human-authored and an AI-authored document pass the same core validation. |

## Out of scope

Arbitrary C# compilation/debugging, scripts, shell commands, user-provided XAML/HTML, runtime AI, executable data, general expression or event language, custom widgets, graph auto-layout, rich animation timelines, autoplay, media or external assets (including URLs, local arbitrary file paths and binary payloads), authoring GUI, cloud sync/login/accounts, analytics, commerce, installer automation, dedicated CLI project and extra language grammars.

The formal schema, bounded declarative composition, basic animations and authoring guide are **not deferred**. They are explicit MVP completion requirements. The exact contract surface and dependency versions remain subject to the implementation spikes and author review described in [Implementation Plan](IMPLEMENTATION-PLAN.md).
