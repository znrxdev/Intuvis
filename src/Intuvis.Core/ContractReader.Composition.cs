using System.Collections.Immutable;
using System.Text.Json;

namespace Intuvis.Core;

internal sealed partial class ContractReader
{
    private int _slideNodes, _slideEdges;

    private LayoutNode ReadLayout(JsonElement value, string path, Dictionary<string, PresentationElement> byId)
    {
        var references = new HashSet<string>(StringComparer.Ordinal);
        int count = 0;
        var root = ReadLayoutNode(value, path, 0);
        if (references.Count != byId.Count)
            Fail("LAYOUT_INVALID_REF", path, "Layout must refer to every slide element exactly once.");
        return root;

        LayoutNode ReadLayoutNode(JsonElement item, string itemPath, int parentGroups)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (++count > PresentationLimits.LayoutNodesPerSlide)
                Fail("LIMIT_EXCEEDED", itemPath, "Layout contains too many nodes.");
            RequireKind(item, JsonValueKind.Object, itemPath);
            var kind = String(Required(item, "kind", itemPath), itemPath + ".kind", 64, true);
            if (kind == "element")
            {
                Object(item, itemPath, ["kind", "elementId"]);
                var elementId = Id(Required(item, "elementId", itemPath), itemPath + ".elementId");
                if (!byId.ContainsKey(elementId) || !references.Add(elementId))
                    Fail("LAYOUT_INVALID_REF", itemPath + ".elementId", "Layout leaf must reference an existing, unused slide element.");
                return new ElementLayout(elementId);
            }

            // Group depth only counts stack/split ancestors (a leaf does not consume a group level).
            if (kind != "stack" && kind != "split")
                Fail("DOC_INVALID_VALUE", itemPath + ".kind", "Unknown layout kind.");
            if (parentGroups >= PresentationLimits.LayoutGroupDepth)
                Fail("LIMIT_EXCEEDED", itemPath, "Layout exceeds the allowed group depth.");
            if (kind == "stack")
            {
                Object(item, itemPath, ["kind", "children"]);
                var children = ReadArray(Required(item, "children", itemPath), itemPath + ".children",
                    1, PresentationLimits.ElementsPerSlide,
                    (child, childPath) => ReadLayoutNode(child, childPath, parentGroups + 1));
                return new StackLayout(children);
            }
            Object(item, itemPath, ["kind", "children"], ["ratio"]);
            var splitChildren = ReadArray(Required(item, "children", itemPath), itemPath + ".children",
                2, 2, (child, childPath) => ReadLayoutNode(child, childPath, parentGroups + 1));
            var ratio = item.TryGetProperty("ratio", out var ratioValue)
                ? Choice(ratioValue, itemPath + ".ratio", ("equal", SplitRatio.Equal), ("wide-left", SplitRatio.WideLeft), ("wide-right", SplitRatio.WideRight))
                : SplitRatio.Equal;
            return new SplitLayout(splitChildren[0], splitChildren[1], ratio);
        }
    }

    private DiagramElement ReadDiagram(JsonElement value, string path, string id)
    {
        Object(value, path, ["id", "kind", "viewport", "nodes", "edges"]);
        var viewport = ReadViewport(Required(value, "viewport", path), path + ".viewport");
        var nodeIds = new HashSet<string>(StringComparer.Ordinal);
        var nodes = ReadArray(Required(value, "nodes", path), path + ".nodes", 1,
            PresentationLimits.NodesPerSlide, (item, itemPath) =>
            {
                if (++_slideNodes > PresentationLimits.NodesPerSlide)
                    Fail("LIMIT_EXCEEDED", itemPath, "Too many diagram nodes across this slide.");
                Object(item, itemPath, ["id", "text", "bounds"]);
                var nodeId = Id(Required(item, "id", itemPath), itemPath + ".id");
                Unique(nodeIds, nodeId, itemPath + ".id");
                var text = String(Required(item, "text", itemPath), itemPath + ".text", PresentationLimits.LabelCodePoints);
                var bounds = ReadBounds(Required(item, "bounds", itemPath), itemPath + ".bounds", viewport);
                return new DiagramNode(nodeId, text, bounds);
            });

        var edgeIds = new HashSet<string>(StringComparer.Ordinal);
        var edges = ReadArray(Required(value, "edges", path), path + ".edges", 0,
            PresentationLimits.EdgesPerSlide, (item, itemPath) =>
            {
                if (++_slideEdges > PresentationLimits.EdgesPerSlide)
                    Fail("LIMIT_EXCEEDED", itemPath, "Too many diagram edges across this slide.");
                Object(item, itemPath, ["id", "from", "to"], ["label"]);
                var edgeId = Id(Required(item, "id", itemPath), itemPath + ".id");
                Unique(edgeIds, edgeId, itemPath + ".id");
                var from = Id(Required(item, "from", itemPath), itemPath + ".from");
                var to = Id(Required(item, "to", itemPath), itemPath + ".to");
                if (!nodeIds.Contains(from)) Fail("REF_MISSING", itemPath + ".from", "Edge origin must reference a node in the same diagram.");
                if (!nodeIds.Contains(to)) Fail("REF_MISSING", itemPath + ".to", "Edge destination must reference a node in the same diagram.");
                if (from == to) Fail("DOC_INVALID_VALUE", itemPath + ".to", "Self-edges are not supported; other directed cycles are allowed.");
                var label = item.TryGetProperty("label", out var labelValue)
                    ? String(labelValue, itemPath + ".label", PresentationLimits.LabelCodePoints)
                    : null;
                return new DiagramEdge(edgeId, from, to, label);
            });
        return new DiagramElement(id, viewport, nodes, edges);
    }

    private Viewport ReadViewport(JsonElement value, string path)
    {
        Object(value, path, ["width", "height"]);
        return new(
            Integer(Required(value, "width", path), path + ".width", 1, PresentationLimits.ViewportDimension),
            Integer(Required(value, "height", path), path + ".height", 1, PresentationLimits.ViewportDimension));
    }

    private Bounds ReadBounds(JsonElement value, string path, Viewport viewport)
    {
        Object(value, path, ["x", "y", "width", "height"]);
        var bounds = new Bounds(
            Integer(Required(value, "x", path), path + ".x", 0, PresentationLimits.ViewportDimension),
            Integer(Required(value, "y", path), path + ".y", 0, PresentationLimits.ViewportDimension),
            Integer(Required(value, "width", path), path + ".width", 1, PresentationLimits.ViewportDimension),
            Integer(Required(value, "height", path), path + ".height", 1, PresentationLimits.ViewportDimension));
        CheckBounds(bounds, viewport, path);
        return bounds;
    }

    private static void CheckBounds(Bounds bounds, Viewport viewport, string path)
    {
        if ((long)bounds.X + bounds.Width > viewport.Width || (long)bounds.Y + bounds.Height > viewport.Height)
            Fail("DIAGRAM_BOUNDS", path, "Full node rectangle must fit inside its diagram viewport.");
    }

    private Step ReadStep(JsonElement value, string path, Dictionary<string, PresentationElement> byId)
    {
        Object(value, path, ["id", "visibleElementIds", "emphasis"], ["nodePositions"]);
        var id = Id(Required(value, "id", path), path + ".id");
        var visible = new HashSet<string>(StringComparer.Ordinal);
        var visibleIds = ReadArray(Required(value, "visibleElementIds", path), path + ".visibleElementIds",
            0, PresentationLimits.ElementsPerSlide, (item, itemPath) =>
            {
                var elementId = Id(item, itemPath);
                if (!byId.ContainsKey(elementId))
                    Fail("STEP_UNKNOWN_ELEMENT", itemPath, "Visible element does not exist on this slide.");
                Unique(visible, elementId, itemPath);
                return elementId;
            });

        var targets = new HashSet<Emphasis>();
        var emphasis = ReadArray(Required(value, "emphasis", path), path + ".emphasis",
            0, PresentationLimits.EmphasisPerStep, (item, itemPath) =>
            {
                Object(item, itemPath, ["elementId"], ["lines", "nodeId"]);
                var element = VisibleElement(item, itemPath);
                var hasLines = item.TryGetProperty("lines", out var lineValue);
                var hasNode = item.TryGetProperty("nodeId", out var nodeValue);
                if (hasLines == hasNode)
                    Fail("DOC_INVALID_VALUE", itemPath, "Emphasis requires exactly one target form: lines or nodeId.");
                Emphasis target;
                if (hasLines)
                {
                    if (element is not CodeElement)
                        Fail("DOC_INVALID_VALUE", itemPath, "Line emphasis requires a code element.");
                    var code = (CodeElement)element;
                    target = new CodeEmphasis(code.Id, ReadLines(lineValue, itemPath + ".lines", code.Source.Count(c => c == '\n') + 1));
                }
                else
                {
                    if (element is not DiagramElement)
                        Fail("DOC_INVALID_VALUE", itemPath, "Node emphasis requires a diagram element.");
                    var diagram = (DiagramElement)element;
                    var nodeId = Id(nodeValue, itemPath + ".nodeId");
                    if (!diagram.Nodes.Any(node => node.Id == nodeId))
                        Fail("REF_MISSING", itemPath + ".nodeId", "Node must exist in the specified diagram.");
                    target = new NodeEmphasis(diagram.Id, nodeId);
                }
                if (!targets.Add(target)) Fail("DUPLICATE_ID", itemPath, "Duplicate emphasis target.");
                return target;
            });

        var positionTargets = new HashSet<(string ElementId, string NodeId)>();
        var positions = value.TryGetProperty("nodePositions", out var positionValue)
            ? ReadArray(positionValue, path + ".nodePositions", 0, PresentationLimits.PositionsPerStep, (item, itemPath) =>
            {
                Object(item, itemPath, ["elementId", "nodeId", "x", "y"]);
                var element = VisibleElement(item, itemPath);
                if (element is not DiagramElement)
                    Fail("DOC_INVALID_VALUE", itemPath, "Node position overrides require a diagram element.");
                var diagram = (DiagramElement)element;
                var nodeId = Id(Required(item, "nodeId", itemPath), itemPath + ".nodeId");
                var node = diagram.Nodes.FirstOrDefault(node => node.Id == nodeId);
                if (node is null)
                    Fail("REF_MISSING", itemPath + ".nodeId", "Node must exist in the specified diagram.");
                if (!positionTargets.Add((diagram.Id, nodeId)))
                    Fail("DUPLICATE_ID", itemPath, "Duplicate override for the same diagram node.");
                var x = Integer(Required(item, "x", itemPath), itemPath + ".x", 0, PresentationLimits.ViewportDimension);
                var y = Integer(Required(item, "y", itemPath), itemPath + ".y", 0, PresentationLimits.ViewportDimension);
                CheckBounds(node.Bounds with { X = x, Y = y }, diagram.Viewport, itemPath);
                return new NodePosition(diagram.Id, nodeId, x, y);
            })
            : [];
        return new Step(id, visibleIds, emphasis, positions);

        PresentationElement VisibleElement(JsonElement item, string itemPath)
        {
            var elementId = Id(Required(item, "elementId", itemPath), itemPath + ".elementId");
            if (!byId.TryGetValue(elementId, out var element) || !visible.Contains(elementId))
                Fail("REF_MISSING", itemPath + ".elementId", "Target must refer to an existing, visible slide element.");
            return element;
        }
    }
}

