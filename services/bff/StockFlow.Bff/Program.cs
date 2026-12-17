using StockFlow.Bff.Clients;
using Microsoft.AspNetCore.Mvc;
using StockFlow.Bff.Middlewares;
using StockFlow.Bff.Security;

var builder = WebApplication.CreateBuilder(args);

// Secrets rendered by the Vault agent injector. Optional so local runs use env vars instead.
builder.Configuration.AddJsonFile("/vault/secrets/appsettings.Secrets.json", optional: true, reloadOnChange: false);

builder.Services.AddCognitoAuthentication(builder.Configuration);
builder.Services.AddDownstreamClients(builder.Configuration);
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
        // Keep one error envelope for the frontend instead of ProblemDetails.
        options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(new ErrorDetails
        {
            ErrorType = "ValidationException",
            ErrorMessage = "Validation failed.",
            Errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .ToList(),
        }));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

app.Run();

public partial class Program
{
}
