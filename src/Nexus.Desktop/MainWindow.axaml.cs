using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Nexus.Discovery.Network;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

public partial class MainWindow : Window
{
    private readonly List<(Button Button, Func<Control> Factory)> _pages = new();
    private readonly Dictionary<Button, Control> _cache = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public MainWindow()
    {
        InitializeComponent();
        AppServices.Initialize();
        MonitorServices.Start();

        Register(NavDashboard, () => new DashboardView());
        Register(NavInventory, () => new InventoryView());
        Register(NavDiscovery, () => new DiscoveryView());
        Register(NavMonitoring, () => new MonitoringView());
        Register(NavReports, () => new PlaceholderView("Relatórios",
            "Os relatórios do inventário e do histórico serão criados depois do monitoramento."));
        Register(NavSettings, () => new PlaceholderView("Configurações",
            "Aqui ficarão as preferências do Nexus: limites de varredura, intervalos de monitoramento e credenciais."));
        Register(NavAbout, () => new PlaceholderView("Sobre o Nexus",
            $"Nexus v{AppInfo.Version}  |  .NET {Environment.Version.Major}.{Environment.Version.Minor}\n" +
            $"Banco de dados: {NexusDatabase.DefaultPath}\n" +
            $"Base de fabricantes (IEEE): {OuiDatabase.DefaultPath}"));

        FooterVersion.Text = $"Nexus v{AppInfo.Version}   |   .NET {Environment.Version.Major}.{Environment.Version.Minor}";

        _timer.Tick += (_, _) => UpdateClock();
        _timer.Start();
        UpdateClock();
        Closed += (_, _) => _timer.Stop();

        LoadLogo();
        HeaderSettings.Click += async (_, _) => await ShowAsync(NavSettings);

        _ = ShowAsync(NavDashboard);
    }

    private void LoadLogo()
    {
        try
        {
            var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "logo.png");
            if (!System.IO.File.Exists(path)) return;
            LogoImage.Source = new Avalonia.Media.Imaging.Bitmap(path);
            LogoImage.IsVisible = true;
            LogoVector.IsVisible = false;
        }
        catch { /* sem logo em arquivo: fica o desenho vetorial */ }
    }

    private void Register(Button button, Func<Control> factory)
    {
        _pages.Add((button, factory));
        button.Click += async (_, _) => await ShowAsync(button);
    }

    private async Task ShowAsync(Button button)
    {
        if (!_cache.TryGetValue(button, out var view))
        {
            view = _pages.First(p => p.Button == button).Factory();
            _cache[button] = view;
        }

        ContentHost.Content = view;
        foreach (var page in _pages) SetActive(page.Button, page.Button == button);

        if (view is IRefreshableView refreshable) await refreshable.RefreshAsync();
    }

    private static void SetActive(Button button, bool active)
    {
        if (active)
        {
            if (!button.Classes.Contains("active")) button.Classes.Add("active");
        }
        else
        {
            button.Classes.Remove("active");
        }
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString("HH:mm:ss");
        DateText.Text = now.ToString("dd/MM/yyyy");

        bool net = NetworkInterface.GetIsNetworkAvailable();
        NetText.Text = net ? "Online" : "Sem rede";
        NetDot.Fill = net ? NexusTheme.Green : NexusTheme.Red;
    }
}
