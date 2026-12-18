# Payments

Admins pay supplier invoices from the Payments page. Staff cannot see or start payments.

## Flow

1. Admin picks a supplier, enters an invoice reference (max 20 characters, it appears on the bank statement) and an amount in rand.
2. The BFF looks the supplier up in Inventory (so the name comes from our data, not the browser) and calls the Payment service.
3. The Payment service **stores a `Pending` payment first**, then asks the provider to start it.
4. For Stitch the provider returns a URL. The admin opens it ("Approve at bank") and approves the payment at their bank. The Mock provider needs no approval.
5. The payment leaves `Pending` only when the **provider confirms it server-side**. Two things trigger that check:
   - the provider's webhook (`POST /webhooks/stitch`), and
   - the Payments page, which calls `POST /api/payments/{id}/refresh` for every pending row every 5 seconds.
6. Both paths end in the same code (`PaymentSettlement`): ask the provider for the payment's state, then record it.

## What is never trusted

- **The browser redirect.** Coming back from the bank only prompts a re-check. The status comes from the provider.
- **The webhook body.** Its signature is verified against the raw body, then it is used only to find the payment. The status is re-fetched from the provider, so a forged or replayed body cannot mark a payment paid.
- **Browser-supplied supplier names.** The BFF replaces them with the stored name.

## Idempotency

A payment can leave `Pending` once. The repository does a conditional write (`Status = Pending`), so a webhook retry, a duplicate delivery, or a webhook racing a poll cannot settle it twice or overwrite the first result. A duplicate delivery is acknowledged with 200 and changes nothing. Webhooks for unknown references are also acknowledged, so the provider stops retrying.

## How failures are handled

| What happens | Result |
| --- | --- |
| Provider cannot start the payment (down, rejected) | Payment is saved as `FAILED` with a reason; the dialog shows the error. It stays in history. |
| Payer cancels at the bank | `CANCELLED` with the provider's reason. |
| Approval expires | `FAILED`, "not approved before it expired". |
| Provider unreachable while checking | Payment stays `PENDING` and is checked again on the next poll. Nothing is guessed. |
| Webhook signature wrong, missing or older than 5 minutes | 400, nothing changes. |
| Admin retries a failed payment | A new payment is created. Failed attempts are never edited into new ones. |

Payments are never deleted or edited, so the history is an audit trail.

## Providers

`Payments:Provider` selects one at startup (`Mock` is the default).

**Mock.** For local development and demos. No money moves and nothing is sent to Stitch. A payment stays `Pending` for `Payments:Mock:DelaySeconds` (default 5), then succeeds, or fails if the invoice reference contains `FAIL`. The UI marks Mock payments as simulated.

**Stitch.** Needs these, all from Vault in the cluster (never committed):

| Setting | Notes |
| --- | --- |
| `Payments:Stitch:ClientId`, `ClientSecret` | API client credentials |
| `Payments:Stitch:WebhookSecret` | `whsec_...` from the webhook subscription |
| `Payments:Stitch:RedirectUri` | Where the payer's browser returns, for example `https://stockflow.khumo.cloud/payments` |
| `Payments:Stitch:Beneficiary:Name`, `BankId`, `AccountNumber` | The one account that receives payments. Suppliers have no bank details in this app. |

With `Stitch` selected and anything above missing, the service refuses to start and names the missing keys.

### Status of the Stitch provider: not verified against Stitch

**No real Stitch transaction has been made, and the provider has not been checked against a live or sandbox Stitch account.** When it was written, `docs.stitch.money` returned 403 to the tools available and there were no sandbox credentials. These parts are best knowledge and need checking against https://docs.stitch.money/api:

- the GraphQL mutation and query shapes (`clientPaymentInitiationRequestCreate`, `PaymentInitiationRequest.state`) and the state type names (`...Completed`, `...Cancelled`, `...Expired`)
- the token endpoint, the `client_paymentrequest` scope and the `audience` parameter
- the `bankId` and `accountType` values, and how `redirect_uri` is appended to the payment URL
- the webhook event types and payload shape. The reference is read from `data.paymentInitiationRequestId`, `data.id` or `data.paymentInitiationRequest.id`. If none match, the webhook is ignored and polling still settles the payment.

Webhook signature verification follows the Svix scheme (`svix-id`, `svix-timestamp`, `svix-signature`, HMAC-SHA256 over `{id}.{timestamp}.{body}` with a 5 minute tolerance) as described by third-party sources, and is unit-tested with known-good and tampered signatures.

The tests for this provider use a fake HTTP server. They show our code handles the responses we expect, not that Stitch sends them.
