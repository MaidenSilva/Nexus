using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Nexus.Infrastructure.Persistence;
using Nexus.Core.Operations;
using Xunit;

namespace Nexus.Tests;

public class Passo7Test
{
    [Fact]
    public async Task Banco_Deve_Aceitar_Nova_Tabela_De_Intervencoes()
    {
        // 1. Configura um banco de dados na memória para o teste
        var options = new DbContextOptionsBuilder<NexusDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new NexusDbContext(options);
        await context.Database.OpenConnectionAsync();
        await context.Database.EnsureCreatedAsync();

        // 2. Cria uma intervenção (ação de um técnico)
        var intervencao = new Intervention
        {
            DeviceId = Guid.NewGuid(),
            ActionType = "ResetPassword",
            Result = "Success",
            Details = "Senha da câmera Hikvision resetada via SADP pelo técnico.",
            Timestamp = DateTime.Now
        };

        // 3. Salva no banco
        context.Interventions.Add(intervencao);
        await context.SaveChangesAsync();

        // 4. Verifica se realmente foi salvo
        var salvo = await context.Interventions.FirstOrDefaultAsync();
        
        Assert.NotNull(salvo);
        Assert.Equal("ResetPassword", salvo.ActionType);
        Assert.Equal("Success", salvo.Result);
    }
}
