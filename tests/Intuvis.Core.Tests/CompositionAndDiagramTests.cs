using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace Intuvis.Core.Tests;

public sealed class CompositionAndDiagramTests
{
    private const string Deck = """
    {"schemaVersion":1,"title":"Composition","slides":[
      {"id":"example","title":"Layout test",
      "elements":[
          {"kind":"text","id":"body","role":"body","text":"Test"},
          {"kind":"code","id":"code","language":"csharp","source":"a\nb\n"},
          {"kind":"diagram","id":"graph","viewport":{"width":100,"height":60},
           "nodes":[{"id":"a","text":"A","bounds":{"x":0,"y":10,"width":20,"height":20}},
                    {"id":"b","text":"B","bounds":{"x":75,"y":10,"width":25,"height":20}}],
           "edges":[{"id":"a","from":"a","to":"b"},{"id":"return","from":"b","to":"a"}]}
      ],
      "layout":{"kind":"stack","children":[{"kind":"element","elementId":"body"},
          {"kind":"split","ratio":"wide-right","children":[{"kind":"element","elementId":"code"},{"kind":"element","elementId":"graph"}]}]},
      "steps":[
          {"id":"baseline","visibleElementIds":["body","code","graph"],"emphasis":[]},
          {"id":"moved","visibleElementIds":["code","graph"],"emphasis":[{"elementId":"code","lines":{"start":2,"end":3}},{"elementId":"graph","nodeId":"a"}],"nodePositions":[{"elementId":"graph","nodeId":"a","x":40,"y":20}]},
          {"id":"restored","visibleElementIds":["body","graph"],"emphasis":[]}
      ]},
      {"id":"after","title":"End","elements":[{"kind":"text","id":"text","role":"body","text":"End"}]}
    ]}
    """;

    private static JsonNode Root() => JsonNode.Parse(Deck)!;
    private static JsonNode Slide(JsonNode root) => root["slides"]![0]!;
    private static JsonNode Graph(JsonNode root) => Slide(root)["elements"]![2]!;
    private static JsonNode FirstNode(JsonNode root) => Graph(root)["nodes"]![0]!;
    private static JsonNode Moved(JsonNode root) => Slide(root)["steps"]![1]!;

    [Fact]
    public void LayoutAndBoundedGraphMaterializeInAuthoredOrder()
    {
        var document = LoadValid(Deck);
        var slide = document.Slides[0];
        var stack = Assert.IsType<StackLayout>(slide.Layout);
        Assert.Equal(2, stack.Children.Length);
        Assert.Equal("body", Assert.IsType<ElementLayout>(stack.Children[0]).ElementId);
        var split = Assert.IsType<SplitLayout>(stack.Children[1]);
        Assert.Equal(SplitRatio.WideRight, split.Ratio);
        Assert.Equal("code", Assert.IsType<ElementLayout>(split.Left).ElementId);
        Assert.Equal("graph", Assert.IsType<ElementLayout>(split.Right).ElementId);
        var graph = Assert.IsType<DiagramElement>(slide.Elements[2]);
        Assert.Equal(new Viewport(100, 60), graph.Viewport);
        Assert.Equal(new Bounds(0, 10, 20, 20), graph.Nodes[0].Bounds);
        // Node and edge identifiers are independent; directed cycles other than self edges are legal.
        Assert.Equal("a", graph.Edges[0].Id);
        Assert.Equal("a", graph.Nodes[0].Id);
        Assert.Equal(("b", "a"), (graph.Edges[1].From, graph.Edges[1].To));
    }

    [Fact]
    public void OmittedSplitRatioDefaultsToEqual()
    {
        var root = Root();
        Slide(root)["layout"]!["children"]![1]!.AsObject().Remove("ratio");
        var stack = Assert.IsType<StackLayout>(LoadValid(root.ToJsonString()).Slides[0].Layout);
        Assert.Equal(SplitRatio.Equal, Assert.IsType<SplitLayout>(stack.Children[1]).Ratio);
    }

