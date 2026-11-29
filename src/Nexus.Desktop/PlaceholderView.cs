using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nexus.Desktop;

/// <summary>Tela simples para areas que ainda serao construidas (sem simular funcionalidades).</summary>
public sealed class PlaceholderView : UserControl
{
    public PlaceholderView(string title, string text)
    {
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(new TextBlock
        {
            Text = title, FontSize = 18, FontWeight = FontWeight.SemiBold, Foreground = NexusTheme.Text
        });
        panel.Children.Add(new TextBlock
        {
            Text = text, Foreground = NexusTheme.Muted, TextWrapping = TextWrapping.Wrap
        });

        Content = new Border
        {
            Child = panel,
            Background = NexusTheme.CardBg,
            BorderBrush = NexusTheme.CardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(18),
            VerticalAlignment = VerticalAlignment.Top
        };
    }
}
