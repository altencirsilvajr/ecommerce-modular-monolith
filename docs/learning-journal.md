# Learning Journal - E-commerce Modular Monolith

## 1. Objetivo do projeto

Este journal reconstrói a história técnica do projeto `ecommerce-modular-monolith`, localizado em `C:\Users\alten\projects\ecommerce-modular-monolith`, desde o primeiro commit disponível até o último commit analisado.

O projeto é um e-commerce em escala reduzida para demonstrar práticas de backend sênior com:

- ASP.NET Core 8 / .NET 8;
- Modular Monolith;
- DDD pragmático;
- CQRS em nível de abstração compartilhada e separação por serviços de aplicação;
- Domain Events e Integration Events;
- Transactional Outbox;
- Inbox Pattern;
- PostgreSQL com schema por módulo;
- Redis para cache de catálogo;
- RabbitMQ com MassTransit;
- Docker Compose;
- JWT, refresh token e RBAC;
- testes unitários, integração, arquitetura, E2E, concorrência, idempotência e performance.

O objetivo principal do projeto não é ser uma loja pronta para produção, mas sim uma base de demonstração de arquitetura, consistência eventual, comunicação assíncrona e testes em um monólito modular.

## 2. Estado atual do repositório

Último commit analisado:

- `5435e45 fix(inbox): use module-qualified consumer names`
- Data: `2026-06-01 11:31:45 -0300`

Estado do working tree no momento da análise:

- Antes da criação deste journal, `git status --short` não mostrou alterações pendentes.
- Este arquivo `docs/learning-journal.md` foi criado como documentação nova.
- Nenhum código de produção, teste ou configuração foi alterado.

Estrutura principal atual:

- `src/ECommerce.Api`: host ASP.NET Core, Minimal APIs, Razor Pages, DI, Swagger, auth, health checks, MassTransit, Outbox worker, observabilidade.
- `src/ECommerce.Shared`: abstrações compartilhadas de domínio, CQRS, eventos, resultados, idempotência, observabilidade e middleware comum.
- `src/ECommerce.Modules.Catalog`: domínio, aplicação, infraestrutura EF/Redis e endpoints de catálogo.
- `src/ECommerce.Modules.Inventory`: estoque, reservas, consumidores e persistência.
- `src/ECommerce.Modules.Orders`: pedidos, idempotência de criação, outbox compartilhado e consumidores.
- `src/ECommerce.Modules.Payments`: pagamentos fake, gateway fake, consumidores e persistência.
- `src/ECommerce.Modules.Users`: usuários, JWT, refresh token, RBAC e seed admin.
- `tests/ECommerce.UnitTests`: regras puras de domínio e mensagens.
- `tests/ECommerce.IntegrationTests`: API host, auth, health, ProblemDetails, Testcontainers opt-in.
- `tests/ECommerce.ArchitectureTests`: boundaries com NetArchTest e regra de nomes únicos de consumers Inbox.
- `tests/ECommerce.EndToEndTests`: checkout, idempotência, autorização e fluxo local de outbox.
- `docs/adr`: ADRs de arquitetura.
- `docs/api/ecommerce-api.http`: exemplos de API.
- `performance`: scripts k6 e resultados locais.
- `.github/workflows/ci.yml`: pipeline de CI.

## 3. Como ler o repositório primeiro, em ordem de aprendizado

Ordem recomendada para entender o projeto:

1. `README.md`: visão geral, stack, fluxos, trade-offs e como rodar.
2. `plano.md`: histórico resumido de fases e estado de implementação.
3. `docs/adr/*.md`: decisões arquiteturais declaradas.
4. `src/ECommerce.Shared`: entender os contratos comuns antes dos módulos.
5. `src/ECommerce.Modules.Catalog/Domain` e `Application`: módulo mais simples.
6. `src/ECommerce.Modules.Inventory/Domain/StockItems/StockItem.cs`: regra crítica de estoque.
7. `src/ECommerce.Modules.Orders/Domain/Orders/Order.cs` e `Application/Orders/OrderService.cs`: criação de pedido, captura de preço, idempotência e outbox.
8. `src/ECommerce.Modules.Payments`: pagamento assíncrono fake.
9. `src/ECommerce.Modules.Users`: autenticação, refresh token e RBAC.
10. `src/ECommerce.Api/Program.cs`: composição do monólito, mensageria, health checks e observabilidade.
11. `tests/ECommerce.ArchitectureTests/ModuleBoundaryTests.cs`: regras que protegem boundaries.
12. `tests/ECommerce.EndToEndTests`: fluxo realista em memória com outbox pump.
13. `performance/results.md`: resultados k6 e limitações do benchmark.

