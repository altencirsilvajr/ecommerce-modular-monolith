# Local Run Evidence

## Purpose

This document records a real local execution of the E-commerce Modular
Monolith laboratory. It demonstrates that the complete stack can start, that
the asynchronous checkout flow works with real dependencies, and that the
validation can be reproduced by a student.

## Verified on 2026-07-12

Environment:

- Windows PowerShell
- .NET SDK `8.0.421`
- Docker Desktop and Docker Compose
- Project revision `5435e45` before the readiness/documentation commits below

The Banking API laboratory was already running locally, and default broker
ports were occupied by other work. The E-commerce stack was started with
isolated host ports while preserving the normal internal Docker network ports.

```powershell
$env:API_HTTP_PORT='16000'
$env:POSTGRES_PORT='16432'
$env:REDIS_PORT='17379'
$env:RABBITMQ_PORT='17673'
$env:RABBITMQ_MANAGEMENT_PORT='17674'
$env:JAEGER_UI_PORT='17686'
$env:OTLP_GRPC_PORT='14317'
$env:OTLP_HTTP_PORT='14318'
docker compose up --build -d
```

Running services:

| Service | Host endpoint | Result |
|---|---|---|
| API | `http://localhost:16000` | Running |
| PostgreSQL | `localhost:16432` | Healthy |
| Redis | `localhost:17379` | Healthy |
| RabbitMQ AMQP | `localhost:17673` | Healthy |
| RabbitMQ management | `http://localhost:17674` | Running |
| Jaeger | `http://localhost:17686` | Running |

The following endpoints returned HTTP 200:

```powershell
Invoke-WebRequest http://localhost:16000/health/live
Invoke-WebRequest http://localhost:16000/health/ready
Invoke-WebRequest http://localhost:16000/swagger/v1/swagger.json
```

## Business Flow Evidence

The local flow used the development-seeded admin account, created a product,
adjusted stock with an idempotency key, registered customers, and submitted
checkout commands through the HTTP API.

Observed outcomes:

| Scenario | Observed result |
|---|---|
| Rejected payment path | Stock reserved, payment rejected, order reached `Rejected`, and stock was released |
| Approved payment path | Order reached `Confirmed`, payment reached `Approved` |
| Approved order stock | `2` available and `0` reserved after confirmation |
| Outbox | `14` messages in `Processed` status |
| Orders table | Confirmed and rejected terminal states persisted |

The fake gateway deliberately uses the order id as one of its deterministic
approval inputs. A rejected payment is therefore an expected branch of the
laboratory, not a runtime failure.

## Startup Readiness Improvement

The first Compose startup exposed a real readiness race: API started after
container creation but before RabbitMQ accepted AMQP connections. This produced
an initial `503` from `/health/ready` and MassTransit reconnect logs.

`docker-compose.yml` now defines health checks for PostgreSQL, Redis and
RabbitMQ, and starts API only after those services are healthy. A clean restart
then produced healthy dependencies, HTTP 200 from readiness, and `Bus started`
without connection-failure logs.

## Code Quality Verification

| Check | Result |
|---|---|
| `dotnet build --configuration Release --no-restore` | Passed, 0 warnings and 0 errors |
| `dotnet format --verify-no-changes --no-restore` | Passed |
| Default test suite | 35 unit, 8 architecture, 7 integration, 10 E2E passed; 1 Docker-dependent integration test skipped by default |
| Testcontainers integration suite | 8 passed with PostgreSQL, Redis and RabbitMQ |
| `docker compose config --quiet` | Passed |

## Re-run Checklist

```powershell
dotnet restore
dotnet build --configuration Release --no-restore
dotnet format --verify-no-changes --no-restore
dotnet test --configuration Release --no-restore
$env:RUN_TESTCONTAINERS='true'
dotnet test tests/ECommerce.IntegrationTests/ECommerce.IntegrationTests.csproj --configuration Release --no-restore
```

Use `docker compose ps` to inspect the stack. Stop it with `docker compose down`
when finished; the named PostgreSQL volume is retained.
