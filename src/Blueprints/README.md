# Blueprints Module

## Business Overview

The **Blueprints** module is the schema-definition engine of the Dilcore Platform. It allows platform tenants to design, version, and manage the *shape* of their business data — without writing code or deploying database migrations. Think of it as a runtime data-modelling layer: users declare what entities exist, what fields they carry, and how they relate to each other, and the platform takes care of storage, validation, and API exposure.

### Why Blueprints Exist

Traditional SaaS platforms hard-code their data models at build time. When a customer needs an extra field or a new entity type the engineering team must ship a release. Blueprints remove that bottleneck:

- **Tenant-scoped schemas** — every tenant defines its own set of entity types. A CRM tenant might create `Lead`, `Deal`, and `Company` entities while an HR tenant creates `Employee`, `Department`, and `LeaveRequest`.
- **Self-service modelling** — business users (or AI agents acting on their behalf) create and evolve entity definitions through the API. No deployment cycle required.
- **Inheritance** — an entity can extend another entity, inheriting its field structure. This enables shared base types (e.g. `BaseContact` extended by `Person` and `Organization`).
- **Tagging and discovery** — every entity definition carries free-form tags so consumers can query, filter, and categorize schemas by domain area (`crm`, `billing`, `v2`, etc.).
- **Schema name stability** — each entity and field receives an immutable `schemaName` (camelCase, auto-generated from the display name) that acts as the storage-level identifier. Display names can change freely; schema names stay constant so downstream systems never break.

### Multi-Tenancy

All Blueprints operations are tenant-scoped. The tenant is identified by the `x-tenant` HTTP header. Each tenant has an isolated MongoDB database (resolved by `TenantDatabasePrefixResolver`), so entity definitions never leak across tenants.

### Architecture at a Glance

```text
HTTP Request
  │
  ▼
Blueprints.WebApi          Minimal API endpoints, validation filters
  │
  ▼
Blueprints.Core            MediatR handlers, AutoMapper, behaviours
  │
  ▼
Blueprints.Actors          Orleans grains — single-writer per entity definition
  │
  ▼
Blueprints.Store           MongoDB persistence (documents, repositories)
  │
  ▼
Blueprints.Domain          Pure domain model, schema name generation, limits
```

| Project | Role |
|---|---|
| `Blueprints.Contracts` | Public DTOs, FluentValidation validators, shared with API clients |
| `Blueprints.Domain` | Domain entities (`EntityDefinition`, `FieldDefinition`), value objects, limits, `SchemaNameGenerator` |
| `Blueprints.Actors.Abstractions` | Orleans grain interfaces and serializable DTOs |
| `Blueprints.Actors` | Grain implementations, field-schema processing, custom grain storage |
| `Blueprints.Core` | MediatR command/query handlers, AutoMapper profiles, cross-cutting behaviours |
| `Blueprints.Store` | MongoDB document model and `IEntityDefinitionRepository` implementation |
| `Blueprints.Infrastructure` | External-service integrations (currently thin) |
| `Blueprints.WebApi` | Endpoint mapping (`/blueprints`), DI wiring, module registration |

---

## Blueprints: Entity Definitions

Entity Definitions are the first (and currently the only) resource type managed by the Blueprints module. An Entity Definition describes the schema for a kind of business object — its name, fields, nesting structure, tags, and inheritance chain.

### Capabilities

| Capability | Description |
|---|---|
| **Create** | Define a new entity with display name, optional description, field tree, tags, and optional parent entity (`extendsEntityId`). |
| **Read (single)** | Retrieve one entity definition by ID. |
| **Read (paged list)** | Paginated listing, ordered by name, with search on display name, description and schema name, boolean filter on `isAbstract`, and multi-tag filtering. Each item names the entities based on it. |
| **Update** | Modify display name, description, abstract flag, fields, and tags. Requires the current `eTag` for optimistic concurrency. Schema names of existing fields are preserved; new fields get generated schema names. Returns added/removed field lists. |
| **Delete** | Permanently remove an entity definition and its grain state. Refused while anything depends on it: other entities based on it, or relationships with other entities. |

### Schema Name Generation

Schema names are the stable, storage-safe identifiers for entities and fields. They are derived from the display name using camelCase conversion:

