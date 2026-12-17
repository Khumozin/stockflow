using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Queries.Requests;

public class GetSupplierListRequest : IRequest<List<SupplierDTO>>
{
}
