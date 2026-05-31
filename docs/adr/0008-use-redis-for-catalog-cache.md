# Use Redis For Catalog Cache

## Status

Accepted

## Context

Catalog reads are public and can be much more frequent than writes.

## Decision

Use Redis as a cache for product lists and product details. PostgreSQL remains the source of truth.

## Consequences

Read latency can improve without moving ownership away from the Catalog module.

## Alternatives Considered

No cache and database-only reads.

## Trade-offs

Cache invalidation must be handled on product changes. Stale reads are possible if invalidation fails.
