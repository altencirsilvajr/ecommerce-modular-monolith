# Use Modular Monolith

## Status

Accepted

## Context

The project demonstrates an e-commerce backend with several business capabilities while keeping local execution and deployment simple.

## Decision

Use a modular monolith: one ASP.NET Core host, one deployable unit and clearly isolated modules for Users, Catalog, Inventory, Orders and Payments.

## Consequences

The system avoids distributed deployment complexity while preserving module boundaries in code, persistence schemas and contracts.

## Alternatives Considered

Microservices and a single layered monolith.

## Trade-offs

The monolith is easier to operate, but module boundaries must be actively protected with architecture tests and disciplined references.
