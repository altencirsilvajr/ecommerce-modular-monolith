# Use Eventual Consistency For Checkout

## Status

Accepted

## Context

Checkout spans Orders, Inventory and Payments. A distributed transaction would couple modules and infrastructure tightly.

## Decision

Use local transactions and integration events. Order status represents progress while Inventory and Payments react asynchronously.

## Consequences

The checkout flow can tolerate transient failures and module autonomy is preserved.

## Alternatives Considered

Distributed transactions and synchronous orchestration across module persistence boundaries.

## Trade-offs

Users may briefly see intermediate states. The system must model those states clearly and make consumers idempotent.
