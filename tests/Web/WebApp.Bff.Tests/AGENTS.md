# WebApp.Bff.Tests

Covers the BFF host over HTTP: the health endpoint, forwarding to a stub dev server, hosting of the built React files, cache rules, reserved `/api` and `/bff` paths, security headers, and sign-in: configuration, login, session, refresh, logout and the SPA-only rules. It also covers the API proxy: `StubPlatformApi` answers on a real port with the DTOs of the module contracts, and the Refit clients of `WebApi.Client` call it through the BFF. `SignInHost` runs the BFF against `FakeClerk`, which signs its own tokens; no test calls Clerk. The React app has its own Vitest tests in `WebApp.Spa`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Testing](../../../.rules/testing.md)