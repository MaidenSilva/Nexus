using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

/// <summary>Tabela de equipamentos no visual do Nexus (montada em codigo, sem pacotes extras).</summary>
public sealed class DeviceTable : UserControl
{
    private static readonly string[] DefaultColumns = { "18", "125", "150", "*", "165", "115", "115", "150", "76" };
    private readonly string[] _colWidths = (string[])DefaultColumns.Clone();
    private readonly List<Grid> _rowGrids = new();
    private Grid? _headerGrid;

    private readonly StackPanel _rows = new();

    private static readonly string ColumnWidthsFile = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Nexus",
        "column-widths.json");

    private int _dragColIndex = -1;
    private double _dragStartX;
    private double _dragStartWidth;

    public string EmptyText { get; set; } = "Nenhum equipamento encontrado. Faça uma varredura em Descoberta.";

    /// <summary>Disparado ao clicar em "Editar" ou dar duplo clique na linha.</summary>
    public event Action<InventoryItem>? EditRequested;

    public DeviceTable()
    {
        LoadSavedColumnWidths();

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
            Has(i.IpAddress) || Has(i.MacAddress) || Has(i.Name) || Has(i.Hostname) || Has(i.Manufacturer) ||
            Has(i.Category) || Has(DeviceCategories.Label(i.Category)) ||
            Has(LevelLabel(i.Level)) || Has(i.Level.ToString()) || Has(i.Notes)).ToList();
    }

    public void SetItems(IReadOnlyList<InventoryItem> items)
    {
        _rows.Children.Clear();
        _rowGrids.Clear();

        if (items.Count == 0)
        {
            _rows.Children.Add(new TextBlock
            {
                Text = EmptyText, Foreground = NexusTheme.Muted, Margin = new Thickness(12, 18), TextWrapping = TextWrapping.Wrap
            });
            return;
        }

        var duplicateIps = items
            .GroupBy(i => (i.Network, i.IpAddress))
            .ToDictionary(
                g => g.Key,
                g => g.Where(x => !string.IsNullOrWhiteSpace(x.MacAddress)).Select(x => x.MacAddress!).Distinct(StringComparer.OrdinalIgnoreCase).ToList());

        var ordered = items
            .OrderBy(i => i.Status switch
            {
                DeviceStatus.Online => 0,
                DeviceStatus.Offline => 2,
                _ => 1
            })
            .ThenBy(i => i.IpAddress, StringComparer.OrdinalIgnoreCase);

        foreach (var item in ordered)
        {
            var others = duplicateIps.TryGetValue((item.Network, item.IpAddress), out var macs)
                ? macs.Where(m => !string.Equals(m, item.MacAddress, StringComparison.OrdinalIgnoreCase)).ToList()
                : new List<string>();

            bool hasIpCollision = items.Count(x =>
                string.Equals(x.Network, item.Network, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.IpAddress, item.IpAddress, StringComparison.OrdinalIgnoreCase)) > 1;

            _rows.Children.Add(BuildRow(item, hasIpCollision, others));
        }
    }

    private string CurrentColumnsString() => string.Join(",", _colWidths);

    private Grid NewGrid() => new() { ColumnDefinitions = new ColumnDefinitions(CurrentColumnsString()) };

    private void ApplyColumnWidths()
    {
        var defs = CurrentColumnsString();
        if (_headerGrid is not null)
            _headerGrid.ColumnDefinitions = new ColumnDefinitions(defs);

        foreach (var g in _rowGrids)
            g.ColumnDefinitions = new ColumnDefinitions(defs);
    }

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

    private Grid BuildHeaderGrid()
    {
        _headerGrid = NewGrid();
        string[] titles = { "", "IP", "MAC Address", "Fabricante", "Tipo", "Nível", "Status", "Última Atividade", "" };

        for (int i = 1; i < titles.Length; i++)
        {
            var cell = new Grid { VerticalAlignment = VerticalAlignment.Center };
            cell.Children.Add(Txt(titles[i], NexusTheme.Muted, true));

            if (i < titles.Length - 1)
            {
                int colIdx = i;
                var grip = new Border
                {
                    Width = 10,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Background = Brushes.Transparent,
                    Cursor = new Cursor(StandardCursorType.SizeWestEast)
                };
                ToolTip.SetTip(grip, "Arraste para ajustar a largura da coluna");

                grip.PointerPressed += (_, e) =>
                {
                    if (!e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed) return;
                    _dragColIndex = colIdx;
                    _dragStartX = e.GetPosition(this).X;
                    _dragStartWidth = MeasureColumnCurrentWidth(colIdx);
                    e.Pointer.Capture(grip);
                    e.Handled = true;
                };

                grip.PointerMoved += (_, e) =>
                {
                    if (_dragColIndex != colIdx) return;
                    double delta = e.GetPosition(this).X - _dragStartX;
                    double nextWidth = Math.Max(60, Math.Round(_dragStartWidth + delta));
                    _colWidths[colIdx] = ((int)nextWidth).ToString();
                    ApplyColumnWidths();
                    e.Handled = true;
                };

                grip.PointerReleased += (_, e) =>
                {
                    if (_dragColIndex != colIdx) return;
                    _dragColIndex = -1;
                    if (e.Pointer.Captured == grip) e.Pointer.Capture(null);
                    SaveColumnWidths();
                    e.Handled = true;
                };

                grip.DoubleTapped += (_, e) =>
                {
                    _dragColIndex = -1;
                    _colWidths[colIdx] = DefaultColumns[colIdx];
                    ApplyColumnWidths();
                    SaveColumnWidths();
                    e.Handled = true;
                };

                cell.Children.Add(grip);
            }

            Put(_headerGrid, cell, i);
        }

        return _headerGrid;
    }

    private void LoadSavedColumnWidths()
    {
        try
        {
            if (!File.Exists(ColumnWidthsFile)) return;
            var saved = JsonSerializer.Deserialize<string[]>(File.ReadAllText(ColumnWidthsFile));
            if (saved is null || saved.Length != DefaultColumns.Length) return;

            for (int i = 0; i < DefaultColumns.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(saved[i])) continue;
                if (saved[i] == "*" || (double.TryParse(saved[i], out var w) && w >= 60))
                    _colWidths[i] = saved[i];
            }
        }
        catch
        {
            // Mantem larguras padrao se o arquivo estiver ausente ou invalido.
        }
    }

    private void SaveColumnWidths()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(ColumnWidthsFile);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(ColumnWidthsFile, JsonSerializer.Serialize(_colWidths));
        }
        catch
        {
            // Ignora falhas de disco para nao interromper a UI.
        }
    }

    private double MeasureColumnCurrentWidth(int colIdx)
    {
        if (double.TryParse(_colWidths[colIdx], out var fixedW))
            return fixedW;

        if (_headerGrid is not null && colIdx < _headerGrid.ColumnDefinitions.Count)
            return _headerGrid.ColumnDefinitions[colIdx].ActualWidth;

        return 120;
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

    private Control BuildRow(InventoryItem i, bool hasIpCollision = false, IReadOnlyList<string>? otherMacs = null)
    {
        var g = NewGrid();
        _rowGrids.Add(g);

        var dotColor = i.Status switch
        {
            DeviceStatus.Online => NexusTheme.Green,
            DeviceStatus.Offline => NexusTheme.Red,
            _ => NexusTheme.Muted
        };
        Put(g, new Ellipse { Width = 10, Height = 10, Fill = dotColor, VerticalAlignment = VerticalAlignment.Center }, 0);

        var ipText = Txt(i.IpAddress, hasIpCollision ? NexusTheme.Red : NexusTheme.Text, hasIpCollision);
        if (hasIpCollision)
        {
            var detail = otherMacs is { Count: > 0 }
                ? $"IP repetido na rede ({i.Network}). Outros MACs vistos com este IP: {string.Join(", ", otherMacs)}."
                : $"IP repetido na rede ({i.Network}). Verifique se outro equipamento assumiu o endereço.";
            ToolTip.SetTip(ipText, detail);
        }
        Put(g, ipText, 1);
        Put(g, Txt(i.MacAddress ?? "-", NexusTheme.Muted), 2);
        Put(g, NameCell(i), 3);
        Put(g, TypeCell(i), 4);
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
        string? rowTip = null;
        if (hasIpCollision)
        {
            rowTip = otherMacs is { Count: > 0 }
                ? $"IP repetido na rede ({i.Network}). Outros MACs vistos com este IP: {string.Join(", ", otherMacs)}."
                : $"IP repetido na rede ({i.Network}). Verifique se outro equipamento assumiu o endereço.";
        }
        if (!string.IsNullOrWhiteSpace(i.Notes))
            rowTip = string.IsNullOrWhiteSpace(rowTip) ? i.Notes : $"{rowTip}\nObservação: {i.Notes}";
        if (!string.IsNullOrWhiteSpace(rowTip))
            ToolTip.SetTip(row, rowTip);
        return row;
    }

    private static Control TypeCell(InventoryItem i)
    {
        var label = Txt(DeviceCategories.Label(i.Category),
            i.Category == DeviceCategories.Unknown ? NexusTheme.Muted : NexusTheme.Text);

        if (i.Category != DeviceCategories.Unknown)
            return label;

        var suggestion = DeviceCategorySuggester.Suggest(i.MacAddress, i.Manufacturer, i.Hostname);
        if (suggestion.Confidence == SuggestionConfidence.None || suggestion.Category == DeviceCategories.Unknown)
            return label;

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(label);
        var hint = Txt($"Sugestão: {DeviceCategories.Label(suggestion.Category)}", NexusTheme.Muted);
        hint.FontSize = 11;
        ToolTip.SetTip(panel, $"{suggestion.Reason} (Confiança: {suggestion.Confidence})");
        panel.Children.Add(hint);
        return panel;
    }

    private static Control StatusPill(DeviceStatus status)
    {
        string text;
        IBrush dot, bg, border;

        switch (status)
        {
            case DeviceStatus.Online:
                text = "Online";
                dot = NexusTheme.Green;
                bg = NexusTheme.CardBg;
                border = NexusTheme.RowBorder;
                break;
            case DeviceStatus.Offline:
                text = "Offline";
                dot = NexusTheme.Red;
                bg = NexusTheme.CardBg;
                border = NexusTheme.RowBorder;
                break;
            default:
                text = "Desconhecido";
                dot = NexusTheme.Muted;
                bg = NexusTheme.CardBg;
                border = NexusTheme.CardBorder;
                break;
        }

        var dotEl = new Ellipse { Width = 7, Height = 7, Fill = dot, VerticalAlignment = VerticalAlignment.Center };
        var lbl = new TextBlock
        {
            Text = text,
            Foreground = dot,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };

        var stack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        stack.Children.Add(dotEl);
        stack.Children.Add(lbl);

        return new Border
        {
            Background = bg,
            BorderBrush = border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(8, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = stack
        };
    }
}