    [Fact]
    public void ExplicitRootLeafMayBeUsedForSingleElement()
    {
        var root = DocumentCorpus.Fresh();
        DocumentCorpus.Slide(root)["layout"] = new JsonObject { ["kind"] = "element", ["elementId"] = "body" };
        Assert.Equal("body", Assert.IsType<ElementLayout>(LoadValid(root.ToJsonString()).Slides[0].Layout).ElementId);
    }

    [Fact]
    public void ProjectionIgnoresNavigationHistoryAndClampsAtDeckEnds()
    {
        var document = LoadValid(Deck);
        var session = new PresentationSession(document);
        var initial = session.Current;
        Assert.Equal(new Bounds(0, 10, 20, 20), initial.GetNodeBounds("graph", "a"));
        Assert.True(initial.IsVisible("body"));
        Assert.True(session.MoveNext());
        var moved = session.Current;
        Assert.False(moved.IsVisible("body"));
        Assert.Equal(new Bounds(40, 20, 20, 20), moved.GetNodeBounds("graph", "a"));
        Assert.Equal(new CodeEmphasis("code",new LineRange(2,3)), moved.Step.Emphasis[0]);
        Assert.Equal(new NodeEmphasis("graph","a"), moved.Step.Emphasis[1]);
        Assert.True(session.MoveNext());
        var restored = session.Current;
        Assert.Equal(initial.GetNodeBounds("graph","a"), restored.GetNodeBounds("graph","a"));
        Assert.Empty(restored.Step.Emphasis);
        Assert.False(restored.IsVisible("code"));
        Assert.True(session.MoveNext());
        Assert.Equal(1, session.SlideIndex);
        Assert.False(session.MoveNext());
        for(int round=0; round<5; round++)
        {
            Assert.True(session.MovePrevious());
            Assert.Equal(restored, session.Current);
            Assert.Equal(new Bounds(0,10,20,20), session.Current.GetNodeBounds("graph","a"));
            Assert.True(session.MovePrevious());
            Assert.Equal(moved, session.Current);
            Assert.Equal(new Bounds(40,20,20,20), session.Current.GetNodeBounds("graph","a"));
            Assert.True(session.MovePrevious());
            Assert.Equal(initial, session.Current);
            Assert.False(session.MovePrevious());
            Assert.True(session.MoveNext());
            Assert.Equal(moved, session.Current);
            Assert.True(session.MoveNext());
            Assert.Equal(restored, session.Current);
            Assert.True(session.MoveNext());
            Assert.False(session.MoveNext());
        }
        Assert.True(session.Restart());
        Assert.Equal(initial, session.Current);
        // The prior projected state is stable after new navigation.
        Assert.Equal(new Bounds(40,20,20,20), moved.GetNodeBounds("graph","a"));
        Assert.Equal(new Bounds(0,10,20,20), Assert.IsType<DiagramElement>(document.Slides[0].Elements[2]).Nodes[0].Bounds);
    }

    [Theory]
    [InlineData("duplicate-ref")]
    [InlineData("missing-ref")]
    [InlineData("unknown-ref")]
    [InlineData("split-one")]
    [InlineData("split-three")]
    [InlineData("empty-stack")]
    [InlineData("bad-ratio")]
    [InlineData("wrong-kind")]
    [InlineData("null-child")]
    public void RejectsInvalidLayout(string variant)
    {
        var root = Root();
        var layout = Slide(root)["layout"]!;
        var children = layout["children"]!.AsArray();
        var split = children[1]!;
        var splitChildren = split["children"]!.AsArray();
        switch (variant)
        {
            case "duplicate-ref": splitChildren[1]!["elementId"] = "code"; break;
            case "missing-ref": Slide(root)["layout"] = children[0]!.DeepClone(); break;
            case "unknown-ref": splitChildren[1]!["elementId"] = "missing"; break;
            case "split-one": splitChildren.RemoveAt(1); break;
            case "split-three": splitChildren.Add(new JsonObject { ["kind"]="element", ["elementId"]="body" }); break;
            case "empty-stack": children.Clear(); break;
            case "bad-ratio": split["ratio"]="freeform"; break;
            case "wrong-kind": split["kind"]="grid"; break;
            case "null-child": splitChildren[0]=null; break;
        }
        ParserTests.Invalid(root.ToJsonString());
    }

