variable "domain" {
  description = "The domain registered in Route 53, e.g. example.co.za."
  type        = string
}

variable "alert_email" {
  description = "Gets an email when the bill is heading over budget."
  type        = string
}

variable "monthly_budget_usd" {
  description = "About R450 at R18 to the dollar, to leave room under R500."
  type        = number
  default     = 25
}

variable "instance_type" {
  description = "Needs to be ARM (t4g). t4g.small doubles the memory for about R160 a month more."
  type        = string
  default     = "t4g.micro"
}

variable "github_repository" {
  description = "The repository allowed to deploy. GitHub puts the numeric ids in its sign-in tokens."
  type = object({
    owner    = string
    owner_id = number
    name     = string
    id       = number
  })
  default = {
    owner    = "cssedi"
    owner_id = 102983169
    name     = "ruru.io"
    id       = 1404414749
  }
}
