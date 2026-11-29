using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nexus.Core.Monitoring;

public sealed record ProbeOutcome(bool Reachable, long RoundTripMs);

/// <summary>
/// Verifica se equipamentos respondem. Hoje por ping (Discovery.PingProbe); depois por SNMP, HTTP, ONVIF etc.
/// O monitoramento so conhece esta interface, nunca o protocolo.
/// </summary>
public interface IReachabilityProbe
{
    /// <summary>Retorna um resultado para CADA endereco informado (chave = texto original do endereco).</summary>
    Task<IReadOnlyDictionary<string, ProbeOutcome>> ProbeAsync(
        IReadOnlyList<string> ipAddresses, CancellationToken ct = default);
}
