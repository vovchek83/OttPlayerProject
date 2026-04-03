# OttPlayer Backend

A production-ready IPTV backend API built with **.NET 8** and **MongoDB**. Supports M3U/M3U8 playlist management, channel streaming, JWT authentication, and an admin panel.

## Tech Stack

- **Framework:** ASP.NET Core 8 (Minimal API + Controllers)
- **Database:** MongoDB 7.0 (MongoDB.Driver)
- **Auth:** JWT Bearer — access + refresh tokens
- **Password hashing:** BCrypt.Net-Next
- **Logging:** Serilog
- **API Docs:** Swagger / OpenAPI (`docs/openapi.yml`)
- **Tests:** xUnit + Moq + FluentAssertions
- **Containerization:** Docker + Docker Compose

## Architecture

Clean Architecture with four layers:

```
src/
├── OttPlayer.Domain/          # Entities, enums, interfaces
├── OttPlayer.Application/     # Use cases, DTOs, service interfaces
├── OttPlayer.Infrastructure/  # MongoDB, JWT, M3U parser, services
└── OttPlayer.Api/             # Controllers, middleware, DI setup
tests/
└── OttPlayer.Tests/           # Unit tests for services
```

## Getting Started

### Prerequisites

- [Docker](https://docs.docker.com/get-docker/) & Docker Compose
- (Optional for local dev) .NET 8 SDK

### Run with Docker Compose

```bash
# Copy and configure environment variables
cp .env.example .env   # edit JWT_SECRET_KEY, MONGO_ROOT_PASSWORD, etc.

# Start API + MongoDB
docker compose up -d

# (Optional) Start with Mongo Express admin UI
docker compose --profile tools up -d
```

| Service       | URL                        |
|---------------|----------------------------|
| API / Swagger | http://localhost:1085       |
| MongoDB       | localhost:27017             |
| Mongo Express | http://localhost:8081       |

### Run Locally (without Docker)

```bash
cd src/OttPlayer.Api
dotnet run
# API available at http://localhost:5000
```

> Make sure `appsettings.Development.json` has valid `MongoDB__ConnectionString` and `JWT__SecretKey` values.

## Environment Variables

| Variable | Default | Description |
|---|---|---|
| `JWT_SECRET_KEY` | *(required)* | At least 32-character secret for signing JWTs |
| `MONGO_ROOT_USER` | `admin` | MongoDB root username |
| `MONGO_ROOT_PASSWORD` | `changeme` | MongoDB root password |
| `ME_BASICAUTH_USER` | `admin` | Mongo Express basic auth user |
| `ME_BASICAUTH_PASS` | `mongoexpress` | Mongo Express basic auth password |

## API Overview

Base URL: `http://localhost:1085`  
All responses follow: `{ success, data, message, errors }`

### Auth — `/api/v1/auth`

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/register` | No | Register a new user |
| POST | `/login` | No | Login, receive token pair |
| POST | `/refresh` | No | Refresh access token |
| POST | `/logout` | Yes | Invalidate refresh token |
| GET  | `/me` | Yes | Get current user profile |

### Playlists — `/api/v1/playlists`

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/upload` | Upload M3U/M3U8 file (`multipart/form-data`) |
| POST | `/url` | Add playlist from remote URL |
| GET  | `/` | List all user playlists |
| GET  | `/{id}` | Get playlist by ID |
| POST | `/{id}/refresh` | Re-fetch URL-based playlist |
| DELETE | `/{id}` | Delete playlist |

### Channels — `/api/v1`

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/playlists/{id}/channels` | Paged channels (`page`, `pageSize`, `group`, `search`) |
| GET | `/playlists/{id}/groups` | Channel groups with counts |
| GET | `/channels/{id}/stream` | Get stream URL for a channel |

### Admin — `/api/v1/admin` *(Admin role required)*

User management, playlist management, and audit logs. Full spec in `docs/openapi.yml`.

## Running Tests

```bash
dotnet test tests/OttPlayer.Tests
```

## Full API Spec

See [`docs/openapi.yml`](docs/openapi.yml) or browse Swagger UI at http://localhost:1085 when running.
