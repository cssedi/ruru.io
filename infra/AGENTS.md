# Agent instructions: infrastructure

- Everything reaches AWS through `.github/workflows/deploy.yml`. Never run `terraform apply` locally or change resources by hand.
- Follow "Writing Terraform here" in `README.md`: `default_tags` for the project tag, and a module as soon as a group of resources is needed twice.
- This repository is public. Keep account numbers, email addresses and secrets out of code and logs.
