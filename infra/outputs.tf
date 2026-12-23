output "github_variables" {
  description = "Add these as variables on the GitHub environment called production."
  value = {
    AWS_DEPLOY_ROLE = aws_iam_role.deploy.arn
    AWS_REGISTRY    = local.registry
    AWS_BUCKET      = aws_s3_bucket.ruru.id
    AWS_INSTANCE    = aws_instance.server.id
  }
}

output "url" {
  value = "https://${var.domain}"
}
