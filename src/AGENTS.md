# Production code

`src/` is the runnable platform and the libraries that compose it. Each domain module owns one business boundary. Hosts assemble those modules. Common libraries exist so modules do not reimplement authentication, tenancy, results, or HTTP conventions.

## Modules

Identity, Tenancy, and Blueprints follow the same layer set: Domain, Contracts, Actors.Abstractions, Core, Store, Infrastructure, Actors, and WebApi. Infrastructure is present in all three modules and currently has no implementation code.

- **Identity** registers the current user and returns that user's profile. Other modules ask Identity grains for registration state and tenant roles.
- **Tenancy** creates and reads tenants. The tenant system name is the grain key and the usual current-tenant identifier.
- **Blueprints** stores tenant entity definitions, fields, inheritance, tags, and relationships. Schema names are the stable identifiers.

A module WebApi library maps routes and DI. It is not the process host.

## Hosts and client

`WebApi` is the API and Orleans host. It wires Common HTTP concerns and maps Identity, Tenancy, and Blueprints endpoints.

`WebApi.Client` is the consumer SDK. It exposes typed clients over Contracts DTOs.

`Web/WebApp.Bff` is the backend for frontend of the React app in `Web/WebApp.Spa`. Together they will replace the Blazor app.

`Web/WebApp` is the Blazor UI host. `Web/WebApp.Components` is a Razor class-library shell; most UI currently lives in WebApp under component namespaces.

## Common

Common is grouped by concern: Authentication, Configuration, CorrelationId, Domain, FluentResults, FluentValidation, MediatR, MongoDb, MultiTenant, OpenApi, Scalar, and Telemetry. Abstractions stay free of host details. HTTP, Orleans, OpenAPI, and MongoDB packages adapt those abstractions to a host.

## Module interactions

Tenancy and Blueprints call Identity through `IUserGrain` for registration and tenant roles. The API host resolves the current tenant through Tenancy grain lookup. Blueprints persistence is tenant-scoped; Identity user routes are not.

HTTP Contracts types and Orleans grain DTOs often share names such as `UserDto` or `TenantDto`. They are different types in different layers.

## What belongs where

Domain holds invariants. Contracts hold HTTP shapes. Core orchestrates use cases. Actors decide grain behavior. Store persists. Module WebApi exposes HTTP. Hosts compose. The client consumes Contracts.

Identity and Tenancy Actors currently reference their Core projects. Blueprints Actors do not. Infrastructure projects exist in all three modules and currently contain no implementation code.

Project-level `AGENTS.md` files describe the distinctive types and consumers of each library. Terms live in [GLOSSARY.md](../GLOSSARY.md).

## Rules

- [Workflow](../.rules/workflow.md)
- [Evaluation](../.rules/evaluation.md)
- [Maintenance](../.rules/maintenance.md)
- [Production](../.rules/production.md)
- [Architecture](../.rules/architecture.md)
- [Core patterns](../.rules/core.md)