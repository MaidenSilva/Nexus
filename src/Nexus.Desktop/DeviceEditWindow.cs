using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Devices;
using Nexus.Core.Operations;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

/// <summary>Janela de detalhes, metadados, capacidades e historico/registro de intervencoes.</summary>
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
        MinHeight = 84,
        MaxLength = InventoryService.MaxNotesLength
    };

    private readonly StackPanel _capabilitiesList = new() { Spacing = 6 };
    private readonly StackPanel _interventionsList = new() { Spacing = 8 };
    private readonly StackPanel _diagnosticsList = new() { Spacing = 8 };

    private readonly ComboBox _actionType = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _result = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox _details = new()
    {
        Watermark = "Descreva o diagnóstico, ajuste feito, teste ou observação técnica...",
        MaxLength = 1000
    };

    private readonly TextBlock _error = new()
    {
        Foreground = NexusTheme.Red,
        TextWrapping = TextWrapping.Wrap,
        IsVisible = false
    };
    private readonly TextBlock _info = new()
    {
        Foreground = NexusTheme.Green,
        TextWrapping = TextWrapping.Wrap,
        IsVisible = false
    };
    private readonly Button _save = new()
    {
        Content = "Salvar alterações",
        Background = NexusTheme.AccentGradient,
        Foreground = Brushes.White,
        Padding = new Thickness(18, 8),
        CornerRadius = new CornerRadius(10)
    };
    private readonly Button _clearIntervention = new()
    {
        Content = "Limpar",
        Background = Brushes.Transparent,
        BorderBrush = NexusTheme.CardBorder,
        BorderThickness = new Thickness(1),
        Foreground = NexusTheme.Muted,
        Padding = new Thickness(14, 8),
        CornerRadius = new CornerRadius(10)
    };
    private readonly Button _addIntervention = new()
    {
        Content = "Registrar intervenção",
        Background = NexusTheme.AccentGradient,
        Foreground = Brushes.White,
        Padding = new Thickness(16, 8),
        CornerRadius = new CornerRadius(10)
    };

    /// <summary>Abre a janela; retorna true se houve alteracao salva no inventario ou intervencoes.</summary>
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

        Title = $"{GetCategoryBadge(item.Category)} {DeviceCategories.Label(item.Category)} — {item.IpAddress}";
        Width = 640;
        Height = 560;
        MinWidth = 540;
        MinHeight = 460;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        RequestedThemeVariant = ThemeVariant.Dark;
        Background = NexusTheme.CardBg;

        _name.Text = item.CustomName ?? "";
        _category.ItemsSource = DeviceCategories.All.Select(c => c.Label).ToList();
        _category.SelectedIndex = Math.Max(0, DeviceCategories.IndexOf(item.Category));
        _notes.Text = item.Notes ?? "";

        _actionType.ItemsSource = new[]
        {
            "Diagnóstico de rede",
            "Teste de conectividade / porta",
            "Alteração de IP / rede",
            "Reset / credenciais",
            "Atualização / configuração",
            "Substituição de equipamento",
            "Observação de campo"
        };
        _actionType.SelectedIndex = 0;

        _result.ItemsSource = new[]
        {
            "Sucesso",
            "Parcial",
            "Falha",
            "Pendente"
        };
        _result.SelectedIndex = 0;

        var editTabContent = BuildEditTab();
        var capabilitiesTabContent = BuildCapabilitiesTab();
        var interventionsTabContent = BuildInterventionsTab();
        var diagnosticsTabContent = BuildDiagnosticsTab();

        var tabs = new TabControl
        {
            Margin = new Thickness(0, 8, 0, 0),
            Items =
            {
                new TabItem { Header = "Detalhes e Edição", Content = editTabContent },
                new TabItem { Header = "Capacidades", Content = capabilitiesTabContent },
                new TabItem { Header = "Intervenções", Content = interventionsTabContent },
                new TabItem { Header = "Diagnóstico", Content = diagnosticsTabContent }
            }
        };

        var closeBtn = new Button
        {
            Content = "Fechar",
            Foreground = NexusTheme.Text,
            Background = Brushes.Transparent,
            BorderBrush = NexusTheme.CardBorder,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18, 8),
            CornerRadius = new CornerRadius(10)
        };
        closeBtn.Click += (_, _) => Close(false);
        _save.Click += async (_, _) => await OnSaveMetadataAsync();
        _addIntervention.Click += async (_, _) => await OnAddInterventionAsync();
        _clearIntervention.Click += (_, _) => ClearInterventionForm();

        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 8, 0, 0) };
        var statusStack = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        statusStack.Children.Add(_error);
        statusStack.Children.Add(_info);
        footer.Children.Add(statusStack);

        var rightButtons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10
        };
        Grid.SetColumn(rightButtons, 1);
        rightButtons.Children.Add(closeBtn);
        rightButtons.Children.Add(_save);
        footer.Children.Add(rightButtons);

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            Margin = new Thickness(20)
        };

        var header = new StackPanel { Spacing = 4 };
        header.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(item.Name) ? item.IpAddress : $"{item.Name} ({item.IpAddress})",
            FontSize = 20,
            FontWeight = FontWeight.SemiBold,
            Foreground = NexusTheme.Text
        });
        header.Children.Add(new TextBlock
        {
            Text = $"MAC: {item.MacAddress ?? "sem MAC"}  •  Hostname: {item.Hostname ?? "não identificado"}  •  Fabricante: {item.Manufacturer ?? "desconhecido"}  •  Nível: {DeviceTable.LevelLabel(item.Level)}  •  Rede: {item.Network}",
            Foreground = NexusTheme.Muted,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12
        });

        root.Children.Add(header);
        Grid.SetRow(tabs, 1);
        root.Children.Add(tabs);
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        Content = root;
        Opened += async (_, _) => await LoadDeviceDetailsAsync();
    }

    private Control BuildEditTab()
    {
        var panel = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = new StackPanel
            {
                Spacing = 8,
                Margin = new Thickness(4, 12, 4, 8),
                Children =
                {
                    Label("Nome amigável"),
                    _name,
                    Label("Tipo"),
                    _category,
                    BuildSuggestionHint(),
                                        
                }
            }
        };
        return panel;
    }

    private Control BuildCapabilitiesTab()
    {
        return new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = new StackPanel
            {
                Spacing = 8,
                Margin = new Thickness(4, 12, 4, 8),
                Children =
                {
                    new TextBlock
                    {
                        Text = "Capacidades registradas para este equipamento",
                        Foreground = NexusTheme.Muted,
                        FontSize = 13
                    },
                    _capabilitiesList
                }
            }
        };
    }

    private Control BuildInterventionsTab()
    {
        var formGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,150,Auto,Auto"),
            ColumnSpacing = 8,
            RowSpacing = 8,
            RowDefinitions = new RowDefinitions("Auto,Auto")
        };

        var actionStack = new StackPanel { Spacing = 4 };
        actionStack.Children.Add(Label("Tipo de intervenção"));
        actionStack.Children.Add(_actionType);

        var resultStack = new StackPanel { Spacing = 4 };
        resultStack.Children.Add(Label("Resultado"));
        resultStack.Children.Add(_result);

        Grid.SetColumn(resultStack, 1);
        Grid.SetColumn(_clearIntervention, 2);
        _clearIntervention.VerticalAlignment = VerticalAlignment.Bottom;
        Grid.SetColumn(_addIntervention, 3);
        _addIntervention.VerticalAlignment = VerticalAlignment.Bottom;

        formGrid.Children.Add(actionStack);
        formGrid.Children.Add(resultStack);
        formGrid.Children.Add(_clearIntervention);
        formGrid.Children.Add(_addIntervention);

        var detailsStack = new StackPanel { Spacing = 4 };
        detailsStack.Children.Add(Label("Detalhes / observação da ação"));
        detailsStack.Children.Add(_details);
        Grid.SetRow(detailsStack, 1);
        Grid.SetColumnSpan(detailsStack, 4);
        formGrid.Children.Add(detailsStack);

        var formCard = new Border
        {
            Background = NexusTheme.TableHeaderBg,
            BorderBrush = NexusTheme.CardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12),
            Margin = new Thickness(4, 12, 4, 8),
            Child = formGrid
        };

        var historyScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = _interventionsList,
            Margin = new Thickness(4, 4, 4, 8)
        };

        var container = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        container.Children.Add(formCard);
        Grid.SetRow(historyScroll, 1);
        container.Children.Add(historyScroll);
        return container;
    }

    private async Task LoadDeviceDetailsAsync()
    {
        try
        {
            await using var db = NexusDatabase.CreateContext();

            List<DeviceCapability> caps = await db.DeviceCapabilities
                .AsNoTracking()
                .Where(c => c.DeviceId == _item.Id)
                .OrderBy(c => c.Name)
                .ToListAsync();

            List<Intervention> interventions = await db.Interventions
                .AsNoTracking()
                .Where(i => i.DeviceId == _item.Id)
                .OrderByDescending(i => i.Timestamp)
                .ToListAsync();

            var dbDevice = await db.Devices
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == _item.Id);

            Device deviceEntity = dbDevice is not null
                ? new Device
                {
                    Id = dbDevice.Id,
                    IpAddress = dbDevice.IpAddress,
                    MacAddress = dbDevice.MacAddress,
                    Hostname = dbDevice.Hostname,
                    Manufacturer = dbDevice.Manufacturer,
                    Model = dbDevice.Model,
                    Firmware = dbDevice.Firmware,
                    Category = dbDevice.Category,
                    Notes = dbDevice.Notes,
                    Status = dbDevice.Status,
                    Confidence = dbDevice.Confidence,
                    Level = dbDevice.Level,
                }
                : new Device
                {
                    Id = _item.Id,
                    IpAddress = _item.IpAddress,
                    Category = _item.Category,
                    Status = _item.Status,
                    Level = _item.Level
                };

            IReadOnlyList<DiagnosticFinding> findings = DeviceDiagnosticsService.Analyze(deviceEntity, caps, interventions);

            RenderCapabilities(caps);
            RenderInterventions(interventions);
            RenderDiagnostics(findings);
        }
        catch (Exception ex)
        {
            ShowError("Falha ao carregar detalhes do banco: " + ex.Message);
        }
    }

    private Control BuildDiagnosticsTab()
    {
        return new ScrollViewer
        {
            Padding = new Thickness(0, 10, 4, 0),
            Content = _diagnosticsList
        };
    }

    private void RenderDiagnostics(IReadOnlyList<DiagnosticFinding> findings)
    {
        _diagnosticsList.Children.Clear();

        foreach (DiagnosticFinding finding in findings)
        {
            (string label, Avalonia.Media.IBrush accentBrush) = finding.Severity switch
            {
                DiagnosticSeverity.Critical => ("Crítico", Avalonia.Media.Brushes.IndianRed),
                DiagnosticSeverity.Warning => ("Atenção", Avalonia.Media.Brushes.Goldenrod),
                _ => ("Info", Avalonia.Media.Brushes.SteelBlue)
            };

            var headerRow = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 8
            };

            headerRow.Children.Add(new Border
            {
                Background = accentBrush,
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2),
                Child = new TextBlock
                {
                    Text = label,
                    Foreground = Avalonia.Media.Brushes.White,
                    FontWeight = FontWeight.Bold,
                    FontSize = 11
                }
            });

            headerRow.Children.Add(new TextBlock
            {
                Text = finding.Title,
                Foreground = NexusTheme.Text,
                FontWeight = FontWeight.SemiBold,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            });

            var cardStack = new StackPanel { Spacing = 4 };
            cardStack.Children.Add(headerRow);

            cardStack.Children.Add(new TextBlock
            {
                Text = "Evidência: " + finding.Evidence,
                Foreground = NexusTheme.Muted,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            });

            cardStack.Children.Add(new TextBlock
            {
                Text = "Ação recomendada: " + finding.RecommendedAction,
                Foreground = NexusTheme.Text,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            });

            _diagnosticsList.Children.Add(new Border
            {
                Background = NexusTheme.TableHeaderBg,
                BorderBrush = accentBrush,
                BorderThickness = new Thickness(4, 1, 1, 1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10),
                Child = cardStack
            });
        }
    }
    private void RenderCapabilities(IReadOnlyList<DeviceCapability> caps)
    {
        _capabilitiesList.Children.Clear();
        if (caps.Count == 0)
        {
            _capabilitiesList.Children.Add(new TextBlock
            {
                Text = "Nenhuma capacidade registrada para este equipamento ainda.",
                Foreground = NexusTheme.Muted,
                Margin = new Thickness(0, 8, 0, 0)
            });
            return;
        }

        foreach (var cap in caps)
        {
            string statusText = cap.IsTested
                ? (cap.IsAvailable ? "Confirmada e disponível" : "Testada / indisponível")
                : (cap.IsAvailable ? "Disponível (não testada)" : "Não confirmada");

            var card = new Border
            {
                Background = NexusTheme.TableHeaderBg,
                BorderBrush = NexusTheme.RowBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8),
                Child = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                    Children =
                    {
                        new TextBlock { Text = cap.Name, Foreground = NexusTheme.Text, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
                        new TextBlock { Text = statusText, Foreground = NexusTheme.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, [Grid.ColumnProperty] = 1 }
                    }
                }
            };
            _capabilitiesList.Children.Add(card);
        }
    }

    private void RenderInterventions(IReadOnlyList<Intervention> items)
    {
        _interventionsList.Children.Clear();
        if (items.Count == 0)
        {
            _interventionsList.Children.Add(new TextBlock
            {
                Text = "Nenhuma intervenção registrada para este equipamento até o momento.",
                Foreground = NexusTheme.Muted,
                Margin = new Thickness(0, 8, 0, 0)
            });
            return;
        }

        foreach (var item in items)
        {
            var stack = new StackPanel { Spacing = 4 };
            var topLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            topLine.Children.Add(new TextBlock
            {
                Text = item.Timestamp.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                Foreground = NexusTheme.Muted,
                FontSize = 12
            });
            topLine.Children.Add(new TextBlock
            {
                Text = item.ActionType,
                Foreground = NexusTheme.Text,
                FontWeight = FontWeight.SemiBold
            });
            topLine.Children.Add(new TextBlock
            {
                Text = $"[{item.Result}]",
                Foreground = string.Equals(item.Result, "Sucesso", StringComparison.OrdinalIgnoreCase)
                    ? NexusTheme.Green
                    : NexusTheme.Muted,
                FontWeight = FontWeight.SemiBold,
                FontSize = 12
            });

            var deleteBtn = new Button
            {
                Content = "Excluir",
                Background = Brushes.Transparent,
                BorderBrush = NexusTheme.CardBorder,
                BorderThickness = new Thickness(1),
                Foreground = NexusTheme.Muted,
                Padding = new Thickness(10, 3),
                CornerRadius = new CornerRadius(6),
                FontSize = 12
            };
            Guid interventionId = item.Id;
            deleteBtn.Click += async (_, _) => await DeleteInterventionAsync(interventionId);

            var headerGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                ColumnSpacing = 8
            };
            topLine.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
            Grid.SetColumn(deleteBtn, 1);
            headerGrid.Children.Add(topLine);
            headerGrid.Children.Add(deleteBtn);

            stack.Children.Add(headerGrid);
            if (!string.IsNullOrWhiteSpace(item.Details))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = item.Details,
                    Foreground = NexusTheme.Text,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 13
                });
            }

            _interventionsList.Children.Add(new Border
            {
                Background = NexusTheme.TableHeaderBg,
                BorderBrush = NexusTheme.RowBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10),
                Child = stack
            });
        }
    }

    private async Task OnSaveMetadataAsync()
    {
        _save.IsEnabled = false;
        ClearMessages();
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
        finally
        {
            _save.IsEnabled = true;
        }
    }

    private void ClearInterventionForm()
    {
        ClearMessages();
        _details.Text = string.Empty;
        if (_actionType.ItemCount > 0) _actionType.SelectedIndex = 0;
        if (_result.ItemCount > 0) _result.SelectedIndex = 0;
        _details.Focus();
    }
    private async Task DeleteInterventionAsync(Guid interventionId)
    {
        ClearMessages();
        try
        {
            await using var db = NexusDatabase.CreateContext();
            Intervention? entity = await db.Interventions.FirstOrDefaultAsync(i => i.Id == interventionId);
            if (entity is null)
            {
                ShowInfo("Intervenção já não existe no histórico.");
                await LoadDeviceDetailsAsync();
                return;
            }

            db.Interventions.Remove(entity);
            await db.SaveChangesAsync();
            ShowInfo("Intervenção removida do histórico.");
            await LoadDeviceDetailsAsync();
        }
        catch (Exception ex)
        {
            ShowError("Não foi possível excluir a intervenção: " + ex.Message);
        }
    }
    private async Task OnAddInterventionAsync()
    {
        _addIntervention.IsEnabled = false;
        ClearMessages();
        try
        {
            string actionType = _actionType.SelectedItem as string ?? "Observação de campo";
            string result = _result.SelectedItem as string ?? "Sucesso";
            string? details = string.IsNullOrWhiteSpace(_details.Text) ? null : _details.Text.Trim();

            await using var db = NexusDatabase.CreateContext();
            bool exists = await db.Devices.AnyAsync(d => d.Id == _item.Id);
            if (!exists)
            {
                ShowError("Este equipamento não existe mais no banco.");
                return;
            }

            var intervention = new Intervention
            {
                Id = Guid.NewGuid(),
                DeviceId = _item.Id,
                ActionType = actionType,
                Result = result,
                Details = details,
                Timestamp = DateTime.UtcNow
            };

            db.Interventions.Add(intervention);
            await db.SaveChangesAsync();

            _details.Text = "";
            ShowInfo("Intervenção salva no histórico do equipamento.");
            await LoadDeviceDetailsAsync();
        }
        catch (Exception ex)
        {
            ShowError("Não foi possível registrar a intervenção: " + ex.Message);
        }
        finally
        {
            _addIntervention.IsEnabled = true;
        }
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        Foreground = NexusTheme.Muted,
        FontSize = 13,
        Margin = new Thickness(0, 4, 0, 0)
    };

    private void ClearMessages()
    {
        _error.IsVisible = false;
        _info.IsVisible = false;
    }

    private void ShowError(string message)
    {
        _info.IsVisible = false;
        _error.Text = message;
        _error.IsVisible = true;
    }

    private void ShowInfo(string message)
    {
        _error.IsVisible = false;
        _info.Text = message;
        _info.IsVisible = true;
    }

        private TextBlock BuildSuggestionHint()
    {
        var suggestion = DeviceCategorySuggester.Suggest(_item.MacAddress, _item.Manufacturer);
        string confidenceLabel = suggestion.Confidence switch
        {
            SuggestionConfidence.Medium => "Média",
            SuggestionConfidence.Low => "Baixa",
            _ => "Sem indicação"
        };

        string text = suggestion.Confidence == SuggestionConfidence.None
            ? $"Sugestão automática: {suggestion.Reason}"
            : $"Sugestão automática: {DeviceCategories.Label(suggestion.Category)} (Confiança: {confidenceLabel}) — {suggestion.Reason}";

        return new TextBlock
        {
            Text = text,
            Foreground = NexusTheme.Muted,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        };
    }

    private static string GetCategoryBadge(string? categoryKey) => categoryKey switch
    {
        "Mobile" => "[CEL]",
        "Switch" => "[SW]",
        "Router" => "[RTR]",
        "AccessPoint" => "[AP]",
        "Camera" => "[CAM]",
        "Recorder" => "[NVR]",
        "Hvac" => "[HVAC]",
        "Computer" => "[PC]",
        "Server" => "[SRV]",
        "Printer" => "[IMP]",
        "Ups" => "[UPS]",
        "Intercom" => "[PORT]",
        "AccessControl" => "[ACESS]",
        "Alarm" => "[ALARM]",
        _ => "[EQP]"
    };

    private static bool IsLocallyAdministeredMac(string? mac)
    {
        if (string.IsNullOrWhiteSpace(mac)) return false;
        string clean = new string(mac.Where(Uri.IsHexDigit).ToArray());
        if (clean.Length < 2) return false;
        char second = char.ToUpperInvariant(clean[1]);
        return second is '2' or '6' or 'A' or 'E';
    }

    private void ToggleIgnoredTag()
    {
        string current = _notes.Text ?? "";
        if (current.Contains("[IGNORADO]", StringComparison.OrdinalIgnoreCase))
        {
            _notes.Text = current.Replace("[IGNORADO]", "", StringComparison.OrdinalIgnoreCase).Trim();
        }
        else
        {
            string hint = IsLocallyAdministeredMac(_item.MacAddress) && _category.SelectedIndex == 0
                ? " (indício de MAC privado/dispositivo móvel)"
                : "";
            string prefix = $"[IGNORADO]{hint} ";
            _notes.Text = string.IsNullOrWhiteSpace(current) ? prefix.Trim() : prefix + current;
        }
    }
}



