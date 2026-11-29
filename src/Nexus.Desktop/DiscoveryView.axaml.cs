using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Nexus.Core.Devices;
using Nexus.Discovery.Network;

namespace Nexus.Desktop;

public partial class DiscoveryView : UserControl
{
    private CancellationTokenSource? _cts;
    private OuiDatabase? _oui;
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

    private async Task<OuiDatabase> GetOuiAsync(CancellationToken ct)
    {
        if (_oui is { Count: > 0 }) return _oui;
        _oui = await OuiDatabase.LoadOrDownloadAsync(null, ct);
        return _oui;
    }

    private async void OnScan(object? sender, RoutedEventArgs e)
    {
        List<IPAddress> hosts;
        string networkKey;
        try
        {
            hosts = CidrRange.Parse(RangeBox.Text ?? "").ToList();
            networkKey = CidrRange.Normalize(RangeBox.Text ?? "");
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

        bool running = true;
        var status = new Progress<string>(s => { if (running) StatusText.Text = s; });
        var progress = new Progress<double>(v => { if (running) Progress.Value = v; });

        try
        {
            StatusText.Text = "Carregando base de fabricantes (IEEE)...";
            var oui = await GetOuiAsync(_cts.Token);

            var found = await new NetworkDiscovery(oui).ScanAsync(hosts, status, progress, _cts.Token);
            running = false;

            ResultsList.ItemsSource = found.Select(Format).ToList();
            Progress.Value = 100;

            int viaPing = found.Count(h => h.PingAlive);
            int onlyArp = found.Count - viaPing;
            string text = $"Concluido: {found.Count} equipamentos ({viaPing} responderam ao ping, {onlyArp} so por ARP).";

            // Salvar no inventario. Se falhar, o resultado do scan continua valido na tela.
            try
            {
                var observed = found.Select(h => new ObservedHost(
                    h.Address.ToString(), h.Mac, h.Vendor, h.Confidence, h.PingAlive, h.RoundTripMs, h.Hostname)).ToList();
                var saved = await AppServices.Inventory.SaveScanAsync(networkKey, observed);
                text += $" Inventario: {saved.Added} novos, {saved.Updated} atualizados, {saved.MarkedOffline} marcados offline.";
            }
            catch (Exception ex)
            {
                text += " Nao foi possivel salvar no inventario: " + ex.Message;
            }

            if (oui.Warning is not null) text += " Aviso: " + oui.Warning;
            StatusText.Text = text;
        }
        catch (OperationCanceledException)
        {
            running = false;
            StatusText.Text = "Cancelado. Nada foi salvo no inventario.";
        }
        finally
        {
            ScanButton.IsEnabled = true;
            CancelButton.IsEnabled = false;
        }
    }

    private static string Format(DiscoveredHost h)
    {
        string ping = h.PingAlive ? $"{h.RoundTripMs} ms" : "sem ping";
        string vendor = h.Vendor
            ?? (h.Mac is not null && OuiDatabase.IsLocallyAdministered(h.Mac)
                ? "(MAC privado/aleatorio)"
                : "(fabricante desconhecido)");
        string level = h.Confidence == IdentificationConfidence.ManufacturerLikely
            ? "[fabricante provavel]"
            : "[apenas detectado]";

        return $"{h.Address,-16} {h.Mac ?? "-",-17}  {ping,-9} {vendor,-38} {level}";
    }
}

