# plano.md - E-commerce Modular Monolith em ASP.NET Core

Este repositório segue o plano aprovado para construir um E-commerce Modular Monolith em .NET 8.

## Fase atual

Fase inicial:

- estrutura da solution;
- projetos por módulo;
- shared kernel controlado;
- domínio puro dos módulos principais;
- testes unitários de regras de negócio.

Fase Users iniciada:

- UsersDbContext com schema `users`;
- cadastro e login;
- refresh token e logout;
- JWT Bearer e policies RBAC;
- seed configuravel do primeiro Admin para ambiente Docker/dev;
- endpoints `/api/v1/users/*`.

Fase Catalog iniciada:

- CatalogDbContext com schema `catalog`;
- endpoints públicos de consulta;
- endpoints de escrita protegidos por policy `AdminOnly`;
- cache Redis para lista e produto por id;
- invalidação de cache em criação, atualização, ativação e desativação.

Fase Inventory iniciada:

- InventoryDbContext com schema `inventory`;
- consulta de estoque por produto;
- ajuste manual de estoque protegido por `AdminOnly`;
- reservas persistíveis e idempotentes no domínio;
- token de concorrência `Version` preparado no mapeamento EF.

Fase Orders iniciada:

- OrdersDbContext com schema `orders`;
- criação de pedido autenticada;
- captura de nome e preço de produto no momento da compra;
- consulta de pedido com ownership authorization;
- listagem de pedidos do cliente autenticado.

Fase Payments iniciada:

- PaymentsDbContext com schema `payments`;
- FakePaymentGateway determinístico;
- criação idempotente de pagamento por `orderId`;
- consulta de pagamento por pedido.

Fase Outbox iniciada:

- modelo `OutboxMessage` e status `Pending/Processing/Processed/Failed`;
- mapeamento `shared.outbox_messages`;
- criação de pedido grava `OrderCreatedIntegrationEvent` na Outbox;
- worker inicial processa mensagens pendentes via `IEventBus`.

Fase Inbox/consumers iniciada:

- modelo `InboxMessage` e status `Processing/Processed/Failed`;
- mapeamento `shared.inbox_messages`;
- consumers idempotentes para Inventory, Orders e Payments;
- dispatcher local para processar eventos do checkout dentro do modular monolith.

Fase RabbitMQ/MassTransit iniciada:

- `RabbitMqEventBus` publica mensagens da Outbox via MassTransit;
- consumers MassTransit no host delegam para consumers idempotentes dos módulos;
- configuração RabbitMQ adicionada em `appsettings.json`.

Fase UI iniciada:

- Razor Pages habilitado no host;
- layout server-rendered simples;
- páginas `/`, `/login`, `/register`, `/catalog`, `/catalog/{productId}`, `/checkout`, `/orders` e `/orders/{orderId}`;
- validação visual básica feita no browser para `/` e `/register`.

Fase Observabilidade iniciada:

- middleware `X-Correlation-ID` compartilhado;
- correlation id propagado para logs, tracing tags e Outbox inicial de Orders;
- `ProblemDetails` configurado no host para excecoes nao tratadas;
- falhas de dominio retornam `application/problem+json` com `type`, `title`, `status`, `detail` e `traceId`;
- Serilog configurado no host;
- OpenTelemetry traces/metrics para ASP.NET Core com exporter console;
- exporter OTLP opcional configurado por `Telemetry:OtlpEndpoint`;
- Docker Compose aponta OTLP para Jaeger em `http://jaeger:4317`;
- health checks `/health/live` e `/health/ready`;
- readiness valida PostgreSQL, Redis, RabbitMQ e registro do worker de Outbox.

Fase Testes avançados iniciada:

- testes de arquitetura com NetArchTest;
- regra impedindo referência direta entre módulos;
- regra protegendo Domain contra Infrastructure/Presentation;
- regra impedindo endpoints de dependerem diretamente de Persistence;
- regra impedindo Presentation de depender de EF Core;
- regra impedindo Application/Infrastructure de dependerem de Presentation;
- regra garantindo DbContexts apenas em namespaces `Infrastructure.Persistence`;
- base de testes de integração com `WebApplicationFactory`;
- testes de integração para health/correlation id, Users register/login/auth protection e Catalog RBAC.
- teste de integração para contrato `ProblemDetails`.

Fase CI/Docker iniciada:

