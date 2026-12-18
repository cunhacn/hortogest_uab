# HortoGest — Plataforma + FPS + FSS/POS + EMS + EMD + multi-empresa

Sistema de gestão do negócio pesqueiro multi-empresa: frota e pescas, desembarques e vendas certificadas pela AGT, despesas, remunerações e resultados dos sócios, para várias empresas.

| Componente | Tecnologia | Utilizadores |
|---|---|---|
| **API + Worker** (`src/backend`) | .NET 10 LTS, ASP.NET Core Minimal APIs, EF Core 10 (MySQL), Identity (2FA TOTP), Quartz.NET | — |
| **Backoffice** (`src/web`) | React 19, Vite 8, TypeScript, TanStack Router/Query | Direção, gestor, vendas, financeiro, administrador |
| **App de bordo** (`src/mobile`) | Expo SDK 58, React Native 0.88, expo-sqlite (offline-first) | Mestre (tablet, horizontal) |
| **POS de doca** (`src/pos`) | Expo SDK 58, React Native 0.88, expo-sqlite, ESC/POS | Operadora de vendas (Sunmi V2 PRO, vertical) |
| **Gestão de Empresas** (`src/tenants`) | .NET 10 + React 19 (porta 5090) | Operadores da plataforma |
| **Domínio partilhado** (`src/domain-ts`, `src/shared`) | TypeScript | web, tablet, POS |
| **Base de dados** (`db`) | MySQL 8.4 LTS: catálogo (`cat_*` + Identity) e uma base por empresa (`core_*`, `plt_*`, `fps_*`, `fss_*`, `ems_*`, `emd_*`) | — |

## Arranque rápido (desenvolvimento)

Pré-requisitos: .NET SDK 10, Node.js 22+ e MySQL 8.4 (ou 8.0.16+) com um utilizador que possa criar bases.

**Credenciais:** nenhuma credencial está no código nem no git. Copie `.env.example` para `.env` (ignorado pelo git) e preencha `MYSQL_USER`, `MYSQL_PWD`, `HORTOGEST_DEMO_PASSWORD` e `HORTOGEST_OPS_DEMO_PASSWORD`. Os scripts (`tools/`, `db/`, `tools/windows/`) leem o `.env`. Para correr a API pelo Visual Studio ou `dotnet run`, guarde os mesmos valores com *User Secrets*:

```bash
cd src/backend/HortoGest.Api      # e também HortoGest.Worker e src/tenants/HortoGest.Tenants.Api
dotnet user-secrets set "ConnectionStrings:Catalog" "Server=localhost;Database=hortogest_catalog;User Id=<utilizador>;Password=<palavra-passe>"
dotnet user-secrets set "ConnectionStrings:TenantTemplate" "Server=localhost;User Id=<utilizador>;Password=<palavra-passe>"
dotnet user-secrets set "HortoGest:DemoPassword" "<palavra-passe dos utilizadores de demonstração>"
```

Em produção use variáveis de ambiente (`ConnectionStrings__Catalog`, `ConnectionStrings__TenantTemplate`, …) ou o cofre de segredos do servidor.

```bash
cp .env.example .env                                   # 1.ª vez: preencher as credenciais
source tools/env.sh                                    # .NET + variáveis do .env
DB=hortogest_demo DEMO=1 NEW_CATALOG=1 db/create_db.sh  # catálogo + empresa «hortomar» com dados de demonstração
(cd src/web && npm ci && npx vite build)
tools/run-api.sh                                       # http://localhost:5080 (backoffice + API; OpenAPI em /openapi/v1.json)
(cd src/tenants/web && npm ci && npx vite build) && tools/run-tenants.sh   # http://localhost:5090
tools/test-all.sh                                      # todas as baterias de testes
```

Windows (PowerShell, a partir da raiz): `.\tools\windows\create_db.ps1 -NewCatalog`, depois `.\tools\windows\run_backoffice.ps1` e `run_tenants.ps1`.

`HortoGest.DbTool`: `create-catalog --cs <servidor> [--db] [--drop|--if-missing]`, `create-tenant --server <servidor> --db <nome> [--demo --drop --catalog … --code … --name …]`, `register`, `version`.

