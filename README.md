# MedSync

A multi-tenant SaaS platform for clinic appointment and patient-flow management. Each clinic is a tenant. The backend is event-driven, and the patient queue updates in real time.

Built with **ASP.NET Core 10**, **Blazor Server**, **PostgreSQL**, **Redis**, **RabbitMQ**, **Hangfire** and **SignalR**.

---

## Features

- **Multi-tenancy**: the tenant comes from a JWT claim, and EF Core global query filters keep each clinic's data isolated
- **Self-service onboarding**: `register-clinic` creates the tenant and its Admin user in one transaction
- **Auth**: JWT Bearer tokens with refresh tokens and role-based permissions
- **Appointment booking & cancellation**: built on CQRS (MediatR + FluentValidation), with slot availability cached in Redis
- **Outbox pattern**: an event is published only if its database write succeeds
- **Event pipeline**: RabbitMQ consumers for notifications and waitlist promotion
- **Background jobs** (Hangfire): appointment reminders, release of held slots, no-show detection
- **Live queue**: a SignalR hub pushes queue updates to the Blazor UI
- **Soft delete** on appointments, patients and doctors

## Architecture

```
src/
├── MedSync.Domain          # Entities, value objects, domain events, interfaces (no dependencies)
├── MedSync.Application     # CQRS commands/queries, validators, DTO mapping (MediatR)
├── MedSync.Contracts       # Shared request/response contracts
├── MedSync.Infrastructure  # EF Core, Redis, RabbitMQ, Hangfire jobs, auth services
├── MedSync.Api             # REST API, SignalR hub, middleware
└── MedSync.BlazorApp       # Blazor Server front-end
tests/
├── MedSync.UnitTests
└── MedSync.IntegrationTests   # Testcontainers (PostgreSQL)
```

**Booking flow**

```
POST /api/v1/appointments
  → BookAppointmentCommandHandler (checks slot availability via Redis)
  → Appointment + OutboxMessage saved in ONE transaction
  → OutboxProcessorJob (Hangfire, every 30s) → RabbitMQ
  → NotificationConsumer → INotificationService
  → SignalR "QueueUpdated" → Blazor queue page
```

**Cancellation flow**: soft-delete → slot becomes available → `SlotReleasedEvent` → `WaitlistConsumer` promotes the next patient on the waitlist.

## Tech Stack

| Concern | Technology |
|---|---|
| API | ASP.NET Core 10 Web API, Swagger |
| Front-end | Blazor Server |
| Database | PostgreSQL 16, EF Core (code-first migrations) |
| Cache | Redis 7 |
| Messaging | RabbitMQ 3 |
| Background jobs | Hangfire + Hangfire.PostgreSql |
| Real-time | SignalR |
| CQRS / validation | MediatR, FluentValidation |
| Auth | JWT Bearer, BCrypt |
| Logging | Serilog |
| Testing | xUnit, Moq, FluentAssertions, Testcontainers |

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### 1. Configure secrets

Secrets live in a `.env` file at the repo root. Git ignores this file. Create yours from the template:

```bash
cp .env.example .env
```

Then edit the values. The same file is used by:
- **Docker Compose**, which loads it automatically
- **MedSync.Api**, which loads it at startup. Keys like `Jwt__Secret` map to the config path `Jwt:Secret`

> `Jwt__Secret` must be at least 32 characters.

### 2. Start the infrastructure

```bash
docker compose up -d
```

| Service | Address |
|---|---|
| PostgreSQL | `localhost:5433` |
| Redis | `localhost:6379` |
| RabbitMQ | `localhost:5672`, management UI at http://localhost:15672 |

### 3. Run the API

```bash
dotnet run --project src/MedSync.Api
```

In Development, the API applies EF Core migrations automatically on startup.

- API: http://localhost:5263
- Swagger: http://localhost:5263/swagger
- Hangfire dashboard: http://localhost:5263/hangfire (Admin only)
- SignalR hub: `/hubs/queue`

### 4. Run the Blazor app

```bash
dotnet run --project src/MedSync.BlazorApp
```

The Blazor app opens at http://localhost:5032. It calls the API at the `ApiUrl` set in `src/MedSync.BlazorApp/appsettings.json`.

## API Endpoints

All routes are prefixed with `/api/v1`.

| Resource | Endpoints |
|---|---|
| Auth | `POST auth/register-clinic`, `POST auth/login`, `POST auth/refresh-token` |
| Doctors | `GET doctors`, `GET doctors/{id}`, `POST doctors`, `DELETE doctors/{id}` |
| Patients | `GET patients`, `GET patients/{id}`, `POST patients`, `DELETE patients/{id}` |
| Slots | `GET slots/available`, `POST slots`, `DELETE slots/{id}` |
| Appointments | `GET appointments`, `GET appointments/{id}`, `POST appointments`, `DELETE appointments/{id}` |

## Roadmap

- [x] **Phase 1: Foundation**: solution structure, Docker Compose, EF Core, multi-tenancy, auth
- [x] **Phase 2: Core domain**: slots, booking/cancellation, CQRS, Redis caching
- [x] **Phase 3: Event pipeline**: outbox, RabbitMQ publisher and consumers
- [x] **Phase 4: Background jobs**: reminders, slot release, no-show detection, Hangfire dashboard
- [x] **Phase 5: Real-time**: SignalR queue hub, live Blazor queue page
- [x] **Phase 6a: Reliability**: dead-letter queues, idempotent consumers (inbox table), publisher confirms + persistent messages, outbox retry of failed rows, concurrency-safe slot booking, integration tests (Testcontainers)
- [ ] **Phase 6b: Polish**: seed data, Postman collection, GitHub Actions CI
