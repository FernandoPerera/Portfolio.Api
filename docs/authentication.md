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
## 1. Overview

Only **one person**, the owner, can change the portfolio; everyone else reads the public data.

- The API stores no passwords: the login is delegated to GitHub (OAuth 2.0, *Authorization Code*). GitHub only says who the person is; the API decides whether that is the owner, recognised by the **immutable numeric GitHub id**.
- Access is controlled with an **own JWT**: writes need `Authorization: Bearer <access token>`. Another GitHub user gets a 403 and no session.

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

`login` stores a random `state` in a cookie and redirects to GitHub. `callback` checks it, verifies the owner, stores a refresh token in its cookie and redirects to `Auth:FrontendRedirectUri` with nothing in the address. `refresh` answers a new access token with the seconds it lasts and replaces the cookie. `logout` closes the whole session and needs no access token.

The web navigates to `login` and only calls `refresh` and `logout`, both without body and with `credentials: 'include'`.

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

There is no background job. Every login and every refresh removes the expired tokens right after saving the new one. Consumed tokens that have not expired are kept, since reuse detection needs them. The cleaning is best effort: if it fails, the login or the refresh still succeeds.

### Logout

`POST v1/auth/logout` takes the refresh token from its cookie and removes **every** refresh token of its owner, the same removal that reuse detection does. From then on nobody can renew the session, not even with a copy of an older token, and the owner must sign in with GitHub again.

- It is idempotent: no cookie, an unknown token or a session that is already closed also answer 204 and clear the cookie. If the session cannot be closed (503), the cookie is kept to try again. This way the endpoint does not reveal whether a token was valid.
- A token that was already consumed still closes the session.
- The **access token** already issued is a stateless JWT and keeps working until it expires (15 minutes by default). Logout stops the renewals, it does not cut the access token short.

---
## 4. Configuration and Limits

The settings, which of them are secrets and their validation are in the [README](../README.md#configuration). `GitHub:RedirectUri` must be exactly the callback registered in the OAuth App. The repository is public: `appsettings.json` only has empty keys and public URLs.

The auth endpoints share the `auth` [rate limit](../README.md#rate-limiting).
