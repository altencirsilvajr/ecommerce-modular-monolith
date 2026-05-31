# Use Testcontainers For Integration Tests

## Status

Accepted

## Context

Real PostgreSQL, Redis and RabbitMQ behavior should be tested before claiming production-like confidence.

## Decision

Use Testcontainers for dependency-backed integration tests in the full implementation. The current integration base uses in-memory substitutions for fast host tests.

## Consequences

The suite can evolve from fast pipeline tests to dependency-real tests without changing the application architecture.

## Alternatives Considered

Mocks only and shared local developer services.

## Trade-offs

Testcontainers are slower and require Docker, but they provide much stronger confidence than mocks for infrastructure behavior.
