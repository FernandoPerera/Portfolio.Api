output "public_ip" {
  description = "Fixed address of the machine, for the DNS record."
  value       = oci_core_public_ip.portfolio_public_ip.ip_address
}
