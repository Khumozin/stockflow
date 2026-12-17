using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Queries.Requests;

public class GetSupplierDetailRequest : IRequest<SupplierDTO>
{
    public Guid Id { get; set; }
}