    [Theory]
    [InlineData(3,true)]
    [InlineData(4,false)]
    public void EnforcesGroupDepthFromRootToLeaf(int groups,bool expected)
    {
        var root = DocumentCorpus.Fresh();
        JsonNode leaf = new JsonObject {["kind"]="element",["elementId"]="body"};
        for(int n=0;n<groups;n++) leaf = new JsonObject {["kind"]="stack",["children"]=new JsonArray(leaf)};
        DocumentCorpus.Slide(root)["layout"] = leaf;
        Assert.Equal(expected, Load(root.ToJsonString()).Success);
    }

    [Theory]
    [InlineData(200,true)]
    [InlineData(201,false)]
    public void EnforcesAggregateLayoutNodes(int nodes,bool expected)
    {
        // 100 leaves, one root stack, remaining single-child groups; max depth is within bounds.
        var root = JsonNode.Parse(DocumentCorpus.TextDeck(1,100))!.AsObject();
        var children = new JsonArray();
        for(int i=0;i<100;i++)
        {
            JsonNode leaf = new JsonObject {["kind"]="element",["elementId"]=$"e{i}"};
            if(i<nodes-101) leaf=new JsonObject {["kind"]="stack",["children"]=new JsonArray(leaf)};
            children.Add(leaf);
        }
        DocumentCorpus.Slide(root)["layout"]=new JsonObject {["kind"]="stack",["children"]=children};
        Assert.Equal(expected,Load(root.ToJsonString()).Success);
    }

    [Theory]
    [InlineData("duplicate-node")]
    [InlineData("duplicate-edge")]
    [InlineData("missing-from")]
    [InlineData("missing-to")]
    [InlineData("self-edge")]
    [InlineData("no-nodes")]
    [InlineData("zero-width")]
    [InlineData("negative-x")]
    [InlineData("out-right")]
    [InlineData("out-bottom")]
    [InlineData("overflow-x")]
    [InlineData("overflow-y")]
    [InlineData("viewport-zero")]
    [InlineData("viewport-large")]
    [InlineData("fractional-x")]
    [InlineData("too-long-label")]
    public void RejectsInvalidGraph(string variant)
    {
        var root=Root();
        var graph=Graph(root);
        var nodes=graph["nodes"]!.AsArray();
        var edges=graph["edges"]!.AsArray();
        var bounds=FirstNode(root)["bounds"]!;
        switch(variant)
        {
            case "duplicate-node": nodes.Add(nodes[0]!.DeepClone()); break;
            case "duplicate-edge": edges.Add(edges[0]!.DeepClone()); break;
            case "missing-from": edges[0]!["from"]="missing"; break;
            case "missing-to": edges[0]!["to"]="missing"; break;
            case "self-edge": edges[0]!["from"]="b"; break;
            case "no-nodes": nodes.Clear(); break;
            case "zero-width": bounds["width"]=0; break;
            case "negative-x": bounds["x"]=-1; break;
            case "out-right": bounds["x"]=81; break;
            case "out-bottom": bounds["y"]=41; break;
            case "overflow-x": bounds["x"]=int.MaxValue; break;
            case "overflow-y": bounds["y"]=int.MaxValue; break;
            case "viewport-zero": graph["viewport"]!["height"]=0; break;
            case "viewport-large": graph["viewport"]!["width"]=4097; break;
            case "fractional-x": bounds["x"]=0.01; break;
            case "too-long-label": nodes[0]!["text"]=string.Concat(Enumerable.Repeat("😀",201)); break;
        }
        ParserTests.Invalid(root.ToJsonString());
    }

