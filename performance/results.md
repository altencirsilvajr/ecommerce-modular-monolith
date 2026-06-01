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

Executed on 2026-06-01 against the Docker Compose stack running on local override ports.

The Windows host did not have the `k6` binary installed, so both tests were executed with the `grafana/k6` Docker image.

### Catalog Read Test

Command:

```bash
docker run --rm -i -v ${PWD}/performance:/scripts grafana/k6 run -e BASE_URL=http://host.docker.internal:5050 /scripts/k6-catalog-test.js
```

Result:

- 1200 HTTP requests.
- 0 failed requests.
- `GET /api/v1/catalog/products` p95: 20.12ms.
- Threshold `p(95)<200ms`: passed.

### Checkout Command Test

Command:

```bash
docker run --rm -i -v ${PWD}/performance:/scripts grafana/k6 run -e BASE_URL=http://host.docker.internal:5050 -e CUSTOMER_TOKEN=<token> -e PRODUCT_ID=<productId> /scripts/k6-checkout-test.js
```

Result:

- 301 HTTP requests.
- 0 failed requests.
- `POST /api/v1/orders` p95: 25.68ms.
- Threshold `p(95)<500ms`: passed.

Notes:

- Test data was prepared through the real API using the seeded admin user, a generated customer, a generated product and stock adjustment.
- The checkout script validates command acceptance latency. End-to-end asynchronous settlement remains covered by automated E2E tests.