Configuração: `ConnectionStrings:Catalog` + `HortoGest:Catalog:Database` (catálogo), `ConnectionStrings:TenantTemplate` (servidor das bases das empresas), `HortoGest:Database:ServerVersion` (omissão 8.4.0), `HortoGest:Tenancy:*`, `HortoGest:Signing:AllowGenerate`, `HortoGest:Agt:Mode`.

Utilizadores de demonstração (palavra-passe definida em `HORTOGEST_DEMO_PASSWORD`; o 2FA é ativado no primeiro acesso com qualquer app autenticadora):
`admin` (Administrador), `direcao` (Direção), `gestor` (Gestor de frota), `mestre` (Mestre da Hortomar I), `vendedora` (Vendas), `financeiro` e `tesouraria` (Financeiro).
O PIN de supervisor do POS de `direcao` e `financeiro` é `1357` (altera-se no backoffice, botão "PIN POS").
O tablet de demonstração `01926000-0000-7000-8000-00000000d001` já está aprovado e atribuído à Hortomar I; o POS `01926000-0000-7000-8000-00000000d002` ("POS Doca 1") está aprovado.
Os dados de demonstração incluem:
- 5 compradores (3 com crédito), preços, o lote da última pesca e algumas vendas e recibos assinados;
- R3: fornecedores (combustível, gelo, manutenção, comunicações), despesas das pescas concluídas com comprovativo (pagas, por pagar e por aprovar), despesas recorrentes, vales e câmbios BNA dos últimos 90 dias.

App de bordo: `cd src/mobile && npm ci && npx expo run:android` (ou `npx expo start`); POS: `cd src/pos && npm ci && npx expo run:android`. O servidor e o **código da empresa** (ex.: `hortomar`) indicam-se no ecrã de login.
Com a segunda empresa criada, `admin` e `direcao` pertencem às duas (demonstração da troca de empresa).
As chaves de assinatura de desenvolvimento são criadas em `LocalApplicationData/HortoGest/keys` (`HortoGest:Signing:AllowGenerate=true` em Development); a AGT funciona em modo simulador (`HortoGest:Agt:Mode`).

## O que está implementado

**Plataforma (R0)**
- Login com palavra-passe + TOTP obrigatório (ativação guiada, códigos de recuperação), bloqueio após 5 falhas, cookie `SameSite=Strict` na web e bearer + refresh (72 h) no tablet; PIN de bordo para a sessão offline (PLTR-002).
- Papéis por embarcação, utilizadores, dispositivos (registo → aprovação → bloqueio), parâmetros tipados com controlo de concorrência, tabelas de apoio editáveis genericamente a partir do modelo (`db/out/model.json`), auditoria de todas as alterações (antes/depois), notificações.
- Sincronização offline: push idempotente (SYNC_INBOX), merge a três vias campo a campo (o servidor prevalece), pull incremental por embarcação, pacote de referência; Transactional Outbox com CloudEvents publicado pelo Worker (`FOR UPDATE SKIP LOCKED`).
- Navegação: menu lateral recolhível (Ctrl+\, memorizado; gaveta em ecrãs estreitos), caminho com ligações em todas as páginas (incluindo o nome do registo aberto) e botão «Voltar».
- Erros em Problem Details (RFC 9457) com o código da regra violada (`FPL-009`, `PLTR-003`, …); `If-Match`/ETag para concorrência otimista.

**FPS (R1)**
- Frota: ficha completa, sócios e quotas (soma 100 %, histórico), equipamentos, tanques, licenças/certificados com estados, eventos e manutenções (linhas de custo, CAPEX), estados e ciclo de vida com histórico.
- Pessoal: ficha, ausências (com aviso de pescas afetadas), atividade no mar por tripulante.
- Pescas: calendário mensal completo (ou 2 semanas) com seletor de embarcação, planeamento com verificação de regras pelo servidor em tempo real (FPL-002/006/007/010, escala FPL-003/004/012/021), previsão meteo-oceânica e risco (FPL-015), início/fim pela web ou pelo tablet, estimativa de captura pelos porões (FPL-020), relatório da pesca (manifesto, lances, porões, percurso, diário, histórico).
- Regras automáticas: FPL-005 (pescas pendentes/reativadas quando muda o estado da embarcação e cancelamento automático no dia), FPL-019 (avaria registada a bordo altera o estado), alertas de validade e de manutenção, alertas meteorológicos (Open-Meteo).
- App de bordo: presenças, início, lances, leituras, avarias/incidentes, posição GPS periódica, finalização com porões e pagamento aos barcos de apoio — tudo sem rede, com fila de envio, rebase das alterações recebidas e registo das recusas/conflitos para o mestre.

