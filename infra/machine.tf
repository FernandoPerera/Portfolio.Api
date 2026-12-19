data "oci_identity_availability_domains" "available" {
  compartment_id = var.compartment_id
}

data "oci_core_images" "ubuntu" {
  compartment_id           = var.compartment_id
  operating_system         = "Canonical Ubuntu"
  operating_system_version = "24.04"
  shape                    = local.machine_shape
  sort_by                  = "TIMECREATED"
  sort_order               = "DESC"
}

locals {
  machine_shape = "VM.Standard.A1.Flex"
}

resource "oci_core_instance" "portfolio_api_machine" {
  compartment_id      = var.compartment_id
  availability_domain = data.oci_identity_availability_domains.available.availability_domains[0].name
  display_name        = "portfolio-api-machine"
  shape               = local.machine_shape

  shape_config {
    ocpus         = 1
    memory_in_gbs = 6
  }

  source_details {
    source_type             = "image"
    source_id               = data.oci_core_images.ubuntu.images[0].id
    boot_volume_size_in_gbs = 50
  }

  create_vnic_details {
    subnet_id        = oci_core_subnet.portfolio_public_subnet.id
    assign_public_ip = false
    hostname_label   = "api"
  }

  metadata = {
    ssh_authorized_keys = file(pathexpand(var.ssh_public_key_path))
    user_data           = base64encode(file("${path.module}/cloud-init.yaml"))
  }

  instance_options {
    are_legacy_imds_endpoints_disabled = true
  }

  lifecycle {
    prevent_destroy = true
    ignore_changes  = [source_details[0].source_id, metadata["user_data"]]
  }
}

data "oci_core_vnic_attachments" "portfolio_api_machine" {
  compartment_id = var.compartment_id
  instance_id    = oci_core_instance.portfolio_api_machine.id
}

data "oci_core_private_ips" "portfolio_api_machine" {
  vnic_id = data.oci_core_vnic_attachments.portfolio_api_machine.vnic_attachments[0].vnic_id
}

resource "oci_core_public_ip" "portfolio_public_ip" {
  compartment_id = var.compartment_id
  display_name   = "portfolio-public-ip"
  lifetime       = "RESERVED"
  private_ip_id  = data.oci_core_private_ips.portfolio_api_machine.private_ips[0].id

  lifecycle {
    prevent_destroy = true
  }
}
