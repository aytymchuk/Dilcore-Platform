# WebApp.Spa

React and TypeScript single-page app built with Vite. It is served to the browser by `WebApp.Bff`. It is not a .NET project and is not part of the solution.

Code is split into `app` (composition root), `features/<domain>/<operation>` (slices with a public `index.ts`), and `shared`. Dependencies point from app to features to shared. A slice does not import another slice. `features/identity/session` guards every page except `/login-failed`, and the login behavior in `shared/mediator` turns a 401 into a visit to `/bff/login` (`shared/auth`).

Signed-in people without a Platform account are sent to `/register`. `features/identity/profile` asks `/bff/profile` and holds the two route guards, `features/identity/register` is the form, which repeats the limits of `RegisterUserDtoValidator`, and `features/identity/user-menu` shows the name, the email and sign-out. `app` joins them: the claims from `features/identity/session` prefill the form, where an email of the session cannot be changed, and registering refreshes the profile. A page restored from the back/forward cache is reloaded, so that it does not keep waiting for a sign-in.

`features/identity/permissions` is the one place the app reads the current user's permissions from: `usePermissions()` asks `/bff/workspaces/{workspace}/permissions` for the workspace in the address and grants nothing for another workspace's answer. It only decides what to show; the API enforces the permissions.

`features/tenancy/list` is the home page's list of workspaces, with cards of one size, and the header's workspace switcher. `features/tenancy/create` is the create card and its dialog, and the first step for a person without a workspace; both use one form. `features/tenancy/settings` is the Admin section Workspace → General, where the name and description are changed; `app/admin/GeneralPage.tsx` refreshes the top bar and the list after a save. `shared/tenancy/workspaceTexts.ts` repeats the limits of `TenantTextRules` for both forms. `features/tenancy/workspace` reads the current tenant, and shows one "not available" message when the API answers that it is unknown or forbidden. `app` wraps the workspace pages in it, so the message shows once, in place of the page. `app/AppHome.tsx` is the home of App: it says what happens next in an empty workspace, with a button to Admin for a person with `workspace.admin.access`. `app` joins them: creating refreshes the list, the first workspace is opened, and the switcher shows the current tenant's display name.

`features/blueprints/entities` is the Admin section Data setup → Entities: the list of entities, page by page, with the page in the address. `features/blueprints/create` is the button and popup that create one. `shared/blueprints/schemaName.ts` repeats the rules of `SchemaNameGenerator` for it and for the fields; `schemaNameExamples.json` beside it is read by its tests and by `Blueprints.Domain.Tests`. `features/blueprints/entity` is the page of one entity at `entities/:id/:section`, with its fields, relationships and settings, and deleting it. Fields are changed in a draft (`field*.ts`: changes, counts, schema names, the payload, error locations and reapplying over a newer version) that `useFieldsDraft` holds above the sections and that is saved as the whole tree. One `LeaveGuard` there asks before the entity is left, and before the Settings section is left with something typed. Relationships (`relationship*.ts`: the schema, the requests, the sentences that each rule reads as, suggested and taken names) are added, renamed and removed in popups and saved at once, for both entities: the entity that a change answers with is taken over, and the other one is asked for again. Names are typed for both sides, and `relationshipSentences.ts` is the one place that turns `ManyToOne`, `OneToMany`, `OneToOne` and the many to many choice into words. Many to many is no relationship type: it creates an entity in between with two `ManyToOne` relationships, whose name is typed in the first step and four side names in the second (`useBetween`, `useManySides`, `ManyNamesForm`). Its success toast offers to add fields to the new entity. An entity in between is derived by the server: its `connects` shows in the list and on its page, and a relationship's `leadsTo` says what it leads to through it. `shared/blueprints/entityTexts.ts` repeats the limits of an entity's name and description. `app/admin/EntitiesPage.tsx` joins the three and tells them whether the person may only view, from `workspace.blueprints.manage`.

A workspace has two areas: App at `/workspaces/:tenant` and Admin at `/workspaces/:tenant/admin`. `app/useArea.ts` decides which one is shown and whether the person may switch, from `workspace.admin.access`. `app/AdminRoute.tsx` shows access denied without that permission and otherwise loads `app/admin`, which nothing else may import, so that its code arrives only when Admin is opened. `app/areaMenus.ts` builds what each area's menu lists.

Admin grows by sections. `app/adminSection.ts` says what a section is, `app/adminSections.ts` lists them, and the Admin menu, routes, permission checks and home all come from that list. [../README.md](../README.md#add-an-admin-section) shows how to add one.

`shared/navigation` is the main menu of both areas. `MainMenu` takes groups of items, nested up to three levels, and shows them on the left, or in a bottom bar and a sheet below 768px. `MenuStateProvider` keeps each user's collapsed choice, and `useMenuState().collapseForNow()` collapses the menu for a while without changing it.

The route guards and the workspace layout ask for one full-screen loader (`shared/loading`) until there is something to show. After opening or reloading it stays until the first page has its content: `LoadingState` asks for it instead of drawing placeholders. `index.html` holds a copy of it for the time before the code arrives, and `public/theme.js` sets the theme before the first paint. Forms and buttons that change data use `useSendCommand`, `LockableForm` and `LoadingButton` from `shared/forms`. `LockableForm` requires a title and an intro and shows them with `FormHeader`, in a popup or on a page, as [Loading and forms](../../../.rules/loading.md) says.

Pages with an empty list, an empty part or a search without a result use `QueryState`'s `empty`, `FirstStep`, `EmptySection` and `NoMatch` from `shared/states`, as the [React app rules](../../../.rules/react.md) say.

`app/createServices.ts` is the composition root and `app/routes.tsx` holds the routes and layouts. `shared` holds the form helpers, the typed mediator with its error toast, login, forbidden and retry behaviors, cancellation of requests, the login redirect, the client of the BFF, the `Result` type, data hooks over TanStack Query, the theme, shadcn/ui components, the main menu, and the loading, error, access-denied and not-found states. A 403 is shown in place by this shared code; `app/createServices.ts` also reloads the workspace's permissions after one. [../README.md](../README.md) explains how they fit and how to add a feature.

ESLint (`eslint.config.js`) enforces these boundaries, and `eslint.config.test.ts` covers them. Vitest runs `*.test.ts` in Node and `*.test.tsx` in Chromium, next to the code they test. Coverage requirements are in [Testing](../../../.rules/testing.md).

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
- [Testing](../../../.rules/testing.md)
- [React app](../../../.rules/react.md)
- [Loading and forms](../../../.rules/loading.md)