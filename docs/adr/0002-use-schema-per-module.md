# Use Schema Per Module

## Status

Accepted

## Context

Each module owns its data model and should not reach into another module's tables or DbContext.

## Decision

Use one PostgreSQL database with separate schemas: users, catalog, inventory, orders, payments and shared.

## Consequences

Operationally the project keeps one database, while ownership remains visible in the database design.

## Alternatives Considered

One shared schema and one database per module.

## Trade-offs

Schemas are simpler than separate databases, but they do not enforce runtime isolation by themselves. Code boundaries and tests are still required.