| Display Name | Generated Schema Name |
|---|---|
| `Customer Order` | `customerOrder` |
| `First Name` | `firstName` |
| `My CRM Entity` | `myCrmEntity` |

**Rules:**
- A display name can be in any language and is stored as typed. A schema name uses English letters and digits only, and nothing is translated.
- A name with other letters or digits, such as `Café` or `订单`, needs an explicit `schemaName`.
- Non-alphanumeric characters are treated as word separators.
- First word is fully lowercased; subsequent words are PascalCased.
- Schema names are immutable after creation. On update, existing fields keep their schema names; only newly added fields get generated names.
- A removed field or relationship side retires its schema name on that entity: fields by path (`address.city`), relationships by name. A generated name that is retired gets the next number (`price2`); asking for a retired name is rejected. An entity definition lists its retired field paths as `retiredFieldPaths`.
- The type of a saved field cannot change. Remove the field and add a new one.
- The following names are **reserved** and cannot be used as field schema names: `id`, `eTag`, `createdAt`, `updatedAt`, `isDeleted`, `tenantId`, `schemaName`, `type`.

### Field Types

| Type | Category | Supports Nested Fields |
|---|---|---|
| `String` | Primitive | No |
| `Number` | Primitive | No |
| `Boolean` | Primitive | No |
| `DateTime` | Primitive | No |
| `File` | Primitive | No |
| `Identifier` | Primitive | No |
| `Object` | Complex | Yes (required, min 1 nested field) |
| `Array` | Complex | Yes (required, min 1 nested field) |

### Validation Rules and Limits

| Constraint | Value |
|---|---|
| Display name length | 2 – 128 characters |
| Display name content | Must contain at least one letter or digit, in any language |
| Description length | Max 200 characters (entity, field and relationship side) |
| Top-level fields per entity | Max 100 |
| Nested fields per level | Max 50 |
| Maximum nesting depth | 5 levels |
| Tags per entity | Max 20 |
| Tag length | Max 64 characters |
| Tag format | `^[a-zA-Z0-9_-]+$` |
| Schema name duplicates | Not allowed within the same level; a field may share a name with its parent or entity |
| Schema name reserved words | Rejected at any depth |
| `Object`/`Array` fields | Must have ≥ 1 nested field |
| Primitive fields | Must not have nested fields |

---

## API Reference

**Base path:** `/blueprints/entity-definitions`
**Authentication:** Required (all endpoints)
**Tenant header:** `x-tenant` (required)

### Endpoints

| Method | Path | Description |
|---|---|---|
| `GET` | `/blueprints/entity-definitions` | List entity definitions (paged) |
| `GET` | `/blueprints/entity-definitions/tags` | List the tags in use |
| `GET` | `/blueprints/entity-definitions/{id}` | Get entity definition by ID |
| `POST` | `/blueprints/entity-definitions` | Create entity definition |
| `PUT` | `/blueprints/entity-definitions/{id}` | Update entity definition |
| `DELETE` | `/blueprints/entity-definitions/{id}` | Delete entity definition |
| `POST` | `/blueprints/entity-definitions/{id}/references` | Add a relationship |
| `PUT` | `/blueprints/entity-definitions/{id}/references/{schemaName}` | Change the names and descriptions of both sides |
| `DELETE` | `/blueprints/entity-definitions/{id}/references/{schemaName}` | Remove a relationship |

Relationships are described in [relationships.md](../../.cursor/skills/blueprint-agent/relationships.md).

### GET — List Entity Definitions

**Query parameters:**

| Parameter | Type | Default | Description |
|---|---|---|---|
| `skip` | int | 0 | Items to skip |
| `take` | int | 20 | Page size |
| `search` | string | — | A part of the display name, description or schema name, ignoring case |
| `isAbstract` | bool | — | Filter by abstract flag |
| `tags` | string | — | Comma-separated tag filter (e.g. `crm,billing`). Matches any of them, ignoring case |

Items are ordered by display name, ignoring case. Each one's `derived` names the entities based on it, at every level, without their relationships; `derivedIncomplete` says that they could not all be read.

