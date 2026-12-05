# Authentication & Authorization

How the API decides who you are (authentication) and what you may do (authorization).

---
## The Process in Plain Words

For anyone who wants to know how signing in works, without technical terms.

**Who can sign in.** Visitors never sign in: they read the portfolio freely. Only its owner can change what it says, so only the owner signs in.

**Signing in.**

1. The owner asks to sign in.
2. They are taken to GitHub, which checks who they are. The portfolio never sees their password.
3. GitHub sends them back saying who they are.
4. The portfolio checks that this person is the owner. Anyone else is turned away.
5. The owner is back on the web, signed in.

**Staying signed in.** The owner gets two things, much like in a building:

- A **visitor badge** that opens the doors for a quarter of an hour. The web carries it and shows it with every change.
- A **membership card** that lasts a week from the last time it was renewed and is only good for asking for a new badge. The browser keeps it in a locked pocket: the web can hand it over to the portfolio, but cannot open it or read it.

When the badge runs out, the web asks for another one. Each time, the old membership card is torn up and a new one is given, so the owner keeps working without signing in again.

**If a torn card shows up again,** somebody has a copy of it. The portfolio cannot tell who is the real owner, so it cancels every card and the owner has to sign in with GitHub again.

**Signing out** cancels every card. A badge already given keeps working until its quarter of an hour ends.

**Closing the browser** does not sign the owner out: the card stays until it expires or the owner signs out.

---
## 0. How This Kind of Authentication Works

This API does not store passwords. It delegates the login to an external provider using the **OAuth 2.0** standard (*Authorization Code* flow), the same mechanism behind the "Sign in with Google" or "Sign in with GitHub" buttons.

At a high level, it is always the same four steps:

1. **Redirect:** the application sends the user to the provider (here, **GitHub**).
2. **Identification:** the user signs in and accepts *on the provider's site*. The application never sees their password.
3. **Return with a code:** the provider sends the user back to the application with a temporary code.
4. **Verification:** the application, on its server and with its `client_secret`, exchanges that code for the identity of the user.

Here **GitHub** is the provider. GitHub only tells us *who* the user is (their numeric id); **the API decides whether that user is the owner** and, if so, opens its **own session**.

---
## 1. Overview

Only **one person** (the owner) can modify the portfolio. Everyone else can only read the public data.

- **The login** is delegated to GitHub (OAuth 2.0). The API never sees your GitHub password.
- **Access control** is done by the API with its **own JWT**. GitHub is used only once, to prove who you are.
- The owner is recognised by the **immutable numeric GitHub id**, not by username or email.

| Who | What they can do | How |
|---|---|---|
| Visitor | Read the profile and the timeline | No token (`[AllowAnonymous]`) |
| Owner | Everything else (create, update, delete) | `Authorization: Bearer <access token>` |
| Another GitHub user | Read only | GitHub accepts them, but the API answers 403 and opens no session |

---
## 2. The Four Controllers and Why Each One Exists

```mermaid
sequenceDiagram
    autonumber
    actor N as Browser
    participant W as Your web
    participant L as GitHubLoginController
    participant G as GitHub
    participant CB as GitHubAdminAuthenticationController
    participant R as AuthRefreshController

    N->>W: Clicks "Sign in with GitHub"
    W->>L: The browser goes to GET /v1/auth/github/login
    L-->>N: 302 to GitHub + oauth_state cookie
    N->>G: You sign in and accept
    G-->>N: 302 to GitHub:RedirectUri (the callback)
    N->>CB: GET /v1/auth/github/callback?code=GITHUB_CODE&state=...
    Note over CB: Checks the state cookie, asks GitHub<br/>who you are and that you are the owner
    CB-->>N: 302 to your web + refresh_token cookie
    N->>W: Your web loads
    W->>R: POST /v1/auth/refresh (the browser adds the cookie)
    R-->>W: accessToken + expiresInSeconds, and a new cookie
```

### What Each Controller Does

- **`GitHubLoginController`** (`GET v1/auth/github/login`): the entry door. It generates a random value (`state`), stores it in a cookie and redirects the browser to GitHub.
- **`GitHubAdminAuthenticationController`** (`GET v1/auth/github/callback`): the address where GitHub sends the user back. It checks the `state` cookie, asks GitHub who the user is and verifies that they are the owner. If everything is fine, it stores a refresh token, writes it in a cookie and redirects to `Auth:FrontendRedirectUri`, with nothing in the address.
- **`AuthRefreshController`** (`POST v1/auth/refresh`): it takes the refresh token from its cookie, answers a new access token with the seconds it lasts and replaces the cookie. The web calls it when it loads and whenever the access token is about to expire.
- **`AuthLogoutController`** (`POST v1/auth/logout`): it takes the refresh token from its cookie, closes the whole session and removes the cookie. It does not need a valid access token.

Your web navigates to `login`, and then only calls `refresh` and `logout`. Both calls carry no body and must include credentials (`credentials: 'include'`).

