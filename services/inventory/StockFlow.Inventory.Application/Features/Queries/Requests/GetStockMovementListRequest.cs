using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Queries.Requests;

public class GetStockMovementListRequest : IRequest<List<StockMovementDTO>>
{
    /// <summary>Limit the history to one product. Null means all products.</summary>
    public Guid? ProductId { get; set; }

    public int Limit { get; set; } = 200;
}
