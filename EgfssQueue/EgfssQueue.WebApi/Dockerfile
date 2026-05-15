# ── Stage 1: build ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and all project files first (for layer caching)
COPY EgfssQueue.sln ./
COPY EgfssQueue.WebApi/EgfssQueue.WebApi.csproj           EgfssQueue.WebApi/
COPY EgfssQueue.Application/EgfssQueue.Application.csproj EgfssQueue.Application/
COPY EgfssQueue.Domain/EgfssQueue.Domain.csproj           EgfssQueue.Domain/
COPY EgfssQueue.Infrastructure/EgfssQueue.Infrastructure.csproj EgfssQueue.Infrastructure/

RUN dotnet restore

# Copy all source code
COPY . .

RUN dotnet publish EgfssQueue.WebApi/EgfssQueue.WebApi.csproj \
    -c Release -o /app/publish --no-restore

# ── Stage 2: runtime ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "EgfssQueue.WebApi.dll"]
