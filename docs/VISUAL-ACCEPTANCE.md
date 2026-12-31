# Obsidian Violet visual acceptance

## Intuvis 0.2.0 on main

The accepted Cognitive Learning Experience changes are included in 0.2.0. The compositor comparisons below document the final visual behavior that was promoted from `0.2.0-cognitive.3`. The Windows per-user installer now builds 0.2.0 from `main` and keeps the `intuvis play` command. The presentation contract and the official lesson samples remain at v1.

The promotion build passed 152 Core tests, 49 independent schema assertions and 74 desktop acceptance checks. Four checks cover the prototype animation preference, adoption of the experimental reading and motion settings, precedence after a permanent save and migration on first launch. [Windows installation](../README.md#install-the-stable-version-on-windows) · [Preference migration](COGNITIVE-EXPERIENCE-DESIGN.md#preferences-and-contract-boundaries)

## Compositor cadence and stronger ambience

The `0.2.0-cognitive.3` pass starts at `22d0b62`. Workspace ambience previously used a 100 ms UI sampling interval and 19/23-second, low-amplitude fades. The limited color change between samples produced visible plateaus. Native Windows software-rendered sampling at a 1440 × 840 DIP client size compared the same settled enumerator trace, with each ambient layer isolated. The APNGs below interleave the captured sequences on the same time axis. Their sample intervals include window capture overhead and do not represent monitor refresh or presented frame pacing.

| Native comparison | Previous build | Compositor build |
| --- | --- | --- |
| [Obsidian workspace light](visual-acceptance/motion-cadence/01-workspace.png) | 8 distinct rasters from 24 captures over ~3.3 s, with a maximum 4-level RGB channel change. | 24 distinct rasters from 24, maximum 27-level change. |
| Ivory workspace light | 9 distinct rasters from 21, maximum 4-level change. | 19 distinct rasters from 21, maximum 11-level change. |
| [Obsidian diagram crest](visual-acceptance/motion-cadence/02-diagram.png) | Maximum 22-level RGB channel change in the dot region. | Maximum 114-level change in the same region. |
| Ivory diagram crest | Maximum 27-level change in the dot region. | Maximum 69-level change, confined to the same dot region. |
| Ambient preferences off | Four identical rasters. | Four identical rasters. |

The new workspace glow uses two fixed-position pools of light with different periods. The two paints are confined to their visible regions and the opacity is baked into immutable brushes. The shorter, stronger diagram crest preserves each dot's center and radius. Native minimizes suspended both effects and closing the presentation stopped the workspace layer. Rapid reversal settled at the last selected authored state. The semantic trace reached 98 percent around 406 ms in the new test, compared with 70 percent around 422 ms in the previous build.

In single 2.4-second whole-process software-renderer samples with capture paused, diagram-only CPU time was 1,297 ms before and 1,656 ms after, while managed allocations decreased from about 400 kB to 139 kB. Workspace-only CPU time was 703 ms before and 1,359 ms after, with about 139 kB and 205 kB allocated respectively. An uncapped full-area prototype consumed about 3,031 ms of CPU time in the same workspace scenario. The final pass caps redraw cadence and bounds the wash rectangles. With ambience disabled the new sample recorded zero CPU time at the process timer's resolution. These samples include compositor and framework work, vary across runs, and do not establish the GPU cost or the physical display rate. [Architecture](IVORY-VIOLET-AND-MOTION.md#ambient-and-semantic-clocks)

The Release build and 152 Core tests, 49 schema assertions and 70 desktop checks passed. Four desktop checks cover starting visible compositor layers, suspending and resuming on minimize/restore, and stopping the replaced grid on navigation. The experimental `win-x64-cognitive.3` output is separate from the stable CLI.

## Ivory Violet, motion and workspace ambience

Comparison starts at `f552589`. The baseline Release build, 152 Core tests, 49 schema checks and 59 desktop checks passed. The baseline and revision were exercised on actual Win32 windows in an inactive private desktop. Capture used `PrintWindow` and Windows software-rendered Avalonia surfaces. Screenshots are the original native window rasters, with popup surfaces composited at their native window coordinates. The contact sheets use only crops or resizing of those captures.

| Scenario | Evidence and result |
| --- | --- |
| Before and after | [Baseline at 1440 × 840](visual-acceptance/ivory-motion/01-stable-trace.png), [Obsidian](visual-acceptance/ivory-motion/02-obsidian-trace.png), [Ivory](visual-acceptance/ivory-motion/03-ivory-trace.png). The authored state is unchanged. |
| Theme and controls | [Ivory settings](visual-acceptance/ivory-motion/04-settings.png), [Refocus](visual-acceptance/ivory-motion/05-refocus.png). System, Dark and Light were selected in the native flyout with the existing lesson view and reading offset retained. |
| Guided Focus and annotations | [Guided Focus at 1280 × 720](visual-acceptance/ivory-motion/06-guided-1280.png), [lateral notes at 1920 × 1080](visual-acceptance/ivory-motion/07-lateral-1920.png). Source and note identifiers agree. Related line ranges remain clickable. |
| Unrelated lesson | [Maximized water cycle](visual-acceptance/ivory-motion/08-water.png). Diagram and explanation remain in authored order. |
| Minimum window | [Ivory after scroll](visual-acceptance/ivory-motion/09-minimum.png), [Settings scrolled](visual-acceptance/ivory-motion/10-minimum-settings.png). Actual minimum client size was 540 × 467 DIPs for the requested 540 × 460 DIPs. |
| Immersive workspace background | [Obsidian](visual-acceptance/ivory-motion/11-workspace-dark.png), [Ivory](visual-acceptance/ivory-motion/12-workspace-ivory.png). The broad violet and cool washes remain behind the reading content and independent of the diagram grid. |

### Motion evidence and measurements

The [semantic frame sequence](visual-acceptance/ivory-motion/13-semantic-frames.png) shows the authored cursor moving from x=192 to x=352, with intermediate positions sampled from the actual rendered state. In the comparison, the baseline had reached 96.5 percent at 247 ms and was settled at the next capture. The revised view measured approximately 18 percent at 251 ms, 69 percent at 471 ms and 99.6 percent at 678 ms. Capturing frames adds overhead, and these wall-clock observations include view attachment, callback scheduling and window capture. They do not establish a presented frame rate.

The [diagram ambience sequence](visual-acceptance/ivory-motion/14-diagram-ambient-frames.png) isolates several successive samples in each theme. Comparing the first and last captured frames with the workspace effect disabled, 1,338 pixels changed within the Ivory grid and 1,330 within the Obsidian grid. Maximum RGB channel deltas were 23 and 11 respectively. No pixels outside the diagram canvas changed. Two captures with both ambient effects off were identical. Native selection and minimization checks confirmed independent semantic and ambient controls and grid suspension when scrolled out of the viewport.

The [workspace ambience sequence](visual-acceptance/ivory-motion/15-workspace-ambient-frames.png) and [sampled preview](visual-acceptance/ivory-motion/workspace-sampled.gif) show actual frames with diagram ambience disabled. The preview uses about one-second sample intervals. In the 1920 × 1080 immersive capture, RGB differences between the first and final samples were bounded to the reading area, with maximum deltas of 7 levels in Dark and 3 in Light. The native shared clock moved to its 100 ms interval with only workspace ambience enabled. With both ambient choices off or the window minimized, it stopped.

Whole-process CPU time and managed allocations were sampled in a settled trace without screenshots during each 2.4-second interval. Software-renderer results varied across passes. Diagram ambience alone used about 172–766 ms CPU and 0.40 MB allocated bytes, compared with about 156–219 ms CPU and zero measured managed allocations when both ambient effects were off. Workspace ambience alone at 1920 × 1080 used about 563 ms CPU and 0.14 MB allocations. These measurements include the native renderer, UI thread, process background work and framework allocations. No hardware renderer timing, display synchronization or 280 Hz measurement was obtained. The workspace animation uses compositor opacity on two retained layers and the lower cadence to reduce this overhead. Both effects can be switched off separately.

### Correction passes

- The earlier 260 ms ease-out left too little time to notice the transition. The new 620 ms diagram budget begins at the first animation callback and distributes motion through a cubic ease-in and ease-out.
- The first Ivory palette had insufficient contrast for the active note and tokens over the line highlight. A deeper accent, dark code-comment adjustment and theme-specific line fill improved the calculated contrast of the tested pairs.
- The first settings popup was tall and its selector met the scroll thumb at the minimum window size. A bounded scroll surface and right inset preserve access to all choices, including Guided Focus and separately switchable ambience.
- The tall diagrams now receive a height budget that reserves room for adjacent authored explanation. Short single-step content in large windows is centered in the reading stage. The first four personal iterator slides were reviewed separately, including the comparison, deferred execution and state machine.
- The workspace initially had a flat canvas behind the content. Two independent, very slow fixed-position washes provide visual depth and are controlled separately from diagram ambience. The native dark and light samples show the treatment with both foreground and footer geometry retained.

### Regression and publication

The Release build has zero warnings and errors. The Core suite passed 152 tests, independent schema verification passed 49 assertions and desktop acceptance passed 66 checks. Both official lessons and the three personal lessons were loaded on Windows, including every authored slide and step. A repeat native pass with workspace ambience also verified stopping the clock when the lesson closes. The personal lesson originals have matching before and after hashes and their screenshots remain in the local review folder. The experimental framework-dependent Windows x64 output is published separately at `Intuvis-output/cognitive-learning-experience/win-x64-cognitive.2`. No schema, Core model or official lesson data changed. Further verification of the physical monitor, GPU path, cross-monitor DPI, assistive technology and personal learning outcomes remains open. [Design and architecture](IVORY-VIOLET-AND-MOTION.md)

## Cognitive Learning Experience

The comparison build is stable v0.1.0 at `c33d4571ee2acaa09af5c5f3bf35758c642fb7f3`. The baseline passed the Release build, 152 Core tests, 49 independent schema assertions and 32 desktop checks. Both versions were reviewed on an inactive private Win32 desktop using actual Windows application windows, Avalonia's Windows software renderer and `PrintWindow`. The popup comparisons include the native popup surface at its window coordinates. Windows display settings were left in place.

### Before and after

These captures show the same step of the same v1 document at a 1440 × 840 DIP client size, with default settings. Both render `Current: 20` and the corresponding authored emphasis. The experimental version keeps the established workspace and adds the Refocus entry point. Adaptation becomes more pronounced when larger media regions or custom reading preferences are available. [Stable trace](visual-acceptance/cognitive-learning/01-stable-trace-1440.png) · [Experimental trace](visual-acceptance/cognitive-learning/02-experimental-trace-1440.png)

| Native scenario | Reviewed outcome |
| --- | --- |
| [Prose at 1280 × 720](visual-acceptance/cognitive-learning/03-reading-1280.png) | The introduction uses a centered reading measure with separate title, heading, body and caption. |
| [Mixed at 1280 × 720](visual-acceptance/cognitive-learning/04-mixed-1280.png) and [1920 × 1080](visual-acceptance/cognitive-learning/05-mixed-1920.png) | Code and diagram fit beside each other. The wider diagram shows every stop, and the active line, note and diagram state remain visible together. |
| [Maximized annotated code](visual-acceptance/cognitive-learning/06-code-lateral-maximized.png) | Short source starts at the top of its panel. Its notes sit beside it, and the separate paragraph keeps the authored placement. |
| [Refocus](visual-acceptance/cognitive-learning/07-refocus.png) | The panel shows the authored slide context, the selected step and the emphasized targets. Replay is available after an adjacent step and leaves the selection in place. |
| [Guided Focus](visual-acceptance/cognitive-learning/08-guided-focus.png) and [immersive mode](visual-acceptance/cognitive-learning/09-immersive.png) | Guided Focus reinforces the present code and diagram targets. Immersive mode increases usable media area and retains the context bar, timeline and selection. The immersive capture uses the separate Immersive density with Source Sans 3. |
| [Minimum after scrolling](visual-acceptance/cognitive-learning/10-minimum-scrolled.png) and [minimum Settings](visual-acceptance/cognitive-learning/11-minimum-settings.png) | The requested 540 × 460 DIP minimum produced a 540 × 467 DIP client in this environment. The footer remains reachable, vertical scroll reaches the state summary, and the diagram has its own horizontal scroll. Settings and the larger Immersive preview fit. |
| [Maximized water cycle](visual-acceptance/cognitive-learning/12-water-maximized.png) | The same renderer emphasizes the authored diagram state and places the explanation below it. |

### Corrections and verification

| Observed in review | Correction and recheck |
| --- | --- |
| The first wide-window captures lost part of the right and lower window edges. | Moved the test window within the private desktop before recapture. The 1920 × 1080 client capture shows both edges and the footer. Maximized captures provide a separate check. |
| The first Settings flyout extended below the minimum window. | Reduced redundant hint copy and spacing and aligned the selector text. The native dropdown and persistence checks passed for all four fonts, three densities and Guided Focus. |
| The Comfortable prose column read too wide and source sat low beside taller notes. | Reduced the Comfortable prose measure to 700 DIPs and aligned the source at the top. Recaptures show the revised paragraph wrap and the source aligned with its notes. |

| Check | Result |
| --- | --- |
| Release build and automated checks | Zero warnings and errors. 152 Core tests, 49 independent schema assertions and 59 desktop acceptance checks passed. |
| Windows navigation and motion | Exercised resizing, maximize, immersive mode, routed arrow-key navigation, rapid reversal and exact selection with animations off on the native window. Headless input checks also cover Escape, Ctrl+R and timeline navigation. |
| Real v1 lessons | Both official samples and all three available personal lessons opened. Every personal lesson slide and step was selected on Windows and the original file hashes matched. Reviewed representative prose, short and long source, annotated code, comparisons, state machines, compiler and runtime examples, and diagram-focused slides. Personal captures stayed in the local verification folder. |
| Experimental Windows x64 | The framework-dependent build is published to `Intuvis-output/cognitive-learning-experience/win-x64`. Smoke checks use the published apphost, a private desktop and the existing `play` command. |

These checks establish presentation and state behavior for the tested lessons and Windows configuration. Physical 280 Hz frame pacing, live cross-monitor DPI, assistive technology narration and effects on comprehension or retention remain unmeasured. The [personal evaluation protocol](PERSONAL-EVALUATION-PROTOCOL.md) provides a way to compare the two experiences.

## Interactive state visualization

The refinement started at `9b2482c167bddff330d6433e56c874022445f73f`. The baseline Release build, 151 Core tests, 49 independent schema assertions and 28 desktop checks passed. The workspace, welcome, navigation, settings and immersive mode are retained.

The earlier sample placed a diagonal connector between a fixed label and a moving badge. Its explanation sat below both columns. The supplied concept suggested clearer alignment between the badge and selected position, a smaller execution disclaimer and state information beside the graphic. The sample now centers the enumerator above the collection, moves the authored Position marker directly above each stop and places the authored state immediately below the diagram. Both captures show the same active step. [Before](visual-acceptance/state-visualization/00-previous-active.png) · [After](visual-acceptance/state-visualization/02-active.png)

### Windows review

The following are native application captures from an inactive private Win32 desktop. They used the same window capture method as the learning workspace review. The Windows display configuration was left as found.

| Scenario | Reviewed result |
| --- | --- |
| [Before first](visual-acceptance/state-visualization/01-before-first.png) | The rounded connector ends at the Position marker above Before first. The state says MoveNext was not called and Current is undefined. |
| [Active item](visual-acceptance/state-visualization/02-active.png) | The connector ends at the centered marker over 20. Position 1, true and Current 20 match the selected step and line note. |
| [After end](visual-acceptance/state-visualization/03-after-end.png) | A direct jump to step 5 places the marker over After end. The corresponding state says false and Current is undefined. |
| [Water cycle](visual-acceptance/state-visualization/04-water-cycle.png) | The unchanged lesson keeps all four directional labels legible. The highlighted cloud and its existing connections use the same generic emphasis. |
| [Immersive](visual-acceptance/state-visualization/05-immersive.png) | The active position and authored values survive hiding the explorer. Escape restores the workspace. |
| [1280 DIP split](visual-acceptance/state-visualization/06-regular-1280.png) and [780 DIP narrow view](visual-acceptance/state-visualization/07-narrow.png) | The two columns fit at 1280 DIPs with code wrapping. At 780 DIPs the authored order stacks and the graph and all three state values are reachable by scrolling. |
| [Expanded description](visual-acceptance/state-visualization/08-description.png) and [minimum window](visual-acceptance/state-visualization/09-minimum.png) | The description exposes the highlighted nodes and authored connections in a compact selectable summary. At 540 × 460 DIPs the timeline and navigation fit on separate rows. |

The first Windows pass exposed truncation in highlighted Before first and Cloud droplets labels. The final typography measures short labels at the stronger weight and fits both weights within their node, retaining wrapped or trimmed text for longer labels. The first disclosure also listed each node on a separate row. The revised summary groups node names and keeps the directed connections distinct. The final pass also confirmed the short timeline fits at 780 DIPs without an extra horizontal scroll range.

### Contract and coverage

The rendered values are five authored text leaves selected by existing visibility sets. The layout uses a nested stack and the cursor uses absolute node position overrides. This provides a reusable v1 pattern for showing position, values or conditions in a lesson. The contract has fixed edge endpoints and freeform text values. The established `Enumerator e` to `Position` edge follows its marker, and the sample aligns that marker with the highlighted stop. These figures require no change to the schema, Core model or import validation.

| Check | Result |
| --- | --- |
| Restore and Release build | Passed with zero errors and zero warnings. |
| Core regression suite | 152 passed, including exact authored trace state on non-sequential jumps. |
| Independent Draft 2020-12 schema verification | 49 passed, including the refined enumerator and unchanged water cycle documents. |
| Desktop acceptance suite | 32 passed. The new checks confirm authored edge counts, attached ports during interpolation, straight and reciprocal routing, and finite routes for coincident nodes. |
| Private Win32 desktop | Both lessons opened. Normal, immersive, narrow and maximized windows, direct step selection, rapid navigation and adaptive diagram sizing were verified. |
| Published Windows x64 executable | Both lessons loaded through `Intuvis.exe play "<path>"` from the standard output folder. |

The current output is `Intuvis-output/obsidian-violet/win-x64`. The previous workspace build is archived at `Intuvis-output/obsidian-violet/win-x64-9b2482c`. The prior redesign archive and the original MVP output remain available.

Routing is local to each pair of nodes. Dense authored graphs can still have crossings and overlapping labels. Physical 280 Hz frame pacing, cross-monitor DPI transitions and screen-reader narration remain unverified.

## Learning workspace

The refinement started at `d91611c59dd7ee19796fab7cae726afd5f4667ba`. The baseline passed a clean Release build, 145 Core tests, 49 independent schema assertions and 12 desktop acceptance checks.

The supplied concept image guided the left explorer, compact context row, paired educational panels and step timeline. The workspace uses the lesson's authored titles, content and step order. The approved welcome screen and the original JSON documents are preserved. The Core change is a bounds-checked operation that selects an exact slide and step in the existing session.

### Native captures

These screenshots are from the actual Win32 app on an inactive private desktop. Capture used `PrintWindow` and Avalonia's Windows software renderer. Regular captures use a 1440 × 840 DIP client area. The narrower captures cover 1280 DIPs, 780 × 720 DIPs and the 540 × 460 DIP minimum. The maximized capture uses the available Windows work area. No system display settings changed.

| Scenario | Reviewed outcome |
| --- | --- |
| [Introduction with Slide Explorer](visual-acceptance/workspace/01-introduction.png) | The explorer shows all eight authored titles and the selected slide. A single-step introduction shows only its step count. |
| [Annotated C#](visual-acceptance/workspace/02-annotated-code.png) | The editor, Copy action and semantic note cards form one panel. The active note corresponds to the highlighted source line. |
| [Code and diagram](visual-acceptance/workspace/03-code-diagram-split.png) | Both panels stay visible with the explorer open. The viewport shows all trace nodes and an integrated description disclosure. |
| [Active enumerator](visual-acceptance/workspace/04-active-enumerator.png) | The cursor connector joins the node boundary. Node 20, the source marker, the emphasized note and the selected step describe the same authored state. |
| [Direct timeline selection](visual-acceptance/workspace/05-timeline-direct.png) | Selecting step 5 directly renders the After state and changes the primary action to Next slide. |
| [Collapsed explorer](visual-acceptance/workspace/06-collapsed.png) | The lesson gains width and keeps its selected step. The context row retains the explorer toggle. |
| [Narrow stack](visual-acceptance/workspace/07-narrow-stacked.png), [scrolled diagram](visual-acceptance/workspace/07-narrow-diagram.png) and [explorer overlay](visual-acceptance/workspace/07-narrow-explorer.png) | Code and diagram reflow in authored order. Scrolling reaches the full graph. The explorer opens above the content and dismisses with Escape. |
| [Immersive mode](visual-acceptance/workspace/08-immersive.png) | The explorer is hidden. The selected step, timeline and exit action remain available. |
| [Water cycle](visual-acceptance/workspace/09-water-cycle.png) | The same renderer presents the unrelated lesson with its own slides, labels and active connectors. |
| [Completion](visual-acceptance/workspace/10-completion.png) | Slide and step counts agree with the selected final state. Previous and Restart are available. |
| [1280 DIP window](visual-acceptance/workspace/11-regular-1280.png), [minimum window](visual-acceptance/workspace/12-minimum.png) and [maximized](visual-acceptance/workspace/13-maximized.png) | The medium split remains visible with wrapped source, the minimum footer separates the timeline from the actions, and the maximized window retains the content width limits. |

The trace offers a direct comparison with the previous player's [native split capture](visual-acceptance/windows/04-code-diagram-split.png).

### Corrections and verification

| Observed in Windows | Correction and recheck |
| --- | --- |
| At 1280 DIPs the diagram needed a wider slot, leaving the first two C# lines partially outside the editor. | Enabled visual wrapping in narrow code panes. In the recapture, both lines and the complete diagram are readable. Copy preserves the original source. |
| Giving the wrapped editor only a maximum height caused even a six-line example to leave a tall blank area and pushed line notes below the visible area. | Sized the editor from its measured visual-line height with a 420 DIP limit. The final regular and 1280 DIP captures show the short source and its notes together. |
| Hiding the context row actions in immersive mode shortened that row and moved a narrow lesson scrolled to its diagram. | Kept the row height stable. The native check confirmed the exact scroll offset survived entry. |

| Check | Result |
| --- | --- |
| Restore and Release build | Passed with zero warnings and zero errors. |
| Core regression suite | 151 passed. New cases cover direct selection, deterministic state and invalid or unchanged indices. |
| Independent Draft 2020-12 schema verification | 49 passed. The schema and both reference JSON documents are unchanged. |
| Desktop acceptance suite | 28 passed under Avalonia Headless. Coverage includes direct selection, timeline keyboard navigation, import and restart synchronization, explorer restoration, copy, reduced motion and rapid cancellation. A synthetic 100-slide lesson with a 100-step final slide verified scrolling to both selected targets. |
| Private Win32 desktop | Explorer selection and overlay, direct timeline jumps, immersive restoration, narrow scrolling, completion, maximize and restore, and both lessons were verified on native app windows. |
| Windows x64 publication | The framework-dependent executable starts with `Intuvis.exe play "<path>"` and opens both unchanged reference lessons. |

The updated executable is in `Intuvis-output/obsidian-violet/win-x64`. The earlier Obsidian Violet build is in `Intuvis-output/obsidian-violet/win-x64-d91611c`. The original MVP remains in `Intuvis-output/win-x64`.

Physical 280 Hz frame pacing, live cross-monitor DPI changes and screen-reader narration remain unverified. Screenshots and cancellation checks establish rendering and logical state behavior on this Windows setup.

## Earlier Obsidian Violet redesign

### Baseline

The inherited redesign checkpoint was `d6fb91fbfbad358ff39ab0746f68093c1a35181d`. It already contained the centralized theme, bundled Inter and JetBrains Mono fonts, C# token colors, annotated code, redesigned diagram primitives, responsive composition and revised motion timing. The window still used the MVP shell. Restore, Release build, all 145 Core tests and all 49 independent schema assertions passed before the integration.

The functional MVP reference is `b49ea52426e92723af10b812ae3427a3502ae0f1`. Dot recorded eight MVP frames with Windows headless Skia at 1280 × 720. Two comparisons are included below. The old shell gave roughly 144 pixels to a persistent toolbar and animation checkbox, displayed disabled controls on the welcome screen and clipped the last trace node in the equal split.

| View | Functional MVP · headless Skia | Obsidian Violet · native Windows |
| --- | --- | --- |
| Welcome | [Before](visual-acceptance/before/01-welcome.png) | [After](visual-acceptance/windows/01-welcome.png) |
| Code and diagram | [Before](visual-acceptance/before/04-code-diagram-split.png) | [After](visual-acceptance/windows/04-code-diagram-split.png) |

### Native Windows review

The first review ran Intuvis in the interactive Windows session. It confirmed the native file picker through Ctrl+O, import of the unchanged enumerator sample, Right-arrow navigation and the initial five visual scenarios. The correction review used an inactive private Win32 desktop at the user's request.

The final PNGs are captures of Intuvis HWNDs via Win32 `PrintWindow` with Avalonia's Windows software renderer. The settings image places the separate native popup capture at its window-relative position. The screenshots include the Win32 frame, so the image dimensions differ from the requested client sizes. The primary views used 1280 × 820 DIPs. Additional captures cover 780 × 720, 540 × 460 and maximized. Display settings were left as found.

| Scenario | Reviewed outcome |
| --- | --- |
| [Welcome](visual-acceptance/windows/01-welcome.png) | Centered mark, tagline and import actions. Inactive navigation is hidden. |
| [Introduction](visual-acceptance/windows/02-introduction.png) | Strong slide title and centered prose column. The deck title provides context without dominating the chrome. |
| [Annotated C#](visual-acceptance/windows/03-annotated-code.png) | Keywords, generic types and numbers have distinct token colors. JetBrains Mono, line numbers and aligned notes remain visible without a scrollbar on this snippet. |
| [Code and diagram](visual-acceptance/windows/04-code-diagram-split.png) | Both columns remain legible with all five trace nodes, including After, visible in the wide split. |
| [Active enumerator](visual-acceptance/windows/05-active-enumerator.png) | The code highlight, node 20 and the connector to the cursor agree with the same step. The arrow meets the cursor boundary. |
| [Authored compiler error](visual-acceptance/windows/06-compiler-error.png) | Line 4, CS0029 and the explanation share pink semantic styling and an explicit authored-example label. |
| [Authored runtime exception](visual-acceptance/windows/07-runtime-exception.png) | Line 4 and InvalidOperationException use amber semantic styling and an explicit authored-example label. |
| [Water cycle](visual-acceptance/windows/08-water-cycle.png) | The unchanged lesson shows all four process labels and arrowheads, with the cloud node emphasized. Its diagram frame ends at the viewport width. |
| [Settings](visual-acceptance/windows/09-settings.png) | The single animation toggle sits above the active lesson. Opening and dismissing it preserves the session and view. |
| [Immersive mode](visual-acceptance/windows/10-immersive.png) | The exit and navigation controls remain available. The active step and graph match the normal view. |
| [Narrow stacked](visual-acceptance/windows/11-narrow-stacked.png) and [scrolled diagram](visual-acceptance/windows/12-narrow-diagram.png) | The split reflows in reading order. Scrolling reaches the whole diagram, including the last node. |
| [Completion](visual-acceptance/windows/13-completion.png) | The final slide shows a full track and Complete. Previous and Restart remain available. |
| [Maximized](visual-acceptance/windows/14-maximized.png) and [minimum window](visual-acceptance/windows/15-minimum.png) | The maximized window retains its reading measure. Title, caption controls and footer fit at minimum size, and the lesson can scroll. |

### Corrections from the review

| Observed | Correction and recheck |
| --- | --- |
| Annotation rails overlapped the first source glyph. | Moved annotation dots and the emphasis rail into a dedicated native editor margin. Recaptured the annotated and highlighted examples. |
| A six-line code sample exposed an unnecessary vertical scrollbar. | Disabled scrolling past the end of the document and adjusted the code pane height to match its line metrics. The checked snippet measured about 147 DIPs of content in a 158 DIP editor viewport. |
| The intro was pinned to the wide layout and the water-cycle frame stretched far past the diagram. | Bounded the reading column for prose and single-column slides. Limited the diagram frame to its viewport width and retained wide regional splits where authored. |
| The diagram description looked like a large default button. | Styled the native expander as a compact secondary control and refined the background dots. |
| Entering immersive mode at the bottom of the narrow trace moved the reading position. | Reserved the document context row height when its close action is hidden. Re-ran the narrow case and verified the exact scroll offset survived. |

### Verification

| Check | Result |
| --- | --- |
| Solution restore and Release build | Passed with zero warnings and zero errors. |
| Core regression suite | 145 passed. |
| Independent Draft 2020-12 verification | 49 passed, including the meta-schema, fixture and sample cases, and denial of an external reference. |
| [Desktop acceptance checks](../tests/desktop-acceptance/Program.cs) | 12 passed under Avalonia Headless, including actual clipboard paste, Ctrl+C, previous/next/restart, motion cancellation, persistence, responsive reflow and atomic failed import. |
| Native Windows behavior | Win32 hit tests recognized caption drag, minimize, maximize, close and the client-area Settings action. The window reported per-monitor DPI awareness. Native maximize and restore were confirmed. Settings, Escape, navigation in immersive mode, narrow scroll access, failed import and rapid navigation were also checked against the live window. |
| Published executable | The framework-dependent Windows x64 app started on the private desktop and loaded both unchanged lessons with `Intuvis.exe play "<path>"`. Each successful load updated the real window title to the matching deck title. |

Run the desktop behavior checks from the repository root.

```powershell
dotnet run --project tests/desktop-acceptance/DesktopAcceptance.csproj -c Release
```

### Earlier verification limits

Frame pacing on a physical 280 Hz display, live cross-monitor DPI changes, the full Windows pointer gesture sequence for caption drag and edge resizing, and screen-reader narration remain outside this run. Win32 hit tests verify caption roles and DPI awareness. They do not measure physical-display motion or multi-monitor transitions.

See the [design system](DESIGN-SYSTEM.md) for implemented tokens and layout rules.
