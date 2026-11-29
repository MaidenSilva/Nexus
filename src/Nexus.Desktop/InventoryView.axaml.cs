using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

public partial class InventoryView : UserControl, IRefreshableView
{
    private readonly DeviceTable _table = new();
    private IReadOnlyList<InventoryItem> _items = Array.Empty<InventoryItem>();

    public InventoryView()
    {
        InitializeComponent();

        TableHost.Content = _table;
        _table.EditRequested += async item =>
        {
            if (await DeviceEditWindow.ShowAsync(this, item)) await RefreshAsync();
        };
        SearchBox.TextChanged += (_, _) => Apply();
        RefreshButton.Click += async (_, _) => await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        try
        {
            _items = await AppServices.Inventory.ListAsync();
        }
        catch (Exception ex)
        {
            _items = Array.Empty<InventoryItem>();
            _table.EmptyText = "Não foi possível ler o inventário: " + ex.Message;
        }
        Apply();
    }

    private void Apply()
    {
        var filtered = DeviceTable.Filter(_items, SearchBox.Text);
        _table.SetItems(filtered);

        int online = _items.Count(i => i.Status == DeviceStatus.Online);
        int offline = _items.Count(i => i.Status == DeviceStatus.Offline);
        int repeatedIpCount = _items.Count(i => _items.Count(x =>
            string.Equals(x.Network, i.Network, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.IpAddress, i.IpAddress, StringComparison.OrdinalIgnoreCase)) > 1);
        string repeatedPart = repeatedIpCount > 0 ? $", {repeatedIpCount} com IP repetido" : string.Empty;
        SummaryText.Text = _items.Count == 0
            ? "Nenhum equipamento salvo ainda."
            : $"Mostrando {filtered.Count} de {_items.Count} equipamentos  ({online} online, {offline} offline{repeatedPart})  -  dê duplo clique em uma linha para editar";
    }
}

