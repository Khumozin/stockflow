using System.Net;

namespace StockFlow.Bff.Clients;

/// <summary>A non-success response from a downstream service, kept intact so the BFF can pass it through.</summary>
public class DownstreamException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string Body { get; }

    public DownstreamException(HttpStatusCode statusCode, string body)
        : base($"Downstream service returned {(int)statusCode}.")
    {
        StatusCode = statusCode;
        Body = body;
    }
}