**FSS / POS (R2)** — decisões em ADR-R2, na documentação do projeto
- Compradores (peixeiras, empresas, consumidores identificados) com crédito autorizado só pela Direção (limite, prazo, NIF/BI obrigatório — FSSR-001/002/012), bloqueio por dívida vencida (FSSR-003, tarefa diária), conta corrente e antiguidade de saldos.
- Produtos e preços por caixa, preço mínimo e preços por lote; venda abaixo do mínimo só com PIN de supervisor (FSSR-006), verificado também offline no POS.
- Desembarques/lotes criados automaticamente quando a pesca termina no tablet (evento `fps.fishing.completed.v1`), balanço por produto (vendido, quinhão, barcos de apoio, perdas com motivo — FSSR-007) e reconciliação lote ↔ pesca (FSS-RF-014).
- Faturação certificável AGT: FT, FR, NC, ND e RC numerados sem falhas por série e por dispositivo (FSSR-004), assinatura JWS RS256 com a chave do contribuinte no servidor e cadeia SHA-256 (FSSR-005), QR, 2.ª via, nota de crédito limitada ao valor por regularizar (FSSR-008), anulação com reposição de stock e estorno; recibos com imputação FIFO (FSSR-009).
- Gateway AGT (`registarFactura` em lotes ≤ 30, `obterEstado`, `solicitarSerie`) com simulador; envio periódico pelo Worker; exportação SAF-T (AO).
- Caixa por POS: abertura, entradas/saídas, fecho com contagem recalculado no servidor e justificação acima da tolerância (FSSR-011), conferência pelo Financeiro.
- Web: vendas (com indicadores), documento A4 imprimível, compradores, desembarques, caixa, produtos e preços, relatórios (vendas agrupadas, antiguidade, diário de caixa, balanço) e Fiscal (estado AGT, séries, SAF-T).
- POS: venda a pronto e a crédito com e sem rede (série de contingência), recebimento de dívidas, caixa, diário de documentos, talão ESC/POS 58 mm com QR, sincronização.


**EMS (R3)** — decisões em ADR-R3, na documentação do projeto
- Despesas:
  - registo com comprovativo obrigatório (EMSR-001), comprimido no dispositivo até 300 KB (EMS-RN-004);
  - categoria com conta PGC, centro de custo (um por embarcação, criado automaticamente), ligação à embarcação, à pesca, ao evento de manutenção ou à licença;
  - moeda estrangeira ao câmbio BNA (EMSR-005); vencimento pelo prazo do fornecedor.
- Aprovação:
  - por níveis configuráveis: até 500 000 Kz, Financeiro; acima disso, Financeiro e depois Direção;
  - segregação de funções nas regras de negócio (EMSR-002/003): quem submete não aprova e a mesma pessoa não aprova dois níveis;
  - rejeição com motivo e nova submissão, com histórico das rondas;
  - notificações a cada passo.
- Pagamentos parciais ou totais pela tesouraria (meio, conta e referência).
- Validação AGT das faturas de fornecedores (`validarDocumento`, EMS-RF-010) com a percentagem de IVA dedutível. O custo é sempre o total em Kz menos o IVA dedutível (`ems.vw_expense_cost`).
- Fornecedores: NIF, prazo, categoria habitual, IBAN validado, saldo em aberto e compras dos últimos 12 meses.
- Automatismos (Worker, diariamente às 06:15, e eventos do FPS) criam despesas em rascunho para:
  - manutenções concluídas com custo;
  - licenças com taxa;
  - barcos de apoio pagos em numerário;
  - despesas recorrentes (seguros, internet).
  Avisam também as despesas a vencer.
- Remunerações:
  - salários mensais e quinhão por pesca: (vendas líquidas − custos comuns) × 40 %, repartido pelos pontos da tripulação presente;
  - INSS 3 % + 8 % e IRT Grupo A (Lei n.º 14/25, OGE 2026), com a tabela editável por data de vigência;
  - adiantamentos (vales) descontados;
  - aprovação pela Direção, que gera as despesas, e pagamento em lote.