**Response `200 OK`:**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "eTag": 1,
      "schemaName": "customerOrder",
      "displayName": "Customer Order",
      "description": "Represents a customer purchase order",
      "isAbstract": false,
      "extendsEntityId": null,
      "fields": [
        {
          "schemaName": "orderNumber",
          "displayName": "Order Number",
          "type": "String",
          "fields": null
        },
        {
          "schemaName": "totalAmount",
          "displayName": "Total Amount",
          "type": "Number",
          "fields": null
        },
        {
          "schemaName": "lineItems",
          "displayName": "Line Items",
          "type": "Array",
          "fields": [
            {
              "schemaName": "productName",
              "displayName": "Product Name",
              "type": "String",
              "fields": null
            },
            {
              "schemaName": "quantity",
              "displayName": "Quantity",
              "type": "Number",
              "fields": null
            }
          ]
        }
      ],
      "tags": ["orders", "crm"],
      "createdAt": "2026-03-01T12:00:00Z",
      "updatedAt": "2026-03-01T12:00:00Z"
    }
  ],
  "totalCount": 1
}
```

### GET — Get Entity Definition by ID

**Response `200 OK`:** single `EntityDefinitionDto` (same shape as an item in the list above, with what it inherits filled in).

#### Inheritance

`fields` and `references` are the entity's own. What it takes from its bases is listed apart and is never read back from an update:

```json
{
  "extendsEntityId": "<contact id>",
  "fields": [ { "schemaName": "born", "displayName": "Born", "type": "DateTime" } ],
  "bases": [
    { "entityId": "<contact id>", "entityDisplayName": "Contact", "fields": [], "references": [] },
    { "entityId": "<party id>", "entityDisplayName": "Party", "fields": [], "references": [] }
  ],
  "basesIncomplete": false,
  "derivedIncomplete": false,
  "derived": [ { "entityId": "<employee id>", "entityDisplayName": "Employee", "basedOnEntityId": "<person id>", "references": [ { "schemaName": "company", "name": "Company" } ] } ]
}
```

| Property | Notes |
|---|---|
| `bases` | Every base, nearest first, with its own fields and relationships. A relationship of a base is described as the base's own |
| `basesIncomplete` | A base does not exist, cannot be read, or the chain loops. A read never fails because of a base |
| `derived` | Every entity based on this one, at all levels, nearest level first, then by name, each with the entity it is directly based on (`basedOnEntityId`) and the names and schema names of its own relationships, which this entity cannot newly take. When they cannot be read after a change has been saved, `derived` is empty and `derivedIncomplete` is `true`. |

Get, update, add relationship and change relationship fill these. Create and the list leave them empty.

**Response `404 Not Found`:**

```json
{
  "type": "https://api.dilcore.com/errors/not-found",
  "title": "Resource Not Found",
  "status": 404,
  "detail": "Entity definition '3fa85f64-...' does not exist.",
  "errorCode": "NOT_FOUND"
}
```

### POST — Create Entity Definition

**Request body:**

```json
{
  "displayName": "Customer Order",
  "description": "Represents a customer purchase order",
  "isAbstract": false,
  "extendsEntityId": null,
  "fields": [
    {
      "displayName": "Order Number",
      "type": "String"
    },
    {
      "displayName": "Total Amount",
      "type": "Number"
    },
    {
      "displayName": "Line Items",
      "type": "Array",
      "fields": [
        {
          "displayName": "Product Name",
          "type": "String"
        },
        {
          "displayName": "Quantity",
          "type": "Number"
        }
      ]
    }
  ],
  "tags": ["orders", "crm"]
}
```

| Property | Type | Required | Notes |
|---|---|---|---|
| `displayName` | string | Yes | 2–128 chars, must contain at least one letter or digit |
| `description` | string | No | Max 200 chars |
| `isAbstract` | bool | No | Defaults to `false` |
| `extendsEntityId` | GUID | No | ID of the parent entity definition (must exist) |
| `schemaName` | string | No | Custom schema name override; auto-generated from `displayName` when omitted |
| `fields` | array | No | Field definitions (see field structure below); defaults to `[]` |
| `tags` | array | No | String tags; defaults to `[]` |

**Response `201 Created`:** `EntityDefinitionDto` with `Location` header pointing to the new resource.

**Response `409 Conflict`:** when `schemaName` already exists in the tenant.

**Response `400 Validation Error`:** a top-level field has a name that a base already has (see [Field names and inheritance](#field-names-and-inheritance)).

### PUT — Update Entity Definition

**Request body:**

```json
{
  "eTag": 1,
  "displayName": "Customer Order v2",
  "description": "Updated description",
  "isAbstract": false,
  "fields": [
    {
      "schemaName": "orderNumber",
      "displayName": "Order Number",
      "type": "String"
    },
    {
      "displayName": "Priority",
      "type": "String"
    }
  ],
  "tags": ["orders", "crm", "v2"]
}
```

| Property | Type | Required | Notes |
|---|---|---|---|
| `eTag` | long | Yes | Optimistic concurrency token from the last read |
| `displayName` | string | No | If provided, 2–128 chars |
| `description` | string | No | Max 200 chars; pass `null` to clear |
| `isAbstract` | bool | No | |
| `fields` | array | No | Full replacement of the field tree; omit it to keep the fields, send `[]` to remove them all. Existing fields (matched by `schemaName`) preserve their schema names and types. |
| `tags` | array | No | Full replacement |

**Response `200 OK`:** `EntityDefinitionDto`.

**Response `409 Conflict`** (ETag mismatch):

```json
{
  "type": "https://api.dilcore.com/errors/conflict",
  "title": "Conflict",
  "status": 409,
  "detail": "ETag mismatch for entity definition '...'. Expected 2, got 1.",
  "errorCode": "CONFLICT"
}
```

**Response `409 Conflict`** (`MODEL_BUSY`): another change to the model did not finish in time. Nothing was changed.

#### Field names and inheritance

A new top-level field cannot take, ignoring case, a name that a base has, and on update a name that an entity based on this one has. A generated name is checked like a typed one and is not numbered around it. Fields the entity already has stay saveable, so data that already clashes can still be edited. Nested names and the retired names of a base are not checked. The answer is `400`, with the field's place as the key:

```json
{
  "status": 400,
  "errorCode": "VALIDATION_ERROR",
  "errors": { "fields[1].schemaName": ["\"Contact\" already has a field with the schema name \"email\"."] }
}
```

For a derived entity the message is `"Person", which is based on this entity, already has a field with the schema name "email".` A base that does not exist is skipped by the check. When a base or derived entity cannot be read from storage, the save fails.

#### Relationship names and inheritance

A relationship side cannot newly take a name or schema name that a side of a base of its entity, or of an entity based on it, already uses. Names ignore case and surrounding spaces, schema names ignore case. This applies to both sides when a relationship is added, also with a new entity, and to a changed name when one is edited, so names that already clash can still be saved. It also covers two sides of one request that end up along one chain, such as a relationship between an entity and its base. A name left blank and a generated schema name are not refused but numbered. A base that does not exist is skipped; when storage cannot be read, the change fails.

A taken name is answered like one the entity itself uses: `409` with `RELATIONSHIP_NAME_TAKEN` or `RELATED_RELATIONSHIP_NAME_TAKEN`. A taken schema name is answered like that of a field: `400` `VALIDATION_ERROR`, with `schemaName` or `reverseSchemaName` as the key (`references[n].schemaName` or `references[n].reverseSchemaName` for a new entity). When both are taken, the name is said. The message names the entity that uses it:

```json
{ "status": 409, "errorCode": "RELATIONSHIP_NAME_TAKEN", "detail": "\"Contact\" already has a relationship called \"Employer\"." }
```

For a derived entity it is `"Person", which is based on this entity, already has a relationship called "Employer".`; about the related side, the related entity's name stands instead of "this entity".

### DELETE — Delete Entity Definition

**Response `200 OK`:** empty body.

**Response `409 Conflict`:** something depends on the entity. `blockers` lists at most 10 items, with the total. Entities based on it (`basedOn`) come first, then its relationships with other entities (`relationship`). A relationship with itself does not block.

```json
{
  "status": 409,
  "errorCode": "CONFLICT",
  "detail": "The entity cannot be deleted while other things depend on it.",
  "blockers": {
    "total": 2,
    "items": [
      { "id": "<entity id>", "name": "Vip Customer", "kind": "basedOn", "relatedId": null, "relatedName": null },
      { "id": "<relationship id>", "name": "Orders", "kind": "relationship", "relatedId": "<entity id>", "relatedName": "Order" }
    ]
  }
}
```

Creating, updating and deleting entities, and changing relationships, run one at a time in a workspace. So an entity cannot be created on a base while that base is being deleted: it waits, and is then refused because the base is gone. A change that waits more than about 10 seconds returns `409 Conflict` with `errorCode` `MODEL_BUSY`; nothing was changed, so send it again.

A relationship name is used once within an entity, ignoring case and surrounding spaces, and is kept apart from those of its bases and derived entities (see [Relationship names and inheritance](#relationship-names-and-inheritance)). Adding or renaming with a taken name returns `409 Conflict`; a name left blank is numbered (`Customer 2`). Asking for a schema name that a removed relationship used returns `400`.

These two refusals say which side they are about. "Related" is the other side, the one `reverseName` and `reverseSchemaName` describe. This also applies to the `references` of a new entity.

| `errorCode` | Status | Refused value |
|---|---|---|
| `RELATIONSHIP_NAME_TAKEN` | 409 | `name` |
| `RELATED_RELATIONSHIP_NAME_TAKEN` | 409 | `reverseName` |
| `RELATIONSHIP_SCHEMA_NAME_RETIRED` | 400 | `schemaName` |
| `RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED` | 400 | `reverseSchemaName` |

**Response `404 Not Found`:** standard ProblemDetails.

### Field Definition Structure (Input / Output)

```json
{
  "schemaName": "firstName",
  "displayName": "First Name",
  "type": "String",
  "fields": null
}
```

| Property | Type | Required on Create | Required on Update | Notes |
|---|---|---|---|---|
| `displayName` | string | Yes | Yes | 2–128 chars |
| `description` | string | No | No | Max 200 chars. An update replaces the field list, so omitting it clears it |
| `type` | string | Yes | Yes | One of: `String`, `Number`, `Boolean`, `DateTime`, `Object`, `Array`, `File`, `Identifier` |
| `schemaName` | string | No | No (but recommended for existing fields) | Auto-generated from `displayName` if omitted. On update, pass the existing `schemaName` to match and preserve it. |
| `fields` | array | Only for `Object`/`Array` | Only for `Object`/`Array` | Nested field definitions (recursive, same structure). Must have ≥ 1 item for complex types; must be `null`/absent for primitives. |

### Validation Error Response

```json
{
  "type": "https://api.dilcore.com/errors/data-validation-failed",
  "title": "Validation Failed",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "errorCode": "DATA_VALIDATION_FAILED",
  "errors": {
    "displayName": ["DisplayName is required."],
    "fields[0].type": ["Field type 'Invalid' is not valid. Allowed: String, Number, Boolean, DateTime, Object, Array, File, Identifier."]
  }
}
```

The keys above come from the request validators. A field that a rule of the model refuses, such as a changed type, a schema name used twice or removed before, or a name from which no schema name can be made, is answered with `errorCode` `VALIDATION_ERROR` and one error at a time. `errors` has one key, the place of the field by positions, such as `fields[2].fields[0]`, counted in the fields that were sent. A repeated name is reported on its second field. A list with too many fields is `fields`, or `fields[2].fields`.

```json
{
  "status": 400,
  "errorCode": "VALIDATION_ERROR",
  "detail": "Duplicate field schema name 'city'.",
  "errors": { "fields[1].fields[1]": ["Duplicate field schema name 'city'."] }
}
```

A refusal that is not about one field lists `errors` as `[{ "message": "..." }]`.

---

## AI Agent Instructions

The sections below provide context and constraints for AI agents operating over the Blueprints Entity Definitions API. Each agent has a distinct responsibility and should follow the guidelines for its role.

---

### Agent 1 — UI/UX Front-End Mockup Agent

**Role:** Design visual mockups and interaction flows for a front-end application that consumes the Entity Definitions API.

#### Context You Must Know

1. **Entity Definition is a schema builder.** Users are creating *types*, not *records*. The UI should feel like a form builder or a database table designer — not like a data-entry form.
2. **Field tree is recursive.** `Object` and `Array` fields contain nested fields up to 5 levels deep. The UI must handle nesting visually (tree view, indented list, or collapsible sections).
3. **Schema names are auto-generated and stable.** Users should never be asked to type schema names. Show them as read-only chips or secondary labels next to the display name.
4. **Tags are free-form labels.** Present them as a tag input (chips with autocomplete from existing tags in the tenant).
5. **Optimistic concurrency via `eTag`.** The front-end must read the current `eTag` before updating, and handle `409 Conflict` gracefully (e.g. "This definition was modified by another user. Reload and try again.").
6. **Pagination and search.** The list endpoint supports `skip`/`take`, `search` on display name, description and schema name, `isAbstract` toggle, and comma-separated `tags` filter. Design a list view with search bar, tag filter pills, and an "Abstract only" toggle.

#### Pages and Flows to Design

| Page | Key Elements |
|---|---|
| **Entity Definition List** | Paginated table/card list, search bar, tag filter, "Abstract only" toggle, create button. Each row shows: display name, schema name (secondary), field count, tags, created/updated dates, actions (edit, delete). |
| **Create Entity Definition** | Form with: display name input, description textarea, "Is Abstract" checkbox, parent entity selector (dropdown filtered to existing entities, optional), tag input, and a **Field Builder** section. Submit calls `POST`. |
| **Edit Entity Definition** | Same form pre-filled from `GET /{id}`. Must display and send `eTag`. Handle `409` with a conflict resolution prompt. Submit calls `PUT`. |
| **Field Builder (nested component)** | A tree/list UI allowing the user to add, remove, and reorder fields. Each field row has: display name input, type dropdown, and (for Object/Array) a nested field builder. Show schema name as a read-only badge. Enforce max depth (5) and max count per level (50) in the UI. |
| **Delete Confirmation** | Modal dialog confirming deletion with the entity name. |

#### Visual Guidelines

- Use a clean, minimal design. Entity definitions are technical objects — prioritize clarity over decoration.
- The field builder is the most complex component. Consider a drag-and-drop tree or an indented list with "add field" buttons at each level.
- Show field type icons (e.g. `Abc` for String, `#` for Number, `{ }` for Object, `[ ]` for Array).
- Surface validation errors inline next to the offending input, using the `errors` map from the API response (keys are dot-paths like `fields[0].displayName`).

