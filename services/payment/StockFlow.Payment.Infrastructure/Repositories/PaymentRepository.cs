using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.Exceptions;
using StockFlow.Payment.Domain.Entities;
using StockFlow.Payment.Infrastructure.Persistence;
using static StockFlow.Payment.Infrastructure.Persistence.AttributeValues;

namespace StockFlow.Payment.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    public const string ByProviderReferenceIndex = "ByProviderReference";
    public const string AllPaymentsIndex = "AllPayments";

    private readonly IAmazonDynamoDB _dynamoDb;

    public PaymentRepository(IAmazonDynamoDB dynamoDb)
    {
        _dynamoDb = dynamoDb;
    }

    public async Task AddAsync(SupplierPayment payment, CancellationToken cancellationToken)
    {
        await _dynamoDb.PutItemAsync(
            new PutItemRequest
            {
                TableName = TableNames.Payments,
                Item = PaymentItems.ToItem(payment),
                ConditionExpression = "attribute_not_exists(Id)",
            },
            cancellationToken);
    }

    public async Task<SupplierPayment?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var response = await _dynamoDb.GetItemAsync(
            new GetItemRequest
            {
                TableName = TableNames.Payments,
                Key = new Dictionary<string, AttributeValue> { ["Id"] = S(id) },
                ConsistentRead = true,
            },
            cancellationToken);

        return response.IsItemSet ? PaymentItems.FromItem(response.Item) : null;
    }

    public async Task<SupplierPayment?> GetByProviderReferenceAsync(string reference, CancellationToken cancellationToken)
    {
        var response = await _dynamoDb.QueryAsync(
            new QueryRequest
            {
                TableName = TableNames.Payments,
                IndexName = ByProviderReferenceIndex,
                KeyConditionExpression = "ProviderReference = :ref",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue> { [":ref"] = S(reference) },
                Limit = 1,
            },
            cancellationToken);

        return response.Items.Count > 0 ? PaymentItems.FromItem(response.Items[0]) : null;
    }

    public async Task<IReadOnlyList<SupplierPayment>> GetRecentAsync(int limit, CancellationToken cancellationToken)
    {
        var response = await _dynamoDb.QueryAsync(
            new QueryRequest
            {
                TableName = TableNames.Payments,
                IndexName = AllPaymentsIndex,
                KeyConditionExpression = "#partition = :all",
                ExpressionAttributeNames = new Dictionary<string, string> { ["#partition"] = "Partition" },
                ExpressionAttributeValues = new Dictionary<string, AttributeValue> { [":all"] = S(PaymentItems.AllPartition) },
                ScanIndexForward = false,
                Limit = limit,
            },
            cancellationToken);

        return response.Items.Select(PaymentItems.FromItem).ToList();
    }

    public async Task SetProviderDetailsAsync(Guid id, string reference, string? redirectUrl, DateTime updatedAt, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, AttributeValue>
        {
            [":ref"] = S(reference),
            [":updated"] = Date(updatedAt),
        };
        var update = "SET ProviderReference = :ref, UpdatedAt = :updated";
        if (!string.IsNullOrEmpty(redirectUrl))
        {
            update += ", RedirectUrl = :url";
            values[":url"] = S(redirectUrl);
        }

        try
        {
            await _dynamoDb.UpdateItemAsync(
                new UpdateItemRequest
                {
                    TableName = TableNames.Payments,
                    Key = new Dictionary<string, AttributeValue> { ["Id"] = S(id) },
                    UpdateExpression = update,
                    ConditionExpression = "attribute_exists(Id)",
                    ExpressionAttributeValues = values,
                },
                cancellationToken);
        }
        catch (ConditionalCheckFailedException)
        {
            throw new NotFoundException(nameof(SupplierPayment), id);
        }
    }

    public async Task<bool> TryCompleteAsync(Guid id, PaymentStatus status, string? failureReason, DateTime completedAt, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, AttributeValue>
        {
            [":pending"] = S(nameof(PaymentStatus.Pending)),
            [":status"] = S(status.ToString()),
            [":at"] = Date(completedAt),
        };
        var update = "SET #status = :status, CompletedAt = :at, UpdatedAt = :at";
        if (!string.IsNullOrEmpty(failureReason))
        {
            update += ", FailureReason = :reason";
            values[":reason"] = S(failureReason);
        }

        try
        {
            await _dynamoDb.UpdateItemAsync(
                new UpdateItemRequest
                {
                    TableName = TableNames.Payments,
                    Key = new Dictionary<string, AttributeValue> { ["Id"] = S(id) },
                    UpdateExpression = update,
                    // Only a Pending payment can be settled, and only once.
                    ConditionExpression = "attribute_exists(Id) AND #status = :pending",
                    ExpressionAttributeNames = new Dictionary<string, string> { ["#status"] = "Status" },
                    ExpressionAttributeValues = values,
                },
                cancellationToken);
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }
}
