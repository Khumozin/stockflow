using MediatR;
using StockFlow.Inventory.Application.DTOs;

namespace StockFlow.Inventory.Application.Features.Commands.Requests;

public class CreateProductImageUploadUrlCommand : IRequest<ImageUploadUrlDTO>
{
    public Guid ProductId { get; set; }
    public ImageUploadRequestDTO ImageUploadRequestDto { get; set; } = new();
}