- Resultados:
  - rentabilidade por pesca;
  - apuramento por embarcação e período, com as quotas dos sócios em vigor, retenção e repartição exata (maior resto);
  - aprovação pela Direção (por quem não preparou, EMSR-008) e pagamento das parcelas.
- Relatórios de custos por categoria, centro de custo, embarcação, pesca, fornecedor, mês e CAPEX/OPEX; exportação CSV para o contabilista.
- Registo rápido no telemóvel: PWA instalável (`manifest.json`, `sw.js`), fotografia do talão e fila local sem rede, com envio automático e idempotente quando a ligação volta.

**Multi-empresa (R3.1)** — decisões em ADR-MT, na documentação do projeto (ADR-019 a ADR-025)
- Base de catálogo (`cat.TENANT`, `TENANT_MEMBERSHIP`, `PLATFORM_OPERATOR`, `TENANT_MIGRATION`, `TENANT_EVENT` + Identity) e uma base por empresa com o esquema completo; o `HortoGestDbContext` liga-se à base da empresa do pedido.
- Empresa resolvida por subdomínio → cabeçalho `X-Tenant` → sessão; sessão/token presos à empresa (`TENANT-MISMATCH`), empresa suspensa bloqueada (`TENANT-SUSPENDED`), login só para membros ativos; troca de empresa sem nova palavra-passe (`/auth/switch`).
- Utilizadores globais (uma conta e um 2FA por pessoa) com papéis por empresa; o administrador da empresa associa utilizadores existentes (mesmo e-mail) e desativa apenas o acesso à sua empresa.
- Worker e outbox percorrem todas as empresas ativas; anexos e chave de assinatura do contribuinte por empresa.
- Backoffice: seletor de empresa com logótipo, memorizado no navegador, e troca de empresa no menu; apps de bordo e POS: código da empresa no login (mudar de empresa só sem pendentes e apaga os dados locais).
- Gestão de Empresas (`src/tenants`): operadores com 2FA (OWNER/OPERATOR/SUPPORT); criar empresa (base + esquema + dados de referência + 1.º administrador), editar, logótipo e cor, suspender/reativar, utilizadores, reposição de credenciais, migrações por empresa e registo de operações.
- Também nesta versão: tripulação acrescentada/retirada a bordo antes da partida (FPS-RF-002.e), fecho de lote só com tudo vendido ou abatido e reabertura com motivo (FSSR-014/015), apps móveis responsivas.


**EMD** — indicadores em `HortoGest.Domain/Emd/Kpi.cs` (CPUE, margem, DSO, estado face às metas), catálogo e metas em `emd.KPI_DEFINITION`/`KPI_TARGET`, vistas `emd_mv_daily_sales` e `emd_vw_trip_economics`; painel inicial, relatórios de vendas e de custos e resultados no backoffice. v5.1: módulo `HortoGest.Modules.Emd` com um serviço por classe (KpiDefinitionService, KpiTargetService, DashboardService, KpiSnapshotService, KpiAlertService) e `EmdQueries` (painel, séries, comparação por embarcação, exportação CSV); tarefas `emd.recalc` e `emd.alerts` no Worker.

## Testes (todos a passar, MySQL 8)

| Bateria | Testes | Âmbito |
|---|---|---|
| `src/backend` — Domain.Tests | 35 | Cálculos e regras de domínio .NET + vetores partilhados com o TypeScript (IVA, crédito, FIFO, caixa, IRT, recibo, quinhão, distribuição, pescas, risco, porões, aprovação, configuração, fusos, assinatura) |
| `src/backend` — Api.Tests | 56 | Integração contra MySQL real: plataforma, multi-empresa, sincronização (v1 e conversão), FPS, FSS, EMS, EMD, regras de negócio na gravação (ADR-041/050) , propriedade das classes (ADR-052) e atomicidade entre donos (ADR-055) |
| `src/tenants` — Tenants.Tests | 3 | Gestão de Empresas: operadores com 2FA, aprovisionamento MySQL completo, marca, suspensão, utilizadores |
| `src/domain-ts` | 86 | Cálculos partilhados (TS) + vetores + SHA-256/PBKDF2 |
| `src/web` — vitest | 20 | Formatação pt-AO, totais e crédito da venda, despesas, caminho, calendário |
| `src/mobile` / `src/pos` — vitest | 14 + 15 (+ 2 contrato) | Núcleo offline do tablet e do POS; contratos com a API real |
| `src/web` — Playwright E2E | 28 (+2 ignorados) | Fluxos completos por perfil |
| `src/tenants/web` — Playwright E2E | 3 | Criar, marca, suspender/reativar, utilizadores |

