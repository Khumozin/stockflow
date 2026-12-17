# Build with the repository root as context: docker build -f services/inventory/StockFlow.Inventory.API/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY . .
RUN dotnet publish services/inventory/StockFlow.Inventory.API/StockFlow.Inventory.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0
COPY --from=build /app/publish .
# Alpine ships a non-root "app" user in the official aspnet image.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "StockFlow.Inventory.API.dll"]
