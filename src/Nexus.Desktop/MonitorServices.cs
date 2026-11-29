using Nexus.Discovery.Network;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

/// <summary>Servico e agendador do monitoramento. Classe separada para nao depender de mudancas no AppServices.</summary>
public static class MonitorServices
{
    public static MonitoringService Service { get; } =
        new(() => NexusDatabase.CreateContext(), new PingProbe());

    public static MonitoringHost Host { get; } = new(Service);

    /// <summary>
    /// Chamar uma vez na thread da interface, DEPOIS de AppServices.Initialize().
    /// So inicia se o banco foi criado/atualizado com sucesso.
    /// </summary>
    public static void Start()
    {
        if (AppServices.InitError is null) Host.Start();
    }
}
