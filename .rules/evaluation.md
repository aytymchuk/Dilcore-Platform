# Evaluation

Evaluation is mandatory for every code change. A change is not complete until the required checks have run and passed, or a blocker is reported.

## Required review

After implementation, check the diff against:

- Acceptance criteria from the plan
- Architecture boundaries in [architecture.md](architecture.md)
- Regression risk in callers, contracts, grains, and HTTP endpoints
- Duplication and unnecessary changes
- Documentation consistency under [maintenance.md](maintenance.md)

## Build and test scope

Align local checks with CI in `.github/workflows/dotnet-build-test.yml` and the solution filters.

1. Build the affected production and test projects.
2. Run the matching unit tests.
3. Expand the scope when the change requires it:
   - Dependency or project-reference changes: run the module `*.Architecture.Tests` and `WebApi.Client.Architecture.Tests` when the client is involved.
   - HTTP endpoint, auth, tenancy, or host pipeline changes: run `tests/WebApi/WebApi.IntegrationTests`.
   - Shared `src/Common` or host changes: run the matching solution filter, or `Dilcore.Platform.sln` when the impact crosses filters.
4. For the React app or its BFF, run `make check`.
5. Use these targets:
   - API and modules: `Dilcore.Platform.Api.slnf`
   - Client: `Dilcore.Platform.Client.slnf`
   - WebApp: `Dilcore.Platform.WebApp.slnf`
   - Cross-cutting or uncertain impact: `Dilcore.Platform.sln`

Typical commands:

```bash
dotnet build <project-or-filter>
dotnet test <test-project-or-filter> --no-build
```

The build must be analyzer-clean. Dilcore analyzers `DILCORE001` through `DILCORE005` and `IDE0055` fail the build. Include `tests/Analyzers/Dilcore.Analyzers.Tests` when the change touches analyzers or shared build rules.

`.editorconfig` trims trailing whitespace on save and does not insert a final newline. `dotnet build` does not fail on those settings. After every change, run:

```bash
python3 tools/check-whitespace.py
```

The check must report no trailing whitespace and no newline at the end of every tracked or unignored text file, apart from the React app files listed in [production.md](production.md).

`WebApi.IntegrationTests` needs Docker for MongoDB Testcontainers. If Docker is unavailable, the suite is blocked, not passed.

## Failure and blockers

- Collect every failure, read the test first, then the production code.
- Fix production code when behavior is wrong. Fix the test only when the expectation or setup is wrong.
- Re-run the failed checks after each fix.
- If a check cannot run, stop and report the blocker. Do not treat a skipped, ignored, or unrun check as a pass.
- If the correct fix is unclear, ask first.

## Report

State which projects were built, which tests ran, and the result of each check. Include any documentation updates required by [maintenance.md](maintenance.md).