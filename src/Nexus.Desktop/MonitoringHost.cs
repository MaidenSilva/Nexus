using System;
using System.Threading;
using System.Threading.Tasks;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

/// <summary>Executa o monitoramento em intervalos. Os eventos sao disparados na thread da interface.</summary>
public sealed class MonitoringHost
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly MonitoringService _service;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private CancellationTokenSource? _cts;

    public MonitoringHost(MonitoringService service) => _service = service;

    public bool IsRunning => _cts is not null;
    public MonitorCycleResult? LastResult { get; private set; }
    public string? LastError { get; private set; }

    public event Action? CycleCompleted;
    public event Action? StateChanged;

    public void Start()
    {
        if (_cts is not null) return;
        _cts = new CancellationTokenSource();
        _ = LoopAsync(_cts.Token);
        StateChanged?.Invoke();
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts = null;
        StateChanged?.Invoke();
    }

    /// <summary>Executa um ciclo agora (botao "Verificar agora").</summary>
    public Task RunNowAsync(CancellationToken ct = default) => CycleAsync(ct);

    private async Task CycleAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            LastResult = await _service.RunCycleAsync(ct);
            LastError = null;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            LastError = ex.Message; // o monitoramento continua tentando no proximo ciclo
        }
        finally
        {
            _gate.Release();
        }
        CycleCompleted?.Invoke();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await CycleAsync(ct);
                await Task.Delay(Interval, ct);
            }
        }
        catch (OperationCanceledException) { }
    }
}
