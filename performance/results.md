# Performance Results

## Targets

- `GET /api/v1/catalog/products` p95 < 200ms with Redis cache.
- `GET /api/v1/catalog/products/{id}` p95 < 150ms with Redis cache.
- `POST /api/v1/orders` p95 < 500ms under moderate load.
- 0 duplicate orders under retry/idempotency scenarios.
- 0 overselling under concurrent stock reservation.

## How to Run

```bash
k6 run performance/k6-catalog-test.js
```

```bash
k6 run -e CUSTOMER_TOKEN=<token> -e PRODUCT_ID=<productId> performance/k6-checkout-test.js
```

## Latest Local Result

Not executed yet.

Local blockers observed:

- `k6` is not installed in the current environment.
- Docker Desktop/daemon is not active, so the full PostgreSQL/Redis/RabbitMQ-backed API cannot be started locally yet.

The scripts are ready, but benchmark results should be collected after the Docker environment, migrations and seed data are available.
