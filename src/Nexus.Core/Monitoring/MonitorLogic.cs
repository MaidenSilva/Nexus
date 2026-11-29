using System;
using Nexus.Core.Devices;

namespace Nexus.Core.Monitoring;

public enum StatusTransition { None, WentOnline, WentOffline }

public readonly record struct EvaluationResult(DeviceStatus NewStatus, int ConsecutiveFailures, StatusTransition Transition);

/// <summary>
/// Regra pura de transicao de estado. Um equipamento so e dado como Offline apos N falhas SEGUIDAS
/// (evita alarme falso por uma perda de pacote); volta a Online na primeira resposta.
/// </summary>
public static class MonitorLogic
{
    public const int DefaultFailureThreshold = 3;

    public static EvaluationResult Evaluate(
        DeviceStatus current, int consecutiveFailures, bool reachable, int failureThreshold = DefaultFailureThreshold)
    {
        if (reachable)
        {
            return new EvaluationResult(
                DeviceStatus.Online, 0,
                current == DeviceStatus.Online ? StatusTransition.None : StatusTransition.WentOnline);
        }

        int threshold = Math.Max(1, failureThreshold);
        int failures = Math.Min(Math.Max(0, consecutiveFailures) + 1, 10_000);

        if (current == DeviceStatus.Offline)
            return new EvaluationResult(DeviceStatus.Offline, failures, StatusTransition.None);

        if (failures >= threshold)
            return new EvaluationResult(DeviceStatus.Offline, failures, StatusTransition.WentOffline);

        return new EvaluationResult(current, failures, StatusTransition.None); // ainda dentro da tolerancia
    }
}
