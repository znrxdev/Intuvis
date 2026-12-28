# Intuvis — Authoring Guide

**Status:** Authoring reference for the implemented, frozen MVP v1 contract. Use the matching standalone [formal schema](../schemas/presentation.v1.schema.json), [contract](PRESENTATION-CONTRACT.md), and validated [enumerator](../samples/enumerators.json) and [water cycle](../samples/water-cycle.json) samples. All complete JSON examples in this guide are checked independently against the schema and the actual Core loader.

## Create a lesson

Intuvis plays a document, not a program. A presentation may be written manually or produced by an AI, a script or another application. The same rules apply to every producer.

1. Obtain the supported [v1 schema](../schemas/presentation.v1.schema.json) and this guide from the corresponding checkout or distribution. Match the author's artifacts to the application format version, not a guessed format. The schema is a structural authoring tool; importing additionally requires Core semantic validation.
2. Write UTF-8 JSON using only supported properties, with stable IDs. No comments, trailing commas, nulls or Markdown fences in the actual file. Escape code newlines as `\n` within strings.
3. Validate in an editor via an explicitly selected local schema (for example [VS Code JSON schema association](https://code.visualstudio.com/docs/languages/json)). The schema dialect is Draft 2020-12, the schema ID identifies this version, and the document's `schemaVersion` selects the Intuvis contract. An instance does not carry a schema URI. Intuvis never downloads a schema.
4. Save the document as `lesson.json`. In Windows CMD (once Intuvis is built and its executable is on PATH), run:

   ```cmd
   intuvis play "C:\Lessons\lesson.json"
   ```

   Alternatively open the player and select Open JSON, or copy the raw JSON and choose Paste JSON. File and clipboard use the same validator. The app must never execute sample code or alter the source file.
5. Review every slide and step. Check forward/backward and Restart, resize the window, and switch animations Off to make sure every step still makes sense. Correct content issues in the JSON, then reimport.

## A minimal presentation

A static slide, with no explicit layout and no steps. The engine uses a vertical stack in element order and one baseline state showing all elements.

```json
{
  "schemaVersion": 1,
  "title": "A first presentation",
  "slides": [
    {
      "id": "intro",
      "title": "What is an interface?",
      "elements": [
        {
          "id": "definition",
          "kind": "text",
          "role": "body",
          "text": "An interface defines a contract that implementing types agree to satisfy."
        }
      ]
    }
  ]
}
```

This complete example is verified by both the formal Draft 2020-12 schema evaluator and Core.

## Compose a readable slide

Use a small number of meaningful blocks. A title, a short explanatory paragraph, a focused example, then a summary usually work better than a dense full screen. The supported elements are text (heading/body/caption), code (csharp/text, source, optional annotations), diagram (local viewport, node rectangles, directed edges). IDs are stable and case sensitive. Do not encode layout in the lesson title or create a specialized element for the educational subject.

- Default: ordered vertical stack. Explicit stack gives the same ordered-flow access, and can include a split.
- Split: two visible regions side by side at sufficient width; they stack in order when narrow. `ratio` is optional (equal / wide-left / wide-right). Do not rely on an exact physical width or screen pixels. A hidden child collapses; if only one region remains, it expands.
- Group nesting is bounded. Each element appears exactly once as a layout leaf. No arbitrary control properties, XAML or templates.
- A diagram has its own bounded viewport and node coordinates within it. Use short labels and avoid crossings or overlong edge labels. Include textual explanation of arrows, direction or active position so color is not the only signal.
- Use code blocks short enough to inspect, with numbered, one-based inclusive line ranges. Long code can be scrolled, but the important portion should be clear. The host owns typography, colors, spacing and syntax styling.

### Annotated source beside an explanation

```json
{
  "schemaVersion": 1,
  "title": "A compiler diagnostic",
  "slides": [
    {
      "id": "types",
      "title": "An incompatible assignment",
      "layout": {
        "kind": "split",
        "ratio": "wide-left",
        "children": [
          {"kind":"element", "elementId":"source"},
          {"kind":"element", "elementId":"explanation"}
        ]
      },
      "elements": [
        {
          "id":"source", "kind":"code", "language":"csharp",
          "source":"int value = 10;\nstring name = value;",
          "annotations":[
            {
              "lines":{"start":2,"end":2},
              "category":"compiler-example", "identifier":"CS0029",
              "message":"An integer cannot be implicitly assigned to a string."
            }
          ]
        },
        {
          "id":"explanation", "kind":"text", "role":"body",
          "text":"This is an illustrative compiler diagnostic. The example has not been compiled by Intuvis."
        }
      ],
      "steps":[
        {
          "id":"assignment",
          "visibleElementIds":["source"],
          "emphasis":[{"elementId":"source","lines":{"start":2,"end":2}}]
        },
        {
          "id":"explain",
          "visibleElementIds":["source","explanation"],
          "emphasis":[{"elementId":"source","lines":{"start":2,"end":2}}]
        }
      ]
    }
  ]
}
```

The program's own import error is entirely separate from an authored error annotation. Use category `runtime-example` with an identifier such as InvalidOperationException and accurately describe the circumstances; Intuvis does not reproduce the error by actual execution.

## Progressive traces and motion

A step lists **all** currently visible element IDs and **all** emphasis targets. Node position overrides are absolute coordinates (x/y) of a stable node within a visible diagram. Missing positions mean the baseline geometry in that element, not the previous step. Omitted elements are hidden and collapsed. All references are within the slide; code/diagram emphasis targets the correct type and valid line/node. One document can teach a concept by displaying successive explanations and moving a cursor node.

Use [the contract's complete MoveNext trace](PRESENTATION-CONTRACT.md#illustrative-complete-document) to see code + diagram split, first/next/end captions and absolute node positions. It represents an illustrative sequence, not the internal runtime of .NET. If you need a trace labelled "before first / Current undefined", write the explanation; the engine does not infer these values. All steps are independently understandable, including on direct reverse navigation.

A stable cursor moving between positions may be interpolated with animations enabled. The renderer owns slide fades, appearance, emphasis transitions and diagram movement. Never author a timeline, duration, animation instruction, command, relative movement or code expression. Global Off snaps immediately to exactly the same visual target. Do not convey a vital fact only in intermediate motion; every endpoint and textual label must teach the same concept.

## An unrelated subject, using the same primitives

```json
{
  "schemaVersion":1,
  "title":"The water cycle",
  "slides":[
    {
      "id":"cycle",
      "title":"Evaporation and condensation",
      "elements":[
        {"id":"summary","kind":"text","role":"body","text":"Water evaporates and later condenses in the atmosphere."},
        {
          "id":"process","kind":"diagram","viewport":{"width":420,"height":180},
          "nodes":[
            {"id":"surface","text":"Surface water","bounds":{"x":10,"y":60,"width":140,"height":60}},
            {"id":"cloud","text":"Cloud","bounds":{"x":260,"y":60,"width":140,"height":60}}
          ],
          "edges":[{"id":"flow","from":"surface","to":"cloud","label":"Evaporation / condensation"}]
        }
      ],
      "steps":[
        {"id":"start","visibleElementIds":["summary","process"],"emphasis":[{"elementId":"process","nodeId":"surface"}]},
        {"id":"result","visibleElementIds":["summary","process"],"emphasis":[{"elementId":"process","nodeId":"cloud"}]}
      ]
    }
  ]
}
```

No class named WaterCyclePresentation exists or should be added. Any content producer uses the same vocabulary. Assets are not supported in the first version; leave URLs, external paths, binary payloads, media and scripts out of the document.

## Human authoring

Start from a small valid file. Edit with local schema completion, use unique stable identifiers, then validate and visually review each change. Keep one learning objective per slide; split or shorten dense content. Confirm subject-matter accuracy, not just JSON shape. A structurally valid file can still be semantically invalid (a reference may have the correct string shape but point to an unknown ID). Refer to [Presentation Contract](PRESENTATION-CONTRACT.md) for precise defaults, validation constraints and enforced v1 limits.

## AI-assisted authoring

Provide the *same released schema, this guide and tested samples* to your preferred AI. Ask for a single local JSON document in the desired language and teaching level. No provider integration is needed within Intuvis. Ask for raw JSON, validate and review explanations independently. If import fails, return only actionable diagnostic messages to the producer, avoiding unrelated private content. Do not bypass validation by asking the AI to change the version number.

A prompt template (replace placeholders and attach matching released artifacts):
```text
Create an Intuvis presentation on <topic> for <audience and skill level>.
Use the attached Intuvis presentation schema version <version>, authoring
guide, and verified samples. Return only JSON, without Markdown fences.
Use only the supported element and layout kinds, unique stable IDs,
correct one-based line ranges and existing local references. Each step must
be a complete independently understandable target; use absolute diagram
positions for a stable node and never depend on prior steps or animation.
If showing source or errors, label them illustrative; do not execute code.
Do not include external assets, URL references, scripts, commands or
unsupported fields. Prefer short readable slides and a concise summary.
```

A JSON Schema checks structure, not the truth of a lesson or all cross-references. Review the teaching claims. A generated lesson follows exactly the same contract as a manually authored one. The player validates structure and semantics with Core; the independent [developer parity tests](../tests/schema-parity/README.md) check the formal schema separately. Python is not required to play or import a lesson.

## Troubleshooting

| Symptom | What to do |
|---|---|
| Invalid JSON / duplicate properties | Check the location given by the importer; remove duplicates, comments or trailing commas; escape multiline strings and save UTF-8. |
| Unsupported version | Use the matching supported schema and guide; don't merely change schemaVersion without migrating the content. |
| Unknown property or element kind | Remove unsupported properties or adapt to the released vocabulary. Do not invent an "execute", "event" or "animation" object. |
| Layout reference invalid | Each slide element appears exactly once in explicit layout. A split has exactly two children. Check stable ID casing and nesting budget. |
| Step reference or line range invalid | Check the exact target ID, visibility and element kind. Count lines after newline normalization, using inclusive one-based ranges. |
| Diagram position invalid | Ensure the entire node rectangle fits its local viewport. An override supplies absolute x/y, not a relative delta. |
| Schema-valid file still rejected | Core additionally checks semantic references, uniqueness, bounds and resource totals. Follow the supplied path/message. |
| Previous lesson remains after an error | This is intentional; fix the new JSON and reimport. |
| Dense or clipped content | Use shorter blocks, a vertical stack or split fallback, concise labels and scrolling. Avoid assuming global fixed resolution. |
| Code includes a compiler/runtime warning | Author-supplied educational annotation unless specifically identified as an import diagnostic. No execution occurred. |
| Command not found / file missing | Check published Intuvis.exe location/PATH, and pass a correct quoted absolute path. |
| Missing image or media | External assets and embedded binaries are out of scope. Replace with self-contained text or diagram. |
| Motion distracting | Turn animations Off in player settings; navigation and explanations remain identical. |

## Future producer skill (optional, not part of runtime)

After the MVP, consider an independently versioned `intuvis-authoring/SKILL.md` for Codex/other compatible authoring agents. Keep it a small, reviewed guidance package that references the exact released JSON Schema, this guide and validated examples, rather than copying an evolving specification. Include a trigger description, the authoring workflow and checklist above, requirements to return raw JSON, and diagnostics correction. No mandatory scripts or runtime dependencies, no API keys, no automatic permission or access to unrelated files, no execution of lesson code. A producer may choose to use it; a human needs only this guide and the schema.

Do not copy or integrate UI/UX Pro Max into a content-authoring skill. UI/UX Pro Max informs application design-time decisions; the schema and this guide govern what lesson authors may express.

References: [Draft 2020-12](https://json-schema.org/draft/2020-12), [VS Code JSON language support](https://code.visualstudio.com/docs/languages/json), [Agent Skills](https://agentskills.io/home), [Avalonia accessibility](https://docs.avaloniaui.net/docs/app-development/accessibility), [W3C guidance on nonessential motion](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions) (guidance only).
