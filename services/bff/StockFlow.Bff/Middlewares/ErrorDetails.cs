namespace StockFlow.Bff.Middlewares;

public class ErrorDetails
{
    public string ErrorType { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
}
