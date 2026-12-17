using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Queries.Requests;

public class GetProductDetailRequest : IRequest<ProductDTO>
{
    public Guid Id { get; set; }
}
