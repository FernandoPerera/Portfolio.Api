terraform {
  required_version = ">= 1.12"

  required_providers {
    oci = {
      source  = "oracle/oci"
      version = "~> 10.0"
    }
  }

  backend "oci" {
    bucket    = "portfolio-terraform-state"
    namespace = "axkq4uw3dfhs"
    region    = "eu-madrid-3"
    key       = "portfolio/terraform.tfstate"
  }
}
