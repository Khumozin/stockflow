namespace StockFlow.Inventory.Application.Contracts.Identity;

public interface ICurrentUser
{
    /// <summary>The Cognito subject of the user behind the current request.</summary>
    string UserId { get; }

    string UserName { get; }

    bool IsAdmin { get; }
}
