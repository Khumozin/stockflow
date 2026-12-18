# Terraform: StockFlow on AWS

Creates everything StockFlow needs in one AWS account and region (default `eu-west-2`):

| Area | Resources |
| --- | --- |
| Cognito | User pool (admin-created users only, strong passwords), groups `Admin` and `Staff`, a public app client (code flow + PKCE, no secret), hosted-sign-in domain |
| DynamoDB | `StockFlow-Suppliers`, `-Products`, `-StockMovements`, `-Payments`, on-demand, encrypted, point-in-time recovery, deletion protection |
| S3 | Private `stockflow-product-images` bucket: public access blocked, no ACLs, encrypted, HTTPS only, CORS for `PUT` and `GET` from the web origins, incomplete-upload cleanup |
| IAM | Users `stockflow-inventory` and `stockflow-payment`, each limited to its own tables (Inventory also to `products/*` in the bucket). The BFF needs no AWS access. |

The DynamoDB tables are read from `infrastructure/aws/dynamodb/*.json`, the same files docker compose uses for DynamoDB Local, so keys and indexes cannot drift between local and AWS.

It does **not** create: access keys, users in the Cognito pool, Kubernetes or Vault resources, DNS, or a Terraform state bucket.

## Use

The AWS identity that runs Terraform needs permission to create these resources. [terraform-user-policy.json](terraform-user-policy.json) is a scoped inline policy for that. It assumes the default `StockFlow-*` table names, the service user names above, and the bucket `stockflow-product-images-7k3q`, so change the bucket ARN in it to match `images_bucket_name`.

```sh
cd infrastructure/terraform
cp terraform.tfvars.example terraform.tfvars   # set cognito_domain_prefix (must be unique) and web_origins
export AWS_PROFILE=<a profile allowed to create the resources above>
terraform init
terraform plan
terraform apply
```

Then read the values the app needs:

```sh
terraform output
```

| Output | Goes to |
| --- | --- |
| `cognito_user_pool_id` | BFF `Cognito__UserPoolId` (`dev/bff.yaml` in the GitOps repo, or `.env`) |
| `cognito_client_id` | BFF `Cognito__ClientId` and web `COGNITO_CLIENT_ID` |
| `cognito_domain` | web `COGNITO_DOMAIN` |
| `images_bucket` | Inventory `S3__BucketName` |

### Access keys (manual on purpose)

Keys created by Terraform are written to the state file in plain text, so they are not created here. Create one per service and put it straight into Vault (paths in the GitOps repository README):

```sh
aws iam create-access-key --user-name stockflow-inventory
aws iam create-access-key --user-name stockflow-payment
```

### First user

```sh
POOL=$(terraform output -raw cognito_user_pool_id)
aws cognito-idp admin-create-user --user-pool-id $POOL --username thandi
aws cognito-idp admin-add-user-to-group --user-pool-id $POOL --username thandi --group-name Admin
```

## Things to know

- **State** is local (`terraform.tfstate`, git-ignored). It holds resource ids, not secrets, but it is the only record of what Terraform owns. For anything shared, switch to a private, versioned S3 backend; a commented example is in `versions.tf`.
- **Protection.** `protect_data = true` (default) turns on deletion protection for the tables and the user pool, and stops `terraform destroy` from emptying a bucket that still holds images. For a throwaway environment set it to `false` first and apply, then destroy.
- **Cognito domain prefix** must be unique across AWS in the region, so there is no default.
- **Local sign-in against the real pool.** Add `http://localhost:4200` and `http://localhost:8080` to `web_origins` and apply: that adds the callback, logout and CORS entries.
- **Existing resources.** If you already created the bucket or tables with the AWS CLI, import them (`terraform import 'aws_s3_bucket.images' stockflow-product-images`, `terraform import 'aws_dynamodb_table.this["products"]' StockFlow-Products`, and so on) before the first apply, or apply into a fresh account.
- Changing the table JSON files changes the tables. DynamoDB cannot change a table's key, so such a change would replace the table and lose its data; Terraform shows this in the plan, so read it.
- Cost: on-demand tables and an idle bucket cost close to nothing; point-in-time recovery adds a small per-GB charge. Cognito's free tier covers a project this size.
- Nothing here has been applied to a real AWS account. It has been validated and planned offline only.
