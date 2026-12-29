using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow
{
    private void BuildReadingSettings(StackPanel settings, TextBlock result)
    {
        var readingLabel = Label(PlayerTheme.ControlSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        readingLabel.Text = "Reading";
        readingLabel.Margin = new Thickness(0, PlayerTheme.SpacingXs, 0, 0);
        settings.Children.Add(readingLabel);

        var font = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left
        };
        var density = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(font, "Reading font");
        AutomationProperties.SetName(density, "Content density");

        foreach (var choice in Enum.GetValues<ReadingFontChoice>())
        {
            var name = choice switch
            {
                ReadingFontChoice.AtkinsonHyperlegible => "Atkinson Hyperlegible",
                ReadingFontChoice.IBMPlexSans => "IBM Plex Sans",
                ReadingFontChoice.SourceSans3 => "Source Sans 3",
                _ => "Inter"
            };
            var option = new TextBlock
            {
                Text = name,
                FontFamily = new ReadingProfile(choice, PresentationDensity.Comfortable).FontFamily,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            font.Items.Add(new ComboBoxItem
            {
                Content = option, Tag = choice, HorizontalContentAlignment = HorizontalAlignment.Left
            });
            if (_preferences.Reading.Font == choice)
                font.SelectedIndex = font.Items.Count - 1;
        }
        foreach (var choice in Enum.GetValues<PresentationDensity>())
        {
            density.Items.Add(new ComboBoxItem { Content = choice.ToString(), Tag = choice });
            if (_preferences.Reading.Density == choice)
                density.SelectedIndex = density.Items.Count - 1;
        }

        void AddChoice(string label, ComboBox box)
        {
            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("92,*"),
                ColumnSpacing = PlayerTheme.SpacingSm
            };
            var text = Label(PlayerTheme.CaptionSize, PlayerTheme.TextSecondary);
            text.Text = label;
            row.Children.Add(text);
            Grid.SetColumn(box, 1);
            row.Children.Add(box);
            settings.Children.Add(row);
        }
        AddChoice("Font", font);
        AddChoice("Density", density);
        ToolTip.SetTip(density, "Changes lesson text, spacing and code size. Separate from immersive window mode.");

        var previewText = new TextBlock
        {
            Text = "Read each step at your own pace.\nI l 1   O 0   rn m",
            TextWrapping = TextWrapping.Wrap,
            Foreground = PlayerTheme.TextPrimary
        };
        var preview = new Border
        {
            Child = previewText,
            Padding = new Thickness(PlayerTheme.SpacingMd),
            Background = PlayerTheme.Canvas,
            BorderBrush = PlayerTheme.BorderSubtle,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(PlayerTheme.ControlCornerRadius)
        };
        AutomationProperties.SetName(preview, "Reading preview");
        settings.Children.Add(preview);

        void UpdatePreview()
        {
            previewText.FontFamily = _preferences.Reading.FontFamily;
            previewText.FontSize = _preferences.Reading.BodySize;
            previewText.LineHeight = _preferences.Reading.BodyLineHeight;
        }
        UpdatePreview();

        void ApplyChoice(object? sender, SelectionChangedEventArgs e)
        {
            if (font.SelectedItem is not ComboBoxItem { Tag: ReadingFontChoice family } ||
                density.SelectedItem is not ComboBoxItem { Tag: PresentationDensity presentationDensity })
                return;
            var reading = new ReadingProfile(family, presentationDensity);
            if (reading == _preferences.Reading) return;

            result.IsVisible = !_preferences.TrySetReadingProfile(reading, out var error);
            result.Text = error;
            UpdatePreview();
            OnReadingPreferencesChanged();
        }
        font.SelectionChanged += ApplyChoice;
        density.SelectionChanged += ApplyChoice;

        var guided = new ToggleSwitch
        {
            Content = "Guided Focus",
            IsChecked = _preferences.GuidedFocus,
            OnContent = "On",
            OffContent = "Off",
            FontSize = PlayerTheme.ControlSize,
            Margin = new Thickness(0, PlayerTheme.SpacingXs, 0, 0)
        };
        AutomationProperties.SetName(guided, "Guided Focus");
        var hint = Label(PlayerTheme.CaptionSize, PlayerTheme.TextSecondary);
        hint.Text = "Reinforce authored highlights.";
        guided.Click += (_, _) =>
        {
            result.IsVisible = !_preferences.TrySetGuidedFocus(guided.IsChecked == true, out var error);
            result.Text = error;
            OnReadingPreferencesChanged();
        };
        settings.Children.Add(guided);
        settings.Children.Add(hint);
    }
}
