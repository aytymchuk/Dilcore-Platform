# Testing

TDD is required for behavior changes and bug fixes. Evaluation rules live in [evaluation.md](evaluation.md). C# style lives in [production.md](production.md).

## TDD cycle

1. Write a failing test that expresses the acceptance criterion.
2. Run it and confirm it fails for the intended reason.
3. Implement the minimum production change that makes the test pass.
4. Refactor while the tests stay green.
5. Evaluate with the scope in [evaluation.md](evaluation.md).

Do not write production behavior first and add tests afterward. Refactors start from green tests and must remain green. Test-only edits still require evaluation.

## Coverage

- Unit tests cover domain logic, validators, behaviors, mapping profiles, handlers, grains, and shared libraries in isolation.
- HTTP endpoint behavior is covered in `tests/WebApi/WebApi.IntegrationTests`.
- Layer and client boundaries are covered by `*.Architecture.Tests` and `WebApi.Client.Architecture.Tests`.
- Every feature change needs tests in the matching test project. If the matching test project is an empty scaffold, add the tests there rather than inventing a new project, unless asked otherwise.

## React app

`src/Web/WebApp.Spa` keeps Vitest tests next to the code: `*.test.ts` runs in Node, `*.test.tsx` in Chromium. Name tests `Subject_Scenario_ExpectedResult`. Run `make test`.

Coverage must reach 90% of statements, functions and lines and 85% of branches. Only `app/main.tsx` is excluded.

## Naming and structure

Name tests `MethodName_Scenario_ExpectedResult`. Follow the existing folder layout of the test project. Use NUnit and Moq as provided by `tests/Directory.Build.props`. Reuse `Tests.Common` fixtures instead of copying cluster or logger helpers. Keep frequent test usings in the test project's `Usings.cs`, as described in [production.md](production.md).

## Arrange, Act, Assert

Every test method follows Arrange, Act, Assert.

- Mark each phase that appears in the method with `// Arrange`, `// Act`, and `// Assert`.
- Use `// Act & Assert` when one statement both performs the action and checks the outcome, such as an expected exception.
- Use `// Arrange & Act & Assert` only when setup, execution, and the check are one inseparable chain, such as an ArchUnitNET rule.
- Keep comments short. A brief scenario note after the label is allowed.
- If the comments would push the method over the 20-line limit in [production.md](production.md), extract named helpers.

## Assertions

Match the assertion library already used by the test project.

- Test projects use Shouldly from `tests/Directory.Build.props`.
- Keep ArchUnitNET rule syntax in architecture tests.

Do not add Shouldly or another assertion package to a project that does not already reference it without asking first.

## Integration tests

`WebApi.IntegrationTests` hosts `WebApi` with `WebApplicationFactory`, mock authentication, and MongoDB Testcontainers. Seed users and tenants through the existing grain helpers. If Docker is unavailable, report the suite as blocked.