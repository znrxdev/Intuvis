# Cognitive Learning Experience

Intuvis 0.2.0 incorporates the learner-controlled attention and context recovery features evaluated in Cognitive Learning Experience. The v0.1.0 prototype provides the comparison condition. The player keeps the Obsidian Violet workspace, reversible session, offline architecture and v1 presentation documents.

The follow-up experiment adds a complementary light theme, separate ambient motion, stronger semantic timing, annotation navigation and height-aware composition. See [Ivory Violet and motion](IVORY-VIOLET-AND-MOTION.md).

## Design decisions

| Decision | Rationale and evidence | Evaluation |
| --- | --- | --- |
| Signal the authored emphasis in code, line notes and diagrams | Signaling can reduce visual search in multimedia lessons. Shared emphasis is meaningful when the author included both targets in the same step. [Signaling meta-analysis](https://doi.org/10.1016/j.edurev.2017.11.001) | Check that every emphasized target remains legible and related notes are easy to locate. |
| Keep the timeline learner-controlled | Segmentation can help learners manage transient material and cognitive load. [Segmenting meta-analysis](https://doi.org/10.1007/s10648-018-9456-4) | Compare recovery after a deliberate interruption and check direct navigation and replay. |
| Place related content nearby | Spatial and temporal contiguity support integration of related representations. [Contiguity meta-analysis](https://doi.org/10.1016/j.learninstruc.2006.10.001) | Compare wide and narrow lesson panels and authored reading order. |
| Offer reading font and density choices | Reading performance varies between people and fonts. [Individualized reading study](https://jeffhuang.com/papers/Readability_TOCHI22.pdf) | Use the settings preview and compare comprehension and comfort over several sessions. |
| Provide Refocus on demand | An explicit resumption cue can help reconstruct the point where a task was interrupted. [Task-resumption study](https://escholarship.org/uc/item/18b4r661) | Compare the ease of returning to the selected step after a voluntary interruption. |

The studies concern varied tasks and populations. Their findings motivate the experiment; improvement in C# learning for this user requires individual evaluation. See [Cognitive learning research](research/COGNITIVE-LEARNING-RESEARCH.md) for the evidence and limitations.

## Refocus

The context bar offers Refocus during a lesson; Ctrl+R opens the same surface in normal and immersive modes. It presents the document title, slide title, slide and step position, an excerpt from a visible authored heading or body, and the currently emphasized code ranges or node labels. The v1 contract has no explicit objective or summary field. The excerpt is a bounded extract of available text.

Opening Refocus settles an active animation. Return to lesson restores focus to the reading area. An optional replay reconstructs the current view from its last adjacent source state, using the same finite rendering transition. Direct non-adjacent navigation, restart and document replacement clear that source. Replay is unavailable while animations are disabled. Logical selection and the presentation session remain authoritative.

The renderer has access only to the complete resolved state and the previous selected state. A learner chooses when to use this feature. No behavioral observations are collected.

## Guided Focus

Guided Focus is a learner-owned preference. It reinforces the signals already specified by authored code ranges and diagram node emphasis. Shared styling draws attention to related notes and visuals belonging to the same step. The educational document remains in control of element visibility. Learners can turn animations off separately and continue at their own pace.

## Reading preferences and adaptive layout

Reading font and presentation density belong to the Desktop preference layer; the Core contract is independent of both. Inter remains the default and JetBrains Mono remains the code face. The preview provides a short sample in the chosen reading family and density before the learner returns to the lesson. Compact, Comfortable and Immersive density change the content measure, type and spacing. F11 remains a distinct workspace action.

All four reading options use original, locally bundled TrueType files. The window chrome keeps Inter, while lesson titles, prose, notes and diagram labels can use the selected face. The following values come from the `head` and `OS/2` tables of the bundled regular fonts, normalized to each face's em size.

| Face | X-height / em | Nominal average width / em | Reason for including it |
| --- | ---: | ---: | --- |
| Inter | .546 | .640 | Continuity with the established Obsidian Violet reading experience. |
| Atkinson Hyperlegible | .496 | .534 | Deliberately differentiated character shapes such as I, l, 1 and O, 0. |
| IBM Plex Sans | .516 | .595 | A technical-looking humanist sans with a different measure and letter structure. |
| Source Sans 3 | .486 | .519 | An interface-oriented sans with a narrower nominal average width. |

These are font metrics, independent of the current selection or monitor. They illustrate why equal nominal point sizes can appear different. The preference preview includes both a short sentence and potentially confusable characters. The personal evaluation protocol can help determine whether apparent size, shape, measure or spacing is useful for the learner. Font metrics alone cannot establish gains in comprehension.

The three alternative families are provided by their original distributors under SIL Open Font License 1.1. Both regular and heavier faces ship with the application. Their original license notices are adjacent to the asset files and included in publish output. [Atkinson Hyperlegible 1.006](https://github.com/google/fonts/tree/5e5a3e04a1af8effa6e5708e4e963a49faff93ab/ofl/atkinsonhyperlegible), [IBM Plex Sans 3.006, package 1.3.6](https://github.com/IBM/plex/releases/tag/%40ibm%2Fplex-sans%401.3.6), [Source Sans 3 3.052](https://github.com/adobe-fonts/source-sans/tree/6ff242b93a9b863cbe55a27630e0d2d26bcc11de/TTF).

| Density | Body size / line height (DIP) | Code size (DIP) | Prose measure (DIP) |
| --- | --- | ---: | ---: |
| Compact | 16 / 23 | 14 | 640 |
| Comfortable | 17 / 27 | 15 | 700 |
| Immersive | 20 / 31 | 17 | 810 |

The adaptive layout inspects element kinds and the authored composition tree to decide reasonable width and internal spacing. The renderer preserves layout leaf order and explicit stack and split semantics. Wide views can place annotations beside their code, and diagrams may gain usable space with bounded uniform scaling. See [Adaptive layouts](ADAPTIVE-LAYOUTS.md).

## Preferences and contract boundaries

The installed 0.2.0 player uses `%LOCALAPPDATA%\Intuvis\settings.json` for theme, reading, density, Guided Focus and the three motion choices. It adopts valid settings from `%LOCALAPPDATA%\Intuvis.Cognitive\settings.json` while its own file is absent or still uses the prototype format. If its own file is absent, the player creates it from the adopted settings. With an existing v0.1.0 file, the next preference change saves the adopted profile in the newer format. A current profile then takes precedence on subsequent launches. Existing profile files remain readable by the corresponding earlier players. With only a v0.1.0 profile, its animation choice seeds the three motion preferences. Writes use bounded, atomic replacement.

The current contract supports simultaneous emphasis on multiple elements but has no explicit relationship identifier linking a particular code range to a particular diagram node. Guided Focus can synchronize a shared cue for the whole authored step; it cannot know a one-to-one relationship within a multi-target step. A future optional relationship or objective field would need review of authoring burden, validation and version compatibility before approval. No schema extension is needed for this iteration.

Optional retrieval practice and self-explanation are part of the [personal evaluation protocol](PERSONAL-EVALUATION-PROTOCOL.md). Future thought parking remains a design question in the research report.