## 4. Metodologia usada para reconstruir o journal

Comandos e fontes usados:

- `Get-Content README.md`
- `Get-Content AGENTS.md` com fallback; resultado: `AGENTS.md not found`.
- `Get-ChildItem -Force`
- `Get-ChildItem -Recurse -Depth 3`
- `git config --global --add safe.directory C:/Users/alten/projects/ecommerce-modular-monolith`
- `git log --reverse --date=iso --pretty=format:"%h%x09%ad%x09%s"`
- `git show --stat --oneline --find-renames <commits>`
- `git show --format=fuller --patch <commits importantes>`
- `rg --files`
- `rg -n "\[Fact\]|\[Theory\]" tests`
- `dotnet format --verify-no-changes --no-restore`
- `dotnet build --configuration Release`
- `dotnet test --configuration Release --no-restore`
- `$env:RUN_TESTCONTAINERS='true'; dotnet test tests\ECommerce.IntegrationTests\ECommerce.IntegrationTests.csproj --configuration Release --no-restore`
- `docker compose config`
- `dotnet list package --include-transitive`

Observação operacional:

- O Git inicialmente recusou o histórico por `dubious ownership`. A causa observável foi que `.git` estava associado ao usuário local `CodexSandboxOffline`, enquanto a sessão atual era `alten`.
- Foi adicionado `safe.directory` global para permitir leitura do histórico. Isso não altera arquivos do repositório.

## 5. Premissas, fatos observáveis e inferências

Premissas:

- O placeholder `[STACK/VERSÃO]` foi interpretado como a stack real observável do repositório: `.NET 8`, ASP.NET Core 8, EF Core 8, PostgreSQL, Redis, RabbitMQ/MassTransit, Docker Compose e xUnit.
- A análise histórica se limita aos commits disponíveis no repositório local.
- Como o primeiro commit já adiciona praticamente todo o projeto, não há granularidade suficiente para reconstruir a ordem interna exata de implementação antes desse commit.

Fatos observáveis:

- Existem 10 commits no histórico analisado, de `445f1a2` até `5435e45`.
- O primeiro commit adiciona 238 arquivos e cerca de 11.054 linhas.
- Há 244 arquivos versionados, sendo 191 arquivos `.cs`.
- O projeto compila em Release sem warnings ou erros.
- A suíte padrão passa: 35 unit tests, 8 architecture tests, 7 integration tests executados, 1 integration test Testcontainers ignorado por padrão, 10 E2E tests.
- A suíte Testcontainers opt-in passa com Docker real: 8 integration tests, 0 falhas, 0 ignorados.
- `docker compose config` passa.
- `performance/results.md` registra k6 local via Docker: catálogo p95 20.12ms e checkout p95 25.68ms.

Inferências:

- O baseline parece ter sido criado como uma entrega ampla após uma fase de implementação acumulada, não como sequência de pequenos commits atômicos. Não há evidência suficiente para afirmar como as classes foram criadas internamente.
- Os commits posteriores sugerem endurecimento incremental: CI, documentação de blockers, seed admin, concorrência, observabilidade, Docker real, performance e correção de Inbox.
- A correção `5435e45` sugere que o fluxo assíncrono real revelou colisão de nomes no Inbox compartilhado. A evidência direta é a mudança de `nameof(...)` para nomes qualificados por módulo e o teste de arquitetura adicionado.

## 6. História cronológica da implementação, do primeiro ao último commit

### 445f1a2 - baseline amplo

O projeto nasce já como um monólito modular completo. O commit inicial adiciona solution, módulos, Shared Kernel, API, EF Core, migrations, Redis, RabbitMQ/MassTransit, Outbox, Inbox, idempotência, UI Razor Pages, CI, Docker, ADRs, testes e documentação.

Leitura mais simples e defensável:

- Este commit representa a consolidação de uma primeira grande fase, não uma evolução passo a passo capturada no Git.
- O objetivo era entregar um projeto demonstrável de ponta a ponta rapidamente, com vários conceitos arquiteturais já conectados.

Impacto:

- O repositório já começa com uma arquitetura rica.
- A história fina de TDD, refactors internos e decisões de microdesign não está preservada.

### 08149f5 - estabilização do CI

