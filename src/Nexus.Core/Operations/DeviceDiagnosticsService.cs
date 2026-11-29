using System;
using System.Collections.Generic;
using System.Linq;
using Nexus.Core.Devices;

namespace Nexus.Core.Operations;

public enum DiagnosticSeverity
{
    Info = 0,
    Warning = 1,
    Critical = 2
}

public sealed record DiagnosticFinding(
    string Code,
    string Title,
    string Evidence,
    string RecommendedAction,
    DiagnosticSeverity Severity
);

public static class DeviceDiagnosticsService
{
    public static IReadOnlyList<DiagnosticFinding> Analyze(
        Device device,
        IEnumerable<DeviceCapability>? capabilities = null,
        IEnumerable<Intervention>? interventions = null,
        DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(device);

        DateTimeOffset referenceNow = now ?? DateTimeOffset.UtcNow;
        var caps = capabilities?.ToList() ?? [];
        var history = (interventions ?? [])
            .OrderByDescending(i => i.Timestamp)
            .ToList();

        var findings = new List<DiagnosticFinding>();

        bool isIgnored = !string.IsNullOrWhiteSpace(device.Notes) &&
            (device.Notes.Contains("[IGNORADO]", StringComparison.OrdinalIgnoreCase) ||
             device.Notes.Contains("[FORA DO ESCOPO]", StringComparison.OrdinalIgnoreCase));

        if (isIgnored)
        {
            findings.Add(new DiagnosticFinding(
                Code: "IGNORED_DEVICE",
                Title: "Equipamento marcado como ignorado / fora do escopo",
                Evidence: $"Ativo ({device.IpAddress}) marcado para não gerar pendência ativa no monitoramento.",
                RecommendedAction: "Manter sem ação disruptiva; reativar ou revisar apenas se o cliente solicitar o monitoramento deste ponto.",
                Severity: DiagnosticSeverity.Info
            ));
            return findings;
        }

        string statusPt = FormatStatus(device.Status);
        string levelPt = FormatLevel(device.Level);
        string confidencePt = FormatConfidence(device.Confidence);

        // 1. Equipamento Offline com atividade recente ou persistente
        if (device.Status == DeviceStatus.Offline)
        {
            TimeSpan? sinceLastSeen = device.LastSeen.HasValue
                ? referenceNow - device.LastSeen.Value
                : null;

            bool recentDrop = sinceLastSeen.HasValue && sinceLastSeen.Value <= TimeSpan.FromHours(24);
            string seenText = device.LastSeen.HasValue
                ? $"Último contato há {FormatElapsed(sinceLastSeen!.Value)}."
                : "Sem registro de último contato.";

            findings.Add(new DiagnosticFinding(
                Code: recentDrop ? "OFFLINE_RECENT" : "OFFLINE_PERSISTENT",
                Title: recentDrop
                    ? "Queda recente de conectividade"
                    : "Equipamento offline no inventário",
                Evidence: $"{seenText} Status atual: {statusPt} ({device.IpAddress}).",
                RecommendedAction: recentDrop
                    ? "Verificar alimentação/PoE, enlace de rede e se houve alteração ou intervenção recente no ponto."
                    : "Confirmar se o equipamento foi desligado, removido ou trocou de endereço na rede.",
                Severity: recentDrop ? DiagnosticSeverity.Critical : DiagnosticSeverity.Warning
            ));
        }

        // 2. Equipamento Online ainda em nível Descoberto ou com identificação não confirmada
        if (device.Status == DeviceStatus.Online && device.Level == IntegrationLevel.Discovered)
        {
            bool weakIdentification =
                device.Confidence == IdentificationConfidence.DetectedOnly ||
                device.Confidence == IdentificationConfidence.ManufacturerLikely;

            findings.Add(new DiagnosticFinding(
                Code: weakIdentification ? "UNRECOGNIZED_DEVICE" : "ONLINE_UNINTEGRATED",
                Title: weakIdentification
                    ? "Ativo na rede sem validação de identidade"
                    : "Ativo online sem integração ativa",
                Evidence: $"Responde na rede ({device.IpAddress}), Nível: {levelPt}, Confiança: {confidencePt}.",
                RecommendedAction: weakIdentification
                    ? "Confirmar MAC/fabricante/porta com o cliente; se não pertencer ao escopo, registrar observação ou ignorar em futuras revisões."
                    : "Validar identificação, classificar categoria/nível e testar capacidades disponíveis.",
                Severity: weakIdentification ? DiagnosticSeverity.Warning : DiagnosticSeverity.Info
            ));
        }

        // 3. Capacidades disponíveis ainda não testadas
        var untestedAvailable = caps
            .Where(c => c.IsAvailable && !c.IsTested)
            .Select(c => c.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (untestedAvailable.Count > 0)
        {
            findings.Add(new DiagnosticFinding(
                Code: "CAPABILITIES_UNTESTED",
                Title: "Capacidades disponíveis pendentes de validação",
                Evidence: $"{untestedAvailable.Count} capacidade(s) marcada(s) como disponível(is) e não testada(s): {string.Join(", ", untestedAvailable)}.",
                RecommendedAction: "Executar teste prático das capacidades antes de depender delas em rotina ou automação.",
                Severity: DiagnosticSeverity.Info
            ));
        }

        // 4. Recorrência ou falhas no histórico de intervenções
        var recentHistory = history
            .Where(i => (referenceNow - new DateTimeOffset(i.Timestamp.ToUniversalTime())).TotalDays <= 30)
            .ToList();

        int failureCount = recentHistory.Count(i =>
            !string.IsNullOrWhiteSpace(i.Result) &&
            (i.Result.Contains("falha", StringComparison.OrdinalIgnoreCase) ||
             i.Result.Contains("erro", StringComparison.OrdinalIgnoreCase) ||
             i.Result.Contains("parcial", StringComparison.OrdinalIgnoreCase)));

        if (failureCount >= 2)
        {
            findings.Add(new DiagnosticFinding(
                Code: "RECURRING_FAILURES",
                Title: "Múltiplas intervenções sem resolução plena nos últimos 30 dias",
                Evidence: $"{failureCount} registro(s) com falha ou resultado parcial entre {recentHistory.Count} intervenção(ões) recentes.",
                RecommendedAction: "Correlacionar sintomas com cabeamento/energia/firmware e avaliar troca ou receita de campo.",
                Severity: DiagnosticSeverity.Critical
            ));
        }
        else if (failureCount == 1)
        {
            Intervention lastFailure = recentHistory.First(i =>
                !string.IsNullOrWhiteSpace(i.Result) &&
                (i.Result.Contains("falha", StringComparison.OrdinalIgnoreCase) ||
                 i.Result.Contains("erro", StringComparison.OrdinalIgnoreCase) ||
                 i.Result.Contains("parcial", StringComparison.OrdinalIgnoreCase)));

            findings.Add(new DiagnosticFinding(
                Code: "LAST_INTERVENTION_ISSUE",
                Title: "Última ocorrência com ressalva ou falha",
                Evidence: $"Ação '{lastFailure.ActionType}' teve resultado '{lastFailure.Result}'.",
                RecommendedAction: "Conferir se a causa raiz foi corrigida ou se o problema persiste no ponto.",
                Severity: DiagnosticSeverity.Warning
            ));
        }

        // 5. Mesma ação repetida múltiplas vezes
        var repeatedAction = recentHistory
            .GroupBy(i => i.ActionType.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => !string.IsNullOrWhiteSpace(g.Key) && g.Count() >= 2)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        if (repeatedAction is not null)
        {
            findings.Add(new DiagnosticFinding(
                Code: "REPEATED_ACTION",
                Title: "Ação de manutenção repetida no histórico",
                Evidence: $"'{repeatedAction.Key}' foi registrada {repeatedAction.Count()} vezes nos últimos 30 dias.",
                RecommendedAction: "Investigar causa estrutural em vez de repetir a mesma intervenção isolada.",
                Severity: DiagnosticSeverity.Warning
            ));
        }

        if (findings.Count == 0)
        {
            findings.Add(new DiagnosticFinding(
                Code: "NO_ANOMALY_DETECTED",
                Title: "Sem anomalias evidentes nos dados atuais",
                Evidence: $"Status: {statusPt}, Nível: {levelPt}, histórico sem falhas críticas recentes.",
                RecommendedAction: "Manter monitoramento e registrar novas evidências caso surjam sintomas em campo.",
                Severity: DiagnosticSeverity.Info
            ));
        }

        return findings;
    }

    private static string FormatStatus(DeviceStatus status) => status switch
    {
        DeviceStatus.Online => "Online",
        DeviceStatus.Offline => "Offline",
        _ => "Desconhecido"
    };

    private static string FormatLevel(IntegrationLevel level) => level switch
    {
        IntegrationLevel.Discovered => "Descoberto",
        IntegrationLevel.Integrated => "Integrado",
        IntegrationLevel.Controllable => "Controlável",
        _ => level.ToString()
    };

    private static string FormatConfidence(IdentificationConfidence confidence) => confidence switch
    {
        IdentificationConfidence.DetectedOnly => "Apenas detectado",
        IdentificationConfidence.ManufacturerLikely => "Fabricante provável",
        IdentificationConfidence.ModelLikely => "Modelo provável",
        IdentificationConfidence.ModelConfirmed => "Modelo confirmado",
        _ => confidence.ToString()
    };

    private static string FormatElapsed(TimeSpan elapsed)
    {
        if (elapsed.TotalMinutes < 60)
            return $"{Math.Max(1, (int)elapsed.TotalMinutes)} min";
        if (elapsed.TotalHours < 48)
            return $"{(int)elapsed.TotalHours} h";
        return $"{(int)elapsed.TotalDays} d";
    }
}