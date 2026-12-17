using System.Net.Http.Json;
using System.Text.Json;

namespace StockFlow.Bff.Clients;

/// <summary>Small helpers shared by the typed clients.</summary>
public static class DownstreamHttp
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new DownstreamException(response.StatusCode, await response.Content.ReadAsStringAsync(ct));
        }
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(Json, ct)
            ?? throw new InvalidOperationException("Downstream service returned an empty body.");
    }
}
