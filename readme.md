# WebApiForHikka

[![Board Status](https://dev.azure.com/dentef767/117a8cd6-557d-468a-8275-fc93e66d767e/5fef33b3-d22b-4640-b586-983799272fa2/_apis/work/boardbadge/816f9347-9103-4e38-a5a1-31952e96c56e)](https://dev.azure.com/dentef767/117a8cd6-557d-468a-8275-fc93e66d767e/_boards/board/t/5fef33b3-d22b-4640-b586-983799272fa2/Microsoft.RequirementCategory)

A **Clean Architecture .NET 8 REST API** powering **Hikka-to**, a collaborative anime catalog and community platform. Built with **PostgreSQL + Entity Framework Core**, **Docker**, **OpenTelemetry + Prometheus** metrics, **.NET Aspire** orchestration, **TypeGen** TypeScript DTO generation, and **150+ automated test files**.

> **Related Repositories**
> - **Admin Panel (Next.js 14 + i18n):** [Hikka-to/admin-panel-hikka](https://github.com/Hikka-to/admin-panel-hikka)
> - **Shared TypeScript DTOs (Zod):** [Hikka-to/HikkaTsDtos](https://github.com/Hikka-to/HikkaTsDtos)

---

## Key Features

- **Large-Scale Domain & 59 REST Controllers:** Covers anime metadata, SEO-friendly slugs, episodes, videos, backdrops, genres, studios, characters, reviews, comments, reports, recommendations, user watchlists, search history, and user settings.
- **Clean Architecture:** Modular solution spanning `Domain`, `Application`, `EfPersistence`, `Dtos`, `Constants`, `SharedFunction`, `SharedModels`, and `WebApi`.
- **Observability & Monitoring:** Integrated **OpenTelemetry** (ASP.NET Core, EF Core, HTTP, Runtime instrumentation) exporting to **Prometheus** (`prometheus.yml`) and OTLP, plus **.NET Aspire** (`AppHost` & `ServiceDefaults`).
- **Authentication & Media:** ASP.NET Core Identity + JWT Bearer authentication, role-based access control, and **SkiaSharp** image processing.
- **Type-Safe Frontend Contracts:** **TypeGen** generates TypeScript DTOs synced with [`HikkaTsDtos`](https://github.com/Hikka-to/HikkaTsDtos) for the Next.js admin panel.
- **Containerized & Tested:** Ready-to-run `Dockerfile` and `docker-compose.yml`, backed by **157 test `.cs` files** in `WebApiForHikka.WebApiTest` (`xUnit` + `FluentAssertions`).

---

## Architecture

```mermaid
flowchart LR
    Admin["Admin Panel\n(Next.js 14 + TypeScript + Zod)"] -- "REST / JSON + JWT" --> API

    subgraph Backend["WebApiForHikka (.NET 8 + .NET Aspire)"]
        API["WebApiForHikka\n(59 Controllers + Swagger)"]
        App["Application\n(Services & Business Logic)"]
        Dom["Domain\n(Entities & Identity Models)"]
        Pers["EfPersistence\n(EF Core 8 + Npgsql)"]
        API --> App --> Dom
        API --> Pers --> Dom
    end

    Pers --> DB[("PostgreSQL")]
    API -- "OpenTelemetry" --> Prom["Prometheus\n(prometheus.yml)"]
```

---

## Solution Structure

| Project | Responsibility |
| :--- | :--- |
| `WebApiForHikka` | ASP.NET Core 8 Web API entry point, 59 controllers (with and without SEO additions), JWT auth, Swagger, and Prometheus endpoint. |
| `WebApiForHikka.Domain` | Core domain models, relations, and Identity user definitions. |
| `WebApiForHikka.Application` | Application services, repositories, and business logic. |
| `WebApiForHikka.EfPersistence` | `AppDbContext`, EF Core configurations, and PostgreSQL migrations. |
| `WebApiForHikka.Dtos` | API request/response DTOs configured with **TypeGen**. |
| `WebApiForHikka.SharedFunction` & `SharedModels` | Shared utilities (JWT, SkiaSharp image helpers) and common models. |
| `WebApiForHikka.Constants` | Shared constants and validation/controller strings. |
| `WebApiForHikka.AppHost` & `ServiceDefaults` | **.NET Aspire** orchestration and OpenTelemetry service defaults. |
| `WebApiForHikka.WebApiTest` | Automated test suite (157 test files using xUnit & FluentAssertions). |

---

## Tech Stack

- **Runtime & Framework:** .NET 8, ASP.NET Core Web API, .NET Aspire 8
- **Database:** PostgreSQL, Entity Framework Core 8 (`Npgsql`)
- **Auth & Media:** ASP.NET Core Identity, JWT Bearer, Riok.Mapperly, SkiaSharp
- **Observability & DevOps:** Docker, Docker Compose, OpenTelemetry, Prometheus, GitHub Actions, Azure DevOps
- **Testing:** xUnit, FluentAssertions

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker & Docker Compose](https://www.docker.com/) *(or a local PostgreSQL instance)*

### Run with Docker Compose

```bash
git clone --recurse-submodules https://github.com/Hikka-to/WebApiForHikka.git
cd WebApiForHikka
docker compose up --build
```

### Run Locally with .NET CLI

```bash
# Run the API directly
dotnet run --project WebApiForHikka/WebApiForHikka.WebApi.csproj

# Or run with .NET Aspire AppHost
dotnet run --project WebApiForHikka.AppHost/WebApiForHikka.AppHost.csproj
```

### Run Tests

```bash
dotnet test WebApiForHikka.WebApiTest/WebApiForHikka.Test.csproj
```

---

## Contributors

Built collaboratively using **Azure DevOps** and **GitHub** by [biguard1](https://github.com/biguard1), [Denys Ilchenko](https://github.com/Denys1209), and [kostpost](https://github.com/kostpost).
