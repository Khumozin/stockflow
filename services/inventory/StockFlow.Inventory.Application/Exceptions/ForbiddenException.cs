namespace StockFlow.Inventory.Application.Exceptions;

/// <summary>Raised when the caller is authenticated but not allowed to perform this specific action.</summary>
public class ForbiddenException : ApplicationException
{
    public ForbiddenException(string message)
        : base(message)
    {
    }
}
