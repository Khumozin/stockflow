namespace StockFlow.Bff.Clients;

public interface IPaymentClient
{
}

public class PaymentClient : IPaymentClient
{
    private readonly HttpClient _http;

    public PaymentClient(HttpClient http)
    {
        _http = http;
    }
}
