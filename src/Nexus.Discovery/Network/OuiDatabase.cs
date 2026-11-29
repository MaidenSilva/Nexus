using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Nexus.Discovery.Network;

/// <summary>
/// Base publica de fabricantes por MAC (IEEE OUI). E baixada no computador do usuario na primeira
/// utilizacao e guardada em %LocalAppData%\Nexus\oui.csv. Qualquer falha (sem internet, timeout,
/// arquivo invalido) vira um Warning: a descoberta por ping e ARP continua funcionando, so sem nomes de fabricante.
/// </summary>
public sealed class OuiDatabase
{
    public const string DownloadUrl = "https://standards-oui.ieee.org/oui/oui.csv";

    private readonly Dictionary<string, string> _map = new();

    /// <summary>Quantidade de registros validos carregados.</summary>
    public int Count => _map.Count;

    /// <summary>Preenchido quando algo deu errado (download, leitura ou arquivo sem registros validos).</summary>
    public string? Warning { get; private set; }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nexus", "oui.csv");

    /// <summary>
    /// Nunca lanca excecao por falha de rede/arquivo; apenas por cancelamento solicitado pelo usuario.
    /// </summary>
    public static async Task<OuiDatabase> LoadOrDownloadAsync(
        string? path = null, CancellationToken ct = default, string? downloadUrl = null)
    {
        path ??= DefaultPath;
        downloadUrl ??= DownloadUrl;

        var db = new OuiDatabase();
        string stage = "ler";

        try
        {
            bool fromDownload = !File.Exists(path);
            byte[] bytes;

            if (fromDownload)
            {
                stage = "baixar";
                bytes = await DownloadAsync(downloadUrl, ct).ConfigureAwait(false);
            }
            else
            {
                bytes = await File.ReadAllBytesAsync(path, ct).ConfigureAwait(false);
            }

            stage = "interpretar";
            string text = Encoding.UTF8.GetString(bytes);
            int valid = await Task.Run(() => db.LoadCsv(text), ct).ConfigureAwait(false);

            if (valid == 0)
            {
                if (fromDownload)
                {
                    db.Warning = "O arquivo baixado da IEEE nao contem registros validos de fabricantes. " +
                                 "Nada foi salvo; uma nova tentativa sera feita no proximo scan.";
                }
                else
                {
                    db.Warning = $"O arquivo {path} foi lido, mas nao contem registros validos. " +
                                 "Ele foi renomeado para oui.csv.invalido e uma nova copia sera baixada no proximo scan.";
                    try { File.Move(path, path + ".invalido", overwrite: true); } catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            else if (fromDownload)
            {
                stage = "salvar";
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var tmp = path + ".tmp";
                await File.WriteAllBytesAsync(tmp, bytes, ct).ConfigureAwait(false);
                File.Move(tmp, path, overwrite: true);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw; // cancelamento pedido pelo usuario
        }
        catch (Exception ex)
        {
            // Inclui timeout do HttpClient (TaskCanceledException sem cancelamento do usuario).
            db.Warning = stage switch
            {
                "baixar" => $"Nao foi possivel baixar a base de fabricantes ({ex.Message}). " +
                            $"Voce pode baixar manualmente {DownloadUrl} e salvar em {path}.",
                "salvar" => $"Base de fabricantes carregada, mas nao foi possivel salva-la em {path} ({ex.Message}).",
                _ => $"Nao foi possivel {stage} a base de fabricantes ({ex.Message})."
            };
        }

        return db;
    }

    private static async Task<byte[]> DownloadAsync(string url, CancellationToken ct)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Nexus/0.1");
        return await http.GetByteArrayAsync(url, ct).ConfigureAwait(false);
    }

    /// <summary>Carrega o CSV do IEEE (Registry,Assignment,Organization Name,Organization Address). Retorna quantos registros validos leu.</summary>
    public int LoadCsv(string text)
    {
        int valid = 0;
        foreach (var f in ParseCsv(text))
        {
            if (f.Count < 3) continue;
            var key = f[1].Trim().ToUpperInvariant();
            if (key.Length != 6 || !key.All(Uri.IsHexDigit)) continue; // pula cabecalho/linhas invalidas
            _map[key] = f[2].Trim();
            valid++;
        }
        return valid;
    }

    /// <summary>Bit "administrado localmente": MAC aleatorio/privado (comum em celulares e VMs). Nao tem fabricante.</summary>
    public static bool IsLocallyAdministered(string mac)
    {
        var hex = new string(mac.Where(Uri.IsHexDigit).ToArray());
        if (hex.Length < 2) return false;
        return (Convert.ToInt32(hex[..2], 16) & 0x02) != 0;
    }

    /// <summary>Retorna o fabricante da placa de rede, ou null se nao for possivel afirmar.</summary>
    public string? Lookup(string? mac)
    {
        if (string.IsNullOrWhiteSpace(mac)) return null;

        var hex = new string(mac.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
        if (hex.Length < 6) return null;
        if (IsLocallyAdministered(hex)) return null;

        if (!_map.TryGetValue(hex[..6], out var vendor)) return null;
        // Blocos sub-alocados pelo IEEE nao dizem quem e o dono real.
        if (vendor.Equals("IEEE Registration Authority", StringComparison.OrdinalIgnoreCase)) return null;
        return vendor;
    }

    private static IEnumerable<List<string>> ParseCsv(string text)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { fields.Add(sb.ToString()); sb.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n')
            {
                fields.Add(sb.ToString()); sb.Clear();
                yield return fields;
                fields = new List<string>();
            }
            else sb.Append(c);
        }

        if (sb.Length > 0 || fields.Count > 0)
        {
            fields.Add(sb.ToString());
            yield return fields;
        }
    }
}
