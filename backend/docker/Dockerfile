# syntax=docker/dockerfile:1.7
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["global.json", "."]
COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["NuGet.config", "."]
COPY [".editorconfig", "."]
COPY ["IologyDemo.sln", "."]

COPY ["src/IologyDemo.Domain/IologyDemo.Domain.csproj", "src/IologyDemo.Domain/"]
COPY ["src/IologyDemo.Application/IologyDemo.Application.csproj", "src/IologyDemo.Application/"]
COPY ["src/IologyDemo.Infrastructure/IologyDemo.Infrastructure.csproj", "src/IologyDemo.Infrastructure/"]
COPY ["src/IologyDemo.Api/IologyDemo.Api.csproj", "src/IologyDemo.Api/"]

RUN dotnet restore "src/IologyDemo.Api/IologyDemo.Api.csproj"

COPY src/. src/

RUN dotnet publish "src/IologyDemo.Api/IologyDemo.Api.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && rm -rf /var/lib/apt/lists/* \
    && (getent group app || groupadd --system app) \
    && (id -u app >/dev/null 2>&1 || useradd --system --gid app --home-dir /app --shell /usr/sbin/nologin app)

USER app

COPY --from=build --chown=app:app /app/publish ./

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_GCServer=1 \
    DOTNET_TieredPGO=1 \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl --fail --silent --show-error http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "IologyDemo.Api.dll"]
