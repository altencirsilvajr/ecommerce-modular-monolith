# E-commerce Modular Monolith

## Overview

E-commerce Modular Monolith built with ASP.NET Core 8 to demonstrate senior backend engineering practices: modular architecture, DDD, CQRS, domain events, integration events, transactional outbox, inbox pattern, Redis caching, RabbitMQ messaging, PostgreSQL schemas per module, integration testing and observability.

Current implementation includes module structure, Shared Kernel, domain models, EF Core contexts, JWT auth, RBAC, Catalog cache, Inventory/Orders/Payments flows, API idempotency, Outbox/Inbox models, MassTransit/RabbitMQ publishing, Razor Pages UI, observability, architecture tests, integration test base, Docker and CI.

## Business Flow

The main checkout flow creates an order, reserves stock asynchronously, processes a fake payment and confirms or rejects the order based on inventory and payment outcomes.

## Tech Stack

- .NET 8 and ASP.NET Core Minimal APIs
- Razor Pages for a simple server-rendered UI
- EF Core and PostgreSQL
- Redis for Catalog cache
- RabbitMQ and MassTransit
- FluentValidation for request validation
- Serilog and OpenTelemetry
- xUnit, FluentAssertions, NetArchTest and WebApplicationFactory
- Docker Compose and GitHub Actions

## Why Modular Monolith?

This project uses a modular monolith architecture to keep deployment simple while preserving clear module boundaries. It can evolve to microservices later if business and operational needs justify the complexity.

## Architecture

The API host composes independent modules. Modules own their domain, application services, persistence and endpoints. Cross-module interaction goes through shared contracts and integration events, not direct infrastructure references.

## Module Boundaries

- `ECommerce.Api` hosts the app and composes modules.
- `ECommerce.Shared` contains small shared abstractions and contracts.
- `Catalog` owns products and product cache.
- `Inventory` owns available, reserved and committed stock behavior.
- `Orders` owns checkout order state.
- `Payments` owns fake asynchronous payment processing.
- `Users` owns authentication, roles and refresh tokens.

## System Design Diagram

```mermaid
flowchart TD
    Client["Client/UI"] --> API["ECommerce.Api"]
    API --> Users["Users Module"]
    API --> Catalog["Catalog Module"]
    API --> Orders["Orders Module"]
    API --> Inventory["Inventory Module"]
    API --> Payments["Payments Module"]
    Users --> PG[("PostgreSQL")]
    Catalog --> PG
    Orders --> PG
    Inventory --> PG
    Payments --> PG
    Catalog --> Redis[("Redis Cache")]
    Orders --> Outbox[("Outbox")]
    Inventory --> Outbox
    Payments --> Outbox
    OutboxWorker["Outbox Publisher"] --> RabbitMQ[("RabbitMQ")]
    RabbitMQ --> InventoryConsumer["Inventory Consumers"]
    RabbitMQ --> PaymentConsumer["Payment Consumers"]
    RabbitMQ --> OrderConsumer["Order Consumers"]
    InventoryConsumer --> Inbox[("Inbox")]
    PaymentConsumer --> Inbox
    OrderConsumer --> Inbox
```

## Checkout Flow

```mermaid
sequenceDiagram
    participant Customer
    participant Orders
    participant Outbox
    participant RabbitMQ
    participant Inventory
    participant Payments

    Customer->>Orders: POST /api/v1/orders
    Orders->>Orders: Create order as AwaitingStockReservation
    Orders->>Outbox: Save OrderCreatedIntegrationEvent
    Orders-->>Customer: Accepted
    Outbox->>RabbitMQ: Publish OrderCreatedIntegrationEvent
    RabbitMQ->>Inventory: Consume OrderCreatedIntegrationEvent
    Inventory->>Inventory: Reserve stock
    Inventory->>Outbox: Save StockReservedIntegrationEvent
    Outbox->>RabbitMQ: Publish StockReservedIntegrationEvent
    RabbitMQ->>Orders: Consume StockReservedIntegrationEvent
    RabbitMQ->>Payments: Consume StockReservedIntegrationEvent
    Payments->>Payments: Process fake payment
    Payments->>Outbox: Save PaymentApprovedIntegrationEvent
    Outbox->>RabbitMQ: Publish PaymentApprovedIntegrationEvent
    RabbitMQ->>Orders: Consume PaymentApprovedIntegrationEvent
    Orders->>Orders: Confirm order
```

## Event Flow

Important integration events: `OrderCreatedIntegrationEvent`, `StockReservedIntegrationEvent`, `StockReservationFailedIntegrationEvent`, `PaymentApprovedIntegrationEvent`, `PaymentRejectedIntegrationEvent`, `OrderConfirmedIntegrationEvent` and `OrderCancelledIntegrationEvent`.

## Database Design

The design uses one PostgreSQL database with schemas per module: `users`, `catalog`, `inventory`, `orders`, `payments` and `shared`.

Each module has its own EF Core `DbContext` and initial migration. `OrdersDbContext` owns the shared Outbox/Inbox tables for migrations; Inventory and Payments map those tables for runtime usage but exclude them from their migrations.

## Outbox and Inbox Strategy

State changes write integration events to the Outbox in the same local transaction. A background publisher sends pending messages to RabbitMQ. Consumers record processed messages in the Inbox to ignore duplicates.

Inbox consumer names are module-qualified, so the same integration event can be handled independently by multiple modules without being mistaken for a duplicate delivery.

## API Idempotency

`POST /api/v1/orders` and `POST /api/v1/inventory/products/{productId}/adjust` require an `Idempotency-Key` header. The same key with the same payload returns the previously stored response, while the same key with a different payload returns `409 Conflict`.

