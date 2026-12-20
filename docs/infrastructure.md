# Infrastructure

Terraform code in [`infra/`](../infra). Why this hosting: [ADR 001](decisions/001-api-on-oracle-arm.md).

## Running it
- Credentials come from the `DEFAULT` profile of `~/.oci/config`, never from the repository.
- The public key `~/.ssh/portfolio_oracle.pub` must exist (`ssh_public_key_path`).
- Copy `infra/terraform.tfvars.example` to `infra/terraform.tfvars` and fill it in.
- The state lives in the bucket `portfolio-terraform-state` (private, with versioning), created by hand because Terraform needs it before anything else. `terraform init` connects to it.
- `terraform init -backend=false` and `terraform validate` check the code without touching Oracle.

## Network
One VCN with a public subnet, an internet gateway, its route and a security list.

| Inbound | From | Used for |
|---|---|---|
| TCP 443 | Anyone | The API, through Caddy |
| TCP 80 | Anyone | Certificates and the redirection to HTTPS |
| TCP 22 | `ssh_source_cidr` | Administration |
| ICMP type 3, code 4 | Anyone | Path MTU discovery |

All outbound traffic is allowed. The API and PostgreSQL ports are not open.

The ICMP rule opens no access: it lets a router answer "fragmentation needed" when a packet is too big. Without it, small responses arrive but large ones can hang.

## Machine
One Always Free ARM machine with Ubuntu 24.04 and a reserved public IP.

The database lives on its disk, so Terraform refuses to destroy the machine or the IP (`prevent_destroy`) and does not replace it when a newer Ubuntu image appears (`ignore_changes`).

## First boot
`infra/cloud-init.yaml` installs Docker and opens ports 80 and 443 in the firewall of Ubuntu, which Oracle images close besides the one of the network. It runs only when the machine is created: later changes to the file are ignored and have to be applied by hand.

## Disk backups
Every Sunday, kept for four weeks, within the five backups of Always Free. They are a copy of the whole disk inside Oracle; they do not replace a copy of the database outside it.

## Containers
Everything about Docker is in [`docker/`](../docker):

| File | Used for |
|---|---|
| `compose.local.yaml` | **Local** development: PostgreSQL and Mailpit |
| `compose.deploy.yaml` | **Deploy**: Caddy, the API and PostgreSQL on the machine |
| `Dockerfile` | The image of the API |

On the machine only Caddy publishes ports.

- Network `front` (Caddy and API) has a fixed subnet, the one the API trusts in `ForwardedHeaders:KnownNetworks`. Network `back` (API and PostgreSQL) has no way out to the internet.
- Volumes keep the database, the certificates of Caddy and the Data Protection keys of the API.
- Public values are written in `compose.deploy.yaml`. The repository is public, so personal data goes in `docker/.env`, from `docker/.env.example`.
- The scripts of `database/migrations` run only on an empty database: later ones are applied by hand.

## Deployment
The `Deploy` workflow copies `docker/` and the migrations to `~/portfolio` and runs `docker/deploy.sh`. Once, before the first run:

- **Tailscale:** install it on the machine (`tailscale up`). In its admin console, create the tag `tag:ci` and an OAuth client with the `auth_keys` scope for that tag.
- **SSH:** a key only for the workflow, with its public part in `~/.ssh/authorized_keys` of `ubuntu`.
- **Machine:** `~/portfolio/docker/.env` and `~/portfolio/docker/secrets/`, as below.
- **GitHub:** an environment `production` limited to `main`, with the secrets `TS_OAUTH_CLIENT_ID`, `TS_OAUTH_SECRET`, `DEPLOY_SSH_KEY` and `DEPLOY_KNOWN_HOSTS` (the output of `ssh-keyscan` for the Tailscale address), and the variable `DEPLOY_HOST` (that address).

## Secrets
Docker secrets: one file each in `docker/secrets/`, mounted in `/run/secrets` only in the container that needs it. The API reads them as configuration (the file name is the key). They are not encrypted on disk.

Compose mounts each file with the permissions of the host and the API does not run as the owner, so the files are readable and the folder is what closes them to other users:

```bash
cd docker
mkdir -m 700 secrets
openssl rand -hex 32 > secrets/postgres_password
printf 'Host=postgres;Database=portfolio;Username=portfolio;Password=%s' "$(cat secrets/postgres_password)" > secrets/database_connection_string
openssl rand -hex 32 > secrets/jwt_signing_key
touch secrets/github_client_secret secrets/github_activity_token secrets/smtp_password
chmod 644 secrets/*
```

Fill in the last three with an editor; an unused one stays empty. PostgreSQL only takes its password when the database is created.
