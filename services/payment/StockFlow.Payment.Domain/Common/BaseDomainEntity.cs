namespace StockFlow.Payment.Domain.Common;

public abstract class BaseDomainEntity
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
