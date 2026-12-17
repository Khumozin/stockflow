namespace StockFlow.Bff.Clients;

public interface IInventoryClient
{
}

public class InventoryClient : IInventoryClient
{
    private readonly HttpClient _http;

    public InventoryClient(HttpClient http)
    {
        _http = http;
    }
}