### The Refresh Cookie

| Attribute | Value | Why |
|---|---|---|
| Name | `refresh_token` | |
| `HttpOnly` | yes | JavaScript cannot read it, so a script injected in the web cannot steal it |
| `SameSite` | `Strict` | Another site cannot make the browser send it, which blocks CSRF on `refresh` and `logout` |
| `Path` | `/v1/auth` | It only travels to the authentication endpoints |
| `Domain` | none | Host only: no other subdomain receives it |
| `Max-Age` | `Jwt:RefreshTokenDays` | As long as the token it holds |
| `Secure` | `Auth:RefreshCookie:Secure`, on by default | Only over HTTPS. Off in `Development`, because Safari does not store `Secure` cookies on `http://localhost` |

Two consequences for the deployment:

- **The web and the API must share the registrable domain** (`app.example.com` and `api.example.com`). Otherwise the cookie is cross-site and Safari and Firefox block it. Locally, `localhost:3000` and `localhost:5285` are the same site.
- **Other subdomains of that domain count as the same site:** keep all of them under control.

CORS allows credentials only for the origins of `Cors:AllowedOrigins`.

---
## 3. Refresh Tokens

The access token is a short-lived JWT and nothing is stored about it. The refresh token is the opposite: it lives for days, so the API stores it and can reject it or revoke it.

### What Is Stored

Only the **SHA-256 hash** of the refresh token is stored, never the token itself, together with its owner, its expiration and the moment it was consumed. The token is random and long, so a plain hash is enough: nobody can guess it from the table.

### Rotation: One Token, One Use

Every refresh **consumes** the token it receives and leaves a new one in the cookie. The rules live in the domain model `StoredRefreshToken`, not in the database adapter:

| The token that arrives | Result |
|---|---|
| Unknown | 401 |
| Valid and unused | It is consumed and a new pair is issued |
| Expired | 401 (the session is kept) |
| Already consumed | 401 and **the whole session is revoked** |

An already consumed token that comes back means that someone has a copy of it: either the owner or an attacker is using an old token. The API cannot tell which one, so it removes every refresh token of the owner and forces a new login.

### Two Requests at the Same Time

Two refreshes with the same token can arrive together. The database decides who goes first: `ConsumedAt` is a **concurrency token**, so the update only succeeds if the token was still unconsumed when it was read. The loser is treated as a reuse, with the same consequences.

### Cleaning the Table

There is no background job, because the app may be asleep. Every login and every refresh removes the expired tokens right after saving the new one. Consumed tokens that have not expired are kept, since reuse detection needs them. The cleaning is best effort: if it fails, the login or the refresh still succeeds.

### Logout

`POST v1/auth/logout` takes the refresh token from its cookie and removes **every** refresh token of its owner, the same removal that reuse detection does. From then on nobody can renew the session, not even with a copy of an older token, and the owner must sign in with GitHub again.

- It is idempotent: no cookie, an unknown token or a session that is already closed also answer 204 and clear the cookie. If the session cannot be closed (503), the cookie is kept to try again. This way the endpoint does not reveal whether a token was valid.
- A token that was already consumed still closes the session.
- The **access token** already issued is a stateless JWT and keeps working until it expires (15 minutes by default). Logout stops the renewals, it does not cut the access token short.

---
## 4. Configuration

The repository is **public**: `appsettings.json` only has empty keys and public URLs. The values are never committed.

| Setting | Secret? |
|---|---|
| `Jwt:SigningKey`, `GitHub:ClientSecret`, `Admin:GitHubUserId` | **Yes** |
| `GitHub:ClientId`, `GitHub:RedirectUri`, `Auth:FrontendRedirectUri`, `Auth:RefreshCookie:Secure`, `Admin:Username`, `Jwt:Issuer`, `Jwt:Audience` | No, but they depend on the environment |
| `GitHub:AuthorizeEndpoint`, `TokenEndpoint`, `UserEndpoint`, `UserAgent` | No, they are public URLs and are committed |

- **Locally:** `dotnet user-secrets set "GitHub:ClientSecret" "<value>" --project Portfolio.Api`
- **In production:** environment variables with `__` as separator (`GitHub__ClientSecret`).
- All the `Jwt`, `GitHub`, `Auth` and `Admin` settings are validated at startup: the API does not start if one is missing or invalid. `Jwt:SigningKey` needs at least 32 characters, `Jwt:AccessTokenMinutes` and `Jwt:RefreshTokenDays` must be positive and `Admin:GitHubUserId` must be the numeric id of the GitHub user.
- `GitHub:RedirectUri` must be exactly the callback address registered in the GitHub OAuth App.

---
## 5. Rate Limiting

The four auth controllers share the `auth` rate limit policy: by default 10 requests per minute per IP. It slows down guessing a refresh token at `refresh`, and it protects the calls the API makes to GitHub. Above the limit the API answers `429 Too Many Requests` with a `Retry-After` header. See the [README](../README.md#rate-limiting) for the settings and its limits.
