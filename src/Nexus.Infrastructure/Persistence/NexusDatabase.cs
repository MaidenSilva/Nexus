using System;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Nexus.Infrastructure.Persistence;

/// <summary>
/// Acesso ao banco local (SQLite). Arquivo em %LocalAppData%\Nexus\nexus.db.
/// Banco novo: criado pelo EF na versao atual. Banco existente: atualizado pelo SchemaMigrator (sem perder dados).
/// </summary>
public static class NexusDatabase
{
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nexus", "nexus.db");

    public static string ConnectionString(string? path = null) => new SqliteConnectionStringBuilder
    {
        DataSource = path ?? DefaultPath,
        Pooling = false // nao deixa o arquivo preso (facilita backup, testes e atualizacoes)
    }.ToString();

    public static NexusDbContext CreateContext(string? path = null)
    {
        var options = new DbContextOptionsBuilder<NexusDbContext>().UseSqlite(ConnectionString(path)).Options;
        return new NexusDbContext(options);
    }

    /// <summary>Cria o banco se nao existir, ou atualiza o esquema se for de uma versao anterior.</summary>
    public static void EnsureCreated(string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var cs = ConnectionString(path);

        if (SchemaMigrator.HasUserTables(cs))
        {
            SchemaMigrator.Upgrade(cs);
        }
        else
        {
            using (var db = CreateContext(path)) db.Database.EnsureCreated();
            SchemaMigrator.SetVersion(cs, SchemaMigrator.CurrentVersion);
        }

        SchemaMigrator.TryEnableWal(cs);
    }

    public static int GetSchemaVersion(string? path = null) => SchemaMigrator.GetVersion(ConnectionString(path));
}
