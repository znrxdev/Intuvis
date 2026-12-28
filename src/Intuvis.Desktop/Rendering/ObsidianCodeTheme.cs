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
        var json = $$"""
        {
          "name": "Intuvis Obsidian Violet",
          "colors": {
            "editor.background": "{{Hex(PlayerTheme.CodeSurface)}}",
            "editor.foreground": "#D6DBE7",
            "editorLineNumber.foreground": "{{Hex(PlayerTheme.TextMuted)}}",
            "editor.selectionBackground": "{{Hex(PlayerTheme.AccentSurface)}}"
          },
          "tokenColors": [
            { "settings": { "foreground": "#D6DBE7" } },
            { "scope": "comment, punctuation.definition.comment", "settings": { "foreground": "#858DA1", "fontStyle": "italic" } },
            { "scope": "keyword, storage, storage.modifier, storage.type", "settings": { "foreground": "#C4B5FD" } },
            { "scope": "entity.name.type, entity.name.class, entity.name.struct, entity.name.interface, support.type, support.class", "settings": { "foreground": "#83D5BF" } },
            { "scope": "string, punctuation.definition.string", "settings": { "foreground": "#A8D8A0" } },
            { "scope": "constant.numeric", "settings": { "foreground": "#EBCB8B" } },
            { "scope": "entity.name.function, support.function, meta.function-call variable.function", "settings": { "foreground": "#A9D5FF" } },
            { "scope": "constant.language", "settings": { "foreground": "#C4B5FD" } },
            { "scope": "invalid", "settings": { "foreground": "#F38BA8" } }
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
