using MediatR;

namespace StockFlow.Payment.Application.Features.Commands.Requests;

public class ProcessPaymentWebhookCommand : IRequest<bool>
{
    public string RawBody { get; set; } = string.Empty;
    public IReadOnlyDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>();
}
