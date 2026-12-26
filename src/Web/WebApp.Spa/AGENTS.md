# WebApp.Spa

React and TypeScript single-page app built with Vite. It is served to the browser by `WebApp.Bff`. It is not a .NET project and is not part of the solution.

Code is split into `app` (composition root), `features/<domain>/<operation>` (slices with a public `index.ts`), and `shared`. Dependencies point from app to features to shared. The app currently shows one placeholder page.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)