## Decisões de implementação

| # | Decisão | Motivo |
|---|---|---|
| I-01 | Entidades EF geradas do modelo (`db/model`) e ajustes num ficheiro parcial (`EntityDefaults.g.cs`) | Fonte única do esquema; DEFAULT/ROW_VERSION tratados no parcial, regenerável |
| I-02 | Acesso genérico (`GenericRows`) para sincronização e tabelas de apoio, limitado ao catálogo `model.json` | Um único caminho para as tabelas sincronizáveis, sem SQL dinâmico com nomes não validados |
| I-03 | A "base" de cada mutação é a vista local do tablet (incluindo alterações ainda por enviar) | Várias mutações offline à mesma linha sem falsos conflitos |
| I-04 | Regras em C# no `SaveChanges` (ADR-041/050) + pré-verificação no ecrã com `domain-ts` + restrições declarativas no MySQL | As mesmas regras valem para web, tablet, POS, Worker e importações |
| I-05 | Worker separado com Quartz.NET e outbox com `FOR UPDATE SKIP LOCKED` | Tarefas periódicas e eventos escalam e falham independentemente da API |
| I-06 | Núcleo da app de bordo em TypeScript puro (SQLite abstraído) testado em Node | Lógica offline testável sem dispositivo |
| I-07 | Versões mais recentes (TypeScript 7, Expo SDK 58, .NET 10, MySQL 8.4 LTS) | Instrução do projeto |
| I-08 | ver ADR-R2 (documentação do projeto) | Formato Nygard + Desenho Axiomático |
| I-09 | ver ADR-R3 (documentação do projeto) | idem |
| I-10 | Multi-empresa: ver ADR-MT (documentação do projeto) (ADR-019…025) | idem |
| I-11 | ver ADR-V5 (documentação do projeto) (ADR-049…051); ADR-DB (documentação do projeto) fica como registo histórico (substituído) | idem |
| I-12 | ver HortoGestADR.docx (ADR-052…054, PLT-04/05, CAT-01, FPS-06, FSS-01/02, EMS-01/02, EMD-05) | Matriz CRUD/AD diagonal por subsistema |
| I-13 | Coordenação entre donos (ADR-055): cada serviço grava só as suas classes; quem coordena chama os donos pela ordem (ex.: remunerações → despesas → aprovação → pagamento → vales → processamento), deixa as suas alterações para o fim e faz tudo numa transação (`OwnerService.InTransactionAsync`) | O contexto EF é partilhado no pedido: alterações pendentes de outra classe seriam recusadas pelo `OwnershipInterceptor` |

## Limitações conhecidas desta entrega

- Open-Meteo não estava acessível no ambiente de desenvolvimento: o cliente está implementado e testado com respostas simuladas; os dados de demonstração usam previsões sintéticas.
- AGT: sem credenciais de homologação, a integração segue a especificação e é testada com o simulador.
- IVA do peixe fresco: 14 % (NOR) por omissão, configurável por produto — **a confirmar** com a contabilidade.
- As apps de bordo e POS foram verificadas por tipos, testes do núcleo e testes de contrato com a API; não foram executadas em dispositivos físicos.
- EMS — pontos **a confirmar**: a parcela fixa do 2.º escalão do IRT 2026, a tabela para avençados, os limites de aprovação, a percentagem da tripulação no quinhão (40 %), a dedutibilidade do IVA de fornecedores. NOVO: Novo imposto em Angola, rever impacto sobre o IRT e Segurança Social.
- O MySQL não tem vistas materializadas: `emd_mv_daily_sales` é uma vista normal; os instantâneos dos indicadores ficam em `emd.KPI_SNAPSHOT`.
- Multi-empresa: o catálogo e as associações estão em cache 30 s; não há relatórios agregados entre empresas.