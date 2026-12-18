# API contracts

All public endpoints are under `/api` on the BFF and need `Authorization: Bearer <Cognito access token>`. JSON is camelCase. Money is rand as a number; dates are ISO 8601 UTC.

## Errors

Every error, from the BFF or a service, has the same body:

```json
{ "errorType": "ValidationException", "errorMessage": "Validation failed.", "errors": ["Name is required."] }
```

| Status | When |
| --- | --- |
| 400 | Validation failed, or a rule was broken (for example stock would go below zero). `errors` lists every problem. |
| 401 | Missing, expired or invalid token. |
| 403 | Signed in but not allowed (wrong role, or Staff trying to increase stock). |
| 404 | The thing does not exist. |
| 409 | Conflict: duplicate SKU, supplier still has products, stock kept changing during an adjustment. |
| 502 | A downstream service could not be reached (`DownstreamUnavailable`). |
| 500 | Anything unexpected. The message is generic; details go to the log only. |

## Endpoints

"Staff" means Staff or Admin may call it; "Admin" means Admin only.

### Suppliers
| | | Role |
| --- | --- | --- |
| `GET` | `/api/suppliers`, `/api/suppliers/{id}` | Staff |
| `POST` | `/api/suppliers` | Admin |
| `PUT` | `/api/suppliers/{id}` | Admin |
| `DELETE` | `/api/suppliers/{id}` (409 if it has products) | Admin |

### Products
| | | Role |
| --- | --- | --- |
| `GET` | `/api/products`, `/api/products/{id}` (adds `supplierName`, presigned `imageUrl`) | Staff |
| `POST` | `/api/products` (SKU and opening quantity are set here only) | Admin |
| `PUT` | `/api/products/{id}` (name, description, price, reorder level, supplier) | Admin |
| `DELETE` | `/api/products/{id}` (also deletes its image) | Admin |
| `POST` | `/api/products/{id}/image/upload-url` body `{ contentType, sizeBytes }` returns `{ uploadUrl, objectKey, expiresAt }` | Admin |
| `PUT` | `/api/products/{id}/image` body `{ objectKey }` confirms an upload | Admin |

Image rules: JPEG, PNG or WebP, at most 2 MB, checked again after upload.

### Stock
| | | Role |
| --- | --- | --- |
| `POST` | `/api/products/{id}/stock-adjustments` body `{ type: "Increase"\|"Decrease", quantity, reason }` returns the movement | Staff for `Decrease`, Admin for `Increase` |
| `GET` | `/api/stock-movements?productId=&limit=` newest first (limit 1 to 500, default 200), with `productName` and `sku` | Staff |

### Payments (Admin only)
| | | |
| --- | --- | --- |
| `GET` | `/api/payments`, `/api/payments/{id}` | |
| `POST` | `/api/payments` body `{ supplierId, invoiceReference, amount }` returns a `PENDING` payment (or `FAILED` with `failureReason`) | |
| `POST` | `/api/payments/{id}/refresh` asks the provider for the real state and returns it | |

A payment has `status` of `PENDING`, `SUCCEEDED`, `FAILED` or `CANCELLED`, plus `provider`, `redirectUrl` (only while pending) and `failureReason`. Invoice reference: at most 20 characters from letters, digits and `. _ / -`. Amount: more than 0, at most 10 000 000, two decimal places.

### Dashboard
`GET /api/dashboard` (Staff) returns `totalProducts`, `totalSuppliers`, `totalStockValue`, `lowStockCount`, `lowStockProducts` (at most 10, lowest first), `recentMovements` (5) and `recentPayments` (5, `null` for Staff).

## Webhook

`POST /webhooks/stitch` on the Payment service, routed straight to it by the ingress. No bearer token: the request is authenticated by the `svix-id`, `svix-timestamp` and `svix-signature` headers over the raw body. Wrong, missing or older than 5 minutes returns 400 and changes nothing. A valid delivery returns 200, also for a repeat or an unknown payment, so the provider stops retrying. See [payments.md](payments.md).

## Internal (BFF to services)

Same paths as above without the BFF-only aggregation, under `/api` on Inventory (port 5002) and Payment (port 5003), authenticated by the BFF's internal token. Health: `/health/live` and `/health/ready` on every service, no auth.
