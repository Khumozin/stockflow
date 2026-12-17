using StockFlow.Bff.Clients;
using StockFlow.Bff.Middlewares;
using StockFlow.Bff.Security;

var builder = WebApplication.CreateBuilder(args);

// Secrets rendered by the Vault agent injector. Optional so local runs use env vars instead.
builder.Configuration.AddJsonFile("/vault/secrets/appsettings.Secrets.json", optional: true, reloadOnChange: false);

builder.Services.AddCognitoAuthentication(builder.Configuration);
builder.Services.AddDownstreamClients(builder.Configuration);
builder.Services.AddControllers();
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