O pipeline muda `dotnet test --configuration Release --no-build` para `dotnet test --configuration Release --no-restore` e adiciona `docker compose config`.

Interpretação:

- O comando anterior dependia de artefatos de build de forma menos confiável para a matriz real do CI.
- A inclusão de `docker compose config` valida sintaxe e interpolação do Compose sem exigir subir containers.

### 9898af4 - registro de blockers de performance

Atualiza `performance/results.md` para registrar que k6 e Docker ainda não estavam disponíveis naquele momento.

Interpretação:

- Em vez de fingir resultados, o projeto documentou a limitação operacional. Isso é bom sinal de maturidade documental.

### 20d5126 - seed admin de desenvolvimento

Adiciona seed configurável de usuário Admin, configura Docker Compose com `SeedAdmin__Enabled=true`, adiciona endpoint de login admin no `.http` e teste de integração.

Problema provável:

- Sem Admin inicial, o fluxo demo ficaria bloqueado para criar produto e ajustar estoque.

Trade-off:

- É conveniente para demo/local.
- Não é apropriado como padrão de produção com senha em Compose.

### a0f4970 - concorrência de estoque e readiness

Adiciona teste unitário concorrente para 10 reservas de 1 unidade contra estoque 5, e adiciona check `outbox-worker` em readiness.

Problema provável:

- Demonstrar a regra crítica de não overselling.
- Mostrar que o worker de outbox está registrado como parte da prontidão operacional.

Limitação:

- O teste concorrente usa `lock` ao redor do aggregate. Ele valida a regra do aggregate sob chamadas concorrentes serializadas, mas não prova sozinho isolamento transacional real em banco. A proteção real depende também de concurrency token EF e do comportamento das transações.

### b5f90c3 - OTLP/Jaeger

Adiciona `TelemetryOptions`, pacote OTLP, configuração `Telemetry:OtlpEndpoint`, exportação OTLP opcional para traces e metrics, e Docker Compose apontando para Jaeger.

Problema provável:

- Console exporter é útil localmente, mas Jaeger dá material visual de tracing para demonstração.

Trade-off:

- Simples de configurar.
- Ainda não há dashboards Prometheus/Grafana nem instrumentação customizada profunda.

### eacda2c - readiness RabbitMQ com Docker real

Remove `AspNetCore.HealthChecks.Rabbitmq` e adiciona `RabbitMqTcpHealthCheck`.

Fato importante:

- O health check anterior era incompatível com `RabbitMQ.Client` 7 trazido pelo MassTransit, pois tentava carregar `RabbitMQ.Client.IModel`.

Decisão:

- Trocar por check TCP explícito no host/porta AMQP.

Trade-off:

- Evita incompatibilidade de pacote.
- Valida conectividade TCP, mas não autenticação, vhost, exchange ou capacidade real de publish/consume. O health check `masstransit-bus` complementa parte dessa lacuna.

### 5c45249 - performance k6 documentada

Registra resultados k6 locais via Docker:

- Catálogo: 1200 requests, 0 falhas, p95 20.12ms.
- Checkout command: 301 requests, 0 falhas, p95 25.68ms.

Interpretação:

- O projeto deixa de apenas ter scripts e passa a ter evidência de execução.

Limitação:

- O checkout k6 mede aceitação do comando, não confirmação assíncrona completa até pagamento/estoque final.

### c173f2e - sincronização documental

Remove textos obsoletos que diziam que E2E, Testcontainers, Docker e performance ainda seriam futuros.

Interpretação:

- Commit de higiene documental após validações reais.

### 5435e45 - correção de Inbox compartilhado

Troca `ConsumerName = nameof(...)` por nomes qualificados por módulo, como `Orders.StockReservedIntegrationEventConsumer` e `Payments.StockReservedIntegrationEventConsumer`.

Problema:

- Com Inbox compartilhado e constraint única `message_id + consumer_name`, dois consumers com o mesmo nome em módulos diferentes podiam ser tratados como duplicata do mesmo consumidor.

Impacto:

- Permite que o mesmo evento seja processado independentemente por Orders e Payments.
- Adiciona teste de arquitetura para garantir nomes únicos.

## 7. Timeline dos commits relevantes

