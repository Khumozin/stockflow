# Architecture and decisions

## Request flow

1. The browser signs in at Cognito (Authorization Code + PKCE) and gets an **access token**.
2. Every `/api` call carries it. The **BFF** validates it (signature, issuer, `token_use=access`, `client_id`) and checks the user's group.
3. The BFF calls Inventory or Payment with an **internal token**: HS256, 2 minutes, issuer `stockflow-bff`, audience of the target service, claims `sub`, `name`, `role`. Each service validates it again and applies its own authorization.
4. Errors use one envelope everywhere: `{ "errorType", "errorMessage", "errors": [] }`. The BFF passes service errors through unchanged.

## Roles

| Action | Admin | Staff |
| --- | --- | --- |
| View products | yes | yes |
| Create, edit, delete products and images | yes | no |
| View suppliers (API) | yes | yes |
| Create, edit, delete suppliers | yes | no |
| Suppliers page in the UI | yes | hidden |
| Record stock **decrease** | yes | yes |
| Record stock **increase** | yes | no |
| Dashboard | yes (with payments) | yes (without payments) |
| Payments (view, start) | yes | no |

Staff can only reduce stock (sales, damage); adding stock is an Admin decision. This is enforced in Inventory, not just hidden in the UI.

## Why a BFF?

The browser needs one stable API that speaks Cognito, and the services should not have to. The BFF is the only public entry point: it validates Cognito tokens once, mints the internal tokens, aggregates (product lists with supplier names, the dashboard, movement history with product names), and is the one place that sets CORS. The cost is one more hop and one more service to deploy; for a UI that needs data from two services, that is cheaper than putting that logic in the browser or making the services know about each other.

## Why two microservices?

Inventory and Payment change for different reasons and carry different risk. Payment holds provider credentials, receives a public webhook and must never be tangled with stock logic; Inventory is high-churn CRUD plus image handling. Separate services mean separate IAM users (Payment cannot touch the images bucket, Inventory cannot touch payments), separate tables, and a webhook endpoint that exposes only payment code. Two is the limit: more would be extra infrastructure for no gain at this size.

## Why Clean Architecture inside each service?

Handlers depend on interfaces (`IProductRepository`, `IImageStorage`, `IPaymentProvider`), so the rules that matter (stock cannot go negative, a payment settles once, uploads are checked before they are attached) are tested with fakes and no AWS. DynamoDB, S3 and Stitch live behind those interfaces in Infrastructure, and are swapped by configuration (MinIO locally, the Mock payment provider). Dependencies point inward: API to Application and Infrastructure, Infrastructure to Application, Application to Domain. There is no generic repository or unit of work: DynamoDB has no change tracker, so one typed repository per aggregate says more.

## Why DynamoDB?

Every access pattern is known up front (by id, list all, movements by product, payments newest-first, payment by provider reference), none needs joins, and on-demand billing means the idle cost is near zero, which suits a portfolio project. Where relational features would have been handy they are done explicitly: SKU uniqueness with a lock item in the same transaction, stock changes with a conditional write, and quantity plus movement written together in one `TransactWriteItems`. See [database-design.md](database-design.md).

## Why Cognito?

It gives hosted sign-in, password handling, groups and token issuing without building or storing any of that. The app uses the standard code flow with PKCE and a public client, so there is no client secret in the browser, and tokens stay in memory. The BFF verifies tokens against the pool's public keys, so it needs no Cognito credentials.

## Why presigned S3 URLs for images?

Image bytes never pass through the BFF or Inventory. The browser uploads straight to S3 with a URL that is valid for 5 minutes and locked to one object key and content type. Inventory then checks the object really exists, is under 2 MB and has an allowed type before attaching it, and deletes it otherwise. Reads use 15 minute URLs created when a product is read; only the key is stored, so nothing expires in the database. The bucket stays private with no CloudFront.

## Why one shared version for all container images?

One semver tag describes the whole system at a point in time. Rolling out means setting four images to the same tag; rolling back means reverting one commit. The cost is that an unchanged service gets a new image tag on each release, which is acceptable for four small images.

## Why TanStack Query instead of NgRx?

Almost all state here is server state: lists that must be fetched, cached, refetched after a change and polled while a payment is pending. TanStack Query does exactly that (query keys, invalidation, `refetchInterval`) with a few lines per page. The remaining UI state is local and lives in signals. NgRx would add actions, reducers and effects to re-implement a cache.

## How are payment failures handled?

See [payments.md](payments.md). In short: the payment is stored `Pending` before the provider is called; a provider that cannot start it leaves a `FAILED` record with a reason; the status only changes after the provider confirms it server-side; a payment can settle once (conditional write), so duplicate webhooks and polling races are harmless; and a payment is never edited or deleted, a retry creates a new one.

## How is service-to-service communication secured?

- Inventory and Payment accept only the BFF's internal tokens: signed with a shared 32+ character key from Vault, issuer `stockflow-bff`, audience of that service, 2 minute lifetime. A token for Inventory is rejected by Payment.
- Both services re-check the role themselves, so a bug in the BFF does not open them up.
- They are not exposed by the ingress. The one exception is `POST /webhooks/stitch`, which has no token and instead verifies Stitch's signature over the raw body and rejects old timestamps.
- Services reach AWS with their own least-privilege IAM users. Secrets come from Vault as a JSON file, never from images or Git.
- Limits of this design: the shared key means any holder can mint tokens, so it must stay in Vault and be rotated if exposed; there is no mutual TLS between pods.
