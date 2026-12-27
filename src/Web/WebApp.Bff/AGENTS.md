# WebApp.Bff

ASP.NET Core backend for frontend that will serve the React app in `WebApp.Spa`, replacing the Blazor `WebApp`. The browser talks only to this host.

It exposes `/health`. In Development it forwards every other request to the Vite dev server. Elsewhere it serves the built React files from `wwwroot`, returns `index.html` for app routes, answers 404 under `/api` and `/bff`, and sends a content security policy and other security headers. Sign-in and the Platform API proxy are not implemented yet.

`Dockerfile` builds the React app and this host into one image, from the repository root. `Dockerfile.dockerignore` lists what the build can see. `tools/docker-smoke.cjs` checks the running container and the image. `tests/Web/WebApp.Bff.Tests` covers health, forwarding, hosting and headers.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)