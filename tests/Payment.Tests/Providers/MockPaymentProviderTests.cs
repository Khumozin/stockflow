using Microsoft.Extensions.Configuration;
using Payment.Tests.Support;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Domain.Entities;
using StockFlow.Payment.Infrastructure.Providers;

namespace Payment.Tests.Providers;

public class MockPaymentProviderTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

    private static MockPaymentProvider Create(DateTimeOffset now) => new(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Payments:Mock:DelaySeconds"] = "5" }).Build(),
        new FixedTimeProvider(now));

    private static PaymentInitiation Initiation(string reference) => new(Guid.NewGuid(), 10, reference, "Acme");

    [Fact]
    public async Task GetState_BeforeDelay_IsPending()
    {
        var reference = (await Create(Start).InitiateAsync(Initiation("INV-1"), default)).Reference;

        var state = await Create(Start.AddSeconds(2)).GetStateAsync(reference, default);

        Assert.Equal(PaymentStatus.Pending, state.Status);
    }

    [Fact]
    public async Task GetState_AfterDelay_Succeeds()
    {
        var reference = (await Create(Start).InitiateAsync(Initiation("INV-1"), default)).Reference;

        var state = await Create(Start.AddSeconds(6)).GetStateAsync(reference, default);

        Assert.Equal(PaymentStatus.Succeeded, state.Status);
    }

    [Fact]
    public async Task GetState_InvoiceReferenceContainsFail_FailsWithAReasonThatSaysItIsSimulated()
    {
        var reference = (await Create(Start).InitiateAsync(Initiation("INV-fail-1"), default)).Reference;

        var state = await Create(Start.AddSeconds(6)).GetStateAsync(reference, default);

        Assert.Equal(PaymentStatus.Failed, state.Status);
        Assert.Contains("simulated", state.FailureReason);
    }

    [Fact]
    public async Task Initiate_ReturnsNoRedirectUrlBecauseNothingNeedsApproving()
    {
        var initiated = await Create(Start).InitiateAsync(Initiation("INV-1"), default);

        Assert.Null(initiated.RedirectUrl);
    }

    [Fact]
    public async Task GetState_ReferenceFromAnotherProvider_Throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(Start).GetStateAsync("stitch-123", default));
    }

    [Fact]
    public void VerifyWebhook_Always_ReturnsNullBecauseTheMockSendsNone()
    {
        Assert.Null(Create(Start).VerifyWebhook("{}", new Dictionary<string, string>()));
    }
}