- `src/ECommerce.Api/Dockerfile`;
- `.dockerignore`;
- `docker-compose.yml` com API, PostgreSQL, Redis, RabbitMQ e Jaeger;
- portas do Compose parametrizaveis por variaveis de ambiente para evitar conflito local;
- workflow `.github/workflows/ci.yml` com restore, build, format check, test e docker build;
- `docker compose config` validado localmente;
- `docker info` validado com Docker Desktop ativo;
- `docker compose build` validado localmente;
- stack Docker validada com health checks `/health/live` e `/health/ready`;
- health check RabbitMQ explicito via conectividade TCP para evitar incompatibilidade com `RabbitMQ.Client` 7.

E2E completo, performance e documentação final serão adicionados em fases posteriores.

Fase Documentacao/Performance iniciada:

- ADRs `0001` a `0010` adicionados em `docs/adr`;
- README reestruturado com secoes obrigatorias, diagramas Mermaid, trade-offs e future improvements;
- scripts k6 iniciais para catalogo e checkout;
- `performance/results.md` com metas, instrucoes e resultados locais;
- teste k6 de catalogo executado via Docker contra stack real com p95 20.12ms e 0 falhas;
- teste k6 de checkout executado via Docker contra stack real com p95 25.68ms e 0 falhas.

E2E completo e testes com Testcontainers ainda serao adicionados em fases posteriores.

Fase E2E iniciada:

- `ECommerce.EndToEndTests` com `WebApplicationFactory`;
- bancos in-memory por modulo e cache em memoria para validar o host sem Docker;
- outbox pump local chamando consumers reais;
- checkout feliz confirma pedido, aprova pagamento e commita estoque;
- falta de estoque cancela pedido sem iniciar pagamento;
- pagamento recusado rejeita pedido e libera estoque;
- consumer duplicado de `OrderCreatedIntegrationEvent` reserva estoque apenas uma vez;
- teste unitario adicional cobre protecao contra overselling em multiplas reservas.

Testcontainers reais, migrations/bootstrap e idempotencia de API ainda serao adicionados em fases posteriores.

Fase Banco/Testcontainers iniciada:

- migrations iniciais geradas para Users, Catalog, Inventory, Orders e Payments;
- factories `IDesignTimeDbContextFactory` por modulo;
- `OrdersDbContext` e dono das migrations de `shared.outbox_messages` e `shared.inbox_messages`;
- Inventory/Payments usam Outbox/Inbox compartilhados com `ExcludeFromMigrations`;
- bootstrap `Database:AutoMigrate` no host;
- `docker-compose.yml` ativa `Database__AutoMigrate=true` para a API;
- teste Testcontainers opt-in sobe PostgreSQL, Redis e RabbitMQ e aplica migrations dos modulos em PostgreSQL;
- `RUN_TESTCONTAINERS=true` habilita esses testes em ambientes com Docker;
- suite Testcontainers validada localmente com Docker real.

Fase Idempotencia de API iniciada:

- `shared.idempotency_records` modelado em `ECommerce.Shared`;
- `OrdersDbContext` e dono da migration da tabela compartilhada de idempotencia;
- Inventory mapeia idempotencia compartilhada com `ExcludeFromMigrations`;
- `POST /api/v1/orders` exige `Idempotency-Key`;
- `POST /api/v1/inventory/products/{productId}/adjust` exige `Idempotency-Key`;
- mesma chave com mesmo payload retorna a resposta armazenada;
- mesma chave com payload diferente retorna conflito;
- testes E2E cobrem criacao idempotente de pedido e ajuste idempotente de estoque;
- validado com `dotnet format --verify-no-changes --no-restore`, `dotnet build` e `dotnet test`.

Fase Seguranca/Testes de autorizacao iniciada:

- teste E2E garante que `Customer` nao ajusta estoque;
- teste E2E garante que `Customer` nao consulta pedido de outro cliente;
- teste E2E garante que `Admin` consegue consultar pedido administrativo;
- teste de integracao garante seed configuravel do primeiro Admin;
- teste unitario concorrente garante que 10 reservas de 1 unidade contra estoque 5 resultam em 5 sucessos e 5 falhas sem overselling;
- validado com `dotnet format --verify-no-changes --no-restore`, `dotnet build` e `dotnet test`.

Fase Validacao iniciada:

- pacote `FluentValidation` adicionado;
- validators para Users register/login/refresh/logout;
- validators para Catalog create/update product;
- validator para Inventory adjust stock;
- validator para Orders create order;
- endpoints retornam `ValidationProblem` para payloads invalidos;
- teste de integracao cobre `application/problem+json` para validacao;
- validado com `dotnet format --verify-no-changes --no-restore`, `dotnet build` e `dotnet test`.

Execucao real de Docker/Testcontainers e performance ainda sera adicionada em fases posteriores.
