using Avalonia.Controls;
using Avalonia.Media;

namespace Nexus.Desktop;

public partial class MainWindow : Window
{
    private readonly Control _home;
    private DiscoveryView? _discovery;
    private InventoryView? _inventory;

    public MainWindow()
    {
        InitializeComponent();
        AppServices.Initialize();

        var home = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Visao geral", FontSize = 26, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = "Use 'Descoberta' para encontrar equipamentos e 'Inventario' para ver o que foi salvo.", Opacity = 0.7 }
            }
        };
        if (AppServices.InitError is not null)
            home.Children.Add(new TextBlock { Text = "Aviso: banco de dados indisponivel: " + AppServices.InitError });
        _home = home;

        ContentHost.Content = _home;
        NavHome.Click += (_, _) => ContentHost.Content = _home;
        NavDiscovery.Click += (_, _) => ContentHost.Content = _discovery ??= new DiscoveryView();
        NavInventory.Click += async (_, _) =>
        {
            _inventory ??= new InventoryView();
            ContentHost.Content = _inventory;
            await _inventory.RefreshAsync();
        };
    }
}
