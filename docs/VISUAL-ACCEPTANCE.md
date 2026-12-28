# Obsidian Violet visual acceptance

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