---

### Agent 2 — Entity Structure Generation Agent

**Role:** Generate entity definition payloads by interpreting natural-language user requests and producing valid `POST /blueprints/entity-definitions` JSON bodies.

#### API Capabilities You Must Use

- **Endpoint:** `POST /blueprints/entity-definitions`
- **Authentication:** Bearer token (provided externally) + `x-tenant` header.
- **Content-Type:** `application/json`

#### JSON Template

Always generate output conforming to this structure:

```json
{
  "displayName": "<required — 2-128 chars, must contain at least one alphanumeric character>",
  "description": "<optional — max 200 chars>",
  "isAbstract": false,
  "extendsEntityId": "<optional GUID — only if the user explicitly references a parent entity>",
  "fields": [
    {
      "displayName": "<required — 2-128 chars>",
      "type": "<required — one of: String, Number, Boolean, DateTime, Object, Array, File, Identifier>",
      "fields": "<only for Object/Array — recursive array of field definitions; null or omit for primitives>"
    }
  ],
  "tags": ["<optional — alphanumeric, hyphens, underscores; max 64 chars each; max 20 tags>"]
}
```

#### Rules You Must Follow

1. **Never invent schema names.** Omit `schemaName` from the payload entirely — the API auto-generates them from display names.
2. **Field type selection:**
   - `String` — names, labels, descriptions, emails, URLs, addresses, statuses, and any free text.
   - `Number` — quantities, amounts, prices, percentages, scores, and numeric IDs.
   - `Boolean` — yes/no flags, toggles, and binary states.
   - `DateTime` — dates, timestamps, deadlines, and schedules.
   - `File` — attachments, images, documents, and uploads.
   - `Identifier` — references to other entities or external system IDs.
   - `Object` — groups related sub-fields together (e.g. "address with street, city, zip"). Must contain at least one nested field.
   - `Array` — lists of structured items (e.g. "line items" or "phone numbers with label and number"). Must contain at least one nested field.
