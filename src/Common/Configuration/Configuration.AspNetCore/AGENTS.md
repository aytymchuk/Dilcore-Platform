# Configuration.AspNetCore

Host configuration loading for ASP.NET applications. WebApi, WebApp, and WebApp.Bff use this so environment, user secrets, and shared settings bind the same way. When `AppConfigEndpoint` is set, the host loads the `Shared` JSON and then the JSON named after the host application.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)