using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Nexus.Core.Devices;

public enum SuggestionConfidence
{
    None = 0,
    Low = 1,
    Medium = 2
}

public sealed record CategorySuggestion(
    string Category,
    SuggestionConfidence Confidence,
    string Reason);

public static class DeviceCategorySuggester
{
    public static CategorySuggestion Suggest(string? macAddress, string? vendor, string? hostname = null)
    {
        var host = hostname?.Trim() ?? string.Empty;
        var vnd = vendor?.Trim() ?? string.Empty;
        var combined = $"{vnd} {host}".Trim();

        if (!string.IsNullOrWhiteSpace(combined))
        {
            if (ContainsAny(combined, "NVR", "DVR", "XVR"))
                return new("Recorder", SuggestionConfidence.Medium, $"Identificado por termo de gravador em '{combined}'.");

            if (ContainsAny(combined, "Hikvision", "Dahua", "Axis", "IPC", "Camera", "Câmera", "CAM-", "CAM_"))
                return new("Camera", SuggestionConfidence.Medium, $"Indício de câmera/segurança em '{combined}'.");

            if (ContainsAny(combined, "Ubiquiti", "UniFi", "Aruba", "Cambium", "Ruckus") || HasPrefixToken(host, "AP"))
                return new("AccessPoint", SuggestionConfidence.Medium, $"Indício de Access Point em '{combined}'.");

            if (HasPrefixToken(host, "SW") || ContainsAny(vnd, "Switch"))
                return new("Switch", SuggestionConfidence.Medium, $"Indício de switch de rede em '{combined}'.");

            if (ContainsAny(combined, "MikroTik", "RouterBoard", "TP-LINK", "TP-Link", "Mercusys", "Intelbras", "Huawei") || HasPrefixToken(host, "RTR"))
                return new("Router", SuggestionConfidence.Medium, $"Indício de roteador/rede em '{combined}'.");

            if (ContainsAny(host, "IPHONE", "IPAD", "ANDROID", "GALAXY", "PIXEL", "MOTO") || ContainsAny(vnd, "Apple"))
                return new("Mobile", SuggestionConfidence.Medium, $"Indício de dispositivo móvel em '{combined}'.");

            if (ContainsAny(host, "DESKTOP-", "LAPTOP-", "NOTEBOOK-", "WIN-", "PC-", "WORKSTATION") ||
                ContainsAny(vnd, "ASUSTeK", "ASUS", "Dell", "Hewlett-Packard", "HP Inc", "Lenovo", "Acer", "MSI"))
                return new("Computer", SuggestionConfidence.Medium, $"Indício de computador/estação em '{combined}'.");
        }

        if (IsLocallyAdministeredMac(macAddress))
        {
            return new(
                "Mobile",
                SuggestionConfidence.Low,
                "MAC localmente administrado (privado/aleatório), comum em celular/tablet.");
        }

        return new(DeviceCategories.Unknown, SuggestionConfidence.None, "Sem indício suficiente para sugerir tipo com segurança.");
    }

    public static bool IsLocallyAdministeredMac(string? macAddress)
    {
        if (string.IsNullOrWhiteSpace(macAddress)) return false;

        var hex = new char[12];
        int count = 0;
        foreach (var ch in macAddress)
        {
            if (Uri.IsHexDigit(ch))
            {
                if (count < 12) hex[count] = ch;
                count++;
            }
        }

        if (count != 12) return false;

        var secondNibble = Uri.FromHex(hex[1]);
        return (secondNibble & 0x2) != 0;
    }

    private static bool ContainsAny(string source, params string[] terms) =>
        !string.IsNullOrWhiteSpace(source) &&
        terms.Any(t => source.Contains(t, StringComparison.OrdinalIgnoreCase));

    private static bool HasPrefixToken(string hostname, string token)
    {
        if (string.IsNullOrWhiteSpace(hostname)) return false;
        return Regex.IsMatch(hostname, $@"(^|[^A-Za-z0-9]){Regex.Escape(token)}[-_]?[0-9A-Za-z]*", RegexOptions.IgnoreCase);
    }
}