| Commit | Data | Intenção provável | Mudança feita | Arquivos principais | Teste/verificação associada | Impacto arquitetural |
|---|---:|---|---|---|---|---|
| `445f1a2` | 2026-05-31 10:13 | Criar baseline demonstrável do monólito modular | Adiciona solution, módulos, API, EF, migrations, Docker, CI, ADRs, testes, UI, Outbox/Inbox | `ECommerce.sln`, `src/**`, `tests/**`, `README.md`, `docker-compose.yml` | Testes criados no próprio commit | Define arquitetura principal e boundaries |
| `08149f5` | 2026-05-31 10:15 | Tornar CI mais confiável | Ajusta comando de teste Release e adiciona `docker compose config` | `.github/workflows/ci.yml` | CI esperado | Aumenta confiança operacional |
| `9898af4` | 2026-05-31 10:16 | Documentar limitação local | Registra blockers de k6/Docker | `performance/results.md` | N/A | Evita documentação enganosa |
| `20d5126` | 2026-05-31 10:20 | Destravar fluxo demo Admin | Seed admin configurável e teste | `AdminUserSeeder.cs`, `DatabaseBootstrapper.cs`, `docker-compose.yml`, `AdminSeedTests.cs` | Integration test de seed | Facilita bootstrap local |
| `a0f4970` | 2026-05-31 10:22 | Provar não overselling no domínio | Teste concorrente e readiness do outbox-worker | `StockItemTests.cs`, `Program.cs` | Unit test concorrente | Fortalece regra crítica de estoque |
| `b5f90c3` | 2026-06-01 10:52 | Melhorar observabilidade | OTLP opcional e Jaeger no Compose | `TelemetryOptions.cs`, `Program.cs`, `docker-compose.yml` | Build/test/compose em histórico posterior | Aproxima operação real |
| `eacda2c` | 2026-06-01 11:07 | Corrigir readiness RabbitMQ real | Substitui health check incompatível por TCP check | `RabbitMqTcpHealthCheck.cs`, `Program.cs`, `.csproj` | Docker stack e `/health/ready` | Remove incompatibilidade com RabbitMQ.Client 7 |
| `5c45249` | 2026-06-01 11:14 | Registrar performance real | Atualiza resultados k6 | `performance/results.md`, `plano.md` | k6 via Docker | Evidência de benchmark local |
| `c173f2e` | 2026-06-01 11:17 | Sincronizar docs | Remove pendências obsoletas | `README.md`, `plano.md` | Revisão documental | Reduz divergência entre docs e realidade |
| `5435e45` | 2026-06-01 11:31 | Corrigir colisão Inbox | Consumer names qualificados e teste de arquitetura | consumers em Inventory/Orders/Payments, `ModuleBoundaryTests.cs` | Architecture test | Corrige bug de idempotência cross-module |

## 8. Decisão por decisão

### Modular Monolith em vez de microservices

O que foi feito:

- Um único host `ECommerce.Api`.
- Módulos como assemblies separados.
- Um banco PostgreSQL com schemas por módulo.

Por que provavelmente foi feito:

- Demonstrar boundaries de negócio sem custo operacional de microservices.

Alternativas:

- Microservices reais por módulo.
- Monólito em camadas sem projetos separados.

Alternativas não escolhidas:

- Microservices: maior complexidade de deploy, observabilidade, rede e consistência.
- Monólito simples: menos força para demonstrar boundaries.

Trade-offs:

- Bom para demo e evolução gradual.
- Ainda exige disciplina e testes de arquitetura para não virar acoplamento acidental.

### Shared Kernel controlado

O que foi feito:

- `ECommerce.Shared` contém `Result`, `Entity`, `AggregateRoot`, CQRS interfaces, integration events, outbox/inbox, idempotência e correlação.

Por que provavelmente foi feito:

- Reduzir duplicação em conceitos técnicos comuns.

Trade-off:

- Útil, mas há risco de virar "pasta comum de tudo". O teste `Shared_should_not_depend_on_modules` reduz parte desse risco.

### Schema por módulo

O que foi feito:

- `users`, `catalog`, `inventory`, `orders`, `payments`, `shared`.
- Um `DbContext` por módulo.

Por que provavelmente foi feito:

- Simular separação de propriedade de dados dentro de um banco único.

Trade-off:

- Simplifica operação.
- Não impede acesso indevido por SQL se alguém furar a disciplina; boundaries são protegidos no código e em testes, não pelo banco sozinho.

### Outbox compartilhado

O que foi feito:

- `shared.outbox_messages`.
- `OrdersDbContext` é dono das migrations de shared.
- Outros módulos mapeiam com `ExcludeFromMigrations`.
- Worker no host publica mensagens via `IEventBus`.

Por que provavelmente foi feito:

