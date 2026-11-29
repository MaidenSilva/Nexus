using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Operations;
using Nexus.Infrastructure.Persistence;
using Xunit;

namespace Nexus.Tests;

public class SimulateActionTest
{
    [Fact]
    public void Inserir_Intervencao_Falsa_No_Banco_Real()
    {
        var dbPath = @"C:\Dev\Nexus-start\src\Nexus.Infrastructure\bin\Debug\net10.0\nexus.db";

        var options = new DbContextOptionsBuilder<NexusDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        using var context = new NexusDbContext(options);
        var device = context.Devices.FirstOrDefault();

        if (device != null)
        {
            var intervention = new Intervention
            {
                DeviceId = device.Id,
                ActionType = "ResetPassword",
                Result = "Success",
                Details = "Simulacao inserida com sucesso.",
                Timestamp = DateTime.Now
            };

            context.Interventions.Add(intervention);
            context.SaveChanges();
        }
    }
}
