# Architecture

HOW to place code and references. Architecture tests enforce these boundaries.

## Module layers

Identity, Tenancy, and Blueprints each have Domain, Contracts, Actors.Abstractions, Core, Store, Infrastructure, Actors, and WebApi.

| From | May depend on |
|---|---|
| Domain | `Domain.Abstractions` and NuGet only |
| Contracts | FluentValidation and NuGet only |
| Actors.Abstractions | Domain |
| Core | Domain, Contracts, Actors.Abstractions, Common |
| Store | Core, Domain |
| Infrastructure | Core, Domain |
| Actors | Domain, Store, Actors.Abstractions. Blueprints forbids Actors → Core. Identity and Tenancy currently reference Core. |
| Module WebApi | All layers of the same module |

Do not add a forbidden reference to make a change compile. Ask if the current graph and the intended design disagree.

## Cross-module references

A module may reference another module only through that module's `Actors.Abstractions`. Do not reference another module's Domain, Core, Store, Actors, Infrastructure, or WebApi.

## Hosts and client

- `src/WebApi` is the API and Orleans host. It composes module WebApi, Actors, and Common packages.
- `src/Web/WebApp` is the Blazor host, which is [read-only](#blazor-app-is-read-only). It talks to the API through `WebApi.Client`.
- `src/Web/WebApp.Bff` is the host of the React app in `src/Web/WebApp.Spa`. In the SPA, `app` may import `features` and `shared`, `features` may import `shared`, and nothing imports upward. A slice does not import another slice, and `app` imports a slice only through its `index.ts`.
- `src/WebApi.Client` may depend only on Contracts projects and `Results.Abstractions`. It must not depend on WebApi, Core, Domain, Actors, or Infrastructure. Client types in the clients namespace are public interfaces.

## Blazor app is read-only

The React app (`src/Web/WebApp.Spa`) and its BFF (`src/Web/WebApp.Bff`) are replacing the Blazor app: `src/Web/WebApp`, `src/Web/WebApp.Components` and `tests/Web/WebApp.Tests`.

- Read those projects to learn how a feature behaves. Do not change them.
- Build new features and fixes in the React app and the BFF.
- When a change elsewhere cannot be made without editing them, ask first.
- Remove them from the repository once all their functionality has been migrated.

## Common

`src/Common` holds shared libraries. Modules consume Common abstractions. Common does not depend on Identity, Tenancy, or Blueprints.

## Placement

- Domain invariants: Domain
- HTTP DTOs and request validators: Contracts
- Use-case orchestration: Core
- Grain interfaces and serializable grain DTOs: Actors.Abstractions
- Grain behavior and grain storage: Actors
- MongoDB repositories: Store
- External systems: Infrastructure
- Routes and module DI: module WebApi

## New module

Create all module layers, including Contracts, plus matching unit tests and `*.Architecture.Tests`. Wire the module into `src/WebApi`. Ask before choosing a different shape.