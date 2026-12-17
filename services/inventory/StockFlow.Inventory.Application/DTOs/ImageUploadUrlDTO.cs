namespace StockFlow.Inventory.Application.DTOs;

public class ImageUploadUrlDTO
{
    public string UploadUrl { get; set; } = string.Empty;
    public string ObjectKey { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
