resource "oci_core_volume_backup_policy" "portfolio_weekly_backups" {
  compartment_id = var.compartment_id
  display_name   = "portfolio-weekly-backups"

  schedules {
    backup_type       = "INCREMENTAL"
    period            = "ONE_WEEK"
    offset_type       = "STRUCTURED"
    day_of_week       = "SUNDAY"
    hour_of_day       = 3
    time_zone         = "REGIONAL_DATA_CENTER_TIME"
    retention_seconds = 28 * 24 * 60 * 60
  }
}

resource "oci_core_volume_backup_policy_assignment" "portfolio_weekly_backups_assignment" {
  asset_id  = oci_core_instance.portfolio_api_machine.boot_volume_id
  policy_id = oci_core_volume_backup_policy.portfolio_weekly_backups.id
}
