using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexus.Core.Devices;

public sealed record DeviceCategory(string Key, string Label);

/// <summary>Tipos de equipamento. A chave e gravada no banco (estavel); o rotulo e o que aparece na tela.</summary>
public static class DeviceCategories
{
    public const string Unknown = "Unknown";

    public static readonly IReadOnlyList<DeviceCategory> All = new List<DeviceCategory>
    {
        new(Unknown, "Desconhecido"),
        new("Router", "Roteador"),
        new("Switch", "Switch"),
        new("AccessPoint", "Access Point"),
        new("Radio", "Rádio"),
        new("Camera", "Câmera"),
        new("Recorder", "Gravador (NVR/DVR)"),
        new("Intercom", "Videoporteiro"),
        new("AccessControl", "Controle de acesso"),
        new("Alarm", "Central de alarme"),
        new("Computer", "Computador"),
        new("Server", "Servidor"),
        new("Printer", "Impressora"),
        new("Ups", "Nobreak"),
        new("Mobile", "Celular/Tablet"),
        new("Hvac", "Ar-condicionado / Climatização"),
        new("Other", "Outro")
    }.AsReadOnly();

    public static bool IsValid(string? key) => key is not null && All.Any(c => c.Key == key);

    /// <summary>Rotulo em portugues; para chave desconhecida devolve a propria chave (nunca esconde dado).</summary>
    public static string Label(string? key) =>
        All.FirstOrDefault(c => c.Key == key)?.Label ?? key ?? "Desconhecido";

    public static int IndexOf(string? key)
    {
        for (int i = 0; i < All.Count; i++) if (All[i].Key == key) return i;
        return 0; // Unknown
    }
}
