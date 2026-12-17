using StockFlow.Inventory.Application.Contracts.Identity;

namespace StockFlow.Inventory.API.Security;

public class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string UserId =>
        _httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value
        ?? throw new InvalidOperationException("No authenticated user on the current request.");

    public string UserName =>
        _httpContextAccessor.HttpContext?.User.FindFirst("name")?.Value is { Length: > 0 } name ? name : UserId;

    public bool IsAdmin => _httpContextAccessor.HttpContext?.User.IsInRole("Admin") ?? false;
}
