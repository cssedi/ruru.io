# The Deploy workflow reads these after it has applied Terraform.
output "deploy_role" {
  value = aws_iam_role.deploy.arn
}

output "registry" {
  value = local.registry
}

output "bucket" {
  value = aws_s3_bucket.ruru.id
}

output "instance" {
  value = aws_instance.server.id
}

output "url" {
  value = "https://${var.domain}"
}
