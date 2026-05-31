# Use Server Rendered UI

## Status

Accepted

## Context

The UI exists to demonstrate business flows, not to showcase SPA complexity.

## Decision

Use Razor Pages inside the ASP.NET Core host for a simple server-rendered UI.

## Consequences

The UI remains deployable with the API and avoids a separate frontend toolchain.

## Alternatives Considered

React, Angular, Vue and a separate frontend application.

## Trade-offs

Razor Pages are less interactive than a SPA, but they are enough for demonstrating checkout and reduce project scope.
