variable "region" {
  description = "Home region of the account."
  type        = string
  default     = "eu-madrid-3"
}

variable "compartment_id" {
  description = "OCID of the compartment that holds every resource."
  type        = string
}

variable "ssh_source_cidr" {
  description = "Addresses allowed to reach SSH, in CIDR notation."
  type        = string

  validation {
    condition     = can(cidrhost(var.ssh_source_cidr, 0))
    error_message = "Must be a network in CIDR notation."
  }
}

variable "ssh_public_key_path" {
  description = "Public key that can log in to the machine."
  type        = string
  default     = "~/.ssh/portfolio_oracle.pub"
}
