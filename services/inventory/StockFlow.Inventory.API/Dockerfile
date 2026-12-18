# Build with the repository root as context: docker build -f services/inventory/StockFlow.Inventory.API/Dockerfile .
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY . .
RUN dotnet publish services/inventory/StockFlow.Inventory.API/StockFlow.Inventory.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# Chiseled Ubuntu: no shell, no busybox, no package manager. Far fewer OS packages to be vulnerable (Trivy gate in CI).
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0
COPY --from=build /app/publish .
# The image ships a non-root "app" user; APP_UID is its id.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "StockFlow.Inventory.API.dll"]