- Implementar publicação confiável sem transação distribuída.
- Simplificar operação no MVP.

Alternativas:

- Outbox por módulo.
- MassTransit EF outbox.
- Publicação direta no broker.

Trade-offs:

- Simples para demo.
- O worker usa `OrdersDbContext`, mesmo para mensagens produzidas por outros módulos, porque a tabela é compartilhada. Funciona, mas acopla o worker ao contexto de Orders como dono técnico da tabela.

### Inbox compartilhado

O que foi feito:

- `shared.inbox_messages` com constraint única `message_id + consumer_name`.
- Consumers verificam duplicidade antes de processar.
- Último commit corrige nomes de consumers para serem qualificados por módulo.

Por que provavelmente foi feito:

- Garantir idempotência em consumidores MassTransit.

Trade-off:

- Shared Inbox simplifica consulta e operação.
- Exige nomes únicos globais. Isso virou bug real corrigido em `5435e45`.

### Event-driven checkout

O que foi feito:

- Orders cria pedido e grava `OrderCreatedIntegrationEvent`.
- Inventory reserva estoque.
- Payments inicia após `StockReservedIntegrationEvent`.
- Orders confirma/rejeita conforme evento de pagamento.
- Inventory commita/libera estoque conforme pagamento.

Por que provavelmente foi feito:

- Demonstrar consistência eventual sem transações distribuídas.

Trade-off:

- Mais realista arquiteturalmente.
- Usuário precisa lidar com estados intermediários como `AwaitingStockReservation` e `AwaitingPayment`.

### JWT + refresh token + RBAC

O que foi feito:

- Users tem register/login/refresh/logout/me.
- Senha e refresh token são hasheados.
- Roles `Admin` e `Customer`.
- Seed admin para Docker/dev.

Trade-off:

- Bom para demo completa.
- Não é um sistema Identity completo de produção: faltam política robusta de senha, confirmação de email, rotação avançada, revogação distribuída e gestão operacional de secrets.

### Razor Pages simples

O que foi feito:

- UI server-rendered em `src/ECommerce.Api/Pages`.

Por que provavelmente foi feito:

- Demonstrar fluxo sem complexidade de SPA.

Trade-off:

- Simples e adequado ao objetivo.
- Não pretende ser experiência frontend rica.

### Observabilidade

O que foi feito:

- Serilog.
- Correlation ID.
- OpenTelemetry console + OTLP opcional.
- Jaeger no Compose.
- Health checks liveness/readiness.

Trade-off:

- Boa base.
- Ainda faltam métricas de negócio, dashboards e tracing mais detalhado de consumers/outbox.

## 9. Prós e contras das decisões arquiteturais importantes

Prós:

- Boundaries explícitos por projetos e namespaces.
- Arquitetura fácil de explicar em entrevista.
- Domain rules importantes vivem em aggregates: `Product`, `StockItem`, `Order`, `Payment`, `User`.
- Fluxo assíncrono representa bem consistência eventual.
- Outbox/Inbox/idempotência são temas avançados e testados.
- Testes de arquitetura ajudam a proteger o desenho.
- Docker Compose torna a stack demonstrável localmente.

Contras:

- Primeiro commit é grande demais para mostrar evolução incremental limpa.
- `Program.cs` concentra muita composição de infraestrutura.
- Shared Outbox/Inbox simplifica, mas cria acoplamento operacional.
- Teste concorrente de estoque no domínio não substitui teste transacional concorrente real em PostgreSQL.
- Seed admin com senha explícita é apenas para dev/demo.
- CI não executa Testcontainers opt-in nem k6 por padrão.

## 10. Problemas enfrentados no caminho

Problemas observáveis:

- Comando de CI ajustado em `08149f5`.
- k6 e Docker inicialmente indisponíveis, documentados em `9898af4`.
- Necessidade de seed Admin para destravar fluxo demo, resolvida em `20d5126`.
- Health check RabbitMQ incompatível com `RabbitMQ.Client` 7, resolvido em `eacda2c`.
- Colisão de `ConsumerName` no Inbox compartilhado, resolvida em `5435e45`.
- Documentação ficou obsoleta em alguns pontos e foi sincronizada em `c173f2e`.

Inferência:

- O projeto cresceu organicamente depois do baseline: após validar em ambiente real, surgiram problemas de operação e de idempotência que os testes iniciais não capturavam completamente.

## 11. Como os testes evoluíram ao longo do projeto

No baseline `445f1a2`, já existiam:

