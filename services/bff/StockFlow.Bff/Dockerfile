# Build with the repository root as context: docker build -f services/bff/StockFlow.Bff/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY . .
RUN dotnet publish services/bff/StockFlow.Bff/StockFlow.Bff.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0
COPY --from=build /app/publish .
# Alpine ships a non-root "app" user in the official aspnet image.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "StockFlow.Bff.dll"]
