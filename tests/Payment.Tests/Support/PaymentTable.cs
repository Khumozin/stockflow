using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;

namespace Payment.Tests.Support;

public static class PaymentTable
{
    public static CreateTableRequest Request() => new()
    {
        TableName = "StockFlow-Payments",
        BillingMode = BillingMode.PAY_PER_REQUEST,
        AttributeDefinitions =
        [
            new AttributeDefinition("Id", ScalarAttributeType.S),
            new AttributeDefinition("ProviderReference", ScalarAttributeType.S),
            new AttributeDefinition("Partition", ScalarAttributeType.S),
            new AttributeDefinition("SortKey", ScalarAttributeType.S),
        ],
        KeySchema = [new KeySchemaElement("Id", KeyType.HASH)],
        GlobalSecondaryIndexes =
        [
            new GlobalSecondaryIndex
            {
                IndexName = "ByProviderReference",
                KeySchema = [new KeySchemaElement("ProviderReference", KeyType.HASH)],
                Projection = new Projection { ProjectionType = ProjectionType.ALL },
            },
            new GlobalSecondaryIndex
            {
                IndexName = "AllPayments",
                KeySchema = [new KeySchemaElement("Partition", KeyType.HASH), new KeySchemaElement("SortKey", KeyType.RANGE)],
                Projection = new Projection { ProjectionType = ProjectionType.ALL },
            },
        ],
    };
}
