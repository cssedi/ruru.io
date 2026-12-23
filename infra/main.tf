data "aws_caller_identity" "current" {}
data "aws_region" "current" {}

locals {
  project    = "ruru"
  account_id = data.aws_caller_identity.current.account_id
  region     = data.aws_region.current.region
  secrets    = "/ruru"
  email_from = "ruru <no-reply@${var.domain}>"
  registry   = "${local.account_id}.dkr.ecr.${local.region}.amazonaws.com"
}

# --- Container images -------------------------------------------------------------------------------------------------

resource "aws_ecr_repository" "app" {
  for_each     = toset(["ruru-api", "ruru-web"])
  name         = each.key
  force_delete = true
}

resource "aws_ecr_lifecycle_policy" "app" {
  for_each   = aws_ecr_repository.app
  repository = each.value.name
  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep the last 5 versions"
      selection    = { tagStatus = "any", countType = "imageCountMoreThan", countNumber = 5 }
      action       = { type = "expire" }
    }]
  })
}

# --- Deploy files and database backups --------------------------------------------------------------------------------

resource "aws_s3_bucket" "ruru" {
  bucket = "ruru-${local.account_id}"
}

resource "aws_s3_bucket_public_access_block" "ruru" {
  bucket                  = aws_s3_bucket.ruru.id
  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

resource "aws_s3_bucket_lifecycle_configuration" "ruru" {
  bucket = aws_s3_bucket.ruru.id
  rule {
    id     = "expire-backups"
    status = "Enabled"
    filter { prefix = "backups/" }
    expiration { days = 30 }
  }
}

# Read by deploy.sh and backup.sh on the server.
resource "aws_s3_object" "config" {
  bucket  = aws_s3_bucket.ruru.id
  key     = "deploy/config.env"
  content = <<-EOT
    AWS_REGION=${local.region}
    DOMAIN=${var.domain}
    EMAIL_FROM='${local.email_from}'
    REGISTRY=${local.registry}
    BUCKET=${aws_s3_bucket.ruru.id}
    SECRETS=${local.secrets}
    DATA_DIR=/data
  EOT
}

# --- Secrets: generated once, and never written to the Terraform state ------------------------------------------------

ephemeral "random_password" "secret" {
  for_each = toset(["db-password", "jwt-key"])
  length   = 64
  special  = false
}

resource "aws_ssm_parameter" "secret" {
  for_each         = toset(["db-password", "jwt-key"])
  name             = "${local.secrets}/${each.key}"
  type             = "SecureString"
  value_wo         = ephemeral.random_password.secret[each.key].result
  value_wo_version = 1 # raising this makes a new value
}

# --- Cost alert -------------------------------------------------------------------------------------------------------

resource "aws_budgets_budget" "monthly" {
  name         = "ruru-monthly"
  budget_type  = "COST"
  limit_amount = tostring(var.monthly_budget_usd)
  limit_unit   = "USD"
  time_unit    = "MONTHLY"

  # Counts ruru only. It sees nothing until the Project tag is switched on for billing (see README.md).
  cost_filter {
    name   = "TagKeyValue"
    values = [format("user:Project$%s", local.project)]
  }

  dynamic "notification" {
    for_each = { ACTUAL = 80, FORECASTED = 100 }
    content {
      comparison_operator        = "GREATER_THAN"
      notification_type          = notification.key
      threshold                  = notification.value
      threshold_type             = "PERCENTAGE"
      subscriber_email_addresses = [var.alert_email]
    }
  }
}
