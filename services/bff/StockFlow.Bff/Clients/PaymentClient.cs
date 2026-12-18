using System.Net.Http.Json;
using StockFlow.Bff.Models;

namespace StockFlow.Bff.Clients;

public interface IPaymentClient
{
    Task<List<PaymentResponse>> GetPaymentsAsync(CancellationToken ct);

    Task<PaymentResponse> GetPaymentAsync(Guid id, CancellationToken ct);

    Task<PaymentResponse> InitiatePaymentAsync(InitiatePaymentBody body, CancellationToken ct);

    Task<PaymentResponse> RefreshPaymentAsync(Guid id, CancellationToken ct);
}

public class PaymentClient : IPaymentClient
{
    private readonly HttpClient _http;

    public PaymentClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<PaymentResponse>> GetPaymentsAsync(CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<List<PaymentResponse>>(await _http.GetAsync("api/payments", ct), ct);

    public async Task<PaymentResponse> GetPaymentAsync(Guid id, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<PaymentResponse>(await _http.GetAsync($"api/payments/{id}", ct), ct);

    public async Task<PaymentResponse> InitiatePaymentAsync(InitiatePaymentBody body, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<PaymentResponse>(
            await _http.PostAsJsonAsync("api/payments", body, DownstreamHttp.Json, ct), ct);

    public async Task<PaymentResponse> RefreshPaymentAsync(Guid id, CancellationToken ct) =>
        await DownstreamHttp.ReadAsync<PaymentResponse>(await _http.PostAsync($"api/payments/{id}/refresh", null, ct), ct);
}
