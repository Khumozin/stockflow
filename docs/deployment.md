# Deployment (homelab)

Target: a single-node Kubernetes cluster managed by Argo CD, secrets from HashiCorp Vault, TLS from cert-manager, public name `stockflow.khumo.cloud` (Cloudflare DNS pointing at the homelab). Manifests live in a **separate repository**, `stockflow-gitops-config`; nothing Kubernetes-specific lives here.

> **Status.** The GitOps repository is scaffolded as a sibling folder, `../stockflow-gitops-config`, with its own README (Vault setup, first sync, rollback). It has not been pushed to GitHub yet. Once it is, the release workflow updates its image tags after each release. This document describes what that repository must contain.

## What gets deployed

| Workload | Image | Port | Notes |
| --- | --- | --- | --- |
| web | `khumo/stockflow-web:v<version>` | 8080 | nginx; `config.json` mounted from a ConfigMap over `/usr/share/nginx/html/config.json` |
| bff | `khumo/stockflow-bff:v<version>` | 8080 | the only API the browser calls |
| inventory | `khumo/stockflow-inventory:v<version>` | 8080 | internal only |
| payment | `khumo/stockflow-payment:v<version>` | 8080 | internal, plus the Stitch webhook path |

All four use the same version tag, never `latest`. Each has its own ServiceAccount (`stockflow-<name>-sa`), one replica, a Service on port 80 to 8080, liveness probe `/health/live`, readiness probe `/health/ready`, and resource requests and limits. The .NET images have no shell, so use `httpGet` probes (not `exec`).

## Ingress

One Ingress for `stockflow.khumo.cloud`, TLS from a cert-manager Certificate (`cloudflare-clusterissuer`):

| Path (Prefix) | Backend |
| --- | --- |
| `/api` | `stockflow-bff:80` |
| `/webhooks/stitch` | `stockflow-payment:80` |
| `/` | `stockflow-web:80` |

Serving web and API from one origin keeps CORS simple. Inventory and Payment are not otherwise reachable from outside the cluster.

## Configuration (environment variables)

Non-secret settings come from a ConfigMap as `Section__Key` variables.

| Service | Variable | Value |
| --- | --- | --- |
| bff | `Cognito__Region`, `Cognito__UserPoolId`, `Cognito__ClientId` | from the user pool |
| bff | `Services__InventoryUrl` | `http://stockflow-inventory` |
| bff | `Services__PaymentUrl` | `http://stockflow-payment` |
| bff | `Cors__AllowedOrigins__0` | `https://stockflow.khumo.cloud` |
| inventory | `Aws__Region`, `S3__BucketName`, `S3__PublicServiceUrl` | region, `stockflow-product-images`, empty for AWS |
| payment | `Aws__Region`, `Payments__Provider` | region, `Mock` or `Stitch` |
| payment (Stitch) | `Payments__Stitch__RedirectUri` | `https://stockflow.khumo.cloud/payments` |
| web (`config.json`) | `APP_BFF_API_URL`, `COGNITO_DOMAIN`, `COGNITO_CLIENT_ID`, `COGNITO_REDIRECT_URI`, `COGNITO_LOGOUT_URI` | public values only |

Leave `DynamoDb__ServiceUrl` and `S3__ServiceUrl` unset on AWS.

## Secrets with Vault

The cluster has no IAM roles for service accounts, so each service uses its own IAM user. The Vault agent injector renders secrets as a JSON file that the services load as optional configuration (`/vault/secrets/appsettings.Secrets.json`), which keeps nested keys and needs no shell in the image.

Create one KV entry, one policy and one Kubernetes auth role per service, bound to its ServiceAccount and the `stockflow` namespace:

| KV path | Keys |
| --- | --- |
| `secret/stockflow/inventory` | `Aws.AccessKeyId`, `Aws.SecretAccessKey`, `Internal.SigningKey` |
| `secret/stockflow/payment` | `Aws.AccessKeyId`, `Aws.SecretAccessKey`, `Internal.SigningKey`, `Payments.Stitch.ClientId`, `.ClientSecret`, `.WebhookSecret`, `.Beneficiary.Name`, `.BankId`, `.AccountNumber` (the receiving bank account is kept in Vault, not a ConfigMap) |
| `secret/stockflow/bff` | `Internal.SigningKey` |

`Internal.SigningKey` must be identical in all three and at least 32 characters. Rotating it means updating all three and restarting. Pod annotations: `vault.hashicorp.com/agent-inject: "true"`, `role: stockflow-<service>-role`, and a template for `appsettings.Secrets.json` that writes the nested JSON, for example for Payment:

```text
{{- with secret "secret/data/stockflow/payment" -}}
{ "Aws": { "AccessKeyId": "{{ .Data.data.accessKeyId }}", "SecretAccessKey": "{{ .Data.data.secretAccessKey }}" },
  "Internal": { "SigningKey": "{{ .Data.data.signingKey }}" },
  "Payments": { "Stitch": { "ClientId": "{{ .Data.data.stitchClientId }}", "ClientSecret": "{{ .Data.data.stitchClientSecret }}", "WebhookSecret": "{{ .Data.data.stitchWebhookSecret }}" } } }
{{- end -}}
```

Create the IAM users and policies from `infrastructure/aws/` first (see the README), then store their keys in Vault. Never put them in a ConfigMap, an image or Git.

## Argo CD

An `Application` named `stockflow-application` in the `argocd` namespace, project `default`, pointing at the `dev` folder of the GitOps repository, destination namespace `stockflow` with `CreateNamespace=true` and automated sync with `selfHeal` and `prune`. Sync waves: namespace and certificate first (`0`), workloads, then the Ingress (`1`).

## Releasing

1. Merge to `main` with Conventional Commit messages.
2. `release.yml` publishes the four images tagged `v<version>` after the checks and the Trivy scan pass.
3. The `update-gitops` job (only after all four images are pushed) checks out `khumozin/stockflow-gitops-config` with `GITOPS_TOKEN`, sets each Deployment's image to `khumo/stockflow-<name>:v<version>` with `yq`, and pushes `chore(release): stockflow v<version>` as `github-actions[bot]`. Argo CD syncs from there. If the tags already match, nothing is committed. Roll back by reverting that commit in the GitOps repository.

`GITOPS_TOKEN` must be able to push to `main` of the GitOps repository (a fine-grained token with Contents: read and write on that repository only). If `main` is protected, allow the token's owner to bypass the pull request rule.

## First-time checklist

- [ ] `terraform apply` in `infrastructure/terraform`: Cognito pool, groups, app client and domain (with the production callback and logout URLs), DynamoDB tables, S3 bucket with CORS, IAM users and policies
- [ ] An access key per IAM user, and the internal signing key, in Vault
- [ ] Repository secrets: `RELEASE_TOKEN`, `DOCKER_USERNAME`, `DOCKER_PASSWORD`, `GITOPS_TOKEN`
- [ ] Push `stockflow-gitops-config` to GitHub, fill its `REPLACE-ME` Cognito values, apply its `application.yaml`; DNS record for `stockflow.khumo.cloud`
- [ ] `Payments__Provider=Mock` until the Stitch provider has been checked against a sandbox account
