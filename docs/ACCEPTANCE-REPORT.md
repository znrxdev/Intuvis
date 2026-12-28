# Intuvis — Implementation and Acceptance Evidence

Status: Work in progress. This report distinguishes measured prototype evidence from integrated application verification. No release or merge is authorized.

## Repository and environment

- Dedicated branch: feature/mvp-implementation; approved documentation baseline aa248262c9a2fbdebb2f5944ab80b8aed815d38a. The main baseline remains c36b98983c9146f7bcebf5741d5e9e5f177824f6.
- Independent Windows checkout; no other project modified.
- Windows version 10.0.26300.0, installed SDK 11.0.101; .NET 10.0.16 runtime and reference pack present. Projects explicitly target net10.0 with C# 14. This is not a claim that the .NET 10 SDK is installed.

## Stage 0 — Isolated technical spikes

| Workstream | Actual result | Limitations |
|---|---|---|
| A Core | net10.0/C# 14 restore and compile succeeded; process used .NET 10.0.16, reported PASS duplicate property rejection, immutable array and C#14 null-conditional assignment. Intentional probe nullable warning; no compile errors. | Probe, not integrated implementation. |
| B Contract/schema | JsonSchema.Net 9.7.3 restored and executed a disposable Draft 2020-12 offline corpus. Valid integral spellings 1, 1.0, 1e0 recognized; fractional numbers rejected; Unicode scalar length, closed fields and local refs verified. Duplicate names rejected by preparse. External reference intentionally denied via registry. | Package license includes additional commercial binary usage terms; no runtime dependency selected. Huge exponent and lone escaped surrogate can throw; Core must handle safely. |
| C Desktop/rendering | Actual Windows headless probe: Avalonia/desktop/fluent/headless 12.2.2 with Avalonia.AvaloniaEdit+TextMate 12.0.0 restored without warnings, built without errors/warnings, local C# grammar yielded scoped tokens, read-only/line numbers/selection present, marker geometry and scroll worked. Windows apphost accepted quoted play path. Earlier Avalonia 12.0.0 restore reported NU1903, so updated family and rechecked. | Headless frame capture and startup invocation, not manual Windows desktop acceptance. |
| D Motion/UX | Actual Windows headless restore/build/run: native split fallback, finite crossfade/reveal/highlight, shared-progress diagram interpolation and attached connector geometry, reverse/cancellation and disabled motion settling tested in isolated prototype. | Not yet integrated; no visible user-window verification or FPS claim. |
| E QA/security | Actual net10.0/C#14 parse spike. Escaped duplicate alias rejected, trailing comments/commas rejected, malformed Unicode and astral scalar semantics observed, integral spellings require exact numeric token handling, decimal/double rounding cannot be relied on, explicit BOM handling needed, cancellation honored. | Test corpus to exercise implemented validator independently. |
| F Education | Eleven-beat enumerator fixture plan and unrelated water-cycle example, four visual storyboard states and concrete expected positions. Checked source documentation. | Expected states only, not output from running Intuvis. |

Decision: Stage 0 supports proceeding with the approved architecture. Use the verified Avalonia family and editor package combination. Continue precise structural checks in Core; formal schema/parity tools are evaluated at Stage 4. Timings and native GUI acceptance remain unmeasured.

## Integrated acceptance (pending)

Each AC-01 through AC-10 in MVP-SPECIFICATION.md is pending integration, automated tests and actual Windows checks. See subsequent entries at each completed stage. Do not interpret prototype evidence as integrated acceptance.

### Stage 0 supplemental evidence

The Code spike verified keyboard focus, read-only insertion prevention, synthetic clipboard copy, and scrolling. The Motion spike produced eleven passing headless assertions but did not exit normally; only the isolated probe was interrupted. This cleanup limitation is an explicit integrated Stage 3/6 risk, not a completed GUI verification.

## Stage 1 — First vertical slice

- Solution Release build: .NET 10 target, 0 warnings, 0 errors. Root independently ran VSTest: 83 passed, 0 failed, 0 skipped.
- Agent A implemented bounded parser, text/code models, diagnostics and deterministic full-state session, independently exercised exact integral representations, normalized source and reversal. Agent E separately implemented 83 xUnit tests. Agent B authored independent fixtures including two external Stage 1 presentations. Agent D implemented and independently compiled native player theme; Agent C implemented apphost, file/clipboard import, navigation, read-only code and render pipeline. Agent F authored candidate external sample lessons for Stage 2 onward.
- Actual built PlayerWindow exercised using Windows headless Skia: startup opened a quoted external file, next selected code, syntax-colored lines and marker visibly rendered (captured frame), valid unrelated pasted lesson replaced/reset the deck, malformed paste retained prior session and selected Step 2/2 with diagnostic, reverse worked, overlapping slow/new requests honored latest. Import commit made transactional, UI state only accepted after success; input cap references Core limit.
- Stage 1 end-to-end data-to-render gate passed using headless Windows and compiled apphost. Native Windows window DPI/keyboard/real animation/manual acceptance remains pending.
- The first Core implementation and tests are committed as c3ac525; this checkpoint adds the real Desktop application to the solution. Diagram composition and animation still await later stages.

## Stage 2 — Composition, diagrams and resolved snapshots

