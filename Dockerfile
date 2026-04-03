# ─── Build stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution + project files first (layer cache for NuGet restore)
COPY OttPlayerBackend.sln ./
COPY src/OttPlayer.Domain/OttPlayer.Domain.csproj           src/OttPlayer.Domain/
COPY src/OttPlayer.Application/OttPlayer.Application.csproj src/OttPlayer.Application/
COPY src/OttPlayer.Infrastructure/OttPlayer.Infrastructure.csproj src/OttPlayer.Infrastructure/
COPY src/OttPlayer.Api/OttPlayer.Api.csproj                 src/OttPlayer.Api/

RUN dotnet restore src/OttPlayer.Api/OttPlayer.Api.csproj

# Copy remaining source
COPY src/ src/

# Publish
RUN dotnet publish src/OttPlayer.Api/OttPlayer.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:GenerateDocumentationFile=true

# ─── Runtime stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Create non-root user
RUN adduser --disabled-password --gecos "" appuser && \
    mkdir -p /app/logs && chown -R appuser:appuser /app

USER appuser

COPY --from=build /app/publish .

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=15s --retries=3 \
  CMD wget -qO- http://localhost:1085/health || exit 1

EXPOSE 1085
EXPOSE 8443

ENV ASPNETCORE_URLS="http://+:1085"
ENV ASPNETCORE_ENVIRONMENT="Production"

ENTRYPOINT ["dotnet", "OttPlayer.Api.dll"]
