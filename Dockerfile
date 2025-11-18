# Use the official .NET 8 runtime as the base image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# Use the official .NET 8 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["src/Brandintelle.API/Brandintelle.API.csproj", "src/Brandintelle.API/"]
COPY ["src/Brandintelle.Application/Brandintelle.Application.csproj", "src/Brandintelle.Application/"]
COPY ["src/Brandintelle.Infrastructure/Brandintelle.Infrastructure.csproj", "src/Brandintelle.Infrastructure/"]
COPY ["src/Brandintelle.Persistence/Brandintelle.Persistence.csproj", "src/Brandintelle.Persistence/"]
COPY ["src/Brandintelle.Identity/Brandintelle.Identity.csproj", "src/Brandintelle.Identity/"]
COPY ["src/Brandintelle.Shared/Brandintelle.Shared.csproj", "src/Brandintelle.Shared/"]

# Restore dependencies
RUN dotnet restore "src/Brandintelle.API/Brandintelle.API.csproj"

# Copy the rest of the source code
COPY . .

# Build the application
WORKDIR "/src/src/Brandintelle.API"
RUN dotnet build "Brandintelle.API.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "Brandintelle.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final stage
FROM base AS final
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published application
COPY --from=publish /app/publish .

# Create a non-root user
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:80/health || exit 1

ENTRYPOINT ["dotnet", "Brandintelle.API.dll"]
