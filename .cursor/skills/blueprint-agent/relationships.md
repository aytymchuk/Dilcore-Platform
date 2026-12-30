# Blueprints Domain — Relationships

Relationships define how one entity definition connects to another. They answer the question: **"How do these business object types point to each other?"** This domain part lets tenants model cardinality (`OneToOne`, `OneToMany`, `ManyToOne`) and keep both sides of a link consistent, so navigation remains predictable in downstream consumers.

Relationships are attached to entity definitions and returned as part of the entity definition payload documented in [entities.md](entities.md).

## Base Path

`/blueprints/entity-definitions`

All endpoints require authentication and the `x-tenant` header.

## Operations

| Operation | Method | Path | Description |
|---|---|---|---|
| Add Relationship | `POST` | `/blueprints/entity-definitions/{id}/references` | Add a relationship from one entity definition to another |
| Edit Relationship texts | `PUT` | `/blueprints/entity-definitions/{id}/references/{schemaName}` | Change the names and descriptions of both sides |
| Remove Relationship | `DELETE` | `/blueprints/entity-definitions/{id}/references/{schemaName}` | Remove a relationship by schema name from the source entity |

---

## Relationship Structure

A relationship describes one directed link from a source entity definition to a target entity definition. The platform automatically maintains a reverse link on the target side.

### Relationship Object (Response Format)

```json
{
  "schemaName": "orderCustomer",
  "referenceType": "ManyToOne",
  "relatedEntityDefinitionId": "2f4e1e5a-0c9c-4a3d-bfbe-1348fbe66984",
  "relatedEntitySchemaName": "customer",
  "reverseSchemaName": "purchases",
  "name": "Buyer",
  "description": "Who pays for the order",
  "relatedEntityDisplayName": "Customer",
  "reverseName": "Purchases",
  "reverseDescription": null
}
```

### Property Reference

| Property | Type | Description |
|---|---|---|
| `schemaName` | string | Stable identifier of this relationship on the source entity definition. If omitted on create, the system generates one from source and target schema names. |
| `referenceType` | string | Cardinality from source to target. Allowed values: `OneToOne`, `OneToMany`, `ManyToOne`. |
| `relatedEntityDefinitionId` | GUID | ID of the target entity definition in the same tenant. |
| `relatedEntitySchemaName` | string | Schema name of the target entity definition. Helps consumers reason about relationship intent. |
| `name` | string | Name of this side. A side saved without a name shows the display name of the related entity. |
| `description` | string or null | What this side means. |
| `reverseSchemaName` | string or null | Schema name of the other side. |
| `relatedEntityDisplayName` | string or null | Display name of the related entity. Null when it no longer exists. |
| `reverseName` | string or null | Name of the other side. Null when there is no other side. |
| `reverseDescription` | string or null | What the other side means. |

The values about the related entity are read when the definition is returned, so they are always current.

### Reference Type Semantics

| Source Type | Meaning | Auto-Created Reverse Type |
|---|---|---|
| `OneToOne` | One source maps to one target | `OneToOne` |
| `OneToMany` | One source maps to many targets | `ManyToOne` |
| `ManyToOne` | Many sources map to one target | `OneToMany` |

---

## Validation Rules and Limits

### Relationship-Level Constraints

| Constraint | Value | Why |
|---|---|---|
| Reference types | `OneToOne`, `OneToMany`, `ManyToOne` | Keeps relationship semantics explicit and bounded |
| Related entity id | Required, non-empty GUID | Prevents orphaned links |
| Relationship schema name length | Max 64 characters | Keeps identifiers predictable and storage-safe |
| Name of a side | 2 – 128 characters, at least one alphanumeric character | Same rule as display names |
| Description of a side | Max 200 characters | Same rule as other descriptions |
| Relationships per entity definition | Max 50 | Prevents excessive graph density on one entity |
| Relationship schema name format | camelCase, lowercase start, alphanumeric only | Preserves stable machine-readable identifiers |
| Relationship schema name uniqueness (per source entity) | Must be unique, case-insensitive | Prevents ambiguous relationship targeting |

