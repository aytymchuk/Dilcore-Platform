# WebApp.Bff.Tests

Covers the BFF host over HTTP: the health endpoint, Development forwarding to a stub dev server, and, outside Development, hosting of the built React files, cache rules, reserved `/api` and `/bff` paths, and security headers. The React app has its own Vitest tests in `WebApp.Spa`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Testing](../../../.rules/testing.md)