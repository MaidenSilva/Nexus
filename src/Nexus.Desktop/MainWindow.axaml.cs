using Avalonia.Controls;
using Avalonia.Media;

namespace Nexus.Desktop;

public partial class MainWindow : Window
{
    private readonly Control _home;
    private DiscoveryView? _discovery;

    public MainWindow()
    {
        InitializeComponent();

        _home = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Visao geral", FontSize = 26, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = "Use 'Descoberta' para encontrar equipamentos na rede.", Opacity = 0.7 }
            }
        };

        ContentHost.Content = _home;
        NavHome.Click += (_, _) => ContentHost.Content = _home;
        NavDiscovery.Click += (_, _) => ContentHost.Content = _discovery ??= new DiscoveryView();
    }
}
