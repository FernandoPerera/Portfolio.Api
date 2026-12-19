resource "oci_core_vcn" "portfolio_vcn" {
  compartment_id = var.compartment_id
  display_name   = "portfolio-vcn"
  cidr_blocks    = ["10.0.0.0/16"]
  dns_label      = "portfolio"
}

resource "oci_core_internet_gateway" "portfolio_internet_gateway" {
  compartment_id = var.compartment_id
  vcn_id         = oci_core_vcn.portfolio_vcn.id
  display_name   = "portfolio-internet-gateway"
}

resource "oci_core_route_table" "portfolio_public_routes" {
  compartment_id = var.compartment_id
  vcn_id         = oci_core_vcn.portfolio_vcn.id
  display_name   = "portfolio-public-routes"

  route_rules {
    destination       = "0.0.0.0/0"
    network_entity_id = oci_core_internet_gateway.portfolio_internet_gateway.id
  }
}

locals {
  tcp = "6"

  ingress_tcp = {
    ssh   = { port = 22, source = var.ssh_source_cidr }
    http  = { port = 80, source = "0.0.0.0/0" }
    https = { port = 443, source = "0.0.0.0/0" }
  }
}

resource "oci_core_security_list" "portfolio_public_firewall" {
  compartment_id = var.compartment_id
  vcn_id         = oci_core_vcn.portfolio_vcn.id
  display_name   = "portfolio-public-firewall"

  dynamic "ingress_security_rules" {
    for_each = local.ingress_tcp

    content {
      description = ingress_security_rules.key
      protocol    = local.tcp
      source      = ingress_security_rules.value.source

      tcp_options {
        min = ingress_security_rules.value.port
        max = ingress_security_rules.value.port
      }
    }
  }

  ingress_security_rules {
    description = "path MTU discovery"
    protocol    = "1"
    source      = "0.0.0.0/0"

    icmp_options {
      type = 3
      code = 4
    }
  }

  egress_security_rules {
    protocol    = "all"
    destination = "0.0.0.0/0"
  }
}

resource "oci_core_subnet" "portfolio_public_subnet" {
  compartment_id    = var.compartment_id
  vcn_id            = oci_core_vcn.portfolio_vcn.id
  display_name      = "portfolio-public-subnet"
  cidr_block        = "10.0.1.0/24"
  dns_label         = "public"
  route_table_id    = oci_core_route_table.portfolio_public_routes.id
  security_list_ids = [oci_core_security_list.portfolio_public_firewall.id]
}
