using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Nexus.Infrastructure.Persistence;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NexusDbContext>
{
    public NexusDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<NexusDbContext>();
        
        // Define o caminho onde o arquivo .db fica salvo no seu PC
        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nexus.db");
        
        optionsBuilder.UseSqlite($"Data Source={dbPath}");

        return new NexusDbContext(optionsBuilder.Options);
    }
}
