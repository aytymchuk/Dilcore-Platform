# WebApp.Bff

ASP.NET Core backend for frontend that will serve the React app in `WebApp.Spa`, replacing the Blazor `WebApp`. The browser talks only to this host.

It signs users in through Clerk and keeps their tokens on the server. The Platform API proxy is not implemented yet.

| Path | What it does |
|---|---|
| `/bff/login` | Signs in with authorization code and PKCE, then returns to a local `returnUrl` |
| `/bff/logout` | Ends the BFF session and the Clerk session |
| `/bff/session` | Returns the user's name and email, never a token |
| `/signin-oidc`, `/signout-callback-oidc` | Clerk redirects here |
| `/health` | Health check |

`Features/Identity/<Operation>` holds the endpoints. `Authentication` holds the session cookie, the encrypted ticket store, the token refresh and the Clerk options. `Access` decides which requests the React app could have sent: `/bff/session` needs `Sec-Fetch-Site: same-origin` and `X-CSRF`, and sign-in and sign-out are refused from other sites.

The cookie holds only a session key. Sessions live in process memory for at most 7 days, so the app runs as one replica, and a restart signs everyone out. An expired access token is refreshed once per session, and a failed refresh ends the session.

Sign-in is on when `AuthenticationSettings:Clerk:ClientId` or `ClientSecret` is set, and then `Authority`, `Audience`, `ClientId` and `ClientSecret` are all required. These keys, and `ApiSettings:BaseUrl`, must stay out of `appsettings.json`, which overrides environment variables.

Local `make dev` and the local container read those values from user secrets or `.env`. A deployed host loads Azure App Configuration the same way as WebApi and WebApp: `Shared`, then the `WebApp.Bff` JSON. That blob holds the application name, the Clerk client, and `ApiSettings:BaseUrl`. The `/api` proxy is not implemented yet, so the API address is stored and not called.

With `SpaDevServerSettings:Url` set, as in the launch profile, it forwards every other request to the Vite dev server. Otherwise it serves the built React files from `wwwroot`, returns `index.html` for app routes, answers 404 under `/api` and `/bff`, and sends a content security policy and other security headers.

`Dockerfile` builds the React app and this host into one image, from the repository root. `Dockerfile.dockerignore` lists what the build can see. `tools/docker-smoke.cjs` checks the running container and the image. `tests/Web/WebApp.Bff.Tests` covers health, forwarding, hosting, headers and sign-in.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
- [Core patterns](../../../.rules/core.md)
- [Testing](../../../.rules/testing.md)