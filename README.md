# StockFlow

Retail inventory and supplier payment app. Admins manage products, suppliers, stock and supplier payments; Staff look at products and record stock going out. A portfolio project, so it is deliberately small: no message broker, cache or extra infrastructure.

## Architecture

```mermaid
flowchart LR
  Browser["Angular web (nginx)"] -->|"/api, Cognito access token"| BFF
  Browser -->|"presigned PUT / GET"| S3[("S3 images bucket")]
  Browser -.->|"sign in (PKCE)"| Cognito
  BFF -->|"internal JWT"| Inventory["Inventory service"]
  BFF -->|"internal JWT"| Payment["Payment service"]
  Inventory --> DDB1[("DynamoDB: Products, Suppliers, StockMovements")]
  Inventory --> S3
  Payment --> DDB2[("DynamoDB: Payments")]
  Payment -->|"GraphQL"| Stitch
  Stitch -.->|"signed webhook /webhooks/stitch"| Payment
```

- The browser only ever talks to the web server and the BFF. Inventory and Payment are not reachable from outside the cluster, except `/webhooks/stitch`.
- The BFF validates the Cognito token, then calls the services with a short-lived (2 minute) internal token. See [docs/architecture.md](docs/architecture.md) for the reasoning behind each decision.

## Technology

| Area | Choice |
| --- | --- |
| Web | Angular 22 (zoneless, standalone), Spartan UI, Tailwind v4, TanStack Query and Table, Vitest |
| Services | .NET 10, MediatR 12.5.0, FluentValidation, Clean Architecture (Domain, Application, Infrastructure, API) |
| Data | DynamoDB (on-demand), S3 for product images |
| Auth | Amazon Cognito, Authorization Code + PKCE, groups `Admin` and `Staff` |
| Payments | Stitch, with a Mock provider for local work |
| Delivery | Docker, GitHub Actions, semantic-release, Argo CD (GitOps repo), Vault |

## Project structure

```text
apps/web/                  Angular app (libs/ui holds the Spartan components)
services/bff/              Public API, auth, aggregation
services/inventory/        Products, suppliers, stock, images (Domain/Application/Infrastructure/API)
services/payment/          Payments, providers, webhook (same layers)
tests/                     Bff.Tests, Inventory.Tests, Payment.Tests (xUnit + NSubstitute)
infrastructure/aws/        DynamoDB table definitions, S3 bucket config, IAM policies
scripts/init-local.sh      Creates local tables and the bucket
docker-compose.yml         Whole stack locally
docs/                      Architecture, database, API contracts, deployment, payments
```

## Local development

Prerequisites: Docker, .NET 10 SDK, Node 22 with npm 11.16.0 (`npm i -g npm@11.16.0`).

```sh
cp .env.example .env            # local values only; .env is git-ignored
docker compose up -d dynamodb-local minio init   # tables and bucket
```

Run the pieces you are working on:

```sh
dotnet run --project services/inventory/StockFlow.Inventory.API   # :5002
dotnet run --project services/payment/StockFlow.Payment.API       # :5003
dotnet run --project services/bff/StockFlow.Bff                   # :5001
cd apps/web && npm ci && npm start                                # :4200
```

The services need `Internal__SigningKey` (32+ characters, the same value everywhere) and, for the BFF, the `Cognito__*` settings. Or run everything in containers:

```sh
docker compose up --build        # web :8080 (set WEB_PORT or BFF_PORT in .env if a port is taken), BFF :5001, Inventory :5002, Payment :5003, MinIO :9000/:9001
```

The web app reads `config.json` at start-up (Cognito domain, client id, BFF URL). In Compose it comes from `docker/web-config.json`; for `npm start` edit `apps/web/public/config.json`. No secrets belong in either.

Each API has an `.http` file with example requests. Internal services accept only tokens minted by the BFF, so for manual calls sign an HS256 token with `iss=stockflow-bff`, `aud=stockflow-inventory` or `stockflow-payment`, and a `role` claim.

## AWS with Terraform

`infrastructure/terraform` creates Cognito, the four DynamoDB tables, the images bucket and the two service IAM users in one go; see its [README](infrastructure/terraform/README.md). It prints the values the app needs (user pool id, client id, domain, bucket). The sections below show the same setup with the AWS CLI, which is useful for understanding it or if you do not want Terraform.

## Cognito setup

Users sign in with a hosted Cognito page. The app never sees passwords and keeps tokens in memory only (not in `localStorage`).

```sh
REGION=af-south-1
POOL=$(aws cognito-idp create-user-pool --region $REGION --pool-name stockflow \
  --admin-create-user-config AllowAdminCreateUserOnly=true \
  --query UserPool.Id --output text)

aws cognito-idp create-group --region $REGION --user-pool-id $POOL --group-name Admin
aws cognito-idp create-group --region $REGION --user-pool-id $POOL --group-name Staff

CLIENT=$(aws cognito-idp create-user-pool-client --region $REGION --user-pool-id $POOL \
  --client-name stockflow-web --generate-no-secret \
  --allowed-o-auth-flows code --allowed-o-auth-flows-user-pool-client \
  --allowed-o-auth-scopes openid email profile \
  --supported-identity-providers COGNITO \
  --callback-urls http://localhost:4200/auth/callback http://localhost:8080/auth/callback \
  --logout-urls http://localhost:4200/login http://localhost:8080/login \
  --query UserPoolClient.ClientId --output text)

aws cognito-idp create-user-pool-domain --region $REGION --user-pool-id $POOL --domain <your-unique-prefix>

aws cognito-idp admin-create-user --region $REGION --user-pool-id $POOL --username thandi
aws cognito-idp admin-add-user-to-group --region $REGION --user-pool-id $POOL --username thandi --group-name Admin
```

