# WebApp.Bff

ASP.NET Core backend for frontend that will serve the React app in `WebApp.Spa`, replacing the Blazor `WebApp`. The browser talks only to this host.

Today it exposes `/health` and, in Development, forwards every other request to the Vite dev server. Sign-in, the Platform API proxy, and hosting of the built React files are not implemented yet.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)