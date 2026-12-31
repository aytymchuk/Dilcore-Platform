# Web

The web app has two parts:

- `WebApp.Spa` is the user interface: React and TypeScript, built with Vite. It runs in the browser.
- `WebApp.Bff` is an ASP.NET Core host, the backend for frontend (BFF). The browser talks only to it.

To run the app, see [React app](../../README.md#react-app).

The React app calls only `/bff/**`, and every `/api` path returns 404. Under `make dev`, run the Platform API too and set `ApiSettings:BaseUrl`, as below.

## BFF endpoints

**No pass-through to the Platform API.** Each thing the app does has its own endpoint in the BFF, with its own response model. Do not forward a path, and do not return a type of a `*.Contracts` project.

| App calls | The BFF calls |
|---|---|
| `GET /bff/profile` | `GET /users/me` |
| `POST /bff/profile` | `POST /users/register` |
| `GET /bff/workspaces` | `GET /tenants` |
| `POST /bff/workspaces` | `POST /tenants` |
| `GET /bff/workspaces/{workspace}` | `GET /tenants/current` |
| `PUT /bff/workspaces/{workspace}` | `PUT /tenants/current` |
| `GET /bff/workspaces/{workspace}/permissions` | `GET /users/me/permissions` |
| `GET /bff/workspaces/{workspace}/entities?page=&search=&tag=&baseOnly=` | `GET /blueprints/entity-definitions`, and once more without them when nothing matches, for `hasEntities` |
| `GET /bff/workspaces/{workspace}/entity-tags` | `GET /blueprints/entity-definitions/tags` |
| `POST /bff/workspaces/{workspace}/entities` | `POST /blueprints/entity-definitions` |
| `GET /bff/workspaces/{workspace}/entities/{id}` | `GET /blueprints/entity-definitions/{id}` |
| `PUT /bff/workspaces/{workspace}/entities/{id}` | `PUT /blueprints/entity-definitions/{id}`, with the whole field tree, or without fields, so that they are kept |
| `DELETE /bff/workspaces/{workspace}/entities/{id}` | `DELETE /blueprints/entity-definitions/{id}` |
| `GET /bff/workspaces/{workspace}/entity-bases` | `GET /blueprints/entity-definitions`, every page |
| `POST /bff/workspaces/{workspace}/entities/{id}/relationships` | `POST /blueprints/entity-definitions/{id}/references` |
| `PUT /bff/workspaces/{workspace}/entities/{id}/relationships/{schemaName}` | `PUT /blueprints/entity-definitions/{id}/references/{schemaName}` |
| `DELETE /bff/workspaces/{workspace}/entities/{id}/relationships/{schemaName}` | `DELETE /blueprints/entity-definitions/{id}/references/{schemaName}` |

An entity is read and answered with its own `fields`, in their saved order, as `{ schemaName, name, type, description, fields }`. `type` is `String`, `Number`, `Boolean`, `DateTime`, `Object`, `Array`, `File` or `Identifier`, and `fields` holds the fields of an `Object` or `Array`, and is `null` for the other types. Inherited fields are not among them, and `fieldCount` counts the top level of its own only. `retiredFieldPaths` lists the schema name paths of removed fields, such as `address.zip`, which the app skips when it names a new field.

An entity is also answered with its `relationships`, each as `{ schemaName, type, entityId, entityName, name, description, reverseSchemaName, reverseName, reverseDescription, leadsTo }`. `type` is `ManyToOne`, `OneToMany` or `OneToOne` and reads from this entity. `name` is what this entity calls the relationship and `reverseName` what the entity at `entityId` does. `entityName`, both names, both descriptions and `reverseSchemaName` can be `null`. The list of entities still gives only the names of the related entities.

An entity in between connects two others: it has exactly two relationships, both `ManyToOne`. It is answered, and listed, with `connects`, the names of those two in the order of its relationships. For any other entity `connects` is empty. A relationship whose other end is such an entity has `leadsTo`, as `{ entityId, entityName }`: the entity reached through it, which can be this one. Otherwise `leadsTo` is `null`.

A new entity is sent as `{ name, schemaName, description, baseOnly, basedOn, relationships }` and answers `{ id }`. `relationships` is optional, and each is sent as a new relationship of an entity, described below. When a relationship is refused, the entity is not created. That refusal, or a failed save of the entity, makes the API try to undo the sides it added to related entities; the undo is not guaranteed. `null` in the place of a relationship is refused with 400. A refusal about one of them lists it in `errors` under its place, such as `references[1]`.

What an entity gets from its bases is answered beside its own, with a read and with every change that answers the entity: `bases`, nearest first, each as `{ id, name, fields, relationships }`, and `derived`, the entities based on it at every level, as `{ id, name, basedOnId, relationships }`, where `basedOnId` is the entity it is directly based on and each relationship is `{ schemaName, name }`. When they cannot be read after a change has been saved, `derived` is empty and `derivedIncomplete` is `true`. `basesIncomplete` says that a base is missing from `bases`. `basedOn` is `{ id, name }` of the nearest base, with an empty `name` when that one cannot be read.

A new relationship is sent as `{ type, entityId, schemaName, name, description, reverseSchemaName, reverseName, reverseDescription }`, and a change of its texts as `{ eTag, name, description, reverseName, reverseDescription }`, with the `eTag` of the entity. Both answer the entity. A removal takes no body and answers `{ schemaName }`. The keys of field errors are the API's, so read them without regard to case; `type` and `entityId` come back as `ReferenceType` and `RelatedEntityDefinitionId`.

A `PUT` may send `fields` as `{ schemaName?, name, type, description?, fields? }`. It is the whole tree: a saved field that is left out is removed. Leave `fields` out to keep them. A field without a `schemaName` is new, and the API makes its name. `null` in the place of a field is refused with 400. `name`, `description`, `tags`, `baseOnly` and `eTag` are sent as for any change. A refused field comes back in `errors` under its place, such as `fields[2].fields[0]`; the keys of the request validators look like `fields[0].DisplayName` or `fields[0].Fields[1].Type`, so read them without regard to case.

The browser never sends `x-tenant`. The BFF sets it from `{workspace}` in the address, and the API checks that the user belongs to it. Registration uses the email of the signed-in session; only a session without one takes the email the user types, and the form then lets them.

An error answer is problem details with a safe `detail`, a known `errorCode`, field `errors` and the API's `traceId`. The API's text is kept for invalid input, a missing record, a conflict (a taken schema name included) and an unknown tenant. A relationship adds the codes `RELATIONSHIP_NAME_TAKEN` and `RELATED_RELATIONSHIP_NAME_TAKEN` (409), `RELATIONSHIP_SCHEMA_NAME_RETIRED` and `RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED` (400), where "related" means the other entity's side. `MODEL_BUSY` (409) means that another change of the workspace's entities was under way; a change that is stale stays `CONFLICT`. A blocked deletion also keeps its `blockers`. Anything else gets the BFF's own text, and the original is logged without tokens or email addresses.

### Add an operation

This example returns the current user's registration date, in `WebApp.Bff`.

1. Add the path to `Constants/RouteConstants.cs`, for example `Account = "/account"`.
2. Add `Features/Identity/GetAccount/` with one type per file. The response holds only what the screen shows:

```csharp
internal sealed record GetAccountQuery : IQuery<AccountResponse>;

internal sealed record AccountResponse(DateTime RegisteredAt)
{
    public static AccountResponse From(UserDto user) => new(user.RegisteredAt);
}

internal sealed class GetAccountQueryHandler(IIdentityClient client, ApiAnswers answers)
    : IQueryHandler<GetAccountQuery, AccountResponse>
{
    public async Task<Result<AccountResponse>> Handle(GetAccountQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetCurrentUserAsync(cancellationToken);

        return answers.Read<UserDto, AccountResponse>(answer, AccountResponse.From);
    }
}

internal static class GetAccountEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAccountQuery(), cancellationToken);

        return result.ToEndpointResult(context);
    }
}
```

3. Map it in `Extensions/EndpointExtensions.cs`, inside the group it belongs to: `MapUserEndpoints`, or `MapWorkspaceEndpoints` for a path under `/workspaces/{workspace}`. The group checks the app's headers, the session and the workspace name.
4. A command reads its body with `RequestBody.ReadAsync`, after those checks.
5. Test it in `tests/Web/WebApp.Bff.Tests` against `StubPlatformApi`, and add it to `BffOperation.All`, which runs the access and failure tests for every operation.

## Sign-in

Users sign in on Clerk's hosted pages. The BFF keeps the tokens, and the browser gets only a `__Host-` cookie with a session key. `app/routes.tsx` puts every page except `/login-failed` behind `RequireSession`.

After the first sign-in, a user has no Platform account yet. `GET /bff/profile` answers 404 with `NOT_FOUND`, and `RequireProfile` sends them to `/register`. The form is prefilled from the Clerk claims that `/bff/session` returns. Registered users who open `/register` are sent home.

To sign in locally, put the client of the Development instance in the BFF's user secrets. `Dilcore client development` is managed in `Dilcore-Shared-InfraAsCode`. The local API address is the `ApiSettings:BaseUrl` key.

```bash
cd src/Web/WebApp.Bff
dotnet user-secrets set "AuthenticationSettings:Clerk:Authority" "<authority>"
dotnet user-secrets set "AuthenticationSettings:Clerk:Audience" "https://localhost:7191"
dotnet user-secrets set "AuthenticationSettings:Clerk:ClientId" "<client id>"
dotnet user-secrets set "AuthenticationSettings:Clerk:ClientSecret" "<client secret>"
dotnet user-secrets set "ApiSettings:BaseUrl" "https://localhost:7191"
```

For the local container, set the same values in `.env`; see `.env.example`. Without a Clerk client the app starts and shows that sign-in did not work.

A deployed BFF does not use those secrets. It loads Azure App Configuration: the `Shared` JSON, then the `WebApp.Bff` JSON. That blob holds the application name, the Clerk client, and `ApiSettings:BaseUrl`. `SpaDevServerSettings:Url` stays on the local launch profile.

## Development and container

Under `make dev`, the BFF forwards pages to the Vite dev server, because its launch profile sets `SpaDevServerSettings:Url`. Without that setting it serves the built files from `wwwroot` and sends security headers. The [Dockerfile](WebApp.Bff/Dockerfile) puts both parts into one image; the [root README](../../README.md#react-app) lists the commands.

The content security policy allows scripts, styles, fonts and requests from the app's own address only, plus inline styles for the toast library. A new library or external service can break it, and only the container shows that, so run `make docker-smoke` after adding one.

## The React app for a .NET developer

| In .NET | In `WebApp.Spa` |
|---|---|
| `Program.cs` service registration | `app/createServices.ts` |
| `IServiceCollection` and constructor injection | `useServices()` and function parameters |
| MediatR `IRequest<T>` | `defineQuery` and `defineCommand` |
| `IRequestHandler` | A function passed to `mediator.register` |
| `IPipelineBehavior` | `Behavior`, for example `errorToastBehavior` |
| FluentResults `Result<T>` | `Result<T>` in `shared/result` |
| Refit client | `ApiClient` in `shared/http` |
| Contracts DTO and its validator | A `zod` schema, which gives both the type and the check |
| Razor component | React component (`.tsx`) |
| `@layout` | A layout route in `app/routes.tsx` |

## Folders

```text
WebApp.Spa/src/
  app/                          starts the app: services, routes, layouts
  features/<domain>/<operation> one slice per user operation
  shared/                       building blocks every slice can use
```

`app` may import `features` and `shared`, `features` may import `shared`, and nothing imports upward. A slice does not import another slice, and `app` imports a slice only through its `index.ts`. `make lint` enforces this. `@/` stands for `src/`.

When a screen needs two slices, `app` joins them: it passes one slice's result or component to the other, as `app/HomeRoute.tsx` does. `shared/forms` has what forms have in common: `useFormValues`, `Field` and the API's field errors.

## How a request flows

1. A component calls `useRequestQuery` (read) or `useRequestCommand` (change).
2. The mediator runs the behaviors and then the handler.
3. The handler calls the API client, which adds the `X-CSRF` header and checks the response against a `zod` schema.
4. The handler returns a `Result`. The error toast behavior shows each error of a failed command.

A 401 response starts a sign-in: the login behavior goes to `/bff/login`, which returns to the same page. If a 401 comes back right after that, the page shows the error instead of looping.

The API client is `bff`, and its paths start below `/bff`. A path inside a workspace starts with `workspacePath(tenant)` from `shared/tenancy`.

[TanStack Query](https://tanstack.com/query) keeps the result of a query, so that components can share it. It keeps each tenant's results apart. It does not retry by itself; the retry behavior does.

## Slow starts and retries

The BFF and the API scale to zero when idle, so the first request can take a while.

- After 4 seconds the loader and the placeholders say that the server is waking up, and offer **Cancel** for a query. The loader counts from when loading started, not from the last request.
- While the app starts, until the first page has its content, the full-screen loader stays through the retries, so a warm-up of the API looks like one wait.
- A query that gets no answer, or 408, 502, 503 or 504, is tried again after 1, 2, 4 and then every 8 seconds. No new attempt starts after 150 seconds.
- A command is never repeated, because the server may have done it although the answer was lost.
- The BFF also retries a `GET` or `HEAD` twice, within a second or so, after a lost connection, 502 or 503. It uses Polly, on each HTTP client of the Platform API. Longer waits are the app's job, where the user sees them.
- One attempt may take 130 seconds. The BFF gives up on a silent API after 120 seconds.
- `/bff/session`, the app's first call, makes the BFF wake the API.

A sleeping BFF only makes the first page load slow: there is no app yet to say why.

## Cancel

Pass the handler's `signal` to the API client. Then a request ends when the user reloads, closes the tab or leaves for another site, and the BFF cancels its call to the API.

Moving to another screen inside the app drops a query that nothing shows any more. It does not stop a command: a form that should stop its command on leaving has to call `cancel()` itself.

- `useRequestQuery` returns `cancel()`. `QueryState` uses it and then offers **Try again**.
- `useRequestCommand` returns `cancel()`. It resets the command and refreshes the cached data.
- `useSendCommand` offers it to a form or button after 4 seconds, and says that the change may still have been saved.

Cancel means that the app stops waiting. It does not undo what the server has already done: a cancelled "create" may still have created.

## Areas and the main menu

A workspace has two areas. **App**, at `/workspaces/:tenant`, is for working with data. **Admin**, at `/workspaces/:tenant/admin`, is for setting the workspace up and needs `workspace.admin.access`. Everyone lands in App.

Admin pages are sections, [registered](#add-an-admin-section) in `app/adminSections.ts`. Import nothing from `app/admin` elsewhere: a static import would put its code in the first download, and `make lint` rejects it.

The menu of an area is data, built in `app/areaMenus.ts`:

```ts
const menu: MenuGroup[] = [
  {
    heading: 'Operations',
    items: [
      {
        id: 'customers',
        label: 'Customers',
        icon: Users, // every top-level item needs one, for the collapsed menu
        to: '/workspaces/acme/customers', // leave out for an item that only holds others
        items: [{ id: 'new', label: 'New this month', to: '/workspaces/acme/new' }],
      },
    ],
  },
]
```

The current item is the one with the longest `to` that the address is at or below. Set `end` when addresses below `to` belong to other items, as for a home.

## Add an Admin section

A section gets its menu item, route, permission check and row on the Admin home by being registered. Nothing else in the shell changes.

1. Create the slice for the operation, as in [Add a feature](#add-a-feature). Export its page from `index.ts`, and add its registration function to `app/features.ts`.
2. Add `app/admin/<Name>Page.tsx`, whose default export shows that page.
3. Add an entry to the list in `app/adminSections.ts`:

```ts
import { SlidersVertical } from 'lucide-react'
import { lazy } from 'react'

export const adminSections = defineAdminSections([
  {
    group: 'Workspace', // or 'Data setup' or 'People', which show in that order
    label: 'General',
    description: 'Name, description and web address', // shown on the Admin home
    icon: SlidersVertical,
    path: 'general', // under /workspaces/:tenant/admin/
    permission: 'workspace.settings.update',
    Page: lazy(() => import('./admin/GeneralPage')),
  },
])
```

`path` is made of words in lower case, such as `general` or `data/entities`. Two sections with the same path, or with one path under the other such as `data` and `data/entities`, fail the tests with a message that names both. Sections of a group show in the order of the list.

The page owns every address under its path, so it can have `Routes` of its own. A person without `permission` sees no menu item and no row, and the address shows **Access denied**. The API has to refuse them too. A group without a section to show is left out.

Register a section only when it is ready: there is no "coming soon".

For something left to set up, add `SetupStep`, a component that the Admin home shows above the sections to people who have the permission. It decides itself whether there is anything left, and renders nothing when there is not. It is part of the first download, so keep it small or load it with `lazy` inside its own `Suspense`.

`app/adminSections.test.tsx` shows a fake section at work: `App` takes `adminSections` in place of the registered list.

## Loading and forms

[Loading and forms](../../.rules/loading.md) says which to use when.

A route guard shows the full-screen loader in place of the placeholders:

```tsx
<QueryState query={session} loading={renderScreenLoading} Frame={WholeScreen}>
  {() => <Outlet />}
</QueryState>
```

`Frame` centres an error or a cancelled state on a page that has no layout yet, and `errorTitle` says what did not open there. A command says what did not happen with `failureTitle` in `defineCommand`, and its success toast takes `successMessage` as the title and `successDetail` below it.

A form sends with `useSendCommand` and locks itself while it does:

```tsx
const command = useSendCommand(saveName, { successMessage: 'Name saved.', onSuccess: close })

<LockableForm
  title="Rename workspace"
  intro="Your team sees this name. Choose one they will recognise."
  onSubmit={submit} // calls event.preventDefault() and command.send(input)
  isLocked={command.isSending}
  isSlow={command.canCancel} // says the server is waking up, and what Cancel leaves
  ifCancelled="the name may still be saved"
  actions={
    <>
      {command.canCancel && <CancelButton onClick={command.cancel} />}
      <LoadingButton type="submit" isLoading={command.isSending} loadingLabel="Saving…">
        Save
      </LoadingButton>
    </>
  }
>
  {/* fields */}
</LockableForm>
```

`LockableForm` shows the title and intro with `FormHeader`. In a popup, put the form straight into `DialogContent`: the header names and describes the popup, the fields scroll and `actions` stay in view. On a page, the header is a heading that names and describes the form. A `Field` takes advice about itself in `hint`.

`features/tenancy/create` is the example for a popup, and `features/identity/register` for a page.

`features/tenancy/settings` is the example for a page that changes what is already saved:

- `isUnavailable` on `LoadingButton` holds Save back until something changed and is valid. The button keeps the focus, as it does while sending.
- `LeaveGuard` asks before unsaved changes are lost, on moving inside the app and on closing the tab. It needs a data router, so a test renders the page with `createMemoryRouter`. Its `kept` prop is for changes held above the sections of a page, which moving below `within` does not lose. `features/blueprints/entity` is the example of a list changed as a draft and saved together.
- The command sends the `eTag` that the form started from. A command names the failures that its form explains with `isShownByForm` in `defineCommand`, and they get no toast. Here that is the 409 for a change made by someone else.
- A form with nothing typed follows the latest data. One with changes keeps its version until **Load latest**, which keeps the fields that were changed and takes the others. A button outside a form, such as Delete, uses `useSendCommand` and `LoadingButton` the same way, with `onClick` calling `send`.

## Empty lists

[React app rules](../../.rules/react.md#empty-lists) says which component to use when. A list shows its first step in place of the whole page, so the title and the controls of the list belong inside `QueryState`:

```tsx
<QueryState query={orders} empty={{ when: hasNone, show: <FirstOrder /> }}>
  {(items) => (
    <>
      <h1>Orders</h1>
      <OrderList items={items} />
    </>
  )}
</QueryState>
```

`features/tenancy/list` is the example, with `CreateFirstTenant` from `features/tenancy/create` as the first step. `app/HomeRoute.tsx` joins them.

## Errors

| Failure | What the user sees |
|---|---|
| A query | The message where the data would be, with **Try again**. No toast |
| A command | A toast for each error |
| Field errors of a command defined with `showsFieldErrors` | Nothing from the toast; the form shows them next to its fields |
| 403 for a query | **Access denied** where the data would be, with no button. No toast |
| 403 for a command | A toast that says "Access denied". The form stays as it was |
| 401 | A sign-in |
| 500 and other server faults | A fixed message with the `traceId` as a reference |
| 408, 504, or no answer within 130 seconds | "The server took too long to answer." |
| 502, 503 | "The server is unavailable. Try again in a moment." |
| No connection | "The connection was lost. Check your network." |
| A command with a timeout or a lost connection | The message above, then "Your change may still have been saved. Check before trying again." |
| Cancelled | Nothing |

Features do not handle 403. In a workspace, a 403 also marks the user's permissions for reload, so that menus and buttons match what is allowed. Code that shows a query without `QueryState` checks `isRefused` from `shared/data/RequestError` first. See the [React app rules](../../.rules/react.md).

A command that sets `showsFieldErrors` must show every field error it gets, also one for a field it has no input for. A query shown without `QueryState` has to show its own errors.

## Add a feature

This example shows the current user's registration date. First [add the BFF operation](#add-an-operation), then create `features/identity/account`.

`getAccount.ts` holds the request and its handler:

```ts
import { z } from 'zod'

import type { RegisterFeature } from '@/shared/di/services'
import { defineQuery } from '@/shared/mediator/requestType'

const accountSchema = z.object({ registeredAt: z.string() })

export type Account = z.infer<typeof accountSchema>

export const getAccount = defineQuery<void, Account>('identity/getAccount')

export const registerAccount: RegisterFeature = (mediator, { bff }) => {
  mediator.register(getAccount, (_, signal) => bff.get('/account', accountSchema, signal))
}
```

`AccountPage.tsx` shows it. `QueryState` handles loading, errors and retry:

```tsx
import { useRequestQuery } from '@/shared/data/useRequest'
import { QueryState } from '@/shared/states/QueryState'

import { getAccount } from './getAccount'

export function AccountPage() {
  const account = useRequestQuery(getAccount, undefined)

  return <QueryState query={account}>{(user) => <h1>{user.registeredAt}</h1>}</QueryState>
}
```

`index.ts` is the only file `app` can import:

```ts
export { registerAccount } from './getAccount'
export { AccountPage } from './AccountPage'
```

Then connect the slice:

1. Add `registerAccount` to the list in `app/features.ts`.
2. Add a route for `AccountPage` in `app/routes.tsx`.

A command that changes data does not refresh queries by itself. After it succeeds, call `queryClient.invalidateQueries` with the query's name, for example `{ queryKey: [getAccount.name] }`.

## Tests

Tests sit next to the code. `*.test.ts` runs in Node and `*.test.tsx` in Chromium. Write the test first, as described in [Testing](../../.rules/testing.md).

Every service can be replaced. `renderWithServices` and `testServices` in `shared/testing` render one component with fakes. `createServices({ fetch })` runs the real services against a fake server.

## UI components

Components come from [shadcn/ui](https://ui.shadcn.com). Its CLI copies their source into `shared/ui`, so you can change them. Run `npx shadcn@latest add <name>` in `WebApp.Spa` to add one, then `npm run format`. Add only what you use, because unused code counts against the coverage limits.

There are two local changes. `shared/ui/sonner.tsx` takes the theme from the app, not from `next-themes`. `shared/ui/dialog.tsx` is laid out for forms: a sheet on a phone, no padding of its own, a larger close button, `isLocked` on `DialogContent` which dims that button, and `InDialogContext` from `shared/ui/dialogContext.ts`. It has no `DialogHeader` or `DialogFooter`. If you overwrite one of these files, make its change again, and remove `next-themes`. `tooltip.tsx` and `popover.tsx` are written in the same style, without the animations.

Colors are CSS variables in `shared/styles/global.css`. The app follows the system's light or dark setting until the user picks one.