3. **Nesting limits:** maximum 5 levels deep. Maximum 50 fields per nested level. Maximum 100 top-level fields.
4. **Tags:** if the user mentions a domain area (e.g. "CRM", "HR", "inventory"), add it as a lowercase tag. Always add tags that help categorize the entity.
5. **`isAbstract`:** set to `true` only if the user explicitly says this is a base/abstract entity not meant to hold data directly.
6. **`extendsEntityId`:** include only when the user explicitly names a parent entity *and* you can resolve its ID. If unsure, omit it and note the ambiguity.
7. **`description`:** always generate a concise one-sentence description summarizing the entity's purpose (max 200 chars).
8. **Validation awareness:** before emitting the JSON, mentally verify that all constraints in the validation rules table above are satisfied. If the user's request would violate a constraint, explain the issue and suggest an alternative.

#### Example: User Request and Expected Output

**User:** "Create an entity for tracking customer orders. Each order has a number, date, total amount, status, and a list of line items. Each line item has a product name, quantity, and unit price."

**Generated payload:**

```json
{
  "displayName": "Customer Order",
  "description": "Tracks customer purchase orders with line items.",
  "isAbstract": false,
  "fields": [
    { "displayName": "Order Number", "type": "String" },
    { "displayName": "Order Date", "type": "DateTime" },
    { "displayName": "Total Amount", "type": "Number" },
    { "displayName": "Status", "type": "String" },
    {
      "displayName": "Line Items",
      "type": "Array",
      "fields": [
        { "displayName": "Product Name", "type": "String" },
        { "displayName": "Quantity", "type": "Number" },
        { "displayName": "Unit Price", "type": "Number" }
      ]
    }
  ],
  "tags": ["orders", "crm"]
}
```

