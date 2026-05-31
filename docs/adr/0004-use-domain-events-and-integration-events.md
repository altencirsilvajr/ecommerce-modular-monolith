# Use Domain Events And Integration Events

## Status

Accepted

## Context

Business rules happen inside aggregates, while module communication should use explicit cross-module contracts.

## Decision

Use domain events for internal aggregate facts and integration events for communication between modules.

## Consequences

Domain behavior remains expressive, and cross-module messages become stable contracts.

## Alternatives Considered

Direct service calls between modules and shared database reads.

## Trade-offs

Events improve decoupling, but they require idempotency, observability and clear naming to avoid hidden workflows.
