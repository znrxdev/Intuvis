# Obsidian Violet

Intuvis separates application actions, presentation context and the learning workspace into distinct regions. The slide explorer sits beside the authored content when space permits. Slide progress, the step timeline and the navigation actions share the footer.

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
| Active node, welcome mark, selected slide and highlighted notes | Accent Surface | `#25223C` |
| Main reading color | Text Primary | `#E8EAF2` |
| Captions and document context | Text Secondary | `#959BAC` |
| Gutter, secondary metadata and disabled controls | Text Muted | `#858DA1` |
| Code editor | Code Surface | `#10131B` |
| Diagram viewport and dots | Diagram Canvas and Diagram Grid | `#121421` and `#4A4761` |
| Quiet ring around emphasized nodes | Diagram Halo | `#2DB3A3FF` (alpha first) |
| Informational and warning note surfaces | Note Surface and Warning Note Surface | `#192631` and `#2A261F` |
| Background dimming under the narrow explorer | Overlay Scrim | `#AA0C0E14` |
| Informational teaching notes | Information | `#A9D5FF` |
| Authored runtime examples | Warning | `#EBCB8B` |
| Authored compiler examples and player errors | Error | `#F38BA8` |
| Player error surface | Error Surface | `#39242D` |
| Pressed error action | Error Pressed | `#442736` |
| Positive semantic color | Success | `#83D5BF` |

The muted token is lighter than the initial palette to improve gutter and metadata legibility. Semantic annotations pair their color with a line number and a written category. Active diagram nodes combine a brighter outline, a translucent halo, a stronger label weight and a small corner dot where the node has room.

The complementary Ivory Violet palette, token contrasts and independent motion architecture are documented in [Ivory Violet and motion](IVORY-VIOLET-AND-MOTION.md).

## Type and spacing

Inter is bundled for the interface and is the default lesson font. JetBrains Mono is bundled for source and annotation identifiers. The experimental reading profile can use Atkinson Hyperlegible, IBM Plex Sans or Source Sans 3 for lesson content. All font licenses ship with the app. The table describes the default Comfortable density. See the [reading profiles](COGNITIVE-EXPERIENCE-DESIGN.md#reading-preferences-and-adaptive-layout).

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

The theme spacing scale uses 4, 8, 12, 20 and 28 DIPs. Content insets and spacing follow the reading profile. The top bar is 48 DIPs tall, typical buttons are at least 36 DIPs tall, and surfaces use 8 or 10 DIP corners. Captions and prose wrap with the reading column.

## Shell and controls

The application bar groups Open JSON, Paste JSON, Settings and immersive mode ahead of the Windows caption controls. Secondary actions use readable vector marks with accessible names and tooltips. Icons share a 24-unit artboard and inherit the button foreground. The Windows caption uses Avalonia's native non-client roles for drag and window commands.

The welcome view centers the Intuvis mark, tagline and import actions. During a lesson, the context bar displays the authored presentation title with controls for the explorer and closing the presentation. The 228 DIP explorer lists authored titles and numbers with violet selection, visible keyboard focus and automatic scrolling to the current slide. Selecting a different slide opens its first step. Selecting the current slide keeps its step.

The footer's bar tracks slide position. The step timeline connects numbered targets with short rules, uses a violet outline for the current step and tints the steps before it. Longer timelines scroll horizontally and keep the selected step in view. Single-step slides retain the count without showing a redundant target. **Continue** advances within a slide, **Next slide** crosses a slide boundary, and **Complete** marks the terminal state. Previous and Restart allow review.

The settings flyout hosts System, Light and Dark theme preference, independent semantic and ambient toggles, reading font and density with a live preview, Guided Focus and preference save feedback. Refocus opens from the context bar or Ctrl+R and presents the authored slide context and emphasized targets. Immersive mode frees the explorer width and expands the media budget while keeping the exit control, lesson context and footer. It preserves the selected state and restores the docked explorer preference on exit. The reading region keeps its scroll position when its dimensions allow it. Real import or player errors appear above the reading area in a dismissible notice.

## Code and diagrams

The read-only AvaloniaEdit pane uses a language heading, line numbers and local C# TextMate tokens. Learners can select source to copy, or use **Copy** for the full example. Emphasis fills the authored line and adds a rail in the gutter. Annotation dots follow the first visual row of their source line through wrapping and scrolling. Each line note shows its line or range, category, optional identifier and explanation. A note intersecting the active range receives an accent surface. Compiler and runtime notes keep distinct semantic labels and tints. Narrow panes wrap source visually while copying retains the original text. The editor fits measured visual lines up to a viewport-dependent scroll budget, and sufficiently wide panels place their notes beside the source.

Diagrams retain their authored coordinate systems. A titled panel groups rounded nodes, directional arrowheads, labeled connectors and a dotted viewport. The renderer prefers straight runs and rounded right-angle turns where the node faces have clearance. The authored bounds give each edge a preferred axis. Its ports, channel and arrowhead use the interpolated geometry. Connections touching an emphasized node receive a restrained violet tint. The panel footer discloses a selectable summary of highlighted nodes, visible labels and directed connections.

Node labels use the selected lesson font. Short labels fit the available line at a common size for both emphasis weights. Longer labels wrap or trim within their authored node, with the full labels available in the description.

An author can place state beside a diagram using a nested stack and the existing body and heading roles. In the enumerator lesson, each complete step selects its own multiline state text and positions a marker above the corresponding stop. The diagram's edge from the enumerator to that marker is authored once. Position, the outcome of `MoveNext()` and `Current` are explanatory text supplied by the lesson.

## Responsive layout

The reading area scrolls independently of the application bar, context, explorer and footer. Its width and spacing follow the presentation density and the [adaptive layout policy](ADAPTIVE-LAYOUTS.md). Each split uses its authored ratio when the regions fit. A region can borrow space to reach its readable minimum while maintaining the intended wider side, or the split stacks in authored order when space is insufficient.

Below 1,040 DIPs the explorer opens over the lesson. Escape or a click outside dismisses it. Below 720 DIPs the footer places the timeline on its own row and keeps the primary action within reach. The minimum window remains 540 × 460 DIPs.

Diagram viewports scale uniformly within the available width and height, with a 72% floor. A narrower slot can scroll horizontally to preserve readable labels and reach all nodes. The main reading area remains vertically scrollable at the minimum 540 × 460 DIP window size.

## Motion

Incoming slide fade, reveal and emphasis have 260 ms, 300 ms and 320 ms time budgets. Diagram motion has a 430 ms budget. The optional 5.6-second diagram wave and the broader workspace light are rendered by separate compositor layers and controlled independently. When semantic effects share a view, the longest applicable budget drives a single eased progress value. Nodes, connector endpoints and arrowheads derive from the same interpolated rectangles on each frame.

The player requests native animation frames only while an effect runs. The selected document state takes effect immediately. Navigation, replacement, resize reflow and disabling motion cancel or settle the previous effect. A direct jump to a different slide or a non-adjacent step renders the chosen state immediately. Adjacent step selections can use the same transition as Continue and Previous. Sidebar collapse and timeline selection provide immediate feedback. Settings can turn presentation motion off and persists the choice outside the lesson.

See the [visual acceptance report](VISUAL-ACCEPTANCE.md) for screenshots and verification limits.
