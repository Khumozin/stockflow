using StockFlow.Payment.API.Middlewares;
using StockFlow.Payment.API.Security;
using StockFlow.Payment.Application;
using StockFlow.Payment.Application.Contracts.Identity;
using StockFlow.Payment.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Secrets rendered by the Vault agent injector. Optional so local runs use env vars instead.
builder.Configuration.AddJsonFile("/vault/secrets/appsettings.Secrets.json", optional: true, reloadOnChange: false);

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddInternalAuthentication(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

app.Run();

public partial class Program
{
}
