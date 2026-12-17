namespace StockFlow.Inventory.Application.DTOs;

public class ImageUploadRequestDTO
{
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}
