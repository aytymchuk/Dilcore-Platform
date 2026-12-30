# Blueprints.Actors

`EntityDefinitionGrain`, `EntityRelationshipGrain`, `EntityDefinitionValidator`, `FieldSchemaProcessor`, and `BlueprintDefinitionStorage` implement Blueprints actor behavior. Grains enforce definition invariants and persist through Store: a saved field keeps its type, and the schema name of a removed field or relationship side is never used again. A new top-level field cannot take a name sent in the command as taken by a base or a derived entity (`TakenFieldNameRules`); the grain checks it because it generates blank schema names. A refused field is answered with its place in the tree (`ErrorPath` on the grain result). The entity grain keeps both sides of a relationship in step: it names each on the other, marks the link owner, removes the matching side, and edits the texts of both sides. A relationship name is used once within an entity: a typed name that is taken is refused, and a blank one is numbered. The refusal of a taken name or of a retired relationship schema name says whether it is about this side or the related one, and a refused create names the reference it is about. When a relationship write's own save fails, the grain tries to undo what it changed on the related entity and to read its saved state again; neither is guaranteed, and a failure of either is logged. `EntityRelationshipGrain`, one per tenant, runs add, remove and edit one at a time, so two entity grains never wait for each other. `EntityModelLockGrain`, one per tenant, is a lock with a lease that the holder renews: Core holds it so that changes to the model do not overlap. How to call them is in [core.md](../../../.rules/core.md). Related-grain lookups use the owning grain's tenant, and storage rejects a missing or mismatched tenant before touching MongoDB. This project does not reference Blueprints.Core.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)