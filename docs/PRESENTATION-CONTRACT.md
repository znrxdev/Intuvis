# Intuvis — Presentation Contract

**Status:** Implemented v1, frozen for MVP acceptance after the integrated vertical slices. The standalone [formal schema](../schemas/presentation.v1.schema.json), runtime Core validator, [authoring guide](AUTHORING-GUIDE.md), fixtures and independent standards-evaluator tests define and verify this version. This does not imply a public release has been published.

## Philosophy and versioning

A presentation is UTF-8 JSON, independent of its producer. It contains data, not commands, program state, binding expressions, timers, or rendering code. An AI may author it; no part of the content requires AI.

- Formal schema: [presentation.v1.schema.json](../schemas/presentation.v1.schema.json). Its dialect is [JSON Schema Draft 2020-12](https://json-schema.org/draft/2020-12); its version-specific identifier is `https://raw.githubusercontent.com/znrxdev/Intuvis/main/schemas/presentation.v1.schema.json`. The identifier is an identity, not a fetch instruction; use the local schema from the matching checkout or distribution. The application does not retrieve this URL.
- A presentation **instance** requires `schemaVersion: 1`. The application selects its implemented Core contract by this integer; the standalone schema shipped for authors is the corresponding structural specification. No lesson-supplied schema URLs, custom keywords, extension bags or network resolution. An editor may associate the local schema with lesson files independently.
- The reviewed layout, node-position state model and rendering vertical slices are implemented. The frozen machine-readable schema uses reusable `$defs`, closed discriminated `oneOf` alternatives plus `const kind` where applicable, required fields, `additionalProperties: false`, types, enums, ranges and local item/length limits.
- Keep the released schema, DTOs, validator, fixtures and authoring guide synchronized; strict unknown-field rejection means changes that old readers reject or that alter meaning require a new format version. Preserve documented v1 semantics. Explicit supported-version dispatch and tested adapters only when needed. Application version and schema version are distinct.
- [System.Text.Json schema export](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/extract-schema) can assist inspection but is not a full JSON Schema evaluator or a substitute for authoring the contract.

## Document structure

All property names are case-sensitive camelCase. Unknown properties, duplicate object names, null values or missing required fields reject the document. No implicit type coercion. Numeric fields declared integers are finite integral values in the allowed range; canonical examples use ordinary integer tokens (no fractional truncation). JSON object property order has no meaning. Required ID/title strings cannot be whitespace or empty. Use stable case-sensitive ASCII identifiers 1–64 characters matching `^[a-zA-Z][a-zA-Z0-9_-]*$`. Standard string limits refer to Unicode code points, not UTF-16 code units, to match schema length semantics; the encoded input budget is measured in UTF-8 bytes.

| Object | Required fields | Optional fields/default |
|---|---|---|
| Document | schemaVersion, title, slides (nonempty array) | none |
| Slide | id, title, elements (nonempty array) | layout: default vertical stack in element-array order; steps: default one all-visible baseline state |
| Text element | id, kind: "text", role: "heading"/"body"/"caption", text | none |
| Code element | id, kind: "code", language: "csharp"/"text", source (nonempty) | annotations: empty array |
| Annotation | lines, category: "note"/"compiler-example"/"runtime-example", message | identifier (e.g. "CS0029" or "InvalidOperationException"), only for illustrative error categories |
| Diagram element | id, kind: "diagram", viewport, nodes (nonempty), edges (array) | none |
| Viewport | width, height | none |
| Node | id, text, bounds {x,y,width,height} | none |
| Edge | id, from, to (local node IDs) | label |
| Step | id, visibleElementIds, emphasis (arrays) | nodePositions: empty array |

IDs are unique separately for slides in a document; elements and steps within a slide; nodes and edges within a diagram (separate namespaces). All references use exact string identity, not array indices. Require nonblank step/element IDs and references; do not generate random IDs to repair invalid input. Type-specific content is inert text. For source line numbering normalize CRLF and CR to LF, split at LF including the final empty line if present, then count from 1. `lines: { "start": 1, "end": 2 }` is inclusive and both values must exist. A compiler/runtime annotation is supplied by the author, not a real compiler result. The interface labels it accordingly.

## Declarative composition

A slide owns exactly one ordered collection of elements. Layout places those same elements; it never contains a renderer or duplicates content.

| Node | Shape | Semantics |
|---|---|---|
| Leaf | `{"kind":"element","elementId":"code"}` | Single reference to a slide element. |
| Stack | `{"kind":"stack","children":[...]}` | Ordered vertical flow; app owns gap and spacing. |
| Split | `{"kind":"split","children":[left,right],"ratio":"equal"}` | Two side-by-side regions when readable, otherwise left/top first vertical fallback. Ratio optional default "equal"; other presets "wide-left" / "wide-right" (2:1 / 1:2 when side by side). |

Explicit composition must reference every element exactly once. No duplicate/missing leaves, circular references, named group references, nested data bindings or absolute global screen positions. Require nonempty stack (max 100 direct children), exactly two split children. Maximum three nested group nodes from root to leaf; Core enforces depth and total nodes. A root leaf is valid. A slide with no layout defaults to a vertical stack of element refs. Hidden leaves collapse and empty groups collapse. If only one split region has visible content it takes full available width. At a narrower width, the visible split children retain reading order in vertical flow. The renderer uses native measurement, not authored breakpoint pixels. Unreachable or duplicate references are semantic errors, even if schema accepts their types.

Example: heading above a code/diagram pair and caption below.

```json
{
  "kind": "stack",
  "children": [
    {"kind": "element", "elementId": "intro"},
    {"kind": "split", "ratio": "equal", "children": [
      {"kind": "element", "elementId": "source"},
      {"kind": "element", "elementId": "collection"}
    ]},
    {"kind": "element", "elementId": "caption"}
  ]
}
```

This is a layout fragment, not a complete document. It must match elements on the slide. It is intentionally not XAML: no templates, arbitrary property setters, styles, actions, custom classes or layout expressions.

## Diagrams and complete-state steps

Nodes have integer local logical bounds with nonnegative x/y, positive width/height, and right/bottom entirely inside the diagram viewport. The application fits the bounded area uniformly; labels and edges have no screen coordinates. Edges refer to existing nodes in the same diagram, and derive endpoints/arrowheads from current node rectangles. A self-edge is excluded until a meaningful renderer supports it; other directed cycles are acceptable because references are not recursed as graph traversal instructions.

A step is a **complete state**, not a diff against the previous step:

- `visibleElementIds`: unique IDs visible on this step; omitted elements are hidden/collapsed.
- `emphasis`: complete array of either `{"elementId":"source","lines":{"start":1,"end":2}}` (code) or `{"elementId":"collection","nodeId":"item-1"}` (diagram). Exactly one target form, correct type, visible target, valid lines/node. Reject duplicates.
- `nodePositions`: optional set of absolute x/y positions `{"elementId":"collection","nodeId":"cursor","x":210,"y":60}`. Both coordinates required; element must be a visible diagram; node must exist; no duplicate override for same pair; resulting full rectangle must remain inside the viewport. Base width/height and content never change. **Omitted override resolves to that node's authored baseline**, not its previous step coordinates. A step without nodePositions therefore has no overrides.

If no steps are present, all elements are visible with no emphasis and baseline positions. An explicit steps array must be nonempty. Use the first step when entering from forward navigation and the last upon reversing over the slide boundary. No implicit history, event listeners, relative motion, executable expressions or step timers. Multiple explanations can be authored as different text leaves and selected with visibility; no arbitrary text mutation or value expressions.

The renderer observes the resolved previous and target states. It infers finite slide fades, new-element opacity, emphasis transitions and node-position interpolation; a node is matched by stable slide/diagram/node identity. Other newly visible elements appear. Animations are deliberately not encoded in JSON (no timing/easing fields, scripts or timelines in v1). The host controls defaults and global motion preference. Hidden leaves reflow immediately; only drawing transitions are animated. The same target is meaningful without any motion.

### Illustrative complete document

This complete example is checked against the formal v1 schema and the actual Core loader. For longer validated lessons see [enumerators.json](../samples/enumerators.json) and [water-cycle.json](../samples/water-cycle.json).

```json
{
  "schemaVersion": 1,
  "title": "MoveNext and Current",
  "slides": [
    {
      "id": "intro",
      "title": "Enumerating a collection",
      "elements": [
        {"id": "body", "kind": "text", "role": "body", "text": "An enumerator starts before the first item. MoveNext advances it; Current is meaningful after a successful advance."}
      ]
    },
    {
      "id": "trace",
      "title": "Illustrative trace — code is not executed",
      "layout": {
        "kind": "stack",
        "children": [
          {"kind": "split", "ratio": "equal", "children": [
            {"kind":"element", "elementId":"source"},
            {"kind":"element", "elementId":"collection"}
          ]},
          {"kind":"element", "elementId":"before-caption"},
          {"kind":"element", "elementId":"first-caption"},
          {"kind":"element", "elementId":"second-caption"},
          {"kind":"element", "elementId":"end-caption"}
        ]
      },
      "elements": [
        {
          "id":"source", "kind":"code", "language":"csharp",
          "source":"var values = new List<int> { 10, 20 };\nusing IEnumerator<int> e = values.GetEnumerator();\nwhile (e.MoveNext())\n{\n    Console.WriteLine(e.Current);\n}",
          "annotations":[
            {"lines":{"start":3,"end":3},"category":"note","message":"Advance and check whether another item exists."},
            {"lines":{"start":5,"end":5},"category":"note","message":"Read the value only after MoveNext succeeds."}
          ]
        },
        {
          "id":"collection", "kind":"diagram", "viewport":{"width":640,"height":240},
          "nodes":[
            {"id":"before","text":"Before","bounds":{"x":10,"y":140,"width":120,"height":60}},
            {"id":"item-1","text":"10","bounds":{"x":170,"y":140,"width":120,"height":60}},
            {"id":"item-2","text":"20","bounds":{"x":330,"y":140,"width":120,"height":60}},
            {"id":"after","text":"After","bounds":{"x":490,"y":140,"width":120,"height":60}},
            {"id":"cursor","text":"e","bounds":{"x":45,"y":65,"width":50,"height":40}},
            {"id":"owner","text":"Enumerator","bounds":{"x":10,"y":10,"width":125,"height":40}}
          ],
          "edges":[
            {"id":"advance-1","from":"before","to":"item-1"},
            {"id":"advance-2","from":"item-1","to":"item-2"},
            {"id":"advance-3","from":"item-2","to":"after"},
            {"id":"tracks","from":"owner","to":"cursor"}
          ]
        },
        {"id":"before-caption","kind":"text","role":"caption","text":"Before first item: MoveNext has not been called. Current is undefined."},
        {"id":"first-caption","kind":"text","role":"caption","text":"MoveNext returns true. Current is 10."},
        {"id":"second-caption","kind":"text","role":"caption","text":"MoveNext returns true. Current is 20."},
        {"id":"end-caption","kind":"text","role":"caption","text":"MoveNext returns false. Current is undefined."}
      ],
      "steps":[
        {
          "id":"initial","visibleElementIds":["source","collection","before-caption"],
          "emphasis":[{"elementId":"collection","nodeId":"before"}]
        },
        {
          "id":"first","visibleElementIds":["source","collection","first-caption"],
          "emphasis":[{"elementId":"source","lines":{"start":5,"end":5}},{"elementId":"collection","nodeId":"item-1"}],
          "nodePositions":[{"elementId":"collection","nodeId":"cursor","x":205,"y":65}]
        },
        {
          "id":"second","visibleElementIds":["source","collection","second-caption"],
          "emphasis":[{"elementId":"source","lines":{"start":5,"end":5}},{"elementId":"collection","nodeId":"item-2"}],
          "nodePositions":[{"elementId":"collection","nodeId":"cursor","x":365,"y":65}]
        },
        {
          "id":"end","visibleElementIds":["source","collection","end-caption"],
          "emphasis":[{"elementId":"source","lines":{"start":3,"end":3}},{"elementId":"collection","nodeId":"after"}],
          "nodePositions":[{"elementId":"collection","nodeId":"cursor","x":525,"y":65}]
        }
      ]
    }
  ]
}
```

All cursor positions are absolute and all frame geometry fits the viewport; the "tracks" edge must stay attached during motion. At initial (no override) x=45, at first x=205, at second x=365, at end x=525. Previous to initial restores x=45, even with animations Off. Caption visibility identifies a complete step. The JSON does not calculate these values or invoke MoveNext.

## Validation and diagnostics

Trust no document. Apply byte and depth limits before accepting input, sequentially parse strict JSON with duplicate-member rejection (`JsonDocumentOptions.AllowDuplicateProperties = false`, max depth, no comments/trailing commas), inspect root/version, then validate structural conformance against the versioned schema's rules. Use explicit allowlisted discriminator dispatch independent of property order, read typed values explicitly from JsonDocument (reject unknown members and check required properties, nulls and collection entries), apply semantic checks, and atomically publish immutable validated model. The selected runtime mechanism is strict System.Text.Json parsing, closed typed structural checks in Core and semantic validation; there is no runtime JSON Schema evaluator dependency. The standalone formal schema is independently evaluated against known valid and invalid documents using pinned Python jsonschema 4.26.0 in [test-only parity tooling](../tests/schema-parity/README.md). That evaluator validates the schema against the Draft 2020-12 meta-schema, rejects remote references, parses numeric tokens exactly and verifies every complete authoring example and sample. The app does not invoke Python. The structural/semantic test corpus establishes tested parity, not a mathematical proof of equivalence for all future inputs. No remote schema/asset lookup.

| Enforced v1 limit | Value |
|---|---|
| Encoded document | 2 MiB UTF-8, optional UTF-8 BOM counted in budget and stripped only at start |
| JSON nesting | 32 |
| Slides / total elements | 100 / 2,000 |
| Elements / explicit steps per slide | 100 / 100 |
| Explicit steps total | 2,000 |
| Layout depth / nodes per slide | 3 group levels / 200 nodes |
| Code/text per element | 20,000 Unicode code points, source <=1,000 logical lines, <=1,000 code points per line |
| ID / slide or document title / diagram node label | 64 ASCII chars / 200 code points / 200 code points |
| Diagram viewport dimensions | 1..4,096 logical units per axis; all rectangles contained |
| Diagram nodes / edges per slide | 100 / 200 aggregated across its diagrams |
| Annotation counts per code / per document | 100 / 2,000 |
| Emphasis / position overrides per step | 100 / 100; bound aggregates by the document byte and total-step limits |
| Diagnostics | Bounded; current Core returns the first actionable import diagnostic rather than accumulating all errors |

These are implemented v1 resource limits, verified with ordinary and hostile inputs, not measured performance guarantees. They are not lesson-configurable. JSON Schema expresses local bounds/types and simple array uniqueness; Core ensures ID uniqueness, every layout leaf, aggregate counts, finite in-bounds geometry, cross references, correct typed targets and visibility, code line ranges, supported composition depth, and default resolution. Beware integer arithmetic overflow and duplicate properties before schema processing. Enforce limits before allocating visual controls. Use cancellation and request identity, avoid logging source or private paths. No claim of formal sandbox.

Importer diagnostics and authored compiler/runtime annotations are separate:
```json
{
  "severity":"error",
  "code":"STEP_UNKNOWN_ELEMENT",
  "path":"$.slides[1].steps[0].visibleElementIds[1]",
  "message":"The element ID 'missing-caption' does not exist on this slide."
}
```

Stable codes e.g. DOC_INVALID_JSON, DOC_UNSUPPORTED_VERSION, DOC_UNKNOWN_PROPERTY, LAYOUT_INVALID_REF, REF_MISSING, LINE_OUT_OF_RANGE, DIAGRAM_BOUNDS, LIMIT_EXCEEDED. Syntax diagnostics may include parser line and UTF-8 byte position (presented one-based with documented conversion); semantic issues have a JSON path, not invented source coordinates. No stack trace, absolute private path or full source dump. Validate before replacing current deck and retain prior valid selected state.

## Assets and portability

MVP documents are self-contained. Text/code are plain strings, diagrams finite labeled primitives. No local path or file references, image/audio/video/SVG, remote URLs, base64 data, externally authored XAML/HTML, executable content or dynamic plugins. File and clipboard have identical semantics. A future local raster asset model would require an explicit root, safe containment/symlink/junction handling, byte and decoded resource limits, and a separate compatibility/security review. No such model in v1.

### References

[JSON Schema core](https://json-schema.org/draft/2020-12/json-schema-core), [validation](https://json-schema.org/draft/2020-12/json-schema-validation), [JSON RFC 8259](https://www.rfc-editor.org/rfc/rfc8259.html), [.NET 10 JSON features](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/libraries), [missing members](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/missing-members), [required properties](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties), [JsonSchema.Net candidate evaluation](https://docs.json-everything.net/schema/basics/).