- Agent A added bounded explicit layout, directed diagrams and absolute per-step node positions; independent smoke: both candidate lessons and seven valid fixtures accepted, all 19 invalid rejected, full forward/backward projections identical including omitted overrides restoring baseline.
- Agent E added composition/diagram/fixture tests: 145/145 independent Windows xUnit assertions passed. Root reran the Release solution build and test at this checkpoint. Agent F supplied the eight-slide/16-state enumerator and two-slide/6-state water cycle external JSON; both Core-traversed forward/reverse. Agent B ran a private Draft 2020-12 parity draft against current Core: 9 valid accepted, 19 invalid rejected (including structural vs semantic-only cases); private parser corrected exact zero with huge exponent. Schema **not frozen yet**.
- Agent D created the bounded DiagramView with arrow geometry, label/edge summary and semantic emphasis; Agent C rendered native stack/split, collapsed hidden leaves, responsive narrow stacking and uniform diagram scaling/scroll. Actual headless integration: wide 691/345 logical region width, narrow 576 vertical with same child instances, resize restored split; hidden split child occupied available space; enumerator cursor x=45→205→365→205→45 and emphasis markers rendered; unrelated water-cycle rendered; invalid input retained exact active state. Headless screenshots inspected. Node movement is still a snap at this stage.
- Stage 2 gate passed for composition/diagram snapshots, independent validation and integrated headless rendering. Actual desktop/high-DPI and motion verification remain pending.

## Stage 3 — Motion, cancellation, and persistence

- Agent D implemented one finite native frame controller, shared diagram position/connector geometry interpolation, emphasis fade, and bounded app-owned AnimationPreferences; isolated actual linked 22 assertions passed, rendered intermediate and settled geometry captured. Closed normally. No fixed-rate frame loop.
- Agent C integrated a single shared clock per selected view: incoming slide fade, newly-visible element opacity, code emphasis marker fade, diagram motion, global checkbox and persisted motion preference, responsive structure change snap, stale file-picker protection and best-effort visual cleanup. Actual Headless/Skia integration build clean and harness exit 0: logical target immediately selected; intermediate slide/reveal/marker values between 0 and 1, exact final value; actual node x59.52 between x45 and x205, reverse exact x45; Off snaps and persists; rapid input/resize/replacement/closure cancels effects.
- Agent E independently exercised the real compiled PlayerWindow with forced Avalonia headless render ticks (not real monitor timing): slide opacity 0.2330, reveal/marker progress 0.3945, prior marker line2/target line3 then exact 1; cursor x86.568 with connector endpoint on that same interpolated rectangle. Latest-request wins for controlled slow/fast acquisitions including late success and error, invalid paste preserved exact prior session/index/view; close canceled pending requests and stale results could not recreate deck. Off/On persisted via freshly loaded isolated settings, reverse and reflow settled exactly, old view/effect disposal verified observably.
- Measured headless warm import-to-logical-view attach, preloaded enumerators JSON bytes, motion Off, excludes disk/picker/native monitor: two independent ten-import runs min/max/mean 9.27/16.33/14.65 ms and 10.37/20.68/15.89 ms. Same 147 visual descendants after equivalent navigation each time and repeated cycles. Observable control count only; no GC leak, memory, FPS, real-display latency or DPI claim. Actual Windows UI and current display scale to verify at final gate.
- Root checked NuGet direct/transitive vulnerability list: no known package advisories returned for Core, Desktop or Core.Tests from current feeds at this check. Package versions pinned; this is not a security guarantee.
- Stage 3 motion gate passed with real headless integration evidence; native Win32 graphical and DPI acceptance still distinct. Contract vocabulary unchanged; no authored motion instructions, schema formalization may proceed.

## Stage 4 - Formal schema and independent parity

- Agent B froze the local Draft 2020-12 schema at schemas/presentation.v1.schema.json and updated the contract and authoring guide. The independent pinned, test-only Python evaluator passed the meta-schema check, 49 case assertions and external-reference denial. A separate actual Core loader probe evaluated the same 49 raw inputs: 49 passed. This includes both sample files, all four complete documentation examples, exact numeric spelling, Unicode, malformed input and semantic-only rejection. The checked-in evaluator is the structural oracle; the xUnit suite independently checks Core; the one-off paired probe was isolated development evidence.
- Agent E independently reran the committed-schema candidate evaluator: 49/49, including offline reference denial. No structural mismatch found in source review. Core alone enforces semantic rules and raw-input constraints that cannot be expressed in JSON Schema. No Python or external schema retrieval is part of the runtime.
- Root reran Release build (0 warnings, 0 errors), Core tests (145/145) and the independent evaluator (49/49). Stage 4 gate passed.

## Stage 5 - Reference curriculum and authoring

- Agent F authored the IEnumerator<T>/foreach external sample (8 slides, 16 states) and unrelated water-cycle sample (2 slides, 6 states). Independently reran both through the final local schema and actual Core: zero diagnostics, exact cursor X=45,205,365,525,685, reverse equality and restart for both. The same generic renderer supports both. Samples remain unchanged after schema finalization.
- The guide explains complete authoring documents, explicit layouts, stable IDs, absolute positions, semantic validation, troubleshooting and AI-neutral generation. All four complete guide/contract JSON examples passed both validators in Stage 4. Sample README documents build/play, controls and learning references.
- Root launched the actual Windows Intuvis app from CMD with the enumerator JSON. Native accessibility state confirmed all eight slides through the final summary, compiler/runtime illustrative annotations, trace diagram and disabled Next at the endpoint; checkbox disabled/re-enabled motion; app window closed. Native screenshots inspected at approximately 1102x792 and 1920x1032 window dimensions. Large view shows full diagram; smaller view supports scrolling. No display configuration changed.
- Stage 5 gate met for content, schema, Core and native reference playback. Network-disconnected and full DPI matrix remain explicit Stage 6 manual checks.
