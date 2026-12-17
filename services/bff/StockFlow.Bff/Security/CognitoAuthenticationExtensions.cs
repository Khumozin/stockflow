using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace StockFlow.Bff.Security;

public static class CognitoAuthenticationExtensions
{
    public const string AdminOnly = "AdminOnly";
    public const string StaffOrAdmin = "StaffOrAdmin";

    /// <summary>
    /// Validates Cognito access tokens against the user pool's JWKS endpoint. Access tokens carry
    /// <c>client_id</c> instead of <c>aud</c>, so the app client is checked explicitly.
    /// </summary>
    public static IServiceCollection AddCognitoAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var region = configuration["Cognito:Region"] ?? throw new InvalidOperationException("Cognito:Region is required.");
        var poolId = configuration["Cognito:UserPoolId"] ?? throw new InvalidOperationException("Cognito:UserPoolId is required.");
        var clientId = configuration["Cognito:ClientId"] ?? throw new InvalidOperationException("Cognito:ClientId is required.");
        var authority = configuration["Cognito:Authority"] ?? $"https://cognito-idp.{region}.amazonaws.com/{poolId}";

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = authority;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = authority,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = "cognito:groups",
                    NameClaimType = "sub",
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var principal = context.Principal;
                        var tokenUse = principal?.FindFirst("token_use")?.Value;
                        var tokenClient = principal?.FindFirst("client_id")?.Value;
                        if (tokenUse != "access" || tokenClient != clientId)
                        {
                            context.Fail("Token is not an access token for this application.");
                        }

                        return Task.CompletedTask;
                    },
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminOnly, p => p.RequireRole("Admin"))
            .AddPolicy(StaffOrAdmin, p => p.RequireRole("Admin", "Staff"));

        return services;
    }
}
