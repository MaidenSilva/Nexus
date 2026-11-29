using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

/// <summary>Tabela de equipamentos no visual do Nexus (montada em codigo, sem pacotes extras).</summary>
public sealed class DeviceTable : UserControl
{
    private const string Columns = "18,125,150,*,120,115,115,150,76";

    private readonly StackPanel _rows = new();

    public string EmptyText { get; set; } = "Nenhum equipamento encontrado. Faça uma varredura em Descoberta.";

    /// <summary>Disparado ao clicar em "Editar" ou dar duplo clique na linha.</summary>
    public event Action<InventoryItem>? EditRequested;

    public DeviceTable()
    {
        var header = new Border
        {
            Background = NexusTheme.TableHeaderBg,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 10),
            Child = BuildHeaderGrid()
        };

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = _rows
        };

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        root.Children.Add(header);
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);
        Content = root;
    }

    public static string LevelLabel(IntegrationLevel level) => level switch
    {
        IntegrationLevel.Discovered => "Descoberto",
        IntegrationLevel.Integrated => "Integrado",
        IntegrationLevel.Controllable => "Controlável",
        _ => level.ToString()
    };

    /// <summary>Filtra por IP, MAC, nome, fabricante, tipo, nivel ou observacoes (sem diferenciar maiusculas).</summary>
    public static IReadOnlyList<InventoryItem> Filter(IReadOnlyList<InventoryItem> items, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return items;
        var t = text.Trim();
        bool Has(string? s) => s is not null && s.Contains(t, StringComparison.OrdinalIgnoreCase);
        return items.Where(i =>
            Has(i.IpAddress) || Has(i.MacAddress) || Has(i.Name) || Has(i.Manufacturer) ||
            Has(i.Category) || Has(DeviceCategories.Label(i.Category)) ||
            Has(LevelLabel(i.Level)) || Has(i.Level.ToString()) || Has(i.Notes)).ToList();
    }

    public void SetItems(IReadOnlyList<InventoryItem> items)
    {
        _rows.Children.Clear();
        if (items.Count == 0)
        {
            _rows.Children.Add(new TextBlock
            {
                Text = EmptyText, Foreground = NexusTheme.Muted, Margin = new Thickness(12, 18), TextWrapping = TextWrapping.Wrap
            });
            return;
        }
        foreach (var item in items) _rows.Children.Add(BuildRow(item));
    }

    private static Grid NewGrid() => new() { ColumnDefinitions = new ColumnDefinitions(Columns) };

    private static void Put(Grid grid, Control child, int column)
    {
        Grid.SetColumn(child, column);
        grid.Children.Add(child);
    }

    private static TextBlock Txt(string text, IBrush? fg = null, bool semi = false) => new()
    {
        Text = text,
        Foreground = fg ?? NexusTheme.Text,
        FontWeight = semi ? FontWeight.SemiBold : FontWeight.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
        Margin = new Thickness(0, 0, 8, 0)
    };

    private static Grid BuildHeaderGrid()
    {
        var g = NewGrid();
        string[] titles = { "", "IP", "MAC Address", "Fabricante", "Tipo", "Nível", "Status", "Última Atividade", "" };
        for (int i = 1; i < titles.Length; i++) Put(g, Txt(titles[i], NexusTheme.Muted, true), i);
        return g;
    }

    /// <summary>Com nome amigavel: nome em destaque e fabricante embaixo. Sem nome: so o fabricante.</summary>
    private static Control NameCell(InventoryItem i)
    {
        if (string.IsNullOrWhiteSpace(i.Name))
            return Txt(i.Manufacturer ?? "(desconhecido)", i.Manufacturer is null ? NexusTheme.Muted : NexusTheme.Text);

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(Txt(i.Name!, NexusTheme.Text, true));
        var sub = Txt(i.Manufacturer ?? "(fabricante desconhecido)", NexusTheme.Muted);
        sub.FontSize = 12;
        panel.Children.Add(sub);
        return panel;
    }

    private Control BuildRow(InventoryItem i)
    {
        var g = NewGrid();

        var dotColor = i.Status switch
        {
            DeviceStatus.Online => NexusTheme.Green,
            DeviceStatus.Offline => NexusTheme.Red,
            _ => NexusTheme.Muted
        };
        Put(g, new Ellipse { Width = 10, Height = 10, Fill = dotColor, VerticalAlignment = VerticalAlignment.Center }, 0);

        Put(g, Txt(i.IpAddress), 1);
        Put(g, Txt(i.MacAddress ?? "-", NexusTheme.Muted), 2);
        Put(g, NameCell(i), 3);
        Put(g, Txt(DeviceCategories.Label(i.Category),
            i.Category == DeviceCategories.Unknown ? NexusTheme.Muted : NexusTheme.Text), 4);
        Put(g, Txt(LevelLabel(i.Level), NexusTheme.Muted), 5);
        Put(g, StatusPill(i.Status), 6);

        string seen = i.LastSeenUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss") ?? "-";
        Put(g, Txt(seen, NexusTheme.Muted), 7);

        var edit = new Button
        {
            Content = "Editar",
            FontSize = 12,
            Padding = new Thickness(10, 4),
            VerticalAlignment = VerticalAlignment.Center
        };
        edit.Classes.Add("ghost");
        edit.Click += (_, _) => EditRequested?.Invoke(i);
        Put(g, edit, 8);

        var row = new Border
        {
            Padding = new Thickness(12, 8),
            Background = Brushes.Transparent, // necessario para receber o duplo clique
            BorderBrush = NexusTheme.RowBorder,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = g
        };
        row.DoubleTapped += (_, _) => EditRequested?.Invoke(i);
        if (!string.IsNullOrWhiteSpace(i.Notes)) ToolTip.SetTip(row, i.Notes);
        return row;
    }

    private static Control StatusPill(DeviceStatus status)
    {
        string text;
        IBrush dot, bg, border;
        switch (status)
        {
            case DeviceStatus.Online:
                text = "Online"; dot = NexusTheme.Green; bg = NexusTheme.GreenBg; border = NexusTheme.GreenBorder; break;
            case DeviceStatus.Offline:
                text = "Offline"; dot = NexusTheme.Red; bg = NexusTheme.RedBg; border = NexusTheme.RedBorder; break;
            default:
                text = "Desconhecido"; dot = NexusTheme.Muted; bg = NexusTheme.GrayBg; border = NexusTheme.GrayBorder; break;
        }

        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        content.Children.Add(new Ellipse { Width = 9, Height = 9, Fill = dot, VerticalAlignment = VerticalAlignment.Center });
        content.Children.Add(new TextBlock { Text = text, Foreground = NexusTheme.Text, FontSize = 13 });

        return new Border
        {
            Child = content,
            Background = bg,
            BorderBrush = border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 3),
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }
}
