# Hosting ruru on AWS

Everything runs on one small server in Cape Town, so people's details stay in South Africa, as the consent notice promises.

```mermaid
flowchart LR
    P[Phones] -->|https| C
    subgraph Server [EC2 t4g.micro]
        C[Caddy: web app and HTTPS] -->|/api| A[ruru API]
        A --> D[(PostgreSQL on its own disk)]
    end
    A --> E[Amazon SES: email]
    D -->|nightly backup| S[S3]
    G[GitHub Actions] -->|images| R[ECR]
    G -->|run deploy.sh| Server
    R --> Server
```

## What it costs

| Item | USD a month |
| --- | --- |
| Server, t4g.micro | 7.88 |
| Public IP address | 3.65 |
| Disks, 20 GB | 2.09 |
| DNS zone | 0.50 |
| Domain, .co.za at $8 a year | 0.67 |
| Images, backups and email | about 0.25 |
| **Total** | **15.04** |
| **With 15% VAT** | **17.30, about R310 at R17.86 to the dollar** |

Prices checked in December 2026. A budget alert emails you when ruru reaches 80% of $25, and when its month is heading past $25. It leaves out VAT and anything untagged.
With `t4g.small` (twice the memory) the total is about R470.

**The trade-off:** with one server, ruru is offline while it restarts or if it breaks. At most a day of data is lost if the data disk fails.

## How changes reach AWS

Only through the Deploy workflow in GitHub Actions. Nobody runs `terraform apply` or copies files by hand.

1. A merge to `main` starts it, or Actions, Deploy, Run workflow.
2. **Plan** shows what would change on AWS.
3. The run waits for approval on the `production` environment. Read the plan first, above all any line that says *destroy* or *replace*.
4. **Deploy** applies the infrastructure, builds the images and starts the new version.

## First-time setup

1. **Turn on the Cape Town region:** AWS console, Account, AWS Regions, Africa (Cape Town), Enable.
2. **Buy the domain:** AWS console, Route 53, Registered domains. This also creates its DNS zone. A `.co.za` domain has no privacy protection, so use contact details you don't mind being public.
3. **Let GitHub in:** run `bootstrap.sh` once in AWS CloudShell. It creates the bucket for Terraform's state and the role GitHub signs in with.
4. **Set up GitHub,** in the repository settings:
   - An environment called `production` that only allows the `main` branch and needs your approval.
   - Repository secrets `AWS_ACCOUNT_ID` and `ALERT_EMAIL`. They aren't passwords, but this repository's logs are public and GitHub hides secrets in them.
   - Repository variables `DOMAIN` (`rurufit.co.za`) and `DEPLOY_ENABLED` (`true`).
5. **Deploy:** GitHub, Actions, Deploy, Run workflow.
6. **Ask AWS to lift the email limit:** Amazon SES, Account dashboard, Request production access. Until then, email only reaches addresses you've verified in SES.

To turn on AI training plans, add your Anthropic key and deploy again:

```bash
aws ssm put-parameter --region af-south-1 --name /ruru/anthropic-api-key --type SecureString --value "<key>"
```

## Costs by project

The AWS account holds more than one project, so everything Terraform makes here is tagged `Project = ruru`. A new project copies the `default_tags` block in `versions.tf` and uses its own name.

- **Tag what Terraform doesn't make.** The domain and its DNS zone are created in the console, so add `Project = ruru` to both by hand.
- **Switch the tag on for billing, once per account.** The day after the first deploy: Billing and Cost Management, Cost allocation tags, `Project`, Activate. Costs start to split within a day.
- **See the split:** Cost Explorer, Group by, Tag, `Project`. VAT and a few small charges have no tag, so they show separately.
- **Keep one budget for the whole account too.** The ruru budget can't see untagged costs.

## Writing Terraform here

- **Tags:** never set `Project` on a resource. The provider's `default_tags` does it.
- **Modules:** when the same group of resources is needed a second time, move it to `modules/<name>` and call it twice. Until then keep it flat. For example, the second private bucket (workout photos) turns the bucket, its public access block and its rules into a module. Copies of a single resource use `for_each`.
- **State:** when existing resources move into a module, add `moved` blocks so Terraform doesn't rebuild them.

## Looking after it

- **Get a shell on the server:** `aws ssm start-session --region af-south-1 --target <instance id from the EC2 page>`. There's no SSH. ruru lives in `/opt/ruru`.
- **Update the server's system software:** replace the server about once a month. Run the Deploy workflow and tick *Replace the server*. The database is on its own disk and stays. ruru is offline until the deploy finishes.
- **Restore a backup,** in a shell on the server as root:

  ```bash
  cd /opt/ruru && source config.env
  aws s3 ls "s3://$BUCKET/backups/"
  docker compose stop api
  aws s3 cp "s3://$BUCKET/backups/<file>" - | docker compose exec -T db pg_restore --username ruru --dbname ruru --clean --if-exists
  docker compose start api
  ```

## How it's checked

`.github/workflows/infra-checks.yml` validates the Terraform, plans it against a pretend AWS, then starts the real containers, uses the app through the web server, and restores a backup.
