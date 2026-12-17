using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class AdjustStockCommand : IRequest<StockMovementDTO>
{
    public AdjustStockDTO AdjustStockDto { get; set; } = new();
}
