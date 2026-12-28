# Obsidian Violet

Intuvis uses a quiet dark shell, a violet primary action and distinct surfaces for source code and diagrams. The window displays the presentation title as context, followed by the slide title and the authored layout in reading order.

## Color

[`PlayerTheme`](../src/Intuvis.Desktop/Visual/PlayerTheme.cs) exposes shared brushes and typography as typed C# properties and named Avalonia resources. It applies a compact dark Fluent theme and styles its native control templates.

| Role | Token | Value |
| --- | --- | --- |
| Reading background | Canvas | `#0C0E14` |
| Chrome, footer and notes | Surface | `#141720` |
| Settings and code header | Surface Elevated | `#1A1E29` |
| Control and hover surface | Surface Interactive | `#202431` |
| Quiet boundaries | Border Subtle | `#292D3A` |
| Stronger boundaries | Border Strong | `#373D4B` |
| Primary action, focus and emphasis | Primary Accent | `#B3A3FF` |
| Primary action pressed | Secondary Accent | `#A99AF9` |
| Primary action hover | Accent Hover | `#C4B5FD` |
| Active node, welcome mark and selection | Accent Surface | `#25223C` |
| Main reading color | Text Primary | `#E8EAF2` |
| Captions and document context | Text Secondary | `#959BAC` |
| Gutter, secondary metadata and disabled controls | Text Muted | `#858DA1` |
| Code editor and diagram frame | Code Surface | `#10131B` |
| Informational teaching notes | Information | `#A9D5FF` |
| Authored runtime examples | Warning | `#EBCB8B` |
| Authored compiler examples and player errors | Error | `#F38BA8` |
| Player error surface | Error Surface | `#39242D` |
| Pressed error action | Error Pressed | `#442736` |
| Positive semantic color | Success | `#83D5BF` |

The muted token is lighter than the initial palette to improve gutter and metadata legibility. Semantic annotations pair their color with a line number and a written category. A diagram's active node pairs its violet border and fill with an asterisk and stronger label weight.

## Type and spacing

Inter is bundled for the interface and diagram labels. JetBrains Mono is bundled for source and annotation identifiers. Both font license files ship with the app.

| Content | Size in DIPs |
| --- | --- |
| Welcome tagline | 42 |
| Slide title | 32 |
| Authored heading | 22 |
| Settings heading | 18 |
| Authored body | 17 with a 27 DIP line height |
| Code | 15 |
| Buttons | 14 |
| Captions and metadata | 13 and 12 |

Spacing uses 4, 8, 12, 20 and 28 DIPs. The reading page uses 28 DIP side insets. The top bar is 48 DIPs tall, typical buttons are at least 36 DIPs tall, and surfaces use 8 or 10 DIP corners. Captions and prose wrap with the reading column.

## Shell and controls

The application bar groups Open JSON, Paste JSON, Settings and immersive mode ahead of the Windows caption controls. Secondary actions use readable vector marks with accessible names and tooltips. Icons share a 24-unit artboard and inherit the button foreground. The Windows caption uses Avalonia's native non-client roles for drag and window commands.

The welcome view centers the Intuvis mark, tagline and import actions. During a lesson, the footer keeps slide and step counts separate. Its progress bar gives every slide an equal share and fills that share as the learner advances through its steps. **Continue** advances within a slide, **Next slide** crosses a slide boundary, and **Complete** marks the terminal state. Previous and Restart allow review.

The settings flyout hosts the animation toggle and its persistence feedback. Immersive mode keeps an exit control and the navigation footer. Its chrome changes preserve the current view, selection and reading scroll position. Real import or player errors appear above the reading area in a dismissible notice.

## Code and diagrams

The read-only AvaloniaEdit pane uses its own background, line numbers and local C# TextMate tokens. Source remains selectable and copyable. Emphasis fills the authored line and adds a rail in the gutter. Annotation dots share that gutter and align with rendered lines as the source scrolls. Notes below the editor show line or range, category, optional identifier and explanation. Compiler and runtime examples are explicitly labeled as authored. Short snippets fit without an empty vertical scroll range. Long lines and documents use local scrollbars.

Diagrams retain their authored coordinate systems. Rounded nodes, directional arrowheads and labeled connectors sit on a dotted viewport. A compact disclosure exposes a selectable text description. A standalone diagram surface ends at the authored viewport width plus its frame. This keeps the water-cycle diagram compact on wide windows.

## Responsive layout

The reading area scrolls independently of the top bar and footer. Prose-only slides use a centered column up to 820 DIPs. Single-column slides with media use up to 960 DIPs. Slides with a split can use up to 1,440 DIPs. Each visible split measures its own two regions against their readable minimum widths and stacks in authored order when space is insufficient.

Diagram viewports scale uniformly down to 72% and stop at the authored size on large windows. A narrower slot can scroll horizontally to preserve readable labels and reach all nodes. The main reading area remains vertically scrollable at the minimum 540 × 460 DIP window size.

## Motion

Incoming slide fade, reveal and emphasis have 240 ms, 180 ms and 180 ms time budgets. Diagram motion has a 260 ms budget. When effects share a view, the longest applicable budget drives a single eased progress value. Nodes, connector endpoints and arrowheads derive from the same interpolated rectangles on each frame.

The player requests native animation frames only while an effect runs. The selected document state takes effect immediately. Navigation, replacement, resize reflow and disabling motion cancel or settle the previous effect. Imports and Restart open directly at the selected state. Settings can turn presentation motion off and persists the choice outside the lesson.

See the [visual acceptance report](VISUAL-ACCEPTANCE.md) for screenshots and verification limits.
