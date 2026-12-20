# 002. The API is deployed from GitHub Actions, over Tailscale
- **Status:** Accepted
- **Date:** 2026-12-20

## Context
The API runs with Docker Compose on one machine (ADR 001). Deploying it by hand means building on a machine with 1 OCPU and remembering the steps. SSH only accepts the address of the owner, and the runners of GitHub change address on every run. The repository of the API is public.

## Decision
- Publishing a GitHub release `vX.Y.Z` builds the `linux/arm64` image on an ARM runner and publishes it to GitHub Container Registry as `X.Y.Z`. We choose the number.
- Another workflow deploys, started by hand (`workflow_dispatch`): its runner joins the Tailscale network of the owner, connects by SSH, copies the Compose files and the migrations, and starts the new image. The deployment succeeds only if `/health` answers.
- The secrets of the application stay on the machine. GitHub only holds what is needed to get in: the Tailscale credential and the SSH key.

## Why
- Every deployment is the same and leaves a record of what was deployed and when.
- A release ties each version to a commit, and its tag cannot be taken twice by mistake.
- Port 22 stays closed to the internet.
- Starting the deployment by hand lets us choose the moment, because a deployment can stop the API (ADR 001). Deploying on every merge is considered once it has proved reliable.
- The runners and the registry are free for public repositories.

## Alternatives discarded
- **Port 22 open to everyone, with keys only:** nothing else to install, but SSH is exposed to constant scanning.
- **Opening the firewall to the runner during the deployment:** GitHub would hold an Oracle key that can change the whole infrastructure.
- **The machine polls the registry for new images:** no access from outside, but the workflow cannot tell whether the deployment worked.
- **A self-hosted runner on the machine:** dangerous with a public repository, as a pull request could run code on it.
- **Building on the machine:** slow, and it takes memory and CPU from the API.

## Consequences
- Tailscale is one more account and one more service on the machine. If it is down, we deploy by hand through SSH from the address of the owner.
- Whoever can run the workflow can control the machine: its credentials live in a GitHub environment limited to `main`.
- The workflows do not run the tests: every pull request already does. Nothing forces that check to pass before merging, so merging only when it is green is up to us.
- Going back is deploying an earlier version. It does not undo database migrations, which are still applied by hand.
