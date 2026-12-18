using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Payment.Tests.Support;
using StockFlow.Payment.Application.Contracts.Identity;
using StockFlow.Payment.Application.Contracts.Infrastructure;
using StockFlow.Payment.Application.DTOs;
using StockFlow.Payment.Application.Exceptions;
using StockFlow.Payment.Application.Features.Commands.Handlers;
using StockFlow.Payment.Application.Features.Commands.Requests;
using StockFlow.Payment.Domain.Entities;

namespace Payment.Tests.Payments;

public class PaymentHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

    private readonly IPaymentRepository _repository = Substitute.For<IPaymentRepository>();
    private readonly IPaymentProvider _provider = Substitute.For<IPaymentProvider>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly TimeProvider _time = new FixedTimeProvider(Now);

    public PaymentHandlerTests()
    {
        _provider.Name.Returns("Mock");
        _user.UserId.Returns("user-1");
        _user.UserName.Returns("Thandi");
    }

    private InitiatePaymentCommandHandler Initiate() =>
        new(_repository, _provider, _user, _time, NullLogger<InitiatePaymentCommandHandler>.Instance);

    private RefreshPaymentStatusCommandHandler Refresh() =>
        new(_repository, _provider, _time, NullLogger<RefreshPaymentStatusCommandHandler>.Instance);

    private ProcessPaymentWebhookCommandHandler Webhook() =>
        new(_repository, _provider, _time, NullLogger<ProcessPaymentWebhookCommandHandler>.Instance);

    private static InitiatePaymentCommand ValidInitiate() => new()
    {
        InitiatePaymentDto = new InitiatePaymentDTO
        {
            SupplierId = Guid.NewGuid(),
            SupplierName = " Acme ",
            InvoiceReference = "INV-001",
            Amount = 1250.50m,
        },
    };

    private static SupplierPayment Pending(string? reference = "ref-1") => new()
    {
        Id = Guid.NewGuid(),
        Status = PaymentStatus.Pending,
        ProviderReference = reference,
        Provider = "Mock",
        Amount = 10,
    };

    private void StoreAs(SupplierPayment payment)
    {
        _repository.GetByIdAsync(payment.Id, Arg.Any<CancellationToken>()).Returns(payment);
        _repository.GetByProviderReferenceAsync(payment.ProviderReference!, Arg.Any<CancellationToken>()).Returns(payment);
    }

    [Fact]
    public async Task InitiatePayment_ValidRequest_StoresPendingPaymentThenAttachesProviderDetails()
    {
        _provider.InitiateAsync(Arg.Any<PaymentInitiation>(), Arg.Any<CancellationToken>())
            .Returns(new InitiatedPayment("ref-9", "https://bank.example/approve"));

        var result = await Initiate().Handle(ValidInitiate(), default);

        Assert.Equal("PENDING", result.Status);
        Assert.Equal("https://bank.example/approve", result.RedirectUrl);
        Assert.Equal("Acme", result.SupplierName);
        Received.InOrder(() =>
        {
            _repository.AddAsync(Arg.Is<SupplierPayment>(p => p.Status == PaymentStatus.Pending && p.CreatedBy == "user-1" && p.Amount == 1250.50m && p.Provider == "Mock"), Arg.Any<CancellationToken>());
            _provider.InitiateAsync(Arg.Any<PaymentInitiation>(), Arg.Any<CancellationToken>());
            _repository.SetProviderDetailsAsync(result.Id, "ref-9", "https://bank.example/approve", Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task InitiatePayment_ProviderUnreachable_KeepsAttemptAsFailedInsteadOfPending()
    {
        _provider.InitiateAsync(Arg.Any<PaymentInitiation>(), Arg.Any<CancellationToken>())
            .Returns<InitiatedPayment>(_ => throw new HttpRequestException("down"));

        var result = await Initiate().Handle(ValidInitiate(), default);

        Assert.Equal("FAILED", result.Status);
        Assert.NotNull(result.FailureReason);
        await _repository.Received(1).TryCompleteAsync(result.Id, PaymentStatus.Failed, Arg.Any<string?>(), Now.UtcDateTime, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0, "INV-1")]
    [InlineData(-5, "INV-1")]
    [InlineData(10.123, "INV-1")]
    [InlineData(10, "")]
    [InlineData(10, "THIS-REFERENCE-IS-TOO-LONG")]
    [InlineData(10, "bad ref!")]
    public async Task InitiatePayment_InvalidInput_ThrowsValidationAndNeverCallsProvider(double amount, string reference)
    {
        var command = ValidInitiate();
        command.InitiatePaymentDto.Amount = (decimal)amount;
        command.InitiatePaymentDto.InvoiceReference = reference;

        await Assert.ThrowsAsync<ValidationException>(() => Initiate().Handle(command, default));

        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _provider.DidNotReceiveWithAnyArgs().InitiateAsync(default!, default);
    }

    [Fact]
    public async Task RefreshStatus_ProviderSaysSucceeded_SettlesPayment()
    {
        var payment = Pending();
        StoreAs(payment);
        _provider.GetStateAsync("ref-1", Arg.Any<CancellationToken>()).Returns(new ProviderPaymentState(PaymentStatus.Succeeded, null));
        _repository.TryCompleteAsync(payment.Id, PaymentStatus.Succeeded, null, Now.UtcDateTime, Arg.Any<CancellationToken>()).Returns(true);

        await Refresh().Handle(new RefreshPaymentStatusCommand { PaymentId = payment.Id }, default);

        await _repository.Received(1).TryCompleteAsync(payment.Id, PaymentStatus.Succeeded, null, Now.UtcDateTime, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshStatus_ProviderStillPending_DoesNotSettle()
    {
        var payment = Pending();
        StoreAs(payment);
        _provider.GetStateAsync("ref-1", Arg.Any<CancellationToken>()).Returns(new ProviderPaymentState(PaymentStatus.Pending, null));

        var result = await Refresh().Handle(new RefreshPaymentStatusCommand { PaymentId = payment.Id }, default);

        Assert.Equal("PENDING", result.Status);
        await _repository.DidNotReceiveWithAnyArgs().TryCompleteAsync(default, default, default, default, default);
    }

    [Fact]
    public async Task RefreshStatus_AlreadySettled_DoesNotAskProviderAgain()
    {
        var payment = Pending();
        payment.Status = PaymentStatus.Succeeded;
        StoreAs(payment);

        var result = await Refresh().Handle(new RefreshPaymentStatusCommand { PaymentId = payment.Id }, default);

        Assert.Equal("SUCCEEDED", result.Status);
        await _provider.DidNotReceiveWithAnyArgs().GetStateAsync(default!, default);
    }

    [Fact]
    public async Task RefreshStatus_ProviderUnreachable_LeavesPaymentPending()
    {
        var payment = Pending();
        StoreAs(payment);
        _provider.GetStateAsync("ref-1", Arg.Any<CancellationToken>()).Returns<ProviderPaymentState>(_ => throw new HttpRequestException("down"));

        var result = await Refresh().Handle(new RefreshPaymentStatusCommand { PaymentId = payment.Id }, default);

        Assert.Equal("PENDING", result.Status);
    }

    [Fact]
    public async Task RefreshStatus_UnknownPayment_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Refresh().Handle(new RefreshPaymentStatusCommand { PaymentId = Guid.NewGuid() }, default));
    }

    [Fact]
    public async Task Webhook_InvalidSignature_IsRejectedAndChangesNothing()
    {
        _provider.VerifyWebhook(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>()).Returns((VerifiedWebhook?)null);

        var accepted = await Webhook().Handle(new ProcessPaymentWebhookCommand { RawBody = "{}" }, default);

        Assert.False(accepted);
        await _repository.DidNotReceiveWithAnyArgs().GetByProviderReferenceAsync(default!, default);
        await _repository.DidNotReceiveWithAnyArgs().TryCompleteAsync(default, default, default, default, default);
    }

    [Fact]
    public async Task Webhook_Valid_SettlesFromProviderStateNotFromBody()
    {
        var payment = Pending();
        StoreAs(payment);
        _provider.VerifyWebhook("{\"status\":\"SUCCEEDED\"}", Arg.Any<IReadOnlyDictionary<string, string>>()).Returns(new VerifiedWebhook("evt-1", "ref-1"));
        // The body claims success, but the provider itself says the payment failed.
        _provider.GetStateAsync("ref-1", Arg.Any<CancellationToken>()).Returns(new ProviderPaymentState(PaymentStatus.Failed, "Insufficient funds"));
        _repository.TryCompleteAsync(payment.Id, PaymentStatus.Failed, "Insufficient funds", Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);

        var accepted = await Webhook().Handle(new ProcessPaymentWebhookCommand { RawBody = "{\"status\":\"SUCCEEDED\"}" }, default);

        Assert.True(accepted);
        await _repository.Received(1).TryCompleteAsync(payment.Id, PaymentStatus.Failed, "Insufficient funds", Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        await _repository.DidNotReceive().TryCompleteAsync(payment.Id, PaymentStatus.Succeeded, Arg.Any<string?>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Webhook_DeliveredTwice_SecondDeliveryIsAcknowledgedWithoutChange()
    {
        var payment = Pending();
        StoreAs(payment);
        _provider.VerifyWebhook(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>()).Returns(new VerifiedWebhook("evt-1", "ref-1"));
        _provider.GetStateAsync("ref-1", Arg.Any<CancellationToken>()).Returns(new ProviderPaymentState(PaymentStatus.Succeeded, null));
        // First delivery wins; by the second the payment is already settled.
        _repository.TryCompleteAsync(payment.Id, PaymentStatus.Succeeded, null, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true, false);

        var first = await Webhook().Handle(new ProcessPaymentWebhookCommand(), default);
        payment.Status = PaymentStatus.Succeeded;
        var second = await Webhook().Handle(new ProcessPaymentWebhookCommand(), default);

        Assert.True(first);
        Assert.True(second);
        await _provider.Received(1).GetStateAsync("ref-1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Webhook_UnknownReference_IsAcknowledgedSoTheProviderStopsRetrying()
    {
        _provider.VerifyWebhook(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>()).Returns(new VerifiedWebhook("evt-1", "nope"));

        var accepted = await Webhook().Handle(new ProcessPaymentWebhookCommand(), default);

        Assert.True(accepted);
        await _provider.DidNotReceiveWithAnyArgs().GetStateAsync(default!, default);
    }
}
