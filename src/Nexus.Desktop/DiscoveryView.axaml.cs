using System.Collections.Generic;
using System.Threading;
using System.Net;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Nexus.Discovery.Network;

namespace Nexus.Desktop;

public partial class DiscoveryView : UserControl
{
    private CancellationTokenSource? _cts;
    private readonly IReadOnlyList<LocalNetwork> _networks;

    public DiscoveryView()
    {
        InitializeComponent();

        _networks = LocalNetworks.GetAll();
        InterfaceBox.ItemsSource = _networks.Select(n => $"{n.InterfaceName} - {n.IpAddress}").ToList();
        InterfaceBox.SelectionChanged += (_, _) =>
        {
            if (InterfaceBox.SelectedIndex >= 0)
                RangeBox.Text = _networks[InterfaceBox.SelectedIndex].Cidr;
        };
        if (_networks.Count > 0) InterfaceBox.SelectedIndex = 0;

        ScanButton.Click += OnScan;
        CancelButton.Click += (_, _) => _cts?.Cancel();
    }

    private async void OnScan(object? sender, RoutedEventArgs e)
    {
        List<IPAddress> hosts;
        try
        {
            hosts = CidrRange.Parse(RangeBox.Text ?? "").ToList();
        }
        catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
        {
            StatusText.Text = ex.Message;
            return;
        }

        _cts = new CancellationTokenSource();
        ScanButton.IsEnabled = false;
        CancelButton.IsEnabled = true;
        ResultsList.ItemsSource = null;
        Progress.Value = 0;

        int total = hosts.Count;
        bool running = true;
        StatusText.Text = $"Escaneando {total} enderecos...";
        var progress = new Progress<int>(done =>
        {
            if (!running) return;
            Progress.Value = done * 100.0 / total;
            StatusText.Text = $"Escaneando... {done}/{total}";
        });

        try
        {
            var results = await new PingScanner().ScanAsync(hosts, 32, 1000, progress, _cts.Token);
            running = false;

            var alive = results.Where(r => r.Alive).ToList();
            ResultsList.ItemsSource = alive
                .Select(r => $"{r.Address,-16} {r.RoundTripMs,4} ms   apenas detectado")
                .ToList();
            Progress.Value = 100;
            StatusText.Text = $"Concluido: {alive.Count} respondendo de {total} enderecos. " +
                              "Equipamentos que bloqueiam ping nao aparecem (ARP/SNMP/ONVIF virao nas proximas etapas).";
        }
        catch (OperationCanceledException)
        {
            running = false;
            StatusText.Text = "Cancelado.";
        }
        finally
        {
            ScanButton.IsEnabled = true;
            CancelButton.IsEnabled = false;
        }
    }
}

