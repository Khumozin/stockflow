using System.Globalization;
using Amazon.DynamoDBv2.Model;

namespace StockFlow.Inventory.Infrastructure.Persistence;

/// <summary>Typed helpers for building and reading DynamoDB attribute values.</summary>
internal static class AttributeValues
{
    public static AttributeValue S(string value) => new() { S = value };

    public static AttributeValue S(Guid value) => new() { S = value.ToString() };

    public static AttributeValue Num(int value) => new() { N = value.ToString(CultureInfo.InvariantCulture) };

    public static AttributeValue Num(decimal value) => new() { N = value.ToString(CultureInfo.InvariantCulture) };

    public static AttributeValue Date(DateTime value) => new() { S = value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) };

    public static string GetString(this Dictionary<string, AttributeValue> item, string name) =>
        item.TryGetValue(name, out var value) ? value.S ?? string.Empty : string.Empty;

    public static Guid GetGuid(this Dictionary<string, AttributeValue> item, string name) =>
        Guid.Parse(item.GetString(name));

    public static int GetInt(this Dictionary<string, AttributeValue> item, string name) =>
        item.TryGetValue(name, out var value) && value.N is not null ? int.Parse(value.N, CultureInfo.InvariantCulture) : 0;

    public static decimal GetDecimal(this Dictionary<string, AttributeValue> item, string name) =>
        item.TryGetValue(name, out var value) && value.N is not null ? decimal.Parse(value.N, CultureInfo.InvariantCulture) : 0m;

    public static DateTime GetDate(this Dictionary<string, AttributeValue> item, string name) =>
        DateTime.Parse(item.GetString(name), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();
}
