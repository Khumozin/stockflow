using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace StockFlow.Inventory.API.Security;

public static class InternalAuthenticationExtensions
{
    public const string Issuer = "stockflow-bff";
    public const string Audience = "stockflow-inventory";

    /// <summary>
    /// Trusts only short-lived tokens signed by the BFF with the shared internal key.
    /// The BFF re-issues the caller's identity and roles; this service re-checks them on every request.
    /// </summary>
    public static IServiceCollection AddInternalAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var signingKey = configuration["Internal:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32)
        {
            throw new InvalidOperationException("Internal:SigningKey must be configured with at least 32 characters.");
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = "role",
                    NameClaimType = "sub",
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, p => p.RequireRole("Admin"))
            .AddPolicy(Policies.StaffOrAdmin, p => p.RequireRole("Admin", "Staff"));

        return services;
    }
}
