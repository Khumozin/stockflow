using System.Net.Http.Json;
using StockFlow.Bff.Models;

namespace StockFlow.Bff.Clients;

public interface IInventoryClient
{
    Task<List<SupplierResponse>> GetSuppliersAsync(CancellationToken ct);

    Task<SupplierResponse> GetSupplierAsync(Guid id, CancellationToken ct);

    Task<CommandResponse> CreateSupplierAsync(SupplierRequest request, CancellationToken ct);

    Task UpdateSupplierAsync(Guid id, SupplierRequest request, CancellationToken ct);

    Task DeleteSupplierAsync(Guid id, CancellationToken ct);

    Task<List<InventoryProduct>> GetProductsAsync(CancellationToken ct);

    Task<InventoryProduct> GetProductAsync(Guid id, CancellationToken ct);

    Task<CommandResponse> CreateProductAsync(CreateProductRequest request, CancellationToken ct);

    Task UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct);

    Task DeleteProductAsync(Guid id, CancellationToken ct);

    Task<ImageUploadUrlResponse> CreateProductImageUploadUrlAsync(Guid id, ImageUploadRequest request, CancellationToken ct);

    Task ConfirmProductImageAsync(Guid id, ConfirmImageRequest request, CancellationToken ct);

    Task<InventoryStockMovement> AdjustStockAsync(Guid productId, StockAdjustmentRequest request, CancellationToken ct);

    Task<List<InventoryStockMovement>> GetStockMovementsAsync(Guid? productId, int limit, CancellationToken ct);
}

public class InventoryClient : IInventoryClient
{
    private readonly HttpClient _http;

    public InventoryClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<SupplierResponse>> GetSuppliersAsync(CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<List<SupplierResponse>>(await _http.GetAsync("api/suppliers", ct), ct);

    public async Task<SupplierResponse> GetSupplierAsync(Guid id, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<SupplierResponse>(await _http.GetAsync($"api/suppliers/{id}", ct), ct);

    public async Task<CommandResponse> CreateSupplierAsync(SupplierRequest request, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<CommandResponse>(
            await _http.PostAsJsonAsync("api/suppliers", request, DownstreamHttp.Json, ct), ct);

    public async Task UpdateSupplierAsync(Guid id, SupplierRequest request, CancellationToken ct) =>
        await DownstreamHttp.EnsureSuccessAsync(
            await _http.PutAsJsonAsync($"api/suppliers/{id}", request, DownstreamHttp.Json, ct), ct);

    public async Task DeleteSupplierAsync(Guid id, CancellationToken ct) =>
        await DownstreamHttp.EnsureSuccessAsync(await _http.DeleteAsync($"api/suppliers/{id}", ct), ct);

    public async Task<List<InventoryProduct>> GetProductsAsync(CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<List<InventoryProduct>>(await _http.GetAsync("api/products", ct), ct);

    public async Task<InventoryProduct> GetProductAsync(Guid id, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<InventoryProduct>(await _http.GetAsync($"api/products/{id}", ct), ct);

    public async Task<CommandResponse> CreateProductAsync(CreateProductRequest request, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<CommandResponse>(
            await _http.PostAsJsonAsync("api/products", request, DownstreamHttp.Json, ct), ct);

    public async Task UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct) =>
        await DownstreamHttp.EnsureSuccessAsync(
            await _http.PutAsJsonAsync($"api/products/{id}", request, DownstreamHttp.Json, ct), ct);

    public async Task DeleteProductAsync(Guid id, CancellationToken ct) =>
        await DownstreamHttp.EnsureSuccessAsync(await _http.DeleteAsync($"api/products/{id}", ct), ct);

    public async Task<ImageUploadUrlResponse> CreateProductImageUploadUrlAsync(Guid id, ImageUploadRequest request, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<ImageUploadUrlResponse>(
            await _http.PostAsJsonAsync($"api/products/{id}/image/upload-url", request, DownstreamHttp.Json, ct), ct);

    public async Task ConfirmProductImageAsync(Guid id, ConfirmImageRequest request, CancellationToken ct) =>
        await DownstreamHttp.EnsureSuccessAsync(
            await _http.PutAsJsonAsync($"api/products/{id}/image", request, DownstreamHttp.Json, ct), ct);

    public async Task<InventoryStockMovement> AdjustStockAsync(Guid productId, StockAdjustmentRequest request, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<InventoryStockMovement>(
            await _http.PostAsJsonAsync($"api/products/{productId}/stock-adjustments", request, DownstreamHttp.Json, ct), ct);

    public async Task<List<InventoryStockMovement>> GetStockMovementsAsync(Guid? productId, int limit, CancellationToken ct)
    {
        var url = productId is { } id ? $"api/stock-movements?productId={id}&limit={limit}" : $"api/stock-movements?limit={limit}";
        return await DownstreamHttp.ReadAsync<List<InventoryStockMovement>>(await _http.GetAsync(url, ct), ct);
    }
}
