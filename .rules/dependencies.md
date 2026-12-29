# Entity dependencies

Applies to every change that stores an entity definition's id, or keeps data that needs the definition. Such a thing is a dependency of the entity, and deleting the entity has to account for it.

- A change that adds a dependency adds an `IEntityDependencySource` in `Blueprints.Core` in the same change, with its own kind in `DependencyKinds`, and registers it. Do not add the check to the delete handler, the grain or the endpoint.
- A command that creates or deletes an entity, or adds or removes a dependency, implements `IEntityModelChange` and registers `SerializeModelChangesBehavior`. Such commands of one workspace run one at a time, so nothing is added between a deletion's check and the deletion. When another module makes the change, ask first how it takes the same lock.
- A source finds only the items of the current workspace, through tenant-scoped repositories. When another module owns the data, ask it through its `Actors.Abstractions`.
- Each item has an id, a name and a kind, so that an app can link to it. `BlockedDeletionBehavior` limits the list and counts the total.
- Tests cover: deletion blocked, deletion allowed after cleaning up, and nothing of another workspace listed.
- If a dependency should not block the deletion, say what happens to it instead, and ask first.