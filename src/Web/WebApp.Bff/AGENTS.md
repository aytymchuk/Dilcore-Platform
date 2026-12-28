# WebApp.Bff

ASP.NET Core backend for frontend that will serve the React app in `WebApp.Spa`, replacing the Blazor `WebApp`. The browser talks only to this host.

It signs users in through Clerk and keeps their tokens on the server. It forwards the React app's API calls to the Platform API.

| Path | What it does |
|---|---|
| `/bff/login` | Signs in with authorization code and PKCE, then returns to a local `returnUrl` |
| `/bff/logout` | Ends the BFF session and the Clerk session. Clerk gets the client ID, never the ID token |
| `/bff/session` | Returns the user's name, email, first name and last name from the claims, never a token |
| `/api/users/**`, `/api/tenants/**` | Forwarded to the Platform API with the session's access token |
| `/signin-oidc`, `/signout-callback-oidc` | Clerk redirects here. The sign-out callback always returns to `/`, with or without `state` |
| `/health` | Health check |

`Features/Identity/<Operation>` holds the endpoints. `Authentication` holds the session cookie, the encrypted ticket store, the token refresh and the Clerk options. `Access` decides which requests the React app could have sent: `/bff/session` and the proxied API need `Sec-Fetch-Site: same-origin` and `X-CSRF`, and sign-in and sign-out are refused from other sites.

The cookie holds only a session key. Sessions live in process memory for at most 7 days, so the app runs as one replica, and a restart signs everyone out. An expired access token is refreshed once per session, and a failed refresh ends the session.

Sign-in is on when `AuthenticationSettings:Clerk:ClientId` or `ClientSecret` is set, and then `Authority`, `Audience`, `ClientId` and `ClientSecret` are all required. These keys, and `ApiSettings:BaseUrl`, must stay out of `appsettings.json`, which overrides environment variables.

Local `make dev` and the local container read those values from user secrets or `.env`. A deployed host loads Azure App Configuration the same way as WebApi and WebApp: `Shared`, then the `WebApp.Bff` JSON. That blob holds the application name, the Clerk client, and `ApiSettings:BaseUrl`. `Proxy` forwards the two API areas to `ApiSettings:BaseUrl` without the `/api` prefix. Each API is a `BackendApi`: a client name, an address, the path prefix to drop and the routes the app may call. `AddBackendApi` gives it its own client of the HTTP client factory, which pools and renews connections and keeps no cookies; the Platform API's is `platform-api`. Each client retries a `GET` or `HEAD` without a body twice, after a lost connection, 502 or 503; `TransientFailures` holds that rule. Commands are never repeated, and there is no Polly timeout or circuit breaker. `RetryLog` writes a warning for each failed attempt that is retried and an error when the last one fails, with the method, the address without its query, and the status or exception. A further API gets the same rules and the same user access token, so it has to accept that token's audience. It drops the browser's cookies, `Authorization` and forwarded headers, and the API's cookies, cache headers, `Location`, `Server`, `X-Powered-By` and `Access-Control-*` headers, so that answers do not describe the API. Kestrel sends no `Server` header of its own. A path with a backslash or an encoded slash gets 404. A command is sent once, and an eligible read up to three times. A request is given up when the browser gives up, and may stay silent for 120 seconds, so that a cold start of the API can finish. Its own refusals and failures (401, 403, 502, 503, 504) are problem details with `errorCode` and `traceId`; the status and body of the API's answers pass through unchanged. Without the address the proxy answers 503.

`/bff/session` also sends the API one request without credentials and does not wait for it, so that an API that scaled to zero starts before the app needs it.

With `SpaDevServerSettings:Url` set, as in the launch profile, it forwards every other request to the Vite dev server. Otherwise it serves the built React files from `wwwroot`, returns `index.html` for app routes, answers 404 under `/api` and `/bff`, and sends a content security policy and other security headers.

`Dockerfile` builds the React app and this host into one image, from the repository root. `Dockerfile.dockerignore` lists what the build can see. `tools/docker-smoke.cjs` checks the running container and the image. `tests/Web/WebApp.Bff.Tests` covers health, forwarding, hosting, headers, sign-in and the API proxy.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
- [Core patterns](../../../.rules/core.md)
- [Testing](../../../.rules/testing.md)