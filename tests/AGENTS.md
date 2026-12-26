# Tests

`tests/` proves production behavior and architectural boundaries. The tree mirrors `src/` so a production project usually has a matching test project. Shared helpers live in `Tests.Common`.

## Why the suites are split

Unit tests isolate domain rules, validators, handlers, grains, stores, and shared libraries. Architecture tests freeze layer and client boundaries. HTTP integration tests prove the composed API host. UI tests cover Blazor handlers, validators, and components. Client tests cover Refit wrappers without hosting the server.

## Map

| Path | What it covers |
|---|---|
| `tests/Identity/`, `tests/Tenancy/`, `tests/Blueprints/` | Per-layer module tests and module architecture tests. |
| `tests/Common/` | Shared library tests and `Tests.Common`. |
| `tests/WebApi/WebApi.Tests/` | API host wiring, claims, tenant authorization, and exception handling. |
| `tests/WebApi/WebApi.IntegrationTests/` | Full HTTP flows for users, tenants, and entity definitions, plus legacy MongoDB index initialization. |
| `tests/WebApi/WebApi.Client.Tests/` | Typed client and safe-call wrappers. |
| `tests/WebApi/WebApi.Client.Architecture.Tests/` | Client dependency and public-surface boundaries. |
| `tests/Web/WebApp.Tests/` | Blazor handlers, validators, routing, and components. |
| `tests/Web/WebApp.Bff.Tests/` | BFF health, Development forwarding, built-file hosting and security headers. |
| `tests/Analyzers/Dilcore.Analyzers.Tests/` | Dilcore Roslyn analyzer diagnostics. |

Several module test projects are scaffolds with placeholders or no test classes: some Actors.Abstractions, Infrastructure, and WebApi suites. Blueprints HTTP behavior is covered mainly by `WebApi.IntegrationTests`, not by `Blueprints.WebApi.Tests`.

## Shared fixtures

`Tests.Common` provides Orleans cluster fixtures, list loggers, and result helpers. Integration tests start MongoDB through Testcontainers and seed users and tenants through grains. Those fixtures exist so suites do not each invent host or cluster setup.

## What each suite protects

A Domain or Contracts change is proved by the matching unit suite. A Core change is proved by handler and behavior tests, then by HTTP tests when the public API changes. A grain change is proved by Actors tests. A project-reference change is proved by architecture tests. A host pipeline change is proved by `WebApi.Tests` and, when the HTTP contract moves, by `WebApi.IntegrationTests`.

## Coverage gaps that matter

Empty Infrastructure layers have matching placeholder tests. Missing dedicated tests for some Common abstractions are partly covered by host and extension tests. `WebApp.Components` has no separate test project; WebApp tests cover the UI that currently lives in the host.

Project-level `AGENTS.md` files describe what each suite is responsible for. Terms live in [GLOSSARY.md](../GLOSSARY.md).

## Rules

- [Workflow](../.rules/workflow.md)
- [Evaluation](../.rules/evaluation.md)
- [Maintenance](../.rules/maintenance.md)
- [Production](../.rules/production.md)
- [Testing](../.rules/testing.md)
- [Architecture](../.rules/architecture.md)