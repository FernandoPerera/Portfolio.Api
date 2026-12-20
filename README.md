# Personal Portfolio & Technical Blog API

---
## Overview
Backend of the portfolio: .NET 10 and C# 14 with Clean Architecture, Tactical DDD and functional programming (`LanguageExt`), EF Core on PostgreSQL, and tests with xUnit, Shouldly, NSubstitute and Testcontainers.

---
## Developer Guidelines
* **Agent Quick Rules:** Read [`CLAUDE.md`](./CLAUDE.md)
* **Architecture Rules:** See [`docs/architecture.md`](./docs/architecture.md)
* **Testing Guidelines:** See [`docs/testing.md`](./docs/testing.md)
* **Planning Workflow:** See [`docs/planning.md`](./docs/planning.md)
* **Logging:** See [`docs/logging.md`](./docs/logging.md)

---
## Quick Start

### Requirements
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* [Docker](https://www.docker.com/products/docker-desktop/), for the local database and for the tests
* A GitHub OAuth App (for the owner login, see [`docs/authentication.md`](./docs/authentication.md))

### Configuration
`appsettings.json` only has empty keys and public URLs, so the API needs these settings before it starts. Locally, set them with [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets); in production, use environment variables with `__` as separator (`GitHub__ClientSecret`). The API validates them at startup and does not start if one is missing or invalid: `Jwt:SigningKey` needs at least 32 characters, `Jwt:AccessTokenMinutes` and `Jwt:RefreshTokenDays` must be positive and `Admin:GitHubUserId` numeric.

| Setting | Secret? | Description |
|---|---|---|
| `Database:ConnectionString` | Yes | Npgsql connection string of the PostgreSQL database. `appsettings.Development.json` already points to the local one from `docker/compose.local.yaml` |
| `Jwt:SigningKey` | Yes | Key used to sign the access tokens |
| `GitHub:ClientId` | No | Client id of the GitHub OAuth App |
| `GitHub:ClientSecret` | Yes | Client secret of the GitHub OAuth App |
| `GitHub:RedirectUri` | No | Callback registered in the OAuth App (`.../v1/auth/github/callback`) |
| `Auth:FrontendRedirectUri` | No | Web address where the user lands after the login: the back office, `{web}/admin` (locally `http://localhost:3000/admin`) |
| `Auth:RefreshCookie:Secure` | No | Whether the refresh cookie only travels over HTTPS. `true` by default and `false` in `Development`. Never turn it off in production |
| `Admin:Username` | No | GitHub username of the owner |
| `Admin:GitHubUserId` | Yes | Numeric GitHub id of the owner, the only one allowed to write |
| `Cors:AllowedOrigins` | No | Origins of the web allowed to call the API from a browser, for example `http://localhost:3000`. It is a list: in environment variables use `Cors__AllowedOrigins__0`, `Cors__AllowedOrigins__1`... If it is empty, no browser origin is allowed. Set the production web here once its domain is defined |
| `RateLimiting:Auth:PermitLimit`, `RateLimiting:Auth:WindowSeconds` | No | Requests allowed per client IP in the window on `v1/auth/*`. `10` per `60` s by default |
| `RateLimiting:Public:PermitLimit`, `RateLimiting:Public:WindowSeconds` | No | Same for the public `GET` endpoints. `100` per `60` s by default |
| `RateLimiting:Contact:PermitLimit`, `RateLimiting:Contact:WindowSeconds` | No | Same for `POST /v1/contact`. `3` per `600` s by default |
| `Contact:Sender` | No | Address the mails of the contact form come from. With Gmail, the account itself |
| `Contact:Recipient` | No | Address of the owner, who receives the messages |
| `Contact:Smtp:Host`, `Contact:Smtp:Port` | No | SMTP server. `587` by default |
| `Contact:Smtp:Username` | No | Account of the SMTP server. Without it no authentication is done |
| `Contact:Smtp:Password` | Yes | Password of that account (with Gmail, an application password) |
| `Contact:Smtp:Security` | No | `StartTls` (default), `SslOnConnect` or `None`. `None` only for a mail catcher in the same machine |
| `Contact:Retry:PausesInSeconds` | No | Pause before each new attempt of a mail that did not go through; their number is the number of retries. `2`, `10` and `30` by default |
| `GitHubActivity:Username` | No | GitHub user whose contributions the activity of the web shows. `FernandoPerera` by default |
| `GitHubActivity:Token` | Yes | Token to ask the GraphQL API of GitHub for the contributions calendar. A fine-grained token with no permissions is enough for public contributions. Without it `GET /v1/github/activity` answers `503` |
| `GitHubActivity:Months`, `GitHubActivity:CacheMinutes` | No | Months of activity to return, `6` by default, and how long the answer is kept in memory before asking GitHub again, `60` by default |
| `AllowedHosts` | No | Host the API answers to. `localhost` by default; set the domain in production |
| `ForwardedHeaders:KnownNetworks` | No | Networks of the reverse proxy, in CIDR notation (`ForwardedHeaders__KnownNetworks__0`). Only loopback by default |

```bash
dotnet user-secrets set "<setting>" "<value>" --project Portfolio.Api
```
Locally the callback is `http://localhost:5285/v1/auth/github/callback`.

### Contact form
`POST /v1/contact` answers `202 Accepted` and mails the message to the owner afterwards. Nothing is stored: the queue lives in memory, so a message is lost if every attempt fails (an `Error` line is logged) or if the instance stops before sending it. The hosting must keep the process running between requests.

In `Development` the mails go to Mailpit, which sends nothing: start it with `docker compose -f docker/compose.local.yaml up -d mailpit` and read them at `http://localhost:8025`. To send real ones, set `Contact:Sender`, `Contact:Recipient` and the `Contact:Smtp:*` settings (Gmail: `smtp.gmail.com`, `587`, `StartTls`, an application password). The API does not start without the sender, the recipient and the host.

### Rate limiting
Requests are limited per client IP with three fixed-window policies (`RateLimiting:*`): `auth` for `v1/auth/*`, `public` for the anonymous `GET` endpoints and `contact` for the contact form. Over the limit: `429` as `ProblemDetails` with `Retry-After`.

* **Behind a proxy** (the deployment has one), set its network in `ForwardedHeaders:KnownNetworks`: without it every visitor shares the proxy IP and one quota. `X-Forwarded-For` and `X-Forwarded-Proto` are only read from those networks and from loopback.
* **One instance:** the counters and the queue of the contact form live in memory.

### Database
The API stores its data in PostgreSQL. The API never changes the schema: it is created by the SQL scripts in [`database/migrations`](./database/migrations), which are plain `CREATE ... IF NOT EXISTS` statements numbered in the order they must run (`001_initial_create.sql`, `002_...`).

```bash
docker compose -f docker/compose.local.yaml up -d
docker compose -f docker/compose.local.yaml exec -T postgres psql -U portfolio -d portfolio < database/mock-data/001_mock_data.sql
docker compose -f docker/compose.local.yaml exec -T postgres psql -U portfolio -d portfolio < database/mock-data/002_ways_of_working_mock_data.sql
```
The first command starts PostgreSQL on `localhost:5432` (user, password and database `portfolio`) and runs the scripts of `database/migrations` when its volume is created. The next ones load sample data (`001`: languages, a profile and a timeline; `002`: ways of working, which needs the languages of `001`) and can be repeated. A script added later does not run on an existing volume: run it with `psql` the same way, or start from scratch with `docker compose down -v`.

When an entity changes, add a new numbered script to `database/migrations`; do not edit the ones already applied. In production, run the scripts against the database before deploying the API.

### Run
```bash
docker compose -f docker/compose.local.yaml up -d
dotnet run --project Portfolio.Api
```
The API listens on `http://localhost:5285` (`https://localhost:7012` with the `https` profile). Check it with `GET /health`.

### API documentation
In the `Development` environment the API serves its documentation with [Scalar](https://scalar.com) at `/scalar/v1` (for example `http://localhost:5285/scalar/v1`). It describes what each endpoint does and every response. The raw OpenAPI document is at `/openapi/v1.json`. Neither is served in other environments.

To try the endpoints that only the owner can use, sign in by opening `http://localhost:5285/v1/auth/github/login` in the browser, which leaves the session in a cookie, then call `POST /v1/auth/refresh` from Scalar in that same browser and paste the access token in its `Bearer` authentication. How it works: [`docs/authentication.md`](./docs/authentication.md).

### Build and test
```bash
dotnet build
dotnet test
```
The tests that touch the database run against a real PostgreSQL started with Testcontainers, so Docker must be running. They use the scripts of `database/migrations` to create the schema.

---
## Deploy
The API runs on one Oracle Cloud machine with Docker Compose. How the infrastructure is set up: [`docs/infrastructure.md`](./docs/infrastructure.md). Why it is deployed this way: [ADR 002](./docs/decisions/002-deploy-from-github-actions.md).

1. **Publish a version:** in GitHub, **Releases → Draft a new release**, with a new tag such as `v1.0.0` on `main`. The **Publish image** workflow publishes `ghcr.io/fernandoperera/portfolio-api:1.0.0`.
2. **Deploy it:** **Actions → Deploy → Run workflow**. Leave the version empty for the latest release, or write an earlier one to go back.
