# Use CQRS Inside Modules

## Status

Accepted

## Context

Commands and queries have different concerns, especially around validation, transactions, authorization and read optimization.

## Decision

Expose lightweight CQRS abstractions in Shared and apply them pragmatically inside modules as application complexity grows.

## Consequences

Use cases can be organized explicitly without forcing a heavy framework into every operation.

## Alternatives Considered

Direct service methods only and a mediator library for every use case.

## Trade-offs

CQRS adds structure, but overusing it for trivial operations can add ceremony. The project keeps the abstractions small.
