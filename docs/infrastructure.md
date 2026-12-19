# Infrastructure

Terraform code in [`infra/`](../infra). Why this hosting: ADR 013 in `Portfolio.Frontend`.

## Running it
- Credentials come from the `DEFAULT` profile of `~/.oci/config`, never from the repository.
- The public key `~/.ssh/portfolio_oracle.pub` must exist (`ssh_public_key_path`).
- Copy `infra/terraform.tfvars.example` to `infra/terraform.tfvars` and fill it in.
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
