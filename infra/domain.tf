# Registering the domain in the AWS console creates this zone; Terraform only adds records to it.
data "aws_route53_zone" "ruru" {
  name = var.domain
}

resource "aws_route53_record" "web" {
  zone_id = data.aws_route53_zone.ruru.zone_id
  name    = var.domain
  type    = "A"
  ttl     = 300
  records = [aws_eip.server.public_ip]
}

# --- Email: proves to mail providers that ruru may send from this domain ----------------------------------------------

resource "aws_ses_domain_identity" "domain" {
  domain = var.domain
}

resource "aws_ses_domain_dkim" "domain" {
  domain = aws_ses_domain_identity.domain.domain
}

resource "aws_route53_record" "dkim" {
  count   = 3
  zone_id = data.aws_route53_zone.ruru.zone_id
  name    = "${aws_ses_domain_dkim.domain.dkim_tokens[count.index]}._domainkey.${var.domain}"
  type    = "CNAME"
  ttl     = 1800
  # Cape Town has its own DKIM domain; most other regions use dkim.amazonses.com.
  records = ["${aws_ses_domain_dkim.domain.dkim_tokens[count.index]}.dkim.${local.region}.amazonses.com"]
}

resource "aws_route53_record" "dmarc" {
  zone_id = data.aws_route53_zone.ruru.zone_id
  name    = "_dmarc.${var.domain}"
  type    = "TXT"
  ttl     = 1800
  records = ["v=DMARC1; p=quarantine"]
}
