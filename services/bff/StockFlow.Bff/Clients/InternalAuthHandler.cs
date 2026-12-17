using System.Net.Http.Headers;
using StockFlow.Bff.Security;

namespace StockFlow.Bff.Clients;

/// <summary>Attaches a freshly minted internal token for the current user to every downstream call.</summary>
public class InternalAuthHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IInternalTokenService _tokens;
    private readonly string _audience;

    public InternalAuthHandler(IHttpContextAccessor httpContextAccessor, IInternalTokenService tokens, string audience)
    {
        _httpContextAccessor = httpContextAccessor;
        _tokens = tokens;
        _audience = audience;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var user = _httpContextAccessor.HttpContext?.User
            ?? throw new InvalidOperationException("No authenticated user for downstream call.");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.CreateToken(user, _audience));
        return base.SendAsync(request, cancellationToken);
    }
}
