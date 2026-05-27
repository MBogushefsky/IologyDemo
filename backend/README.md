# IologyDemo — Backend

A C# / .NET 10 backend demonstrating production-quality patterns across efficiency, effectiveness, security, and code quality.

## Stack

| Concern | Choice |
|---|---|
| Runtime | .NET 10 LTS (`net10.0`) |
| Architecture | Clean Architecture (Domain / Application / Infrastructure / Api) |
| API style | ASP.NET Core Web API + MediatR (CQRS) |
| ORM | Entity Framework Core 10 (SQL Server provider) |
| Validation | FluentValidation (MediatR pipeline behavior) |
| Auth | JWT bearer (HS256) with refresh-token rotation |
| Password hashing | `Microsoft.AspNetCore.Identity.PasswordHasher<T>` (PBKDF2-HMAC-SHA512, V3) |
| Refresh token storage | SHA-256 hash at-rest only |
| Logging | Serilog (console sink, structured) with `X-Correlation-ID` propagation |
| Health checks | Split `/health/live` (host) + `/health/ready` (DB) + aggregate `/health` |
| OpenAPI | Built-in `Microsoft.AspNetCore.OpenApi` at `/openapi/v1.json` (Development) |
| Security headers | `NetEscapades.AspNetCore.SecurityHeaders` (HSTS, default CSP, server removal) |
| Rate limiting | Per-IP fixed-window limiter (global 200/min + `auth` 10/min); toggleable for tests |
| Account lockout | 5 failed logins → 15 min lockout (domain-enforced via `User.RegisterFailedLogin`) |
| Forwarded headers | `X-Forwarded-For`/`X-Forwarded-Proto` honored, known networks reset for prod proxy config |
| Response compression | Brotli + gzip, disabled over HTTPS by default (BREACH protection) |
| Domain events | `AppDbContext.SaveChangesAsync` drains aggregate events → `IDomainEventDispatcher` → MediatR `INotification` handlers |
| Errors | RFC 7807 `ProblemDetails` via `Result`/`Error` pattern |
| Static analysis | SonarAnalyzer.CSharp, Roslynator.Analyzers, SecurityCodeScan, NuGetAudit (warnings-as-errors) |
| Central package management | Yes (`Directory.Packages.props`) |
| Tests | xUnit + FluentAssertions + NSubstitute + EF InMemory + WebApplicationFactory integration |

## Layout

```
backend/
├── IologyDemo.sln
├── Directory.Build.props          # MSBuild defaults (target framework, analyzers, audit)
├── Directory.Packages.props       # Central package version pins
├── global.json                    # SDK pin (10.0.x)
├── .editorconfig                  # Strict code style + analyzer severities
├── src/
│   ├── IologyDemo.Domain/         # Entities, value objects, domain events, Result/Error
│   ├── IologyDemo.Application/    # CQRS commands/queries + handlers, validators, abstractions
│   ├── IologyDemo.Infrastructure/ # EF Core context + configurations, JWT, hashers, DateTime
│   └── IologyDemo.Api/            # Controllers, Program.cs, middleware, DI composition
├── tests/
│   ├── IologyDemo.Domain.Tests/             # 105 pure-domain unit tests (~20 ms)
│   ├── IologyDemo.Application.Tests/        # 73 handler + pipeline-behavior + paging-primitive tests + 2 documented skips
│   ├── IologyDemo.Infrastructure.Tests/     # 23 tests: password hasher, token hasher, JWT issuance, domain-event dispatcher
│   └── IologyDemo.Api.IntegrationTests/     # 32 HTTP-level (auth flow, admin role boundaries on Products + Orders, JWT validation boundaries, rate-limiter live + 429 ProblemDetails, CORS preflight, security headers, email case-folding, logout revocation, malformed JSON, prod-env OpenAPI gate, DoS guard, OpenAPI contract, smoke) + 58 unit tests for middleware/filters/services/extensions
└── docker/
    ├── Dockerfile                 # Multi-stage build, non-root runtime user
    └── podman-compose.yml         # mssql + api stack
```

## Production readiness checklist

