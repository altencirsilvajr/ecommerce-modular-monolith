# Use Transactional Outbox

## Status

Accepted

## Context

A module can save state successfully and still fail before publishing an integration event.

## Decision

Persist integration messages as outbox records in the same local transaction as the business state, then publish them asynchronously.

## Consequences

State changes and messages are durably linked without requiring distributed transactions.

## Alternatives Considered

Publishing directly in command handlers and using distributed transactions.

## Trade-offs

Outbox processing introduces eventual delivery and retry handling, but it prevents losing messages after local commits.
