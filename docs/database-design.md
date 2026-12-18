# Database design

DynamoDB, on-demand capacity, one table per aggregate, each owned by one service. Items are mapped by hand (no ORM): GUIDs are strings, dates are ISO 8601 UTC strings, money is a number. Table definitions: `infrastructure/aws/dynamodb/`.

## Access patterns

| Need | How |
| --- | --- |
| Product or supplier by id | `GetItem` on the table key |
| All products, all suppliers | `Scan`. Small catalogue; fine at this size, would need a different design for tens of thousands of items. |
| Does a supplier still have products? | `Scan` of Products filtered by `SupplierId` |
| Movements for one product, newest first | `Query` StockMovements by `ProductId`, descending sort key |
| Movements across all products, newest first | `Query` index `AllMovements` on a constant partition |
| All payments, newest first | `Query` index `AllPayments` on a constant partition |
| Payment by provider reference (webhook) | `Query` index `ByProviderReference` |

## Tables

### StockFlow-Suppliers (Inventory)
Key: `Id`. Attributes: name, contact name, email, phone, address, created/updated.

### StockFlow-Products (Inventory)
Key: `Id`. Attributes: name, SKU (stored uppercase), description, unit price, quantity, reorder level, supplier id, image key (object key only, never a URL), created/updated.

**SKU uniqueness.** DynamoDB has no unique constraint, so each product has a companion **lock item** in the same table with `Id = "SKU#<SKU>"`. Creating a product writes the product and its lock in one `TransactWriteItems`; the lock has `attribute_not_exists(Id)`, so a duplicate SKU cancels the whole transaction and surfaces as 409. Reads filter lock items out (`NOT begins_with(Id, "SKU#")`). SKU and quantity cannot be edited afterwards, which keeps the lock correct.

### StockFlow-StockMovements (Inventory)
Key: `ProductId` (partition) and `SortKey` = `<CreatedAt ISO>#<movement id>` (sort), so one product's history sorts by time. Index `AllMovements`: partition `Partition` (always `ALL`), sort `SortKey`, all attributes projected. A single constant partition is acceptable at this volume (writes are low and the limit is about 1000 writes/second per partition); it would be the first thing to revisit at scale.
Attributes: type (Increase/Decrease), quantity, quantity after, reason, created-by id and name.

### StockFlow-Payments (Payment)
Key: `Id`. Index `ByProviderReference` (partition `ProviderReference`; items without a reference are simply not indexed). Index `AllPayments` (partition `Partition` = `ALL`, sort `SortKey` = `<CreatedAt ISO>#<id>`).
Attributes: supplier id and **name at the time** (so history survives a supplier being renamed or deleted), invoice reference, amount (ZAR), status (`Pending`, `Succeeded`, `Failed`, `Cancelled`), provider, provider reference, redirect URL, failure reason, created-by, created/completed times. Empty strings are not written (DynamoDB rejects them in index keys), optional attributes are left out instead.

## Concurrency and consistency

- **Stock adjustment.** Read the product, compute the new quantity, then in one `TransactWriteItems`: update the product with the condition `attribute_exists(Id) AND Quantity = :expected`, and put the movement. If someone else changed the quantity first, the condition fails, nothing is written, and the handler re-reads and retries up to three times before returning 409. Two staff selling the last item at once cannot both succeed, and a movement never exists without its quantity change (or the reverse).
- **Initial stock.** Creating a product with a quantity writes the product, the SKU lock and an "Initial stock" movement in one transaction.
- **Payment settlement.** `Status = Pending` is a condition on the update that settles a payment, so only the first result is recorded however many webhooks and polls arrive.
- **Reads that decide things** (a payment lookup before settling) use consistent reads.

## Not covered

No backups or point-in-time recovery are configured by this repository; enable them on the real tables. No TTL, no encryption beyond DynamoDB's default.
