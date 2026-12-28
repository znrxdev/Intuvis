using System.Text;
using System.Text.Json.Nodes;

namespace Intuvis.Core.Tests;

internal static class DocumentCorpus
{
    internal const int MaxBytes = 2 * 1024 * 1024;

    internal const string Minimal = """
        {"schemaVersion":1,"title":"Title","slides":[{"id":"s","title":"Slide","elements":[{"kind":"text","id":"body","role":"body","text":"First"}]}]}
        """;

    internal const string Code = """
        {"schemaVersion":1,"title":"Title","slides":[{"id":"s","title":"Slide","elements":[{"kind":"code","id":"source","language":"csharp","source":"a\r\nb\rc\n","annotations":[{"lines":{"start":4,"end":4},"category":"note","message":"Final empty line"}]}]}]}
        """;

    internal static JsonObject Fresh() => JsonNode.Parse(Minimal)!.AsObject();

    internal static JsonArray Slides(JsonObject document) => document["slides"]!.AsArray();

    internal static JsonObject Slide(JsonObject document) => Slides(document)[0]!.AsObject();

    internal static JsonArray Elements(JsonObject document) => Slide(document)["elements"]!.AsArray();

    internal static JsonObject Element(JsonObject document) => Elements(document)[0]!.AsObject();

    internal static string Mutate(Action<JsonObject> mutation)
    {
        var document = Fresh();
        mutation(document);
        return document.ToJsonString();
    }

    internal static string TextDeck(int slides, int elements)
    {
        var root = Fresh();
        var array = Slides(root);
        array.Clear();
        for (int i = 0; i < slides; i++)
        {
            var current = JsonNode.Parse(Minimal)!["slides"]![0]!.DeepClone();
            current["id"] = $"s{i}";
            var leaves = current["elements"]!.AsArray();
            leaves.Clear();
            for (int j = 0; j < elements; j++)
                leaves.Add(new JsonObject { ["id"] = $"e{j}", ["kind"] = "text", ["role"] = "body", ["text"] = "x" });
            array.Add(current);
        }
        return root.ToJsonString();
    }

    internal static byte[] Padded(int bytes, bool bom = false)
    {
        var json = Encoding.UTF8.GetBytes(Minimal);
        var output = new byte[bytes];
        Array.Fill(output, (byte)' ');
        if (bom)
        {
            output[0] = 0xEF;
            output[1] = 0xBB;
            output[2] = 0xBF;
        }
        json.CopyTo(output, bom ? 3 : 0);
        return output;
    }
}