## Consistency Model

The system avoids distributed transactions. Each module commits its own local transaction and publishes integration events through the transactional outbox. Other modules react asynchronously and update their own state. This introduces eventual consistency, handled through explicit order states, idempotent consumers and inbox tracking.

## Authentication and Authorization

Users uses JWT Bearer tokens, refresh tokens and roles. `Admin` can manage products and stock, while `Customer` creates and views their own orders.

Docker Compose enables a development-only seeded admin user: `admin@test.com` / `Password123!`.

Authorization tests cover customer rejection on stock adjustment, ownership protection for order reads and administrative order access.

## Caching Strategy

Catalog reads use Redis keys for product lists and product details. PostgreSQL remains the source of truth, and cache entries are invalidated on product changes.

## Observability

- `X-Correlation-ID` accepted and returned.
- Correlation id flows into logs, tracing tags and initial Orders outbox events.
- Invalid requests and domain failures are returned as `application/problem+json`.
- Serilog request logging is enabled.
- OpenTelemetry traces and metrics are exported to the console locally and can be exported through OTLP when `Telemetry:OtlpEndpoint` is configured.
- Docker Compose points OTLP export to Jaeger at `http://jaeger:4317`; the Jaeger UI is exposed at `http://localhost:16686`.
- `/health/live` checks process liveness.
- `/health/ready` checks PostgreSQL, Redis, RabbitMQ and Outbox worker registration.

## Testing Strategy

- Unit tests cover pure domain rules, including sequential and concurrent overselling protection at aggregate level.
- Architecture tests validate module boundaries, layer direction, endpoint persistence isolation and DbContext placement.
- Integration tests validate API host behavior, auth, ProblemDetails, correlation id and Catalog RBAC with `WebApplicationFactory`.
- End-to-end tests validate happy checkout, insufficient stock cancellation, rejected payment stock release, duplicate consumer idempotency, API idempotency and authorization ownership with a local outbox pump.
- Testcontainers-backed integration validates PostgreSQL, Redis and RabbitMQ startup and applies module migrations when `RUN_TESTCONTAINERS=true`.
- Performance tests validate Catalog reads and checkout command latency with k6.

## Performance Considerations

Performance scripts live under `performance/`. Targets include cached catalog reads under 200ms p95 and checkout command latency under 500ms in moderate load.

## How to Run Locally

```bash
docker compose up --build
```

On PowerShell, use isolated ports when other local laboratories already use
the defaults:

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

With these ports, inspect the running laboratory at:

- API health: `http://localhost:16000/health/ready`
- Swagger: `http://localhost:16000/swagger`
- RabbitMQ management: `http://localhost:17674`
- Jaeger: `http://localhost:17686`

See [`docs/local-run-evidence.md`](docs/local-run-evidence.md) for a recorded
end-to-end local validation.

The API is exposed at `http://localhost:5000`. RabbitMQ management UI is exposed at `http://localhost:15672`, and Jaeger is exposed at `http://localhost:16686`.

The Docker Compose API service sets `Database:AutoMigrate=true`, so module migrations are applied on startup in the container environment.

`docker compose config`, `docker compose build`, container startup and health checks have been validated locally. Compose ports can be overridden with environment variables such as `API_HTTP_PORT`, `POSTGRES_PORT`, `REDIS_PORT`, `RABBITMQ_PORT`, `RABBITMQ_MANAGEMENT_PORT`, `JAEGER_UI_PORT`, `OTLP_GRPC_PORT` and `OTLP_HTTP_PORT` when defaults are already in use.

## How to Run Tests

```bash
dotnet test
```

Dependency-backed Testcontainers tests are opt-in because they require Docker:

```bash
RUN_TESTCONTAINERS=true dotnet test tests/ECommerce.IntegrationTests/ECommerce.IntegrationTests.csproj
```

The Testcontainers integration suite has been validated locally with PostgreSQL, Redis and RabbitMQ.

## CI/CD Pipeline

GitHub Actions runs restore, release build, format check, tests and Docker build.

## Implemented API Surface

- `POST /api/v1/users/register`
- `POST /api/v1/users/login`
- `POST /api/v1/users/refresh`
- `POST /api/v1/users/logout`
- `GET /api/v1/users/me`
- `GET /api/v1/catalog/products`
- `GET /api/v1/catalog/products/{productId}`
- `POST /api/v1/catalog/products`
- `PUT /api/v1/catalog/products/{productId}`
- `PATCH /api/v1/catalog/products/{productId}/activate`
- `PATCH /api/v1/catalog/products/{productId}/deactivate`
- `GET /api/v1/inventory/products/{productId}`
- `POST /api/v1/inventory/products/{productId}/adjust`
- `POST /api/v1/orders`
- `GET /api/v1/orders/{orderId}`
- `GET /api/v1/orders/my`
- `GET /api/v1/payments/{orderId}`
- `GET /health/live`
- `GET /health/ready`

## Trade-offs

- Modular monolith keeps operations simple but requires architecture tests to protect boundaries.
- Eventual consistency avoids distributed transactions but introduces intermediate order states.
- Shared outbox/inbox tables simplify the MVP but may be split by module later.
- Razor Pages keep the demo UI simple but are intentionally not a rich SPA.

## Future Improvements

- Split selected modules into microservices if needed
- Add Kubernetes manifests
- Add API Gateway
- Add real payment provider integration
- Add persistent shopping cart
- Add discount/coupon module
- Add shipping module
- Add Elasticsearch/OpenSearch for catalog search
- Add admin dashboard
- Add multi-tenant support
- Add Saga/Process Manager for checkout orchestration
- Add Prometheus and Grafana dashboards
