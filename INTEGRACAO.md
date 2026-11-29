# Passo 7 - Integracao com os arquivos que voce ja modificou

ANTES: faca `git add -A; git commit -m "antes do passo 7"` para poder desfazer.

## A) Arquivos NOVOS (extraia por cima; nao existem no seu projeto)
- src/Nexus.Core/Monitoring/IReachabilityProbe.cs, MonitorLogic.cs
- src/Nexus.Discovery/Network/PingProbe.cs
- src/Nexus.Infrastructure/Persistence/MonitoringEntities.cs, MonitoringService.cs, SchemaMigrator.cs
- src/Nexus.Desktop/MonitorServices.cs, MonitoringHost.cs, ActivityChart.cs, MonitoringView.axaml, MonitoringView.axaml.cs
- tests/Nexus.Tests/MonitorLogicTests.cs, PingProbeTests.cs, MonitoringServiceTests.cs, SchemaMigrationTests.cs

## B) Arquivos de infraestrutura que SUBSTITUEM os do Passo 4
- src/Nexus.Infrastructure/Persistence/NexusDatabase.cs  (agora cria OU atualiza o banco)
- src/Nexus.Infrastructure/Persistence/NexusDbContext.cs (+2 tabelas)
Confira com `git diff` se voce (ou o agente) alterou esses dois. Se alterou, NAO substitua: mescle estas mudancas:
  NexusDbContext.cs  -> acrescentar as duas linhas
      public DbSet<AlertEntity> Alerts => Set<AlertEntity>();
      public DbSet<NetworkSnapshotEntity> NetworkSnapshots => Set<NetworkSnapshotEntity>();
  e, no fim de OnModelCreating, a configuracao de AlertEntity e NetworkSnapshotEntity (ver o arquivo do zip).
  NexusDatabase.cs   -> trocar o corpo de EnsureCreated pelo do zip (usa SchemaMigrator).

## C) Edicoes pontuais nos SEUS arquivos (3 lugares)

### C1) MainWindow.axaml.cs  - duas linhas
1. Logo depois de `AppServices.Initialize();` acrescente:
       MonitorServices.Start();
2. Localize o Register da aba Monitoramento (hoje cria um PlaceholderView) e troque por:
       Register(NavMonitoring, () => new MonitoringView());

### C2) DashboardView.axaml  - trocar o desenho do grafico "Atividade da Rede"
Dentro do painel "Atividade da Rede", remova as linhas de grade e a curva/area desenhadas na mao
(o Grid com as bordas e o Path/Polygon da curva) e coloque no lugar:
       <ContentControl x:Name="ActivityHost" Grid.Row="1" Margin="0,10,0,0"/>
(ajuste Grid.Row se o seu painel tiver outra estrutura; o ContentControl so precisa ocupar a area do grafico)

### C3) DashboardView.axaml.cs  - ligar o grafico
1. Campo:        private readonly ActivityChart _activity = new();
2. No construtor, depois de InitializeComponent():
       ActivityHost.Content = _activity;
       MonitorServices.Host.CycleCompleted += () => _ = RefreshAsync();
3. Novo metodo:
       private async Task UpdateActivityAsync()
       {
           var to = DateTime.UtcNow;
           var from = to.AddHours(-1);
           try
           {
               var points = await MonitorServices.Service.GetActivityAsync(TimeSpan.FromHours(1));
               _activity.SetData(points, from, to);
           }
           catch (Exception)
           {
               _activity.SetData(Array.Empty<ActivityPoint>(), from, to);
           }
       }
   (precisa de:  using Nexus.Infrastructure.Persistence;  e  using System.Threading.Tasks;)
4. No RefreshAsync, depois de atualizar os cartoes:   await UpdateActivityAsync();

## D) Depois de aplicar
    powershell -ExecutionPolicy Bypass -File .\verificar-versoes.ps1
    dotnet build
    dotnet test        (esperado: 52 testes anteriores + 21 novos = 73)
    dotnet run --project src/Nexus.Desktop
O banco existente e atualizado sozinho na primeira abertura (sem perder dados). Se aparecer erro de versao do esquema,
o nexus.db foi criado por uma versao mais nova do Nexus.
