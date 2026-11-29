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
- UI: code-behind simples sem bindings por enquanto (menos risco); migrar para MVVM quando houver mais telas.

## Feito
- [x] Fase 0: solucao, projetos, CidrRange, PingScanner, Device, IConnector, janela Avalonia, testes (funcionou).
- [x] Passo 2: tela Descoberta (interface -> faixa -> ping -> lista), LocalNetworks, navegacao.

## Proximo (nesta ordem)
1. ARP (MAC) + tabela OUI para fabricante provavel; mostrar na lista de descoberta.
2. Persistencia: SQLite + EF Core (Organizations, Sites, Networks, Devices) e salvar o resultado da descoberta.
3. Tela Inventario lendo do banco; status online/offline e ultimo visto.
4. Logs Serilog; tela de configuracoes.
5. Cofre de credenciais (DPAPI) e acesso rapido de manutencao.
6. Conectores: SNMP, ONVIF, RTSP.
