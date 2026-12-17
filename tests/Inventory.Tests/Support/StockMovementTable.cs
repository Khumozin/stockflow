using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;

namespace Inventory.Tests.Support;

public static class StockMovementTable
{
    public static CreateTableRequest Request() => new()
    {
        TableName = "StockFlow-StockMovements",
        BillingMode = BillingMode.PAY_PER_REQUEST,
        AttributeDefinitions =
        [
            new AttributeDefinition("ProductId", ScalarAttributeType.S),
            new AttributeDefinition("SortKey", ScalarAttributeType.S),
            new AttributeDefinition("Partition", ScalarAttributeType.S),
        ],
        KeySchema = [new KeySchemaElement("ProductId", KeyType.HASH), new KeySchemaElement("SortKey", KeyType.RANGE)],
        GlobalSecondaryIndexes =
        [
            new GlobalSecondaryIndex
            {
                IndexName = "AllMovements",
                KeySchema = [new KeySchemaElement("Partition", KeyType.HASH), new KeySchemaElement("SortKey", KeyType.RANGE)],
                Projection = new Projection { ProjectionType = ProjectionType.ALL },
            },
        ],
    };
}
