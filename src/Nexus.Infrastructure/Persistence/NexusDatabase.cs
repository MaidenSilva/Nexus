using System;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Nexus.Infrastructure.Persistence;

/// <summary>
/// Acesso ao banco local (SQLite). Arquivo em %LocalAppData%\Nexus\nexus.db.
/// Fase atual: o esquema e criado com EnsureCreated. Se o esquema mudar durante o desenvolvimento,
/// apague o nexus.db. Migracoes versionadas entram antes do MVP ser distribuido.
/// </summary>
public static class NexusDatabase
{
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nexus", "nexus.db");

    public static NexusDbContext CreateContext(string? path = null)
    {
        path ??= DefaultPath;
        // Pooling desligado: nao deixa o arquivo preso (facilita backup, testes e atualizacoes).
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Pooling = false
        }.ToString();

        var options = new DbContextOptionsBuilder<NexusDbContext>().UseSqlite(connectionString).Options;
        return new NexusDbContext(options);
    }

    public static void EnsureCreated(string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var db = CreateContext(path);
        db.Database.EnsureCreated();
    }
}
