# IologyDemo

Full-stack demo showcasing production-quality patterns across efficiency, effectiveness, security, and code quality.

| Tier | Stack | Status |
|---|---|---|
| Backend | C# / .NET 10 LTS, Clean Architecture, EF Core 10, JWT, MediatR, FluentValidation, Serilog | Implemented — see [`backend/README.md`](backend/README.md) |
| Frontend | Angular | Not started (backend-first build order) |

## Quick start

```sh
cd backend
# install .NET 10 SDK first (see backend/README.md)
podman compose -f docker/podman-compose.yml up -d db
dotnet ef database update --project src/IologyDemo.Infrastructure --startup-project src/IologyDemo.Api
dotnet run --project src/IologyDemo.Api
```

## Repository layout

```
.
├── backend/           # C# / .NET 10 backend (Clean Architecture, 4 layers + tests + docker)
├── .github/workflows/ # CI: build, test, CodeQL
└── README.md          # this file
```

## Backend highlights

- **Architecture**: Clean Architecture (Domain / Application / Infrastructure / Api) — Domain is framework-free; Application talks to `IApplicationDbContext` abstraction.
- **CQRS**: MediatR commands/queries with FluentValidation + LoggingBehavior pipeline.
- **Result/Error pattern**: All expected errors flow through `Result<T>` → RFC 7807 ProblemDetails. No exceptions for control flow.
- **Auth**: JWT (HS256) + rotating refresh tokens (SHA-256 hashed at rest), `PasswordHasher<T>` PBKDF2 V3.
- **Security**: NuGetAudit (high) as errors, security headers (HSTS, default CSP, server-removed), rate limiting (per-IP, global + `auth` policy), SecurityCodeScan analyzer, RequireHttpsMetadata.
- **Observability**: Serilog console + request logging, `/health` SQL Server probe.
- **Quality gates**: `TreatWarningsAsErrors=true`, SonarAnalyzer.CSharp + Roslynator.Analyzers + SecurityCodeScan, Central Package Management, strict `.editorconfig` (async-suffix, `_camelCase` private fields, accessibility modifiers required).
- **Tests**: 98 Domain unit tests + 13 Application handler tests (xUnit + FluentAssertions + NSubstitute + EF InMemory).
- **Containerized**: Multi-stage Dockerfile (non-root user) + podman-compose with SQL Server.

See [`backend/README.md`](backend/README.md) for the full backend stack reference, endpoint table, and development workflow.