    [Theory]
    [InlineData("duplicate-override")]
    [InlineData("hidden-override")]
    [InlineData("missing-element")]
    [InlineData("wrong-element-type")]
    [InlineData("missing-node")]
    [InlineData("out-of-bounds")]
    [InlineData("overflow")]
    [InlineData("no-y")]
    [InlineData("negative")]
    [InlineData("duplicate-emphasis")]
    [InlineData("hidden-emphasis")]
    [InlineData("wrong-emphasis-kind")]
    [InlineData("two-emphasis-targets")]
    [InlineData("missing-emphasis-node")]
    public void RejectsInvalidCompleteState(string variant)
    {
        var root=Root();
        var step=Moved(root);
        var positions=step["nodePositions"]!.AsArray();
        var position=positions[0]!;
        var emphasis=step["emphasis"]!.AsArray();
        var visible=step["visibleElementIds"]!.AsArray();
        switch(variant)
        {
            case "duplicate-override": positions.Add(position.DeepClone()); break;
            case "hidden-override": visible.RemoveAt(1); emphasis.RemoveAt(1); break;
            case "missing-element": position["elementId"]="missing"; break;
            case "wrong-element-type": position["elementId"]="code"; break;
            case "missing-node": position["nodeId"]="missing"; break;
            case "out-of-bounds": position["x"]=81; break;
            case "overflow": position["x"]=int.MaxValue; break;
            case "no-y": position.AsObject().Remove("y"); break;
            case "negative": position["x"]=-1; break;
            case "duplicate-emphasis": emphasis.Add(emphasis[1]!.DeepClone()); break;
            case "hidden-emphasis": visible.RemoveAt(1); positions.Clear(); break;
            case "wrong-emphasis-kind": emphasis[1]!["elementId"]="code"; break;
            case "two-emphasis-targets": emphasis[1]!["lines"]=new JsonObject{["start"]=1,["end"]=1}; break;
            case "missing-emphasis-node": emphasis[1]!["nodeId"]="missing"; break;
        }
        ParserTests.Invalid(root.ToJsonString());
    }

    [Theory]
    [InlineData("0e999999999",true)]
    [InlineData("-0.00e-999999999",true)]
    [InlineData("0.000000000000000000000000000000001",false)]
    [InlineData("1e-999999999",false)]
    [InlineData("1e999999999",false)]
    [InlineData("1.0",true)]
    [InlineData("10e-1",true)]
    public void NormalizesCoordinatesMathematicallyWithoutRounding(string x,bool expected)
    {
        var json=Deck.Replace("\"x\":0,\"y\":10","\"x\":"+x+",\"y\":10");
        Assert.Equal(expected,Load(json).Success);
    }

    [Theory]
    [InlineData(100,0,true)]
    [InlineData(101,0,false)]
    [InlineData(50,200,true)]
    [InlineData(50,201,false)]
    public void AppliesGraphAggregateLimitsAcrossDiagrams(int nodeCount,int edgeCount,bool expected)
    {
        var root=DocumentCorpus.Fresh();
        var list=DocumentCorpus.Elements(root);
        list.Clear();
        for(int group=0;group<2;group++)
        {
            int count=(nodeCount+group)/2;
            var nodes=new JsonArray();
            for(int i=0;i<count;i++)
                nodes.Add(new JsonObject { ["id"]=$"n{i}", ["text"]="n",
                    ["bounds"]=new JsonObject {["x"]=i,["y"]=0,["width"]=1,["height"]=1} });
            var edges=new JsonArray();
            for(int i=0;i<(edgeCount+group)/2;i++)
                edges.Add(new JsonObject {["id"]=$"e{i}",["from"]=$"n{i%count}",["to"]=$"n{(i+1)%count}"});
            list.Add(new JsonObject{["kind"]="diagram",["id"]=$"d{group}",["viewport"]=new JsonObject{["width"]=100,["height"]=1},["nodes"]=nodes,["edges"]=edges});
        }
        Assert.Equal(expected, Load(root.ToJsonString()).Success);
    }

    private static LoadResult Load(string json) => ParserTests.Load(Encoding.UTF8.GetBytes(json));

    private static PresentationDocument LoadValid(string json)
    {
        var result=Load(json);
        Assert.True(result.Success,string.Join("; ", result.Diagnostics.Select(d=>$"{d.Code} {d.Path} {d.Message}")));
        return Assert.IsType<PresentationDocument>(result.Document);
    }
}