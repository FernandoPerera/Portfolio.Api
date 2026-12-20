# Architecture Decision Records

Decisions of the API. Those of the web live in `Portfolio.Frontend`, with their own numbers.

One short file per decision: context, decision, why, discarded alternatives and consequences. Before changing something decided, read its record; if the change contradicts it, write a new record (or mark the old one `Superseded by NNN`) first.

## When to write one
A record answers **how we work** or **why we use what we use** (technologies, tools and architecture). Write it only when there was a real alternative and changing the decision later is costly. In doubt, the AI proposes it before writing it.

| # | Decision | Status |
|---|---|---|
| [001](./001-api-on-oracle-arm.md) | The API on an Oracle Cloud ARM machine, described with Terraform | Accepted |
| [002](./002-deploy-from-github-actions.md) | The API is deployed from GitHub Actions, over Tailscale | Accepted |

## Template
```markdown
# NNN. Title
- **Status:** Accepted | Superseded by NNN
- **Date:** YYYY-MM-DD

## Context
## Decision
## Why
## Alternatives discarded
## Consequences
```
