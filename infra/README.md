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

## First-time setup

You need an AWS account, the [AWS CLI](https://aws.amazon.com/cli/) signed in to it, and [Terraform](https://developer.hashicorp.com/terraform/install) 1.11 or newer.

1. **Turn on the Cape Town region:** AWS console, Account, AWS Regions, Africa (Cape Town), Enable.
2. **Buy the domain:** AWS console, Route 53, Registered domains. This also creates its DNS zone. A `.co.za` domain has no privacy protection, so use contact details you don't mind being public.
3. **Create the bucket that keeps Terraform's state.** Pick a name nobody else has used:

   ```bash
   aws s3api create-bucket --bucket <state-bucket> --region af-south-1 \
     --create-bucket-configuration LocationConstraint=af-south-1
   aws s3api put-bucket-versioning --bucket <state-bucket> --versioning-configuration Status=Enabled
   ```

4. **Create everything else** from this folder. Read the plan before you type `yes`:

   ```bash
   cp example.tfvars terraform.tfvars   # then fill it in
   terraform init -backend-config="bucket=<state-bucket>"
   terraform apply
   ```

5. **Set up GitHub:** in the repository settings, create an environment called `production` that only allows the `main` branch, and add the values from `terraform output github_variables` as its variables. Then add a repository variable `DEPLOY_ENABLED` set to `true`.
6. **Deploy:** GitHub, Actions, Deploy, Run workflow. After that, every merge to `main` deploys itself.
7. **Ask AWS to lift the email limit:** Amazon SES, Account dashboard, Request production access. Until then, email only reaches addresses you've verified in SES.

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

## Looking after it

- **Get a shell on the server:** `aws ssm start-session --region af-south-1 --target <AWS_INSTANCE>`. There's no SSH. ruru lives in `/opt/ruru`.
- **Update the server's system software:** replace the server about once a month. The database is on its own disk and stays. ruru is offline until the deploy finishes.

  ```bash
  terraform apply -replace=aws_instance.server
  ```

  Then update `AWS_INSTANCE` in GitHub and run the Deploy workflow.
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
