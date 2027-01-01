# Dilcore glossary

Business terms for Dilcore: users, roles, actions, and entities. Technical names, layers, hosts, and test fixtures live in the matching `AGENTS.md` or `.rules/` file. Proposed language from design docs is marked **proposed** and is not current product behavior unless noted.

## People

**User**

A person with a Dilcore account. A user has an email, a name, and an external identity from the sign-in provider. Synonyms: platform user, profile.

**Identity**

The part of Dilcore that owns user accounts, registration, and each user's tenant memberships.

**Identity id**

The sign-in provider's identifier for a user, such as a Clerk subject. Distinct from Dilcore's own user id.

**Registered user**

A user who has completed registration. Only a registered user can create a tenant.

## Organizations

**Tenant**

A customer organization or workspace. Users create tenants and work inside a current tenant. Synonyms: organization, workspace.

**System name**

The stable tenant identifier, written in lower-kebab-case. Callers use it to name the current tenant.

**Storage identifier**

The immutable tenant key that keeps that tenant's data separate.

**Current tenant**

The tenant a user is acting in for a given request or screen.

## Membership and roles

**Tenant access**

A user's membership in one tenant, including the roles they hold there. Synonym: membership.

**Owner**

The tenant role given to the user who creates a tenant. An owner has every permission. Owner is the only role assigned today.

**Member**

The tenant role for a person who uses the workspace but does not administer it. A member has no permissions beyond membership. A member cannot be assigned yet.

**Access Control**

**Proposed** home for membership, roles, invitations, and custom roles. Today membership still lives on the user, and roles grant fixed permissions.

**Invitation**

**Proposed** offer for a user to join a tenant. Invitations are not implemented.

**Permission**

A named right in one tenant, granted through a role. Today the permissions are admin access, updating settings, and managing Blueprints. Every member can read Blueprints.

## Schema

**Blueprints**

The tenant's schema: the business object types, fields, and relationships that tenant defines. Synonym: schema.

**Blueprint**

Informal name for a tenant's Blueprints schema. Not a separate stored thing.

**Entity definition**

The schema for one business object type: display name, schema name, fields, tags, whether it is abstract, an optional parent type, and relationships. Synonyms: entity, entity type. Screens say **Entity**.

**Base entity**

An entity definition that another one is based on. The other one has the base's fields and relationships as well as its own, also those of the base's own base. They are changed on the base. A field cannot be added with the schema name of a field that is already there from a base, and a relationship cannot take a name that one along the same bases already uses. Screens say **Based on** and **Base of**.

**Field**

A typed member of an entity definition. Object and array fields can contain nested fields.

**Relationship**

A link from one entity definition to another. Each side has its own name and description, and the name is used once within its entity definition. Cardinality is one-to-one, one-to-many, or many-to-one; many-to-many goes through an entity in between. Synonyms: reference, entity reference. Screens say **Relationship**.

**Entity in between**

An entity definition that connects two others, or one with itself, so that each record of one can relate to many of the other. It has exactly two relationships, both many-to-one. It is an ordinary entity definition in every other way. Screens say that it **Connects** the two.

**Record**

One stored item of an entity definition that is not abstract, in one tenant. Its id is used by no other record of the tenant, except possibly among records created before ids were kept unique across entities. It holds values for the entity's own and inherited fields, and links to related records through the entity's own relationships.

**Data setup**

The group of the Admin menu where a workspace works on its Blueprints.

**Schema name**

The stable camelCase name of an entity definition, field or relationship side, in English letters. Display names can change; schema names stay the same, and a removed one is not used again on that entity. That of a relationship side ends with `Id` when it leads to one record and `Ids` when it leads to many. Fields and relationships of an entity and of the entities along its bases cannot share one.

## Actions

**Register**

Create the Dilcore user account for a signed-in person.

**Create tenant**

Create an organization. The creator becomes its owner.

**Select tenant**

Choose the current tenant for later work.

**Define entity**

Create, change, or remove an entity definition in the current tenant.

**Create record**

Add a record to an entity in the current tenant.

**Get record**

Open one record of an entity in the current tenant by its id, with the values stored for it.

**Update record**

Change some values of a record of an entity in the current tenant and keep the rest. It needs the record's current eTag, so that a change made in between is not overwritten.

**Link records**

Point a record to a record of a related entity, through a relationship, while creating or updating it. Either side can be used. A record of an entity based on the related one does not count. A record can be linked to only as many records as the relationship allows. Deleting a record leaves what points to it unchanged.

**Delete record**

Remove a record of an entity in the current tenant for good. It needs the record's current eTag, so that a record changed in between is not removed. Records that point to it are not changed.

**Relate entities**

Add or remove a relationship between entity definitions, or change the names and descriptions of its sides.