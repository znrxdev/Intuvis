# Adaptive learning layouts

## Design goal

The workspace should enlarge useful content when there is room, retain a comfortable reading column for prose, and keep related representations close together. These rules are design hypotheses informed by the spatial contiguity, signaling and cognitive load literature. Their benefit for an individual learner requires evaluation. See [Cognitive learning research](research/COGNITIVE-LEARNING-RESEARCH.md).

The implementation operates in Desktop with the existing, validated Core v1 model. Authors still control stack and split composition, split ratios, visibility, emphasis and diagram coordinates. No educational topic receives special treatment.

## Content strategies

`AdaptiveLearningLayout.ForSlide` inspects the element kinds and authored composition of the entire slide. Using the entire slide means the outer reading column stays stable when a step reveals or hides an element. The renderer still materializes only the elements visible in the selected complete state.

| Strategy | Content evidence | Width and allocation |
| --- | --- | --- |
| Reading Focus | Text-only slide with no authored split | Center the reading column at the selected density's reading measure. Preserve deliberate space around a short introduction. |
| Code Focus | Code without diagrams, except authored comparisons | Give an individual code element room for its editor and notes. Expand the code scroll budget with the available viewport height. Retain authored proportions for splits with explanatory text. |
| Visual Focus | Diagram without code, except authored comparisons | Allow the diagram viewport to grow uniformly within both width and height limits. Text retains its reading measure. |
| Comparison Focus | Authored split between multiple code elements, diagrams, or text-only regions | Make space for both regions while retaining the authored split ratio and reading order. |
| Mixed Content | Both code and diagrams | Allocate a wider page. Keep the authored representation order and divide space according to the authored composition. |

The maximum page width follows the selected `ReadingProfile`. Comfortable density uses 700 DIPs for reading, up to 1,344 DIPs for a single-column code slide, 1,200 DIPs for a single-column visual slide, and up to 1,584 DIPs for mixed content. An authored split increases the code or visual page allowance to at least 1,440 DIPs. Comparison width is based on two reading measures and the group spacing. Other densities change these measures through the same profile. A width in DIPs bounds the reading measure, while the number of characters per line varies with font, language and available width.

Immersive window mode increases the media page allowance by 12 percent, to a maximum of 1,920 DIPs, and modestly increases the spacing below the title. A pure reading slide keeps its normal measure. The result is a centered composition with practical width limits, including on displays wider than the available content. Immersive density is a separate learner preference that changes sizes and spacing in both window modes.

## Within an authored split

`ResponsiveSplitGrid` receives the minimum comfortable widths of both visible regions. The existing minimum diagram scale is included in the diagram requirement. Code receives approximately 340 DIPs at the default code size, scaled by density and bounded between 320 and 400 DIPs. The selected density also controls inter-region spacing. When the regions cannot fit while honoring the authored wider side, the split collapses into a vertical flow. Neither the order of the children nor the document's structure changes.

Nested stacks use the tighter related-element spacing. The per-slide title stays outside the authored layout. Text within each region remains bounded by the profile's reading measure, even when the region itself is wider.

## Code and annotation contiguity

An individual code element owns its line notes. It retains the note order and its read-only editor as the first child. Below the required width, notes remain below the editor. When a comfortable code panel reaches 900 DIPs, the renderer can place its notes next to the editor in a region of about 32 percent of the panel width, bounded between 280 and 460 DIPs. The threshold grows with the selected code and note typography. If the window narrows, the notes return below the editor. This avoids adding a second distant annotation panel or rearranging unrelated authored explanatory elements.

The editor preserves the source text and line indices when wrapping. Its height fits measured visual lines, including wrapped lines, within a scroll budget derived from the actual reading viewport. The budget is 55 percent of viewport height in Compact, 65 percent in Comfortable and 72 percent in Immersive density. Immersive window mode adds 10 percentage points. The result is bounded to 180–920 DIPs. Short examples retain their natural height. A long example can show more context before its inner scrollbar is needed.

## Diagram scaling

The authored logical viewport remains authoritative. The viewbox scales nodes, labels, connectors and arrows together. The minimum scale is 72 percent, after which narrow slots permit horizontal scrolling. Extra width can enlarge a diagram up to 118 percent, 135 percent or 150 percent of its logical width in Compact, Comfortable or Immersive density, respectively. Immersive window mode adds 15 percentage points. The available reading height also limits the enlarged diagram to approximately 61 percent, or 68 percent in immersive window mode. The host reserves panel chrome and an estimated share for visible prose in the same authored stack. The readable scale floor wins for exceptionally tall authored graphs; the page remains scrollable.

The description stays attached beneath its diagram. Diagram and text remain independent authored elements; the renderer does not infer a state value, relation or caption from surrounding text. Dense graph overlap and very large authored coordinate systems remain matters for the document's composition.

## Attention and motion

Existing code-line, annotation and diagram-node emphasis already refers to the same selected complete step. A shared semantic accent reinforces this co-occurrence without inventing a relationship between elements that the author has not encoded.

Guided Focus strengthens the line highlight and adds a quiet outline to code or diagram panels that contain currently emphasized content. When a newly selected guided code state highlights a line beyond its initial inner viewport, the editor scrolls that line into view once. Learners retain manual scrolling afterward. All authored content stays visible and readable.

Annotation surfaces transition with the source line emphasis, using the same finite frame-clock scalar as diagram transitions. Newly revealed content arrives with a finite opacity change (38–100 percent); a slide transition uses 58–100 percent. See [motion refinement](IVORY-VIOLET-AND-MOTION.md). Semantic error and warning notes keep their distinct categories and colors. Reduced-motion preference continues to place effects directly at the selected state.

Tall viewports vertically center single-step compositions without forcing long content into the viewport. Multi-step sequences retain a stable top anchor. Numbered annotation gutter markers identify the same authored line ranges as clickable note headings.

Resize updates media measurements and the available page stage. Switching immersive mode changes the available viewport and its width budget without moving the selected navigation coordinates. Existing split reflow, cancellation, disposal and non-adjacent direct jumps preserve exact target-state semantics.

## Verification and remaining questions

The desktop acceptance additions exercise content classification, reading measure preservation, lateral-note reflow, annotation emphasis, long-code budgets and guided scrolling, uniform diagram growth and the narrow scale floor. The visual acceptance report documents observed native window behavior, including the impact of these rules on real presentations. The limits are host-side policy rather than an assertion that every learner benefits from a given measure or density. See [visual acceptance](VISUAL-ACCEPTANCE.md).
