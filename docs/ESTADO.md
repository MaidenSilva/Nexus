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
- UI: code-behind simples sem bindings por enquanto; migrar para MVVM quando houver mais telas.
- Base de fabricantes: IEEE OUI baixada no PC do usuario para %LocalAppData%\Nexus\oui.csv (nao embutida).
- Nexus.Desktop.csproj precisa de <ImplicitUsings>enable</ImplicitUsings> (ja ativado).
- Banco: %LocalAppData%\Nexus\nexus.db (SQLite, Pooling=False). Esquema via EnsureCreated: se o esquema mudar
  durante o desenvolvimento, apagar o nexus.db. Migracoes versionadas ANTES do MVP ser distribuido.
- Dependencias: Discovery -> Core; Infrastructure -> Core; Desktop -> todos. Descoberta e banco se falam
  pelo contrato Core.Devices.ObservedHost (sem referencia direta entre Discovery e Infrastructure).
- Inventario: equipamento casa por MAC (ou por IP se nao houver MAC). Nome/categoria/notas editados manualmente
  nunca sao sobrescritos. Nao visto em scan completo da faixa = Offline. Scan cancelado nao salva nada.
- Organizacao "Minha organizacao" e local "Principal" sao criados automaticamente (edicao na UI vem depois).

## Feito
- [x] Fase 0: solucao, projetos, CidrRange, PingScanner, Device, IConnector, janela Avalonia, testes.
- [x] Passo 2: tela Descoberta (interface -> faixa -> ping -> lista).
- [x] Passo 3: ARP (MAC), OUI (fabricante provavel), validacoes, testes (26 passando).
- [x] Passo 4: SQLite + EF Core (Nexus.Infrastructure), salvar scan no inventario, tela Inventario, CidrRange.Normalize.

## Proximo (nesta ordem)
1. Edicao no inventario: nome, categoria, notas, localizacao (Organizacao/Local/Rede) - nunca sobrescritos pelo scan.
2. Monitoramento continuo: ping periodico dos equipamentos salvos, status online/offline com historico e eventos.
3. Visao geral com contadores reais (online/offline, por fabricante).
4. Logs Serilog; tela de configuracoes.
5. Cofre de credenciais (DPAPI) e acesso rapido de manutencao (abrir http://IP no navegador, SSH).
6. Identificacao ativa: portas/servicos, HTTP, SNMP, ONVIF; conectores SNMP, ONVIF, RTSP.
