# 001. The API on an Oracle Cloud ARM machine, described with Terraform
- **Status:** Accepted
- **Date:** 2026-12-19

## Context
The API and its PostgreSQL database need somewhere to run. It is a personal portfolio with little traffic, so the hosting should cost nothing each month. Web and API must be same-site (ADR 009 of `Portfolio.Frontend`), under `fperera.dev`. The plan so far was Google Cloud (ADR 001 of `Portfolio.Frontend`).

## Decision
- One `VM.Standard.A1.Flex` machine (ARM, 1 OCPU, 6 GB) in `eu-madrid-3`, on a free Oracle Cloud account and only with Always Free resources.
- The API, PostgreSQL and Caddy (HTTPS) run on it with Docker Compose.
- The infrastructure is described with Terraform, with the state in a bucket of the same account. DNS is in Cloudflare.
- The web stays on Firebase Hosting.

## Why
- It is free with no time limit, and 6 GB are enough for the API and the database together.
- The region is in Spain, close to the visitors.
- With a free account and no Pay As You Go, nothing can be charged by mistake.
- Terraform allows rebuilding everything on another machine and reviewing each change before it is applied.

## Alternatives discarded
- **Google Cloud `e2-micro`:** free, but 1 GB of memory is very tight for the API and PostgreSQL, and the free machine is only in some regions of the United States.
- **Cloud Run and Cloud SQL:** nothing to administer, but Cloud SQL has no free tier.
- **AWS:** its free offer for new accounts is limited in time.
- **Creating the resources by hand in the console:** faster the first time, but it leaves no record and cannot be repeated.

## Consequences
- The image of the API is built for `linux/arm64`.
- We maintain the operating system, the database, the certificates and the backups. A copy of the database is kept outside Oracle.
- One machine is a single point of failure: a restart or a deployment can stop the API.
- Oracle may have no ARM capacity (none on 2026-12-17 and 2026-12-19), and the free resources only exist in the home region of the account.
- Oracle can stop an Always Free machine that stays idle. If that happens, or no machine can be got, this decision is reviewed, starting with Pay As You Go.
