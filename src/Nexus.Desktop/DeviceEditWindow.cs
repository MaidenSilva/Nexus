using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

/// <summary>Janela para editar nome amigavel, tipo e observacoes de um equipamento.</summary>
public sealed class DeviceEditWindow : Window
{
    private readonly InventoryItem _item;
    private readonly InventoryService _service;

    private readonly TextBox _name = new() { MaxLength = InventoryService.MaxNameLength };
    private readonly ComboBox _category = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox _notes = new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = 96,
        MaxLength = InventoryService.MaxNotesLength
    };
    private readonly TextBlock _error = new()
    {
        Foreground = NexusTheme.Red,
        TextWrapping = TextWrapping.Wrap,
        IsVisible = false
    };
    private readonly Button _save = new()
    {
        Content = "Salvar",
        Background = NexusTheme.AccentGradient,
        Foreground = Brushes.White,
        Padding = new Thickness(20, 8),
        CornerRadius = new CornerRadius(10)
    };

    /// <summary>Abre a janela; retorna true se o usuario salvou.</summary>
    public static async Task<bool> ShowAsync(Control anchor, InventoryItem item)
    {
        if (TopLevel.GetTopLevel(anchor) is not Window owner) return false;
        var dialog = new DeviceEditWindow(item, AppServices.Inventory);
        return await dialog.ShowDialog<bool>(owner);
    }

    public DeviceEditWindow(InventoryItem item, InventoryService service)
    {
        _item = item;
        _service = service;

        Title = "Editar equipamento";
        Width = 540;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        RequestedThemeVariant = ThemeVariant.Dark;
        Background = NexusTheme.CardBg;

        _name.Text = item.CustomName ?? "";
        _category.ItemsSource = DeviceCategories.All.Select(c => c.Label).ToList();
        _category.SelectedIndex = DeviceCategories.IndexOf(item.Category);
        _notes.Text = item.Notes ?? "";

        var cancel = new Button
        {
            Content = "Cancelar",
            Foreground = NexusTheme.Text,
            Background = Brushes.Transparent,
            BorderBrush = NexusTheme.CardBorder,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18, 8),
            CornerRadius = new CornerRadius(10)
        };
        cancel.Click += (_, _) => Close(false);
        _save.Click += (_, _) => OnSave();

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
            Margin = new Thickness(0, 8, 0, 0)
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(_save);

        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock
        {
            Text = "Editar equipamento", FontSize = 20, FontWeight = FontWeight.SemiBold, Foreground = NexusTheme.Text
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"{item.IpAddress}   |   {item.MacAddress ?? "sem MAC"}   |   {item.Manufacturer ?? "fabricante desconhecido"}",
            Foreground = NexusTheme.Muted,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 6)
        });
        panel.Children.Add(Label("Nome amigável"));
        panel.Children.Add(_name);
        panel.Children.Add(Label("Tipo"));
        panel.Children.Add(_category);
        panel.Children.Add(Label("Observações"));
        panel.Children.Add(_notes);
        panel.Children.Add(_error);
        panel.Children.Add(buttons);
        Content = panel;
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text, Foreground = NexusTheme.Muted, FontSize = 13, Margin = new Thickness(0, 6, 0, 0)
    };

    private async void OnSave()
    {
        _save.IsEnabled = false;
        _error.IsVisible = false;
        try
        {
            string category = DeviceCategories.All[Math.Max(0, _category.SelectedIndex)].Key;
            bool saved = await _service.UpdateMetadataAsync(_item.Id, new DeviceMetadata(_name.Text, category, _notes.Text));
            if (saved)
            {
                Close(true);
                return;
            }
            ShowError("Este equipamento não existe mais no inventário.");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        _save.IsEnabled = true;
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = true;
    }
}
