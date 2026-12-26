# Identity.Store

MongoDB persistence for users: `UserRepository`, `UserDocument`, mapping profile, and `UserCollectionIndexInitializer`. Store implements `IUserRepository` so Core and grain storage can persist users without taking a MongoDB dependency in Domain or Contracts.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
