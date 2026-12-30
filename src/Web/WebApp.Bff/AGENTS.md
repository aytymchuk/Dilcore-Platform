# WebApp.Bff

ASP.NET Core backend for frontend that serves the React app in `WebApp.Spa`. The browser talks only to this host.

It signs users in through Clerk and keeps their tokens on the server. It answers the React app's calls with its own endpoints, which call the Platform API. There is no pass-through to the Platform API: an endpoint returns its own model, never a type of a `*.Contracts` project, so that the browser sees only what a screen uses.

| Path | What it does |
|---|---|
| `/bff/login` | Signs in with authorization code and PKCE, then returns to a local `returnUrl` |
| `/bff/logout` | Ends the BFF session and the Clerk session. Clerk gets the client ID, never the ID token |
| `/bff/session` | Returns the user's name, email, first name and last name from the claims, never a token |
| `/bff/profile` | Reads the profile, or registers the user with the session's email |
| `/bff/workspaces` | Lists and creates workspaces |
| `/bff/workspaces/{workspace}` | Reads and changes one workspace |
| `/bff/workspaces/{workspace}/permissions` | Reads the user's permissions there |
| `/bff/workspaces/{workspace}/entities` | Lists the entities there, 20 to a `page`, narrowed by `search`, `tag` (repeated) and `baseOnly`, and creates one, with its first relationships if any |
| `/bff/workspaces/{workspace}/entities/{id}` | Reads, changes and deletes one entity, with its tree of fields. A change without `fields` keeps them |
| `/bff/workspaces/{workspace}/entities/{id}/relationships` | Connects an entity to another one, or to itself |
| `/bff/workspaces/{workspace}/entities/{id}/relationships/{schemaName}` | Changes the texts of a relationship, or removes it |
| `/bff/workspaces/{workspace}/entity-tags` | Lists the tags that the entities there have |
| `/bff/workspaces/{workspace}/entity-bases` | Lists what a new entity can be based on, with the fields each brings |
| `/api/**` | 404 |
| `/signin-oidc`, `/signout-callback-oidc` | Clerk redirects here. The sign-out callback always returns to `/`, with or without `state` |
| `/health` | Health check |

`Features/<Domain>/<Operation>` holds the endpoints, one MediatR slice per operation. `PlatformApi` holds the calls to the Platform API and `Errors` what the browser hears of a failure. `Authentication` holds the session cookie, the encrypted ticket store, the token refresh and the Clerk options. `Access` decides which requests the React app could have sent: everything in the `/bff` group needs `Sec-Fetch-Site: same-origin` and `X-CSRF`, everything but `/bff/session` needs a session, and sign-in and sign-out are refused from other sites.

The cookie holds only a session key. Sessions live in process memory for at most 7 days, so the app runs as one replica, and a restart signs everyone out. An expired access token is refreshed once per session, and a failed refresh ends the session.

Sign-in is on when `AuthenticationSettings:Clerk:ClientId` or `ClientSecret` is set, and then `Authority`, `Audience`, `ClientId` and `ClientSecret` are all required. These keys, and `ApiSettings:BaseUrl`, must stay out of `appsettings.json`, which overrides environment variables.

Local `make dev` and the local container read those values from user secrets or `.env`. A deployed host loads Azure App Configuration the same way as WebApi: `Shared`, then the `WebApp.Bff` JSON. That blob holds the application name, the Clerk client, and `ApiSettings:BaseUrl`.

The operations use the Refit clients and `Safe*` methods of `WebApi.Client`. `UserRequestHandler` adds the session's access token, and `x-tenant` from the workspace in the address; the API checks membership. The clients keep no cookies, follow no redirects and do not retry by themselves. The BFF retries a `GET` or `HEAD` without a body twice, after a lost connection, 502 or 503; `TransientFailures` holds that rule. Commands are never repeated, and there is no Polly timeout or circuit breaker. `RetryLog` writes a warning for each failed attempt that is retried and an error when the last one fails, without the query of the address. A call is given up when the browser gives up, and after 120 seconds, so that a cold start of the API can finish. Without `ApiSettings:BaseUrl` the endpoints that need the API answer 503.

A response model holds only the fields the React app uses; an `eTag` is sent as text. Errors are problem details with a safe `detail`, a known `errorCode`, field `errors` and the API's `traceId`. `ApiErrorTranslation` keeps the API's text for invalid input, a missing record, a conflict, a taken schema name, a taken or retired relationship name, a busy model and an unknown tenant, and replaces the rest. A blocked deletion also keeps its `blockers`, read into the BFF's own model. `ApiAnswers` logs the original with tokens and email addresses removed. [../README.md](../README.md#add-an-operation) shows how to add an operation.

`/bff/session` also sends the API one request without credentials and does not wait for it, so that an API that scaled to zero starts before the app needs it.

With `SpaDevServerSettings:Url` set, as in the launch profile, it forwards every other request to the Vite dev server. Otherwise it serves the built React files from `wwwroot`, returns `index.html` for app routes, answers 404 under `/api` and `/bff`, and sends a content security policy and other security headers.

`Dockerfile` builds the React app and this host into one image, from the repository root. `Dockerfile.dockerignore` lists what the build can see. `tools/docker-smoke.cjs` checks the running container and the image. `tests/Web/WebApp.Bff.Tests` covers health, forwarding, hosting, headers, sign-in and every endpoint.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
- [Core patterns](../../../.rules/core.md)
- [Testing](../../../.rules/testing.md)