- Unit tests de domínio.
- Integration tests com `WebApplicationFactory`.
- Architecture tests com NetArchTest.
- End-to-end tests com outbox pump local.
- Testcontainers opt-in.
- Testes de idempotência e autorização.

Depois do baseline:

- `20d5126`: adiciona `AdminSeedTests`.
- `a0f4970`: adiciona teste concorrente de estoque.
- `5435e45`: adiciona regra de arquitetura para nomes únicos de consumers Inbox.

Resultado atual:

- Unit tests: 35.
- Architecture tests: 8.
- Integration tests padrão: 7 executados + 1 skip Testcontainers.
- Integration tests com `RUN_TESTCONTAINERS=true`: 8 executados.
- E2E tests: 10.

## 12. Onde há sinais reais de TDD

Há sinais parciais:

- Commits `a0f4970` e `5435e45` adicionam testes próximos a problemas específicos.
- `5435e45` é o melhor indício de teste como prevenção de regressão: corrige bug de nomes no Inbox e adiciona teste de arquitetura para impedir repetição.

## 13. Quando não há evidência de TDD

Não há evidência suficiente para afirmar TDD no baseline.

Motivo:

- O primeiro commit adiciona implementação e testes juntos em massa.
- Não há commits anteriores mostrando teste falhando antes da implementação.

Leitura honesta:

- A maior parte dos testes do baseline parece ter sido adicionada junto ou depois da implementação, como cobertura de comportamento e arquitetura.
- Os commits posteriores mostram melhoria orientada por validação, mas não provam TDD estrito.

## 14. Quais testes protegem quais decisões

- `tests/ECommerce.UnitTests/Catalog/ProductTests.cs`: regras de produto, preço e status ativo/inativo.
- `tests/ECommerce.UnitTests/Inventory/StockItemTests.cs`: estoque negativo, reserva, liberação, commit e overselling.
- `tests/ECommerce.UnitTests/Orders/OrderTests.cs`: criação de pedido, captura de preço e transições de status.
- `tests/ECommerce.UnitTests/Payments/PaymentTests.cs`: pending, approve/reject e duplicidade.
- `tests/ECommerce.UnitTests/Users/UserTests.cs`: email, role e refresh token.
- `tests/ECommerce.UnitTests/Messaging/*`: transições de Outbox/Inbox.
- `tests/ECommerce.ArchitectureTests/ModuleBoundaryTests.cs`: boundaries entre módulos, camadas e nomes únicos de consumers.
- `tests/ECommerce.IntegrationTests/UsersApiTests.cs`: register/login e proteção auth.
- `tests/ECommerce.IntegrationTests/CatalogApiTests.cs`: RBAC em catálogo.
- `tests/ECommerce.IntegrationTests/HealthEndpointTests.cs`: health/correlation.
- `tests/ECommerce.IntegrationTests/ProblemDetailsTests.cs`: contrato ProblemDetails.
- `tests/ECommerce.IntegrationTests/AdminSeedTests.cs`: seed admin.
- `tests/ECommerce.IntegrationTests/DependencyContainerTests.cs`: PostgreSQL, Redis, RabbitMQ e migrations com Testcontainers.
- `tests/ECommerce.EndToEndTests/CheckoutEndToEndTests.cs`: checkout feliz, falta de estoque e pagamento rejeitado.
- `tests/ECommerce.EndToEndTests/ApiIdempotencyEndToEndTests.cs`: idempotência de API.
- `tests/ECommerce.EndToEndTests/ConsumerIdempotencyEndToEndTests.cs`: duplicidade de consumer.
- `tests/ECommerce.EndToEndTests/SecurityEndToEndTests.cs`: ownership e autorização.

## 15. Mapa das boundaries atuais do projeto

Host:

- `ECommerce.Api` referencia todos os módulos e `Shared`.
- Compõe DI, middleware, endpoints, MassTransit e workers.

Shared:

- Não referencia módulos.
- Contém contratos e infraestrutura comum de baixo nível.

Módulos:

- Cada módulo segue aproximadamente `Domain`, `Application`, `Infrastructure`, `Presentation`.
- Modules não referenciam diretamente outros modules.
- Comunicação cross-module ocorre por contratos em `Shared`, integration events e interfaces como `IProductCatalog`.

Persistência:

- Cada módulo possui `DbContext` próprio.
- Schemas separados por módulo.
- Tabelas `shared` mapeadas por alguns módulos com `ExcludeFromMigrations`.

