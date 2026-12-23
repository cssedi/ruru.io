# Plans everything against a pretend AWS, so mistakes show up without an account.
mock_provider "aws" {
  mock_data "aws_subnets" {
    defaults = { ids = ["subnet-b", "subnet-a"] }
  }
  mock_data "aws_caller_identity" {
    defaults = { account_id = "123456789012" }
  }
  mock_data "aws_region" {
    defaults = { region = "af-south-1" }
  }
}

variables {
  domain      = "example.co.za"
  alert_email = "someone@example.co.za"
}

run "plan" {
  command = plan

  assert {
    condition     = alltrue([for rule in aws_vpc_security_group_ingress_rule.web : contains([80, 443], rule.from_port)])
    error_message = "Only web ports may be open to the internet."
  }

  assert {
    condition     = one(aws_instance.server.credit_specification).cpu_credits == "standard"
    error_message = "Unlimited CPU credits can add unexpected costs."
  }

  assert {
    condition     = one(aws_budgets_budget.monthly.cost_filter).values == tolist(["user:Project$ruru"])
    error_message = "The budget must count only what's tagged as ruru."
  }

  assert {
    condition     = aws_route53_record.web.name == "example.co.za" && aws_ebs_volume.data.encrypted
    error_message = "The domain must point at the server and the data disk must be encrypted."
  }
}
