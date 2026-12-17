namespace StockFlow.Inventory.Application.Exceptions;

/// <summary>Raised when a conditional write fails because the data changed underneath the caller.</summary>
public class ConflictException : ApplicationException
{
    public ConflictException(string message)
        : base(message)
    {
    }
}
