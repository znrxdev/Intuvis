using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow
{
    private static TextBlock Label(double size, IBrush foreground, FontWeight weight = FontWeight.Normal) => new()
    {
        FontSize = size, Foreground = foreground, FontWeight = weight,
        VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
    };

    private static StackPanel Row(double spacing, params Control[] children)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = spacing, VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var child in children) row.Children.Add(child);
        return row;
    }

    private static Button ActionButton(string label, string? style = null, string? icon = null, bool iconLast = false)
    {
        var button = new Button { Content = icon is null ? label : ButtonContent(label, icon, iconLast) };
        if (style is not null) button.Classes.Add(style);
        AutomationProperties.SetName(button, label);
        return button;
    }

    private static StackPanel ButtonContent(string text, string icon, bool iconLast)
    {
        var mark = PlayerIcon(icon, 16);
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        return iconLast ? Row(PlayerTheme.SpacingSm, label, mark) : Row(PlayerTheme.SpacingSm, mark, label);
    }

    private static void NameButton(Button button, string label, string tooltip)
    {
        AutomationProperties.SetName(button, label);
        ToolTip.SetTip(button, tooltip);
    }

    private static Button IconButton(string label, string icon, string? shortcut = null)
    {
        var button = new Button { Content = PlayerIcon(icon) };
        button.Classes.Add("quiet");
        button.Classes.Add("icon");
        NameButton(button, label, shortcut is null ? label : $"{label} ({shortcut})");
        return button;
    }

    private static Button CaptionButton(string label, string icon, WindowDecorationsElementRole role)
    {
        var button = new Button { Width = 40, Height = 36, Content = PlayerIcon(icon, 14) };
        button.Classes.Add("icon");
        button.Classes.Add("chrome");
        if (role == WindowDecorationsElementRole.CloseButton) button.Classes.Add("caption-close");
        WindowDecorationProperties.SetElementRole(button, role);
        NameButton(button, label, label);
        return button;
    }

    // All marks use the same 24-unit coordinate space. Button marks inherit the
    // presenter's foreground so hover, focus and disabled states stay legible.
    private static Viewbox PlayerIcon(string name, double size = PlayerTheme.IconSize, IBrush? brush = null)
    {
        var data = name switch
        {
            "brand" => "M 3,8 L 12,3 L 21,8 L 12,13 Z M 3,12 L 12,17 L 21,12 M 3,16 L 12,21 L 21,16",
            "open" => "M 3,19 L 3,6 A 1,1 0 0 1 4,5 L 9,5 L 11,7 L 19,7 L 19,10 M 3,19 L 6,10 L 22,10 L 19,19 Z",
            "paste" => "M 9,5 L 6,5 L 6,21 L 18,21 L 18,5 L 15,5 M 9,3 L 15,3 L 15,7 L 9,7 Z M 9,12 L 15,12 M 9,16 L 15,16",
            "settings" => "M 12,2 L 14,2 L 15,5 L 17,6 L 20,5 L 22,8 L 20,11 L 20,13 L 22,16 L 20,19 L 17,18 L 15,19 L 14,22 L 10,22 L 9,19 L 7,18 L 4,19 L 2,16 L 4,13 L 4,11 L 2,8 L 4,5 L 7,6 L 9,5 L 10,2 Z M 15,12 A 3,3 0 1 1 9,12 A 3,3 0 1 1 15,12 Z",
            "expand" => "M 4,9 L 4,4 L 9,4 M 15,4 L 20,4 L 20,9 M 20,15 L 20,20 L 15,20 M 9,20 L 4,20 L 4,15",
            "collapse" => "M 4,9 L 9,9 L 9,4 M 15,4 L 15,9 L 20,9 M 20,15 L 15,15 L 15,20 M 9,20 L 9,15 L 4,15",
            "sidebar" => "M 3,5 L 21,5 L 21,19 L 3,19 Z M 9,5 L 9,19 M 5.5,9 L 6.5,9 M 5.5,12 L 6.5,12",
            "left" => "M 14,6 L 8,12 L 14,18",
            "right" => "M 10,6 L 16,12 L 10,18",
            "restart" => "M 4,10 A 8,8 0 1 1 6,18 M 4,4 L 4,10 L 10,10",
            "check" => "M 5,12 L 10,17 L 19,7",
            "minimize" => "M 5,12 L 19,12",
            "maximize" => "M 5,5 L 19,5 L 19,19 L 5,19 Z",
            "restore" => "M 8,8 L 8,4 L 20,4 L 20,16 L 16,16 M 4,8 L 16,8 L 16,20 L 4,20 Z",
            "close" => "M 6,6 L 18,18 M 18,6 L 6,18",
            "close-document" => "M 5,3 L 14,3 L 19,8 L 19,21 L 5,21 Z M 14,3 L 14,8 L 19,8 M 9,12 L 15,18 M 15,12 L 9,18",
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown player icon.")
        };
        var path = new Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse(data), StrokeThickness = name == "brand" ? 1.65 : 1.8,
            StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round
        };
        if (brush is null)
            path.Bind(Shape.StrokeProperty, new Avalonia.Data.Binding
            {
                Path = "Foreground",
                RelativeSource = new Avalonia.Data.RelativeSource(Avalonia.Data.RelativeSourceMode.FindAncestor)
                {
                    AncestorType = typeof(Avalonia.Controls.Presenters.ContentPresenter),
                    Tree = Avalonia.Data.TreeType.Visual
                }
            });
        else path.Stroke = brush;
        var artboard = new Canvas { Width = 24, Height = 24, IsHitTestVisible = false };
        artboard.Children.Add(path);
        return new Viewbox
        {
            Width = size, Height = size, Child = artboard,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
    }
}
