using System;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Desktop;

/// <summary>Servicos compartilhados do aplicativo (por enquanto, so o inventario/banco).</summary>
public static class AppServices
{
    private static bool _initialized;

    public static InventoryService Inventory { get; } = new(() => NexusDatabase.CreateContext());

    /// <summary>Preenchido se o banco local nao pode ser criado/aberto.</summary>
    public static string? InitError { get; private set; }

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        try { NexusDatabase.EnsureCreated(); }
        catch (Exception ex) { InitError = ex.Message; }
    }
}
