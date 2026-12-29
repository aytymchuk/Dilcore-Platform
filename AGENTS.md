# Dilcore Platform

Dilcore is a .NET 10 modular monolith for multi-tenant business applications. The platform separates platform users, tenant organizations, and tenant-defined data schemas so each concern can evolve without coupling the others.

## Why the repository is shaped this way

The API process hosts independent domain modules and a co-located Orleans silo. Shared libraries keep authentication, tenancy, messaging, and HTTP conventions consistent. A contracts-only client lets the Blazor UI and other consumers call the API without taking server internals. Tests mirror production projects so behavior, boundaries, and HTTP flows can be checked independently.

## Repository map

| Path | What it is |
|---|---|
| `src/` | Production code: modules, shared libraries, API host, UI host, and API client. See [src/AGENTS.md](src/AGENTS.md). |
| `tests/` | Unit, architecture, client, UI, and HTTP integration tests. See [tests/AGENTS.md](tests/AGENTS.md). |
| `tools/Dilcore.Analyzers/` | Roslyn analyzers that enforce Dilcore C# limits during build. See [tools/Dilcore.Analyzers/AGENTS.md](tools/Dilcore.Analyzers/AGENTS.md). |
| `src/Identity/` | Platform users, profiles, and each user's tenant access list. |
| `src/Tenancy/` | Tenant lifecycle and tenant identity used by the rest of the platform. |
| `src/Blueprints/` | Tenant-scoped entity definitions and relationships. |
| `src/Common/` | Shared libraries used by modules and hosts. |
| `src/WebApi/` | API and Orleans host. |
| `src/WebApi.Client/` | Packable Refit client over module Contracts. |
| `src/Web/` | The React app and its BFF, which are replacing the Blazor WebApp host and component library shell. The Blazor projects are read-only and will be removed once their functionality has been migrated. |
| `docs/` | Design notes, including proposed Identity and Tenancy language that is not all implemented, and the [design system proposal](docs/design-system/README.md). |
| `GLOSSARY.md` | Canonical Dilcore business terms: users, roles, actions, and entities. |
| `.rules/` | Canonical engineering HOW for Cursor, Claude Code, and other agents. |

Solution entry points are `Dilcore.Platform.sln` and the API, client, and WebApp filters.

## Runtime picture

The UI host calls `WebApi.Client`, which calls the API host. Module HTTP endpoints dispatch MediatR commands and queries. Handlers talk to Orleans grains. Grains persist through module stores in MongoDB. Tenant-scoped work uses the resolved tenant, usually from `x-tenant`.

Identity owns users. Tenancy owns tenants. Blueprints owns tenant schemas. Cross-module calls go through another module's Actors.Abstractions.

## Vocabulary and rules

Look up business terms in [GLOSSARY.md](GLOSSARY.md). Technical names live in the matching `AGENTS.md` or `.rules/` file. Proposed Access Control language in `docs/` describes a future split; current membership still lives on the Identity user.

HOW lives only in rules:

- [Workflow](.rules/workflow.md)
- [Evaluation](.rules/evaluation.md)
- [Maintenance](.rules/maintenance.md)
- [Production](.rules/production.md)
- [Conditions](.rules/conditions.md)
- [Architecture](.rules/architecture.md)
- [Core patterns](.rules/core.md)
- [Loading and forms](.rules/loading.md)
- [Testing](.rules/testing.md)
- [React app](.rules/react.md)

Cursor loads those policies through `.cursor/rules/`. Claude Code loads them through `.claude/rules/`. CodeRabbit reviews against the same `.rules/` files, nested `AGENTS.md` guides, and `GLOSSARY.md`.