using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

public partial class DashboardView : UserControl, IRefreshableView
{
    private readonly DeviceTable _table = new();
    private readonly DonutChart _donut = new();
    private readonly ActivityChart _activity = new(); // <-- ADICIONADO
    private IReadOnlyList<InventoryItem> _items = Array.Empty<InventoryItem>();

    public DashboardView()
    {
        InitializeComponent();

        TableHost.Content = _table;
        DonutHost.Content = _donut;
        ActivityHost.Content = _activity; // <-- ADICIONADO
        MonitorServices.Host.CycleCompleted += () => _ = RefreshAsync(); // <-- ADICIONADO

        _table.EditRequested += async item =>
        {
            if (await DeviceEditWindow.ShowAsync(this, item)) await RefreshAsync();
        };

        SearchBox.TextChanged += (_, _) => _table.SetItems(DeviceTable.Filter(_items, SearchBox.Text));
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

        UpdateCards();
        UpdateManufacturers();
        _table.SetItems(DeviceTable.Filter(_items, SearchBox.Text));
        await UpdateActivityAsync(); // <-- ADICIONADO (no lugar certo)
    }

    private void UpdateCards()
    {
        int total = _items.Count;
        int online = _items.Count(i => i.Status == DeviceStatus.Online);
        int offline = _items.Count(i => i.Status == DeviceStatus.Offline);

        TotalText.Text = total.ToString();
        OnlineText.Text = online.ToString();
        OfflineText.Text = offline.ToString();
        AlertsText.Text = "0";

        DateTime? last = total == 0 ? null : _items.Max(i => i.LastSeenUtc);
        TotalSub.Text = last is null ? "Nenhuma varredura ainda" : $"Última varredura: {last.Value.ToLocalTime():dd/MM HH:mm}";
        OnlineSub.Text = total == 0 ? "-" : $"{Percent(online, total)}% da rede";
        OfflineSub.Text = total == 0 ? "-" : $"{Percent(offline, total)}% da rede";
    }

    private void UpdateManufacturers()
    {
        LegendPanel.Children.Clear();

        var groups = _items
            .GroupBy(i => string.IsNullOrWhiteSpace(i.Manufacturer) ? "Desconhecido" : i.Manufacturer!)
            .Select(g => (Name: g.Key, Count: g.Count()))
            .OrderByDescending(g => g.Count).ThenBy(g => g.Name)
            .ToList();

        const int maxSlices = 4;
        var slices = groups.Take(maxSlices).ToList();
        int others = groups.Skip(maxSlices).Sum(g => g.Count);
        if (others > 0) slices.Add(("Outros", others));

        int total = _items.Count;
        var chart = new List<(double, IBrush)>();

        for (int n = 0; n < slices.Count; n++)
        {
            var brush = NexusTheme.SegmentPalette[n % NexusTheme.SegmentPalette.Length];
            chart.Add((slices[n].Count, brush));
            LegendPanel.Children.Add(LegendRow(slices[n].Name, Percent(slices[n].Count, total), brush));
        }

        if (slices.Count == 0)
        {
            LegendPanel.Children.Add(new TextBlock
            {
                Text = "Sem dados ainda.", Foreground = NexusTheme.Muted
            });
        }

        _donut.SetData(chart);
    }

    private static Control LegendRow(string name, int percent, IBrush brush)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("20,*,Auto"), Margin = new Thickness(0, 5) };

        var dot = new Ellipse { Width = 12, Height = 12, Fill = brush, VerticalAlignment = VerticalAlignment.Center };
        var label = new TextBlock
        {
            Text = name, Foreground = NexusTheme.Text,
            TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 200
        };
        var pct = new TextBlock
        {
            Text = $"{percent}%", Foreground = NexusTheme.Muted, Margin = new Thickness(12, 0, 0, 0)
        };

        Grid.SetColumn(label, 1);
        Grid.SetColumn(pct, 2);
        row.Children.Add(dot);
        row.Children.Add(label);
        row.Children.Add(pct);
        return row;
    }

    private static int Percent(int part, int total) => total == 0 ? 0 : (int)Math.Round(100.0 * part / total);

    // <-- MÉTODO ADICIONADO NO LUGAR CORRETO (final da classe)
    private async Task UpdateActivityAsync()
    {
        var to = DateTime.UtcNow;
        var from = to.AddHours(-1);
        try
        {
            var points = await MonitorServices.Service.GetActivityAsync(TimeSpan.FromHours(1));
            _activity.SetData(points, from, to);
        }
        catch (Exception)
        {
            _activity.SetData(Array.Empty<ActivityPoint>(), from, to);
        }
    }
}