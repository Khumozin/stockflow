using StockFlow.Bff.Security;

namespace StockFlow.Bff.Clients;

public static class DownstreamClientsRegistration
{
    public static IServiceCollection AddDownstreamClients(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<IInternalTokenService, InternalTokenService>();

        services.AddHttpClient<IInventoryClient, InventoryClient>(client =>
                client.BaseAddress = new Uri(configuration["Services:InventoryUrl"] ?? "http://localhost:5002"))
            .AddHttpMessageHandler(sp => new InternalAuthHandler(
                sp.GetRequiredService<IHttpContextAccessor>(), sp.GetRequiredService<IInternalTokenService>(), "stockflow-inventory"));

        services.AddHttpClient<IPaymentClient, PaymentClient>(client =>
                client.BaseAddress = new Uri(configuration["Services:PaymentUrl"] ?? "http://localhost:5003"))
            .AddHttpMessageHandler(sp => new InternalAuthHandler(
                sp.GetRequiredService<IHttpContextAccessor>(), sp.GetRequiredService<IInternalTokenService>(), "stockflow-payment"));

        return services;
    }
}