Removing a relationship retires the schema name of each side on its entity. A generated name skips retired ones; asking for a retired name is rejected (see [Error Codes](#error-codes)).

### Generated Schema Name Behavior

When `schemaName` is not provided:
- The platform combines source and target entity schema names into a camelCase relationship name
- If the name already exists on the source entity, numeric suffixes (`2`, `3`, ...) are appended until unique
- If no valid unique name can be produced, the request is rejected

### Names along inheritance

A side cannot newly take a `name` or `schemaName` used by a side of a base of its entity, or of an entity based on it. This applies to both sides when a relationship is added, also with a new entity, and to a changed name when one is edited. A name left blank and a generated schema name are numbered instead. A taken name is `409` (`RELATIONSHIP_NAME_TAKEN`, `RELATED_RELATIONSHIP_NAME_TAKEN`); a taken schema name is `400` `VALIDATION_ERROR` at `schemaName` or `reverseSchemaName` (`references[n].schemaName` or `references[n].reverseSchemaName` for a new entity). The message names the entity that uses it. Read `bases` first and do not send a name that is there.

---

## Add Relationship

Creates a directed relationship from the source entity definition (`{id}`) to the target entity definition (`relatedEntityDefinitionId`) and automatically creates the inverse relationship on the target entity definition.

### Request Body

```json
{
  "schemaName": "orderCustomer",
  "referenceType": "ManyToOne",
  "relatedEntityDefinitionId": "2f4e1e5a-0c9c-4a3d-bfbe-1348fbe66984",
  "name": "Buyer",
  "description": "Who pays for the order",
  "reverseSchemaName": "purchases",
  "reverseName": "Purchases"
}
```

The same values are accepted in `references` when an entity is created together with its relationships.

### Request Properties

| Property | Type | Required | Description |
|---|---|---|---|
| `schemaName` | string | No | Optional explicit relationship name. If omitted, generated automatically. |
| `referenceType` | string | Yes | Source-to-target cardinality (`OneToOne`, `OneToMany`, `ManyToOne`). |
| `relatedEntityDefinitionId` | GUID | Yes | Target entity definition id. |
| `name` | string | No | Name of this side. Suggested from the related entity's display name when omitted. |
| `description` | string | No | Description of this side. |
| `reverseSchemaName` | string | No | Schema name of the other side. Defaults to the source entity's schema name. A number is appended when it is taken. |
| `reverseName` | string | No | Name of the other side. Suggested from the source entity's display name when omitted. |
| `reverseDescription` | string | No | Description of the other side. |

### Responses

- **201 Created**: Returns the updated source entity definition including its `references`
- **400 Validation Failed**: Invalid reference type, invalid schema name, missing target id, a retired schema name, more than 50 relationships, or other relationship validation failure
- **409 Conflict**: A name is already used on its side, or another change to the model is still in progress (see [Error Codes](#error-codes))
- **404 Not Found**: Source entity definition does not exist, or the target entity definition is unavailable in the current tenant

### Business Rules

- The target entity definition must exist in the same tenant.
- A reverse relationship is created automatically on the target entity definition using inverse cardinality.
- Self-relationships are supported and create a paired reverse entry on the same entity definition. The two entries always get different schema names.
- Each side keeps the schema name of the other side.
- Exactly one side stores the link for future records: the "many" side, or, for `OneToOne`, the side that declared the relationship. The API does not return this.
- An entity definition that has relationships cannot be deleted.
- If reverse-link creation fails, the operation is compensated so partial links are not left behind.

---

## Edit Relationship Texts

Changes the name and description of both sides, from either entity. The rule, the related entity and the schema names cannot be changed. Renaming never changes a schema name.

### Request Body

```json
{
  "eTag": "3",
  "name": "Payer",
  "description": "Who pays for the order",
  "reverseName": "Bills",
  "reverseDescription": null
}
```

All four texts are replaced. `name` and `reverseName` are required. An omitted or empty description is cleared. `eTag` is the one of the entity in the path.

### Responses

- **200 OK**: The updated entity definition. Both entity definitions get a new `eTag`.
- **400 Validation Failed**: Invalid texts, or the other side of the relationship is missing
- **404 Not Found**: The entity definition or the relationship does not exist
- **409 Conflict**: The entity definition changed since it was read, a name is already used on its side, or another change to the model is still in progress (see [Error Codes](#error-codes))

---

## Remove Relationship

Removes a relationship from the source entity definition by `schemaName` and removes the reverse relationship from the target entity definition when present.

### Path Parameters

| Parameter | Type | Description |
|---|---|---|
| `id` | GUID | Source entity definition id |
| `schemaName` | string | Relationship schema name on the source entity definition |

### Responses

- **200 OK**: Relationship removed from source and reverse side (when present)
- **404 Not Found**: Source entity definition not found or relationship schema name not found on that entity
- **400 Validation Failed**: Reverse-side removal fails with a validation error
- **409 Conflict**: Another change to the model is still in progress (`MODEL_BUSY`)

### Business Rules

- `schemaName` matching is case-insensitive.
- The `schemaName` path value is normalized to the canonical schema naming format before lookup.
- Removal from either side removes its counterpart, also when the schema names are custom. A side that belongs to another relationship is never removed.
- Reverse removal ignores missing reverse links to support resilient cleanup.

---

## Error Formats

### Error Codes

"Related" means the other side, the one `reverseName` and `reverseSchemaName` describe.

| `errorCode` | Status | When |
|---|---|---|
| `RELATIONSHIP_NAME_TAKEN` | 409 | `name` is already used on this entity |
| `RELATED_RELATIONSHIP_NAME_TAKEN` | 409 | `reverseName` is already used on the related entity |
| `RELATIONSHIP_SCHEMA_NAME_RETIRED` | 400 | `schemaName` was used by a removed relationship |
| `RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED` | 400 | `reverseSchemaName` was used by a removed relationship |
| `MODEL_BUSY` | 409 | Another change to the model in the workspace did not finish in time. Send the request again |
| `CONFLICT` | 409 | The `eTag` is outdated. Read the entity again |

### Validation Error (400)

```json
{
  "type": "https://api.dilcore.com/errors/data-validation-failed",
  "title": "Validation Failed",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "errorCode": "DATA_VALIDATION_FAILED",
  "errors": {
    "referenceType": ["ReferenceType must be OneToOne, OneToMany, or ManyToOne."]
  }
}
```

Occurs when the relationship payload or schema constraints are invalid.

### Not Found (404)

```json
{
  "type": "https://api.dilcore.com/errors/not-found",
  "title": "Resource Not Found",
  "status": 404,
  "detail": "Reference with schema name 'orderCustomer' does not exist on this entity.",
  "errorCode": "NOT_FOUND"
}
```

Occurs when the source entity definition or the relationship being removed cannot be found.