using StockFlow.Inventory.API.Middlewares;
using StockFlow.Inventory.API.Security;
using StockFlow.Inventory.Application;
using StockFlow.Inventory.Application.Contracts.Identity;
using StockFlow.Inventory.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Secrets rendered by the Vault agent injector. Optional so local runs use env vars instead.
builder.Configuration.AddJsonFile("/vault/secrets/appsettings.Secrets.json", optional: true, reloadOnChange: false);

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddInternalAuthentication(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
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