Then set:
- Web `config.json`: `COGNITO_DOMAIN` (`https://<prefix>.auth.af-south-1.amazoncognito.com`), `COGNITO_CLIENT_ID`, and the redirect and logout URIs.
- BFF: `Cognito__Region`, `Cognito__UserPoolId`, `Cognito__ClientId`. The BFF accepts only access tokens (`token_use=access`) issued to that client. Add the production URLs to the client's callback and logout lists when you deploy.

Sign-in names are plain usernames (not email addresses) because the BFF passes the username on to Inventory to record who made each stock movement.

## DynamoDB setup

Four on-demand tables, defined in `infrastructure/aws/dynamodb/*.json`: `StockFlow-Suppliers`, `StockFlow-Products`, `StockFlow-StockMovements` (Inventory) and `StockFlow-Payments` (Payment). Keys and indexes are explained in [docs/database-design.md](docs/database-design.md).

```sh
for t in suppliers products stock-movements payments; do
  aws dynamodb create-table --region af-south-1 --cli-input-json file://infrastructure/aws/dynamodb/$t.json
done
```

Locally, `docker compose up init` does this against DynamoDB Local (`scripts/init-local.sh`). Each service gets its own IAM user scoped to its own tables (`infrastructure/aws/dynamodb/iam-payment-policy.json`, `infrastructure/aws/s3/iam-inventory-policy.json`); access keys go in Vault.

## S3 images bucket

One private bucket, `stockflow-product-images`, owned by Inventory. Follow [infrastructure/aws/s3/README.md](infrastructure/aws/s3/README.md) for the bucket, public-access block, CORS (`PUT` and `GET` from the web origin only) and the IAM policy. Only the object key is stored; presigned URLs are created when a product is read (PUT 5 minutes, GET 15). Locally MinIO stands in for S3.

## Stitch configuration

`Payments:Provider` is `Mock` (default) or `Stitch`. **The Stitch provider has not been verified against a live Stitch account**, and the Mock provider never moves money. Read [docs/payments.md](docs/payments.md) for the flow, failure handling, every required setting, and exactly what still needs checking against Stitch's documentation.

## Docker

```sh
docker compose up --build
docker build -f services/bff/StockFlow.Bff/Dockerfile -t stockflow-bff .     # repo root as context
docker build -f apps/web/Dockerfile -t stockflow-web apps/web                # web context is apps/web
```

The .NET images use Microsoft's chiseled Ubuntu base (no shell, non-root). The web image is nginx-unprivileged. All listen on 8080. Images are scanned with Trivy in the release workflow; `.trivyignore` lists the three accepted busybox findings and when to remove them.

## Homelab deployment

See [docs/deployment.md](docs/deployment.md): the Argo CD GitOps layout, ingress paths, Vault paths and the settings each service needs. The GitOps repository (`stockflow-gitops-config`) is separate and is not part of this repository; it is scaffolded next to it and has its own README.

## CI/CD

- **Pull requests** (`.github/workflows/pr.yml`) run the shared checks in `checks.yml`: secret scan (Gitleaks), web lint, tests and build, .NET format, build and tests (with DynamoDB Local as a service container so the repository tests run), a NuGet vulnerability gate, and a build of all four images.
- **Pushes to `main`** (`release.yml`) run the same checks, then semantic-release. Commits must follow [Conventional Commits](https://www.conventionalcommits.org): `feat:` makes a minor release, `fix:` a patch, `feat!:` or a `BREAKING CHANGE:` footer a major one. If a release is published, the four images are built, scanned (HIGH and CRITICAL fail the release) and pushed as `khumo/stockflow-{web,bff,inventory,payment}:v<version>`.
- **One version for everything.** All four images share one semver tag, so one number describes the whole system and a rollback is a single revert.
- Workflows in this repository are self-contained; they do not call the shared `workflow-templates` repository. After the images are pushed, an `update-gitops` job sets the new tag in the `stockflow-gitops-config` repository, and Argo CD rolls it out (see [docs/deployment.md](docs/deployment.md)).

Repository secrets: `RELEASE_TOKEN` (a token that can push tags and create releases), `DOCKER_USERNAME`, `DOCKER_PASSWORD`, `GITOPS_TOKEN`. CI never touches AWS and needs no AWS credentials. `GITOPS_TOKEN` is used by the `update-gitops` job to push to the GitOps repository.

## Testing

```sh
dotnet test StockFlow.sln                          # xUnit
cd apps/web && npm test -- --watch=false           # Vitest
cd apps/web && npm run lint
dotnet format StockFlow.sln --verify-no-changes
```

Repository and storage tests need DynamoDB Local (`localhost:8000`) and MinIO (`localhost:9000`); they skip with a message when those are not running (`docker compose up -d dynamodb-local minio init`). They write to the same local tables the stack uses, so expect test rows there.