- [x] **No committed secrets** — `appsettings.json` ships with empty placeholders so startup fails fast without user-secrets / env vars / secret manager.
- [x] **JWT signing key validated at startup** (`ValidateOnStart` + `MinLength(32)`).
- [x] **JwtBearer options resolved at runtime via DI** (so test/secret rotation paths bind correctly).
- [x] **Account lockout** after 5 failed logins for 15 minutes.
- [x] **Refresh-token rotation** on every refresh; old token revoked atomically.
- [x] **At-rest hashing** for refresh tokens (SHA-256).
- [x] **HTTPS redirect + HSTS** (configurable for non-TLS containers behind a TLS-terminating proxy).
- [x] **Optimistic concurrency** on `User`, `Product`, and `Order` via `RowVersion` — concurrent edits (parallel admin price changes, parallel login + password change, parallel order-status transitions) surface as 409 `Concurrency.Conflict` instead of silently overwriting one another.
- [x] **Deterministic Domain layer** — `RefreshToken.IsActive(nowUtc)` takes the clock explicitly; no wall-clock reads inside aggregates.
- [x] **Reverse-proxy headers** (`X-Forwarded-For`/`X-Forwarded-Proto`) honored.
- [x] **Rate limiting** (global + auth policies). Toggleable via `RateLimiting:Enabled`.
- [x] **Response compression** (brotli + gzip); disabled over HTTPS by default.
- [x] **Correlation IDs** propagated end-to-end; echoed in `X-Correlation-ID`.
- [x] **Structured logs** (Serilog) with correlation-id enrichment.
- [x] **Split health probes** for k8s-style `livenessProbe`/`readinessProbe`.
- [x] **Domain events dispatched** post-commit (no firing on rollback).
- [x] **DoS guards** — Kestrel `MaxRequestBodySize = 64 KB` and a server-agnostic `RequestBodySizeLimitMiddleware` that pre-checks `Content-Length` (defense-in-depth behind proxies / test hosts). `AddRequestTimeouts` with a 30 s default policy returning 503 protects against slow-handler thread-pool exhaustion.
- [x] **Query indexes** — `Products.Category`, `Products.CreatedAtUtc`, composite `Orders(CustomerId, CreatedAtUtc)` cover the catalog filter and per-customer order-history hot paths without filesort.
- [x] **EF Core retry-on-transient-failure** enabled for SQL Server connections.
- [x] **OpenAPI declares JWT bearer scheme** at `components.securitySchemes.bearerAuth` so Swagger UI and generated clients can authenticate automatically.
- [x] **No-store cache filter** (`[NoStoreCache]`) on every auth endpoint so tokens never land in any intermediary cache.
- [x] **Dockerfile** multi-stage, non-root user, HEALTHCHECK; backed by `.dockerignore` that excludes `bin/`, `obj/`, dev `appsettings.*.json`, secrets, `.git/`, and test artifacts.
- [x] **Migrations idempotent**; track via `__EFMigrationsHistory`.
- [x] **CI gates** — `backend-ci.yml` builds with warnings-as-errors, runs every test project (Domain, Application, Infrastructure, Integration), runs `dotnet list package --vulnerable --include-transitive` to fail on any CVE-flagged dep, runs the CodeQL `security-and-quality` query pack, and validates the Dockerfile build.
- [x] **Admin-role HTTP boundary tests** — `ProductsAdminBoundaryTests` (POST/PUT/PATCH price/PATCH stock) and `OrdersAdminBoundaryTests` (confirm/ship/deliver) assert a customer JWT returns 403 and an anonymous request returns 401. Catches any regression that drops `[Authorize(Roles=Admin)]` from an admin endpoint.
- [x] **JWT validation boundary tests** — `JwtValidationBoundaryTests` covers tampered-signature → 401, gibberish-token → 401, and missing-bearer-prefix → 401. Pins `TokenValidationParameters.ValidateIssuerSigningKey` against silent regression.
- [x] **Rate-limiter live test** — `RateLimiterIntegrationTests` re-enables the limiter via a parallel `RateLimiterEnabledFactory` and verifies the `auth` policy rejects the 11th request inside the window with 429.
- [x] **Audit log primitive** — `AuditLogger` lives in `Api/Services/`, emits `SecurityEvent=true` on every auth event so a Serilog filter can route security logs to an immutable audit ledger. Pinned by 8 direct unit tests covering success/failure log levels, anonymous + unknown-error fallbacks, and input validation.
- [x] **Email-enumeration mitigation pinned** — login handler runs `_hasher.Verify(password, DummyHash)` on the no-user path to equalise PBKDF2 latency. A behaviour-level test asserts the verify is invoked, not just the error code, so a refactor that drops the dummy verify is caught.
- [x] **Tests**: 105 Domain + 73 Application + 23 Infrastructure + 90 Integration = **291 passing** (2 documented EF-InMemory skips).

### Production deployment notes

