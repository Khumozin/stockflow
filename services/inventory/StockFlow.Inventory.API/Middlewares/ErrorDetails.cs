using System.Text.Json;

namespace StockFlow.Inventory.API.Middlewares;

public class ErrorDetails
{
    public string ErrorType { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();

    public override string ToString() => JsonSerializer.Serialize(this, ExceptionMiddleware.JsonOptions);
}
