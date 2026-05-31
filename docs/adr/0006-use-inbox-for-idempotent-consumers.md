# Use Inbox For Idempotent Consumers

## Status

Accepted

## Context

Message brokers can deliver the same event more than once, especially around retries and failures.

## Decision

Record processed messages in an inbox table by message id and consumer name before applying side effects.

## Consequences

Consumers can safely ignore duplicates and keep module state consistent.

## Alternatives Considered

Assuming exactly-once delivery and relying only on aggregate checks.

## Trade-offs

Inbox storage adds writes to consumers, but it makes duplicate delivery explicit and testable.
