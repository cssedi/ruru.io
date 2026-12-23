terraform {
  required_version = ">= 1.11"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.0"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.7"
    }
  }

  # The bucket name is passed to `terraform init` (see .github/workflows/deploy.yml).
  backend "s3" {
    key          = "ruru/terraform.tfstate"
    region       = "af-south-1"
    encrypt      = true
    use_lockfile = true
  }
}

provider "aws" {
  region = "af-south-1" # Cape Town: the consent notice promises that people's details stay in South Africa.

  # Splits the AWS bill by project. Every project in the account uses its own value for the same tag.
  default_tags {
    tags = { Project = local.project }
  }
}
