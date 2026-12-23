#!/usr/bin/env bash
# Creates the few things GitHub Actions needs before it can run Terraform. Everything else is made by the Deploy workflow.
# Run it once per project, signed in as an administrator, for example in AWS CloudShell. Running it again is safe.
set -euo pipefail

project=ruru
region=af-south-1
repository=cssedi@102983169/ruru.io@1404414749 # GitHub puts these numeric ids in its sign-in tokens
account=$(aws sts get-caller-identity --query Account --output text)
bucket=$project-terraform-state-$account
role=$project-terraform
issuer=token.actions.githubusercontent.com
provider=arn:aws:iam::$account:oidc-provider/$issuer

# Where Terraform remembers what it made. Versioned, so an older copy can be brought back.
if ! aws s3api head-bucket --bucket "$bucket" 2> /dev/null; then
  aws s3api create-bucket --bucket "$bucket" --region "$region" --create-bucket-configuration "LocationConstraint=$region" > /dev/null
fi
aws s3api put-bucket-versioning --bucket "$bucket" --versioning-configuration Status=Enabled
aws s3api put-bucket-tagging --bucket "$bucket" --tagging "TagSet=[{Key=Project,Value=$project}]"

# Lets GitHub Actions sign in without a stored key. An AWS account can only have one, so every project shares it.
aws iam get-open-id-connect-provider --open-id-connect-provider-arn "$provider" > /dev/null 2>&1 ||
  aws iam create-open-id-connect-provider --url "https://$issuer" --client-id-list sts.amazonaws.com > /dev/null

# Only this repository's main branch (to plan) and its production environment (to apply) can use the role.
trust=$(cat <<EOF
{"Version": "2012-10-17", "Statement": [{
  "Effect": "Allow",
  "Action": "sts:AssumeRoleWithWebIdentity",
  "Principal": {"Federated": "$provider"},
  "Condition": {"StringEquals": {
    "$issuer:aud": "sts.amazonaws.com",
    "$issuer:sub": ["repo:$repository:ref:refs/heads/main", "repo:$repository:environment:production"]
  }}
}]}
EOF
)
# On top of PowerUserAccess, which leaves out IAM: manage this project's own roles, and stay away from other projects.
permissions=$(cat <<EOF
{"Version": "2012-10-17", "Statement": [
  {"Sid": "ManageProjectRoles", "Effect": "Allow", "Action": "iam:*", "Resource": [
    "arn:aws:iam::$account:role/$project-*", "arn:aws:iam::$account:instance-profile/$project-*"]},
  {"Sid": "ReadIam", "Effect": "Allow", "Action": ["iam:Get*", "iam:List*"], "Resource": "*"},
  {"Sid": "KeepAdminRolesAsTheyAre", "Effect": "Deny", "NotAction": ["iam:Get*", "iam:List*"], "Resource": [
    "arn:aws:iam::$account:role/$project-admin", "arn:aws:iam::$account:role/$role"]},
  {"Sid": "LeaveOtherProjectsAlone", "Effect": "Deny", "NotAction": ["iam:Get*", "iam:List*"], "Resource": "*",
   "Condition": {"Null": {"aws:ResourceTag/Project": "false"}, "StringNotEquals": {"aws:ResourceTag/Project": "$project"}}}
]}
EOF
)
if aws iam get-role --role-name "$role" > /dev/null 2>&1; then
  aws iam update-assume-role-policy --role-name "$role" --policy-document "$trust"
else
  aws iam create-role --role-name "$role" --description "GitHub Actions runs Terraform for $project" \
    --tags "Key=Project,Value=$project" --assume-role-policy-document "$trust" > /dev/null
fi
aws iam attach-role-policy --role-name "$role" --policy-arn arn:aws:iam::aws:policy/PowerUserAccess
aws iam put-role-policy --role-name "$role" --policy-name "$project" --policy-document "$permissions"

echo "Done. GitHub can now run Terraform for $project in account $account."
