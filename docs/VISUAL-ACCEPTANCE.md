# Obsidian Violet - Visual Acceptance

Status: Implementation and verification in progress. This report distinguishes actual application captures, automated assertions, simulated render scaling, and native Windows observations.

## Baseline and scope

- Functional reference: feature/mvp-implementation at b49ea52426e92723af10b812ae3427a3502ae0f1.
- Dedicated redesign: feature/visual-redesign. No merge or release.
- Before edits, Release build succeeded with zero warnings/errors; 145/145 .NET tests and 49/49 independent Draft 2020-12 verification assertions passed, including meta-schema and offline reference denial.
- An independent QA workstream captured eight actual baseline frames using the existing published MVP assemblies and Windows headless Skia at 1280x720. Settings and immersive mode did not exist in the MVP, so there are no baseline frames for those two views. These are not mockups or physical-display captures.
- Baseline defects: deck title, oversized administrative toolbar and persistent checkbox dominate the first ~144 pixels. The empty state has a generic disabled footer and extensive unused space. Code annotations appear like lightly styled diagnostic lines rather than integrated teaching notes. In the 1280-wide equal split the last diagram node is clipped by the viewport, requiring horizontal scrolling. The navigation row provides little hierarchy or visual progress.
- Design goal: compact chrome and visual focus on educational content, a consistent dark violet identity, readable text/code and diagram geometry, settings and immersive mode without state loss. Preserve the existing document contract, CLI, immutable state, offline operation and import/security behavior.

## Workstream ownership

| Agent | Responsibility |
| --- | --- |
| A | Design system, native resource styles, typography and licensed offline assets. |
| B | Application shell, welcome, navigation, import diagnostics, settings and immersive presentation mode. |
| C | IDE-like read-only code, bundled grammar/theme, line markers and educational annotations. |
| D | Generic diagram visuals, edge/arrow geometry and active-state treatment. |
| E | Text hierarchy, responsive composition, bounded native motion and deterministic cancellation. |
| F | Independent baseline/final captures, regression tests, visual defects and correction-cycle verification. |

The implementation lead coordinates the shared tokens, reviews diffs, builds/tests integration checkpoints, publishes local Windows output, and verifies remote branch boundaries. No document-driven runtime feature or new Core dependency is authorized.

