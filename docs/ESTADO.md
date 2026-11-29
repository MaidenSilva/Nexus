# Nexus - Estado do projeto (anexe este arquivo ao iniciar um novo chat)

## O que e
Software desktop (Windows) que UNIFICA equipamentos de QUALQUER fabricante (redes, CFTV, videoporteiro,
radios, controle de acesso, climatizacao...) em um unico lugar: descobrir, inventariar, monitorar e
acessar para manutencao, sem abrir um software por marca. As marcas citadas nos documentos sao so exemplos.

## Decisoes
- C# + .NET LTS (SDK 10), Avalonia UI, SQLite + EF Core, Serilog, xUnit, Git/GitHub. Monolito modular.
- Somente ferramentas gratuitas por enquanto (todas permitem uso comercial). VS Code + C# Dev Kit.
- Protocolo primeiro (SNMP, ONVIF, RTSP, SIP, HTTP/REST), adaptador por fabricante so quando necessario.
- Catalogo de marcas ABERTO: matriz de compatibilidade cresce com o que for testado em campo.
- Central de acesso para manutencao ja no MVP (abrir interface/SSH do equipamento com credencial do cofre).
- Somente leitura no MVP. Controle depois. Licenca simples (chave assinada) no inicio.
- Confianca de identificacao: DetectedOnly < ManufacturerLikely < ModelLikely < ModelConfirmed.
- Niveis de integracao: 1 Descoberto, 2 Integrado, 3 Controlavel.
- Descoberta: so redes autorizadas, limite de concorrencia, sem testes destrutivos. Evitar Npcap e LibVLC/GPL.
- Base de fabricantes: IEEE OUI baixada no PC do usuario para %LocalAppData%\Nexus\oui.csv (nao embutida).
- Banco: %LocalAppData%\Nexus\nexus.db (SQLite, Pooling=False). Esquema via EnsureCreated; se mudar no
  desenvolvimento, apagar o nexus.db. Migracoes versionadas ANTES do MVP ser distribuido.
- Dependencias: Discovery -> Core; Infrastructure -> Core; Desktop -> todos. Descoberta e banco se falam
  por Core.Devices.ObservedHost.
- Inventario: casa por MAC (ou IP se sem MAC). Nome/categoria/notas editados a mao nunca sao sobrescritos.
  Nao visto em scan completo = Offline. Scan cancelado nao salva nada.
- Nexus.Desktop.csproj precisa de <ImplicitUsings>enable</ImplicitUsings> (ja ativado).
- REGRA DE VERSOES: todos os projetos em net10.0; pacotes Microsoft (EF Core, Sqlite) sempre na linha 10.x.
  Ao adicionar pacote usar `--version "10.*"` (o .NET 11 ja e a versao mais recente do NuGet). Conferir com verificar-versoes.ps1.
- REGRA DE ESQUEMA: EnsureCreated NAO altera banco existente. Mudar tabelas/colunas exige introduzir migracoes
  (previsto para o passo do monitoramento, que precisa de tabelas novas).

## Interface (Passo 5) - visual definido pelo desenho Painel_Nexus_de_Monitoramento_de_Redes.png
- Tema escuro vermelho/roxo. Cores em Nexus.Desktop/NexusTheme.cs (fonte unica). Estilos em MainWindow.axaml (Window.Styles).
- Estrutura: barra superior (logo, status de rede real, relogio) + barra lateral + conteudo + rodape.
- Telas: Dashboard, Inventario, Descoberta (reais); Monitoramento, Relatorios, Configuracoes, Sobre (Placeholder/Sobre simples).
- Sem pacotes de graficos: DonutChart e DeviceTable sao desenhados em codigo.
- Code-behind (sem MVVM) por enquanto; migrar para MVVM quando houver mais logica de tela.
- Itens do desenho SEM dados reais ainda (mantidos honestos, nao simulados): grafico "Atividade da Rede",
  "Rede Segura/alertas" (mostra 0 alertas + "Monitoramento ainda nao ativo"), "Equipamento sem fio" (virou
  "Equipamentos Offline") e coluna "Tipo" (mostra Desconhecido ate existir classificacao).
- Tipo editavel: chaves em ingles gravadas no banco (Core.Devices.DeviceCategories), rotulos em portugues na tela.
- Adiado por decisao do dono: barra de titulo personalizada, logo definitiva (pedir SVG/PNG), versao no rodape
  (hoje 0.5.0), subtitulo "Monitoramento e Gestao de Redes".

## Feito
- [x] Fase 0 a 4: base, descoberta (ping+ARP+OUI), banco SQLite, inventario.
- [x] Passo 5: interface no visual do desenho (Dashboard com dados reais do inventario).
- [x] Passo 6: edicao do inventario (nome amigavel, tipo, observacoes) - sem mudar o esquema do banco; 37 testes antigos intactos + novos.

## Proximo (nesta ordem)
1. Monitoramento continuo (ping periodico), historico e eventos -> alimenta o grafico de Atividade e os Alertas.
   Exige tabelas novas: introduzir migracoes (EF Core) ANTES, de forma que o nexus.db existente seja atualizado.
2. Campo Local (localizacao do equipamento) - tambem exige coluna nova (junto com as migracoes).
3. Logs Serilog; tela de configuracoes real.
4. Cofre de credenciais (DPAPI) e acesso rapido de manutencao.
5. Identificacao ativa e conectores: SNMP, ONVIF, RTSP.
