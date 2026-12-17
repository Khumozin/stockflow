namespace StockFlow.Inventory.Application.Contracts.Infrastructure;

/// <summary>Result of replacing a product's image key.</summary>
public record ImageKeyChange(string? PreviousKey);