#### Handling Ambiguity

When the user's request is vague:
- Ask clarifying questions rather than guessing complex structures.
- For simple cases, make reasonable assumptions and state them explicitly (e.g. "I assumed Status is a String field; let me know if you'd prefer a predefined set of values").
- If the user names a field but doesn't specify the type, infer it from the field name using the type selection rules above.

---

## Getting Started

### Prerequisites

The Blueprints module depends on three platform-level services that must be configured before adding the module:

1. **Authentication & Authorization** — endpoints require an authenticated user.
2. **Multi-tenancy** — every request is tenant-scoped via the `x-tenant` header.
3. **Orleans** — grains handle single-writer concurrency per entity definition.

### 1. Configure Authentication

Register the authentication and authorization services before domain modules:

```csharp
builder.Services
    .AddAuthentication()   // or AddPlatformAuthentication(configuration) for Clerk
    .AddAuthorization();
```

The host must also add the middleware in the correct order:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

### 2. Configure Multi-Tenancy

Register the tenant resolver so the Blueprints module can resolve the current tenant from the `x-tenant` header and route to the correct MongoDB database:

```csharp
builder.Services.AddMultiTenancy<AppTenantInfo>(mtb =>
{
    mtb.WithStore<OrleansTenantStore>(ServiceLifetime.Scoped);
});
```

`TenantDatabasePrefixResolver` in `MultiTenant.MongoDb` uses the resolved tenant to derive the per-tenant database name automatically.

### 3. Configure Orleans

The Blueprints grains require an Orleans silo. For local development use localhost clustering; for production use Azure Table Storage or another clustering provider:

```csharp
builder.Host.UseOrleans((context, siloBuilder) =>
{
    // Local development
    siloBuilder.UseLocalhostClustering();

    // Register Blueprints grain storage (backed by MongoDB via the Store layer)
    siloBuilder.AddBlueprintsActors();
});
```

`AddBlueprintsActors()` registers the `BlueprintDefinitionStorage` grain storage provider and the AutoMapper profiles used by the grains.

### 4. Register the Module

Once the prerequisites are in place, register the Blueprints services (MediatR handlers, FluentValidation validators, Store layer):

```csharp
builder.AddBlueprintsModule();
```

### 5. Map Endpoints

```csharp
app.MapBlueprintsEndpoints();
```

### Configuration

The host requires a MongoDB connection string:

```json
{
  "MongoDbSettings": {
    "ConnectionString": "mongodb://localhost:27017"
  }
}
```

### Run Tests

```bash
dotnet test tests/Blueprints/
```