Regras de negócio:

- Regras invariantes vivem nos aggregates.
- Orquestração de caso de uso vive nos services de aplicação.
- Endpoints traduzem HTTP para aplicação e aplicam auth/validação.

## 16. Checklist de boundaries para futuras features

Antes de adicionar uma feature:

- Ela pertence a qual módulo?
- O domínio precisa de novo aggregate ou cabe em aggregate existente?
- O módulo precisa falar com outro módulo? Se sim, use contrato em `Shared` ou integration event.
- Não injete `DbContext` de outro módulo.
- Não referencie `Infrastructure` de outro módulo.
- Não coloque regra de negócio no endpoint.
- Use `Result`/`Error` para falhas esperadas.
- Se houver comando POST sensível, avaliar `Idempotency-Key`.
- Se houver consumer, definir `ConsumerName` qualificado por módulo.
- Se publicar evento, gravar na Outbox na mesma transação local.
- Se consumir evento, registrar Inbox.
- Adicionar teste unitário de domínio, integração se tocar API/DI, E2E se tocar fluxo, e arquitetura se criar nova regra de boundary.

## 17. Como adicionar a próxima feature seguindo a arquitetura atual

Exemplo: módulo de desconto simples.

1. Criar ou estender módulo adequado, por exemplo `ECommerce.Modules.Discounts` se for contexto novo.
2. Criar domínio puro com aggregate/value objects.
3. Criar contratos de aplicação e validators.
4. Criar `DbContext` com schema próprio.
5. Criar endpoints em `Presentation/Endpoints`.
6. Criar `Module.cs` com `AddDiscountsModule` e `MapDiscountsModuleEndpoints`.
7. Registrar módulo em `ECommerce.Api/Program.cs`.
8. Se Orders precisar de desconto, evitar referência direta: usar contrato compartilhado ou evento.
9. Adicionar migrations.
10. Adicionar testes unitários, integração, arquitetura e E2E conforme impacto.
11. Atualizar README/ADR se a decisão alterar arquitetura.

## 18. Onde a arquitetura atual é simples de propósito

- Um único deploy.
- Um banco PostgreSQL único.
- UI Razor Pages simples, sem SPA.
- Gateway de pagamento fake.
- Shared Outbox/Inbox.
- Health check RabbitMQ TCP em vez de verificação profunda de broker.
- k6 mede endpoints principais, não uma suíte extensa de carga.
- Sem Kubernetes, service mesh, gateway de API ou dashboards complexos.

Essas simplificações são coerentes com o objetivo de demonstrar arquitetura sem transformar o projeto em operação de microservices.

## 19. Onde a solução atual não seria suficiente em produção

- Segredo JWT e senha admin estão em configuração de demo; produção exigiria secret manager.
- Não há confirmação de email, MFA, política avançada de senha ou lockout.
- Outbox worker não usa locking pessimista/claim robusto para múltiplas instâncias.
- O health check RabbitMQ TCP não prova publish/consume completo.
- Testes Testcontainers não rodam no CI por padrão.
- Não há observabilidade de negócio suficiente: métricas de pedidos confirmados, falhas de estoque, retries e latência de eventos.
- Não há dead-letter/reprocessamento operacional documentado em profundidade.
- Não há paginação robusta/limites explícitos em todos os endpoints de leitura.
- Não há migração/rollback de banco em pipeline real.
- Não há política de retenção/limpeza para Outbox, Inbox e idempotency records.

## 20. Limites técnicos, riscos e dívidas conhecidos

Riscos importantes:

- `OutboxPublisherBackgroundService` usa `OrdersDbContext` como contexto de acesso à tabela compartilhada; isso funciona, mas torna Orders dono técnico de uma preocupação compartilhada.
- Concorrência de estoque depende de EF concurrency token e transações; há teste de domínio concorrente, mas falta teste de múltiplas transações PostgreSQL competindo no mesmo produto.
- `Program.cs` está grande e mistura composição de módulos, MassTransit, health, auth e telemetry.
- `MassTransitHostOptions.WaitUntilStarted = false` melhora startup, mas pode aceitar app pronto antes de broker totalmente disponível; readiness mitiga parcialmente.
- O CI não executa k6 nem Testcontainers por padrão.
- Alguns pacotes transitivos são antigos por herança de bibliotecas, embora os checks executados não tenham reportado falha.

## 21. Resultado das revisões de qualidade

Revisão estrutural:

