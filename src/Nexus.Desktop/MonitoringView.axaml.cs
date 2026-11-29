using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Nexus.Core.Monitoring;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

public partial class MonitoringView : UserControl, IRefreshableView
{
    public MonitoringView()
    {
        InitializeComponent();

        ToggleButton.Click += (_, _) =>
        {
            if (MonitorServices.Host.IsRunning) MonitorServices.Host.Stop();
            else MonitorServices.Host.Start();
        };

        NowButton.Click += async (_, _) =>
        {
            NowButton.IsEnabled = false;
            NowButton.Content = "Verificando...";
            try { await MonitorServices.Host.RunNowAsync(); }
            finally { NowButton.IsEnabled = true; NowButton.Content = "Verificar agora"; }
        };

        MonitorServices.Host.CycleCompleted += () => Dispatcher.UIThread.Post(async () => await RefreshAsync());
        MonitorServices.Host.StateChanged += () => Dispatcher.UIThread.Post(UpdateStatus);
    }

    public async Task RefreshAsync()
    {
        UpdateStatus();
        try
        {
            var alerts = await MonitorServices.Service.ListAlertsAsync();
            AlertsList.ItemsSource = alerts.Count == 0
                ? new[] { "Nenhum alerta registrado." }
                : alerts.Select(Format).ToList();
        }
        catch (Exception ex)
        {
            AlertsList.ItemsSource = new[] { "Não foi possível ler os alertas: " + ex.Message };
        }
    }

    private void UpdateStatus()
    {
        var host = MonitorServices.Host;
        ToggleButton.Content = host.IsRunning ? "Pausar" : "Retomar";

        string text = host.IsRunning
            ? $"Monitoramento ativo: verificação a cada {MonitoringHost.Interval.TotalSeconds:0} s. " +
              $"Um equipamento só é dado como fora do ar após {MonitorLogic.DefaultFailureThreshold} falhas seguidas."
            : "Monitoramento pausado.";

        if (host.LastResult is { } r)
            text += $"  Último ciclo: {r.CompletedUtc.ToLocalTime():HH:mm:ss} - {r.Checked} verificados, {r.Online} online, {r.Offline} offline.";
        if (host.LastError is not null)
            text += "  Erro no último ciclo: " + host.LastError;

        StatusText.Text = text;
    }

    private static string Format(AlertItem a)
    {
        string state = a.IsActive ? "ATIVO     " : "RESOLVIDO ";
        string name = a.DeviceName.Length > 28 ? a.DeviceName[..27] + "…" : a.DeviceName;

        string when = a.IsActive
            ? $"desde {a.OpenedUtc.ToLocalTime():dd/MM HH:mm} ({Duration(DateTime.UtcNow - a.OpenedUtc)})"
            : $"{a.OpenedUtc.ToLocalTime():dd/MM HH:mm} até {a.ClosedUtc!.Value.ToLocalTime():HH:mm} ({Duration(a.ClosedUtc.Value - a.OpenedUtc)})";

        return $"{state}{a.IpAddress,-16} {name,-28} {when}";
    }

    private static string Duration(TimeSpan t)
    {
        if (t < TimeSpan.FromMinutes(1)) return "menos de 1 min";
        if (t < TimeSpan.FromHours(1)) return $"{(int)t.TotalMinutes} min";
        if (t < TimeSpan.FromDays(1)) return $"{(int)t.TotalHours}h {t.Minutes}min";
        return $"{(int)t.TotalDays}d {t.Hours}h";
    }
}