- **AllowedHosts**: the base `appsettings.json` ships with `"*"` — operators should set explicit hostnames in `appsettings.Production.json` or `ASPNETCORE_ALLOWEDHOSTS=api.example.com;app.example.com` when not behind a hostname-filtering reverse proxy.
- **CORS**: explicit origins required (`Cors:AllowedOrigins:0=https://app.example.com`). Wildcard `"*"` is rejected at startup because the API uses credentials.
- **HTTPS**: terminate TLS at the proxy/load balancer; the container listens on plain HTTP port 8080. Set `HttpsRedirection:Enabled=false` if the API itself does not face the internet directly.
- **Forwarded headers**: `KnownIPNetworks.Clear()` is the default — add your reverse-proxy CIDR via `ForwardedHeaders:KnownProxies:0=10.0.0.1` in production so `X-Forwarded-For` is trusted only from your proxy.
- **Data Protection keys**: `Microsoft.AspNetCore.DataProtection` stores keys on disk under the home directory by default. For multi-replica deployments, mount a shared persistent volume or configure `PersistKeysToAzureBlobStorage` / `PersistKeysToFileSystem` to a network share.
- **Migrations**: prefer running `dotnet ef database update` from a pre-deploy job or sidecar rather than the API container itself so a failed migration doesn't take down the live app.
- **Secrets**: never bake into images. Use env vars, K8s secrets, AWS SecretsManager, or Azure KeyVault. The Dockerfile expects them at runtime.
- **Rate limiter**: tune the per-IP `PermitLimit` and `Window` in production based on observed traffic. Default is global 200/min + auth 10/min (very conservative).
- **Health probes**: wire `livenessProbe` → `/health/live`, `readinessProbe` → `/health/ready`. Use `startupProbe` against `/health/ready` for slow cold starts.
- **Observability**: route Serilog console output to your log aggregator. Filter on `SecurityEvent=true` to build an immutable audit ledger separate from operational logs.

## Local development

### Prerequisites

- .NET 10 SDK (`dotnet --version` → `10.0.x`)
- Podman or Docker
- (Optional) `dotnet ef` global tool: `dotnet tool install --global dotnet-ef --version 10.0.0`

### Set secrets

```sh
cd src/IologyDemo.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)"
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=IologyDemo;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;Encrypt=True"
```

### Run the database

```sh
podman compose -f docker/podman-compose.yml up -d db
```

### Apply migrations

```sh
dotnet ef database update \
  --project src/IologyDemo.Infrastructure \
  --startup-project src/IologyDemo.Api
```

### Run the API

```sh
dotnet run --project src/IologyDemo.Api
```

- OpenAPI JSON: <http://localhost:5080/openapi/v1.json>
- Health: <http://localhost:5080/health>

## Tests

```sh
# Fast (unit)
dotnet test tests/IologyDemo.Domain.Tests
dotnet test tests/IologyDemo.Application.Tests

# Full (integration; requires Podman/Docker)
dotnet test tests/IologyDemo.Api.IntegrationTests

# Whole solution
dotnet test
```

## Endpoints

| Method | Path | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | anon | Register a new user |
| POST | `/api/auth/login` | anon | Issue access + refresh tokens |
| POST | `/api/auth/refresh` | anon | Rotate refresh token |
| POST | `/api/auth/logout` | anon | Revoke refresh token |
| GET | `/api/users/me` | bearer | Current user profile |
| GET | `/api/products` | anon | List products (paged, filtered) |
| GET | `/api/products/{id}` | anon | Product detail |
| POST | `/api/products` | admin | Create product |
| PUT | `/api/products/{id}` | admin | Update product |
| PATCH | `/api/products/{id}/price` | admin | Change product price |
| PATCH | `/api/products/{id}/stock` | admin | Adjust stock |
| GET | `/api/orders` | bearer | List current user's orders |
| GET | `/api/orders/{id}` | bearer (owner or admin) | Order detail |
| POST | `/api/orders` | bearer | Place a new order |
| POST | `/api/orders/{id}/confirm` | admin | Pending → Confirmed |
| POST | `/api/orders/{id}/ship` | admin | Confirmed → Shipped |
| POST | `/api/orders/{id}/deliver` | admin | Shipped → Delivered |
| POST | `/api/orders/{id}/cancel` | bearer | Cancel order (pre-shipment) |
| GET | `/health` | anon | DB connectivity health probe |

## Quality bar

- `TreatWarningsAsErrors=true` plus opinionated analyzers (Sonar, Roslynator, SecurityCodeScan).
- `NuGetAudit` set to `high` severity, transitive suppressions documented in `Directory.Build.props`.
- Strict code style enforced via `.editorconfig` (async-suffix, `_camelCase` private fields, accessibility modifiers required).
- Domain layer is framework-agnostic; Application talks to `IApplicationDbContext` abstraction.
- All errors flow through the `Result<T>` / `Error` pattern (no exceptions for expected failures).
- ProblemDetails (RFC 7807) for HTTP error responses.
- JWT with refresh-token rotation + at-rest SHA-256 hashing of refresh tokens.