- Sem achados bloqueantes.
- Boundaries estão protegidos por testes.
- Domain não depende de Infrastructure/Presentation.
- Endpoints não acessam Persistence diretamente.
- Shared não depende de módulos.

Revisão específica ASP.NET Core:

- Usa `WebApplicationBuilder` moderno.
- `UseAuthentication()` vem antes de `UseAuthorization()`.
- Swagger é limitado a Development.
- ProblemDetails está configurado.
- Health checks separados por tags `live` e `ready`.
- Razor Pages e Minimal APIs coexistem de forma simples.

Observações:

- `Program.cs` cresceu além do ideal e poderia ser quebrado em extension methods por tema.
- Não há uso de forwarded headers, HTTPS redirection ou HSTS; isso é aceitável para demo local, mas seria necessário revisar em produção.

Checks executados nesta análise:

- `dotnet format --verify-no-changes --no-restore`: passou.
- `dotnet build --configuration Release`: passou com 0 warnings e 0 erros.
- `dotnet test --configuration Release --no-restore`: passou.
- `RUN_TESTCONTAINERS=true dotnet test tests\ECommerce.IntegrationTests\ECommerce.IntegrationTests.csproj --configuration Release --no-restore`: passou.
- `docker compose config`: passou.

## 22. Ajustes recomendados

### Bloqueantes

Nenhum bloqueante encontrado no estado atual analisado.

### Importantes

- Executar Testcontainers no CI, ao menos em job separado.
- Adicionar teste de concorrência real com PostgreSQL para reserva do mesmo estoque em transações paralelas.
- Melhorar o Outbox worker para cenário multi-instância com claim/lock de mensagens, evitando que duas instâncias processem a mesma mensagem.
- Adicionar limpeza/retention para Outbox, Inbox e idempotency records.
- Mover secrets de demo para documentação clara e usar secret manager em ambiente não local.

### Melhorias futuras

- Extrair configuração de `Program.cs` para extension methods: `AddMessaging`, `AddTelemetry`, `AddHealth`, `AddAuth`.
- Adicionar métricas de negócio e dashboards.
- Adicionar DLQ/reprocessamento operacional documentado.
- Adicionar teste de contrato para mensagens de integração.
- Rodar k6 no CI ou em workflow manual.

### Puramente estéticos ou opcionais

- Remover `.github/workflows/.gitkeep`, já que `ci.yml` existe.
- Adicionar diagramas Mermaid também em arquivos separados dentro de `docs/diagrams`.
- Padronizar nomes de endpoints de route groups com trailing slash, se desejado.

## 23. Resultado final do projeto no último commit analisado

No commit `5435e45`, o projeto está em bom estado para o objetivo declarado: demonstrar um e-commerce modular monolith com arquitetura, consistência eventual, event-driven design, Outbox, Inbox, idempotência, testes e observabilidade.

Evidências principais:

- Solution .NET 8 organizada por host, Shared e módulos.
- Módulos com boundaries claras e testes de arquitetura.
- Fluxo de checkout assíncrono implementado.
- PostgreSQL, Redis, RabbitMQ e Jaeger no Docker Compose.
- API versionada em `/api/v1`.
- Swagger em Development.
- UI server-rendered simples.
- JWT, refresh token, RBAC e seed admin.
- Outbox/Inbox com correção de nomes de consumers.
- Testes unitários, integração, arquitetura, E2E e Testcontainers.
- k6 documentado com resultados locais.
- README, ADRs e `.http` disponíveis.

Limitação histórica final:

- Como o primeiro commit já contém quase todo o projeto, este journal consegue reconstruir bem o estado final, os ajustes posteriores e as decisões documentadas, mas não consegue provar a ordem exata de implementação interna antes do baseline. Não há evidência suficiente no histórico para afirmar isso com certeza.

## Addendum: local readiness validation

On 2026-07-12, the repository was validated again with its real Docker
dependencies. Release build, formatting, unit, architecture, integration, E2E,
and opt-in Testcontainers checks passed. The complete local API flow covered a
stock adjustment, a rejected-payment order, and a confirmed order with an
approved payment and committed inventory.

The verification identified a startup readiness race: Compose started API after
RabbitMQ container creation, but before AMQP was ready. The Compose file now
waits for PostgreSQL, Redis and RabbitMQ health checks. A clean restart then
returned HTTP 200 for `/health/ready` and started the MassTransit bus without
connection failures.

Detailed commands and observed results are recorded in
`docs/local-run-evidence.md`.
