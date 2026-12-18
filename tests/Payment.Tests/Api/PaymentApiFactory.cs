using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Payment.Tests.Support;
using StockFlow.Payment.Application.Contracts.Infrastructure;

namespace Payment.Tests.Api;

public class PaymentApiFactory : WebApplicationFactory<Program>
{
    public IPaymentRepository Payments { get; } = Substitute.For<IPaymentRepository>();

    public IPaymentProvider Provider { get; } = Substitute.For<IPaymentProvider>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Internal:SigningKey", TestTokens.SigningKey);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IPaymentRepository>();
            services.AddSingleton(Payments);
            services.RemoveAll<IPaymentProvider>();
            services.AddSingleton(Provider);
        });
    }

    public HttpClient CreateClientFor(params string[] roles)
    {
        var client = CreateClient();
        if (roles.Length > 0)
        {
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TestTokens.Create(roles));
        }

        return client;
    }
}
