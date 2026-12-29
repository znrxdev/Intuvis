using System.Text;
using Avalonia.Media;
using Intuvis.Desktop.Visual;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace Intuvis.Desktop.Rendering;

// A local host-owned theme; the grammar still comes from TextMateSharp's bundled C# grammar.
internal sealed class ObsidianCodeTheme : IRegistryOptions
{
    private readonly RegistryOptions _grammars = new(ThemeName.DarkPlus);
    private readonly IRawTheme _theme;

    public ObsidianCodeTheme()
    {
        string Tone(string dark, string light) => PlayerTheme.IsLight ? light : dark;
        var json = $$"""
        {
          "name": "{{(PlayerTheme.IsLight ? "Intuvis Ivory Violet" : "Intuvis Obsidian Violet")}}",
          "colors": {
            "editor.background": "{{Hex(PlayerTheme.CodeSurface)}}",
            "editor.foreground": "{{Tone("#D6DBE7", "#29263B")}}",
            "editorLineNumber.foreground": "{{Hex(PlayerTheme.TextMuted)}}",
            "editor.selectionBackground": "{{Hex(PlayerTheme.AccentSurface)}}"
          },
          "tokenColors": [
            { "settings": { "foreground": "{{Tone("#D6DBE7", "#29263B")}}" } },
            { "scope": "comment, punctuation.definition.comment", "settings": { "foreground": "{{Tone("#A3A9BA", "#626077")}}", "fontStyle": "italic" } },
            { "scope": "keyword, storage, storage.modifier, storage.type", "settings": { "foreground": "{{Tone("#C4B5FD", "#6846B4")}}" } },
            { "scope": "entity.name.type, entity.name.class, entity.name.struct, entity.name.interface, support.type, support.class", "settings": { "foreground": "{{Tone("#83D5BF", "#1C7060")}}" } },
            { "scope": "string, punctuation.definition.string", "settings": { "foreground": "{{Tone("#A8D8A0", "#317042")}}" } },
            { "scope": "constant.numeric", "settings": { "foreground": "{{Tone("#EBCB8B", "#85550D")}}" } },
            { "scope": "entity.name.function, support.function, meta.function-call variable.function", "settings": { "foreground": "{{Tone("#A9D5FF", "#255E95")}}" } },
            { "scope": "constant.language", "settings": { "foreground": "{{Tone("#C4B5FD", "#6846B4")}}" } },
            { "scope": "invalid", "settings": { "foreground": "{{Tone("#F38BA8", "#A32649")}}" } }
          ]
        }
        """;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        using var reader = new StreamReader(stream);
        _theme = ThemeReader.ReadThemeSync(reader);
    }

    private static string Hex(IBrush brush)
    {
        var color = ((ISolidColorBrush)brush).Color;
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    public IRawTheme GetDefaultTheme() => _theme;
    public IRawTheme GetTheme(string scopeName) => _grammars.GetTheme(scopeName);
    public IRawGrammar GetGrammar(string scopeName) => _grammars.GetGrammar(scopeName);
    public ICollection<string> GetInjections(string scopeName) => _grammars.GetInjections(scopeName);
    public string CSharpScope => _grammars.GetScopeByExtension(".cs");
}
