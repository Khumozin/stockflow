namespace StockFlow.Payment.Application.Contracts.Identity;

public interface ICurrentUser
{
    string UserId { get; }

    string UserName { get; }
}
