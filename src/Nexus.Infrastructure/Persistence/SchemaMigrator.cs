using System;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Nexus.Infrastructure.Persistence;

/// <summary>
/// Atualizador de esquema versionado (usa PRAGMA user_version do SQLite).
///   versao 1 = esquema dos Passos 4-6 (bancos criados antes tem user_version 0 e sao tratados como 1)
///   versao 2 = tabelas Alerts e NetworkSnapshots (monitoramento)
/// Bancos novos sao criados pelo EF ja na versao atual. Bancos existentes recebem os scripts que faltam, sem perder dados.
/// Para mudar o esquema no futuro: aumente CurrentVersion e acrescente um script em Scripts.
/// </summary>
public static class SchemaMigrator
{
    public const int CurrentVersion = 2;
    private const int BaselineVersion = 1;

    private static readonly (int Version, string Sql)[] Scripts =
    {
        (2, """
CREATE TABLE IF NOT EXISTS "Alerts" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Alerts" PRIMARY KEY,
    "DeviceId" TEXT NOT NULL,
    "Kind" TEXT NOT NULL,
    "Severity" TEXT NOT NULL,
    "OpenedUtc" TEXT NOT NULL,
    "ClosedUtc" TEXT NULL,
    "Message" TEXT NOT NULL,
    CONSTRAINT "FK_Alerts_Devices_DeviceId" FOREIGN KEY ("DeviceId") REFERENCES "Devices" ("Id") ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS "IX_Alerts_DeviceId_ClosedUtc" ON "Alerts" ("DeviceId", "ClosedUtc");
CREATE INDEX IF NOT EXISTS "IX_Alerts_OpenedUtc" ON "Alerts" ("OpenedUtc");
CREATE TABLE IF NOT EXISTS "NetworkSnapshots" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_NetworkSnapshots" PRIMARY KEY,
    "CapturedUtc" TEXT NOT NULL,
    "TotalDevices" INTEGER NOT NULL,
    "OnlineDevices" INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS "IX_NetworkSnapshots_CapturedUtc" ON "NetworkSnapshots" ("CapturedUtc");
""")
    };

    public static bool HasUserTables(string connectionString)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    public static int GetVersion(string connectionString)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public static void SetVersion(string connectionString, int version)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA user_version = {version};";
        cmd.ExecuteNonQuery();
    }

    /// <summary>Aplica, em ordem e em transacao, os scripts que o banco ainda nao recebeu.</summary>
    public static void Upgrade(string connectionString)
    {
        int version = GetVersion(connectionString);
        if (version == 0) version = BaselineVersion;

        if (version > CurrentVersion)
            throw new InvalidOperationException(
                $"O banco de dados foi criado por uma versão mais nova do Nexus (esquema {version}; esta versão entende até {CurrentVersion}). Atualize o Nexus.");

        foreach (var (scriptVersion, sql) in Scripts.OrderBy(s => s.Version))
        {
            if (scriptVersion <= version) continue;

            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();
                using var tx = conn.BeginTransaction();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    cmd.ExecuteNonQuery();
                }
                tx.Commit();
            }
            SetVersion(connectionString, scriptVersion);
            version = scriptVersion;
        }

        if (GetVersion(connectionString) != CurrentVersion) SetVersion(connectionString, CurrentVersion);
    }

    /// <summary>WAL: a tela le o banco enquanto o monitoramento grava, sem se bloquearem. Falha aqui nao e fatal.</summary>
    public static void TryEnableWal(string connectionString)
    {
        try
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode = WAL;";
            cmd.ExecuteScalar();
        }
        catch (SqliteException) { }
    }
}
