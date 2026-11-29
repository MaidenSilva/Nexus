using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

public partial class InventoryView : UserControl
{
    public InventoryView()
    {
        InitializeComponent();
        RefreshButton.Click += async (_, _) => await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        try
        {
            var items = await AppServices.Inventory.ListAsync();
            ItemsList.ItemsSource = items.Select(Format).ToList();

            int online = items.Count(i => i.Status == DeviceStatus.Online);
            SummaryText.Text = items.Count == 0
                ? "Nenhum equipamento salvo ainda. Faca um scan em Descoberta."
                : $"{items.Count} equipamentos ({online} online, {items.Count - online} offline)";
        }
        catch (Exception ex)
        {
            SummaryText.Text = "Nao foi possivel ler o inventario: " + ex.Message;
        }
    }

    private static string Format(InventoryItem i)
    {
        string state = i.Status switch
        {
            DeviceStatus.Online => "ONLINE ",
            DeviceStatus.Offline => "OFFLINE",
            _ => "?      "
        };
        string name = i.Name ?? i.Manufacturer ?? "(sem nome)";
        string seen = i.LastSeenUtc?.ToLocalTime().ToString("dd/MM HH:mm") ?? "-";
        string level = i.Confidence == IdentificationConfidence.ManufacturerLikely
            ? "[fabricante provavel]"
            : "[apenas detectado]";

        return $"{state} {i.IpAddress,-16} {i.MacAddress ?? "-",-17}  {name,-34} {seen,-12} {level}";
    }
}
