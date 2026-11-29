using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Devices;

namespace Nexus.Infrastructure.Persistence;

public sealed record SaveScanResult(int Added, int Updated, int MarkedOffline);

public sealed record InventoryItem(
    Guid Id,
    string Network,
    string IpAddress,
    string? MacAddress,
    string? Name,
    string? Manufacturer,
    string Category,
    DeviceStatus Status,
    IdentificationConfidence Confidence,
    IntegrationLevel Level,
    DateTime FirstSeenUtc,
    DateTime? LastSeenUtc,
    string? CustomName = null,
    string? Notes = null,
    string? Hostname = null);

/// <summary>Dados que o usuario edita a mao. O scan nunca sobrescreve estes campos.</summary>
public sealed record DeviceMetadata(string? CustomName, string Category, string? Notes);

/// <summary>Guarda e consulta o inventario. Cada operacao usa um contexto novo e curto.</summary>
public sealed class InventoryService
{
    public const string DefaultOrganizationName = "Minha organizacao";
    public const string DefaultSiteName = "Principal";
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    private readonly Func<NexusDbContext> _factory;
    public InventoryService(Func<NexusDbContext> factory) => _factory = factory;

    /// <summary>
    /// Registra o resultado de um scan COMPLETO da faixa informada:
    /// novos equipamentos sao inseridos, conhecidos sao atualizados (casando por MAC, ou por IP se nao houver MAC)
    /// e os que existiam na faixa mas nao foram vistos agora ficam Offline.
    /// Dados editados manualmente (nome, categoria, notas) nunca sao sobrescritos.
    /// </summary>
    public async Task<SaveScanResult> SaveScanAsync(
        string networkCidr, IReadOnlyList<ObservedHost> hosts, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        await using var db = _factory();

        var network = await GetOrCreateNetworkAsync(db, networkCidr, ct).ConfigureAwait(false);
        var existing = await db.Devices.Where(d => d.NetworkId == network.Id).ToListAsync(ct).ConfigureAwait(false);

        var seen = new HashSet<Guid>();
        int added = 0, updated = 0;

        foreach (var h in hosts)
        {
            var dev = Find(existing, h, seen);
            if (dev is null)
            {
                var initialSuggestion = DeviceCategorySuggester.Suggest(h.Mac, h.Vendor, h.Hostname);
                dev = new DeviceEntity
                {
                    NetworkId = network.Id,
                    IpAddress = h.IpAddress,
                    MacAddress = h.Mac,
                    Hostname = h.Hostname,
                    Manufacturer = h.Vendor,
                    Category = initialSuggestion.Category,
                    Confidence = h.Confidence,
                    Status = DeviceStatus.Online,
                    FirstSeenUtc = now,
                    LastSeenUtc = now
                };
                db.Devices.Add(dev);
                existing.Add(dev);
                added++;
            }
            else
            {
                dev.IpAddress = h.IpAddress;
                dev.MacAddress ??= h.Mac;
                if (!string.IsNullOrWhiteSpace(h.Hostname)) dev.Hostname = h.Hostname;
                dev.Status = DeviceStatus.Online;
                dev.LastSeenUtc = now;

                // Nunca piorar o que ja se sabe: so atualiza fabricante/confianca se melhorou ou estava vazio.
                if (h.Vendor is not null && (dev.Manufacturer is null || h.Confidence > dev.Confidence))
                    dev.Manufacturer = h.Vendor;
                if (h.Confidence > dev.Confidence)
                    dev.Confidence = h.Confidence;

                if (string.Equals(dev.Category, DeviceCategories.Unknown, StringComparison.Ordinal))
                {
                    var suggestion = DeviceCategorySuggester.Suggest(dev.MacAddress, dev.Manufacturer, dev.Hostname);
                    if (!string.Equals(suggestion.Category, DeviceCategories.Unknown, StringComparison.Ordinal))
                        dev.Category = suggestion.Category;
                }

                updated++;
            }
            seen.Add(dev.Id);
        }

        int offline = 0;
        foreach (var d in existing)
        {
            if (!seen.Contains(d.Id) && d.Status != DeviceStatus.Offline)
            {
                d.Status = DeviceStatus.Offline;
                offline++;
            }
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return new SaveScanResult(added, updated, offline);
    }

    public async Task<IReadOnlyList<InventoryItem>> ListAsync(CancellationToken ct = default)
    {
        await using var db = _factory();
        var devices = await db.Devices.AsNoTracking().Include(d => d.Network).ToListAsync(ct).ConfigureAwait(false);

        return devices
            .Select(d => new InventoryItem(
                d.Id,
                d.Network.AddressRange,
                d.IpAddress,
                d.MacAddress,
                d.CustomName ?? d.Hostname,
                d.Manufacturer,
                d.Category,
                d.Status,
                d.Confidence,
                d.Level,
                DateTime.SpecifyKind(d.FirstSeenUtc, DateTimeKind.Utc),
                d.LastSeenUtc is null ? null : DateTime.SpecifyKind(d.LastSeenUtc.Value, DateTimeKind.Utc),
                d.CustomName,
                d.Notes,
                d.Hostname))
            .OrderBy(i => i.Network)
            .ThenBy(i => IpSortKey(i.IpAddress))
            .ToList();
    }


    /// <summary>
    /// Salva nome amigavel, tipo e observacoes de um equipamento. Retorna false se o equipamento nao existe.
    /// Texto vazio vira null. Lanca ArgumentException para tipo invalido ou texto longo demais.
    /// </summary>
    public async Task<bool> UpdateMetadataAsync(Guid deviceId, DeviceMetadata metadata, CancellationToken ct = default)
    {
        var name = Clean(metadata.CustomName, MaxNameLength, "Nome");
        var notes = Clean(metadata.Notes, MaxNotesLength, "Observações");
        if (!DeviceCategories.IsValid(metadata.Category))
            throw new ArgumentException($"Tipo inválido: '{metadata.Category}'.", nameof(metadata));

        await using var db = _factory();
        var dev = await db.Devices.FirstOrDefaultAsync(d => d.Id == deviceId, ct).ConfigureAwait(false);
        if (dev is null) return false;

        dev.CustomName = name;
        dev.Category = metadata.Category;
        dev.Notes = notes;
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return true;
    }

    private static string? Clean(string? value, int max, string field)
    {
        var t = value?.Trim();
        if (string.IsNullOrEmpty(t)) return null;
        if (t.Length > max) throw new ArgumentException($"{field} deve ter no máximo {max} caracteres.");
        return t;
    }

    private static DeviceEntity? Find(List<DeviceEntity> existing, ObservedHost h, HashSet<Guid> seen)
    {
        if (h.Mac is not null)
        {
            var byMac = existing.FirstOrDefault(x => x.MacAddress == h.Mac && !seen.Contains(x.Id));
            if (byMac is not null) return byMac;
            // Equipamento antes registrado sem MAC, agora com MAC: casa pelo IP.
            return existing.FirstOrDefault(x => x.MacAddress is null && x.IpAddress == h.IpAddress && !seen.Contains(x.Id));
        }

        // Sem MAC neste scan (ex.: ARP falhou): casa pelo IP.
        return existing.FirstOrDefault(x => x.IpAddress == h.IpAddress && !seen.Contains(x.Id));
    }

    private static async Task<NetworkEntity> GetOrCreateNetworkAsync(NexusDbContext db, string cidr, CancellationToken ct)
    {
        var org = await db.Organizations.OrderBy(o => o.CreatedUtc).FirstOrDefaultAsync(ct).ConfigureAwait(false);
        if (org is null)
        {
            org = new OrganizationEntity { Name = DefaultOrganizationName };
            db.Organizations.Add(org);
        }

        var site = await db.Sites.Where(s => s.OrganizationId == org.Id).FirstOrDefaultAsync(ct).ConfigureAwait(false);
        if (site is null)
        {
            site = new SiteEntity { OrganizationId = org.Id, Organization = org, Name = DefaultSiteName };
            db.Sites.Add(site);
        }

        var network = await db.Networks
            .FirstOrDefaultAsync(n => n.SiteId == site.Id && n.AddressRange == cidr, ct).ConfigureAwait(false);
        if (network is null)
        {
            network = new NetworkEntity { SiteId = site.Id, Site = site, Name = cidr, AddressRange = cidr };
            db.Networks.Add(network);
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return network;
    }

    private static uint IpSortKey(string ip) =>
        IPAddress.TryParse(ip, out var a) && a.AddressFamily == AddressFamily.InterNetwork
            ? BinaryPrimitives.ReadUInt32BigEndian(a.GetAddressBytes())
            : uint.MaxValue;
}



