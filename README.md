# Directory Service

Directory Service is a company directory for managing departments, locations, and positions. It provides an HTTP API and a web interface for browsing and maintaining the organization structure.

The repository also contains **FileService**, which manages media assets and transfers file contents through S3 compatible storage. DirectoryService can request files from FileService for directory entities. The video processing module contains a pipeline and FFmpeg steps under development. It is not currently referenced by the FileService web project.

## Features

### DirectoryService

- Manage a hierarchy of departments, including moving a department to another parent.
- Manage locations with addresses and time zones, and associate them with departments.
- Manage positions and their associations with departments.
- Browse lists, individual records, dictionaries, and the department tree.
- Activate and deactivate directory records.
- Cache selected queries with Redis and expose API documentation through Scalar.

### FileService

- Upload files directly or through a multipart upload flow.
- Generate upload and download URLs for objects in S3 compatible storage.
- Retrieve media asset information individually or in batches.
- Track media asset state and persist processing records in PostgreSQL.
- Expose API documentation through Swagger UI.

### Web interface

The Next.js application provides list and detail pages for departments, locations, and positions. It uses DirectoryService for directory data and FileService for media operations.

## Repository layout

```text
backend/
  DirectoryService/
    src/
      DirectoryService.Web/             HTTP API and application startup
      DirectoryService.Core/            Commands, queries, and validation
      DirectoryService.Domain/          Entities and value objects
      DirectoryService.Contracts/       Request and response models
      DirectoryService.Infrastructure.Postgresql/  EF Core persistence
    tests/                              Integration tests
  FileService/
    FileService.Web/                    HTTP API and application startup
    FileService.Core/                   Request handlers and storage interfaces
    FileService.Domain/                 Media assets and processing models
    FileService.Contracts/              Request and response models
    FileService.Infrastructure.Postgres/  EF Core persistence and migrations
    FileService.Infrastructure.S3/      S3 storage adapter
    FileService.VideoProcessing/        Video pipeline and FFmpeg integration
    tests/                              Unit and integration tests
  Shared/                               Shared libraries and web infrastructure
frontend/                               Next.js application
docker-compose.yml                      Local infrastructure and DirectoryService
```

## Technology stack

| Area | Technologies |
| --- | --- |
| Backend | .NET 9, ASP.NET Core, EF Core |
| Persistence | PostgreSQL, Redis |
| Object storage | S3 API, MinIO for local development |
| Logging | Serilog, Seq |
| Video processing | FFmpeg and ffprobe |
| Frontend | Next.js, React, TypeScript, Tailwind CSS |
| Testing | xUnit, Testcontainers, Respawn |

## Getting started

### Prerequisites

- .NET SDK 9 and the .NET 9 runtime.
- Node.js 20.9 or newer and npm.
- Docker with Docker Compose.
- Access to the GitHub Packages feed configured in each service's `nuget.config`.

NuGet reads environment variables from the `dotnet` process. A repository `.env` file is read by Docker Compose, but the `dotnet` CLI does not load it automatically. Make the variables referenced by the relevant `nuget.config` available in your terminal before restoring .NET packages.

The commands below assume the current directory is the repository root.

### Option 1 — Run DirectoryService with Docker Compose

```powershell
docker compose up --build -d
```

Compose starts DirectoryService, PostgreSQL, Redis, Seq, and MinIO. The directory API is available at `http://localhost:8080`. FileService and the frontend are started separately.

```powershell
docker compose ps
docker compose logs -f directory_service
docker compose down
```

The PostgreSQL data volume persists after `docker compose down`. The Compose build expects the `GITHUB_TOKEN` variable for the package restore step.

### Option 2 — Run the APIs from source

Start the infrastructure without the containerized API:

```powershell
docker compose up -d postgres redis seq minio
```

The Compose PostgreSQL instance creates `reservation_service_db` for DirectoryService. FileService uses `file_service_db`. If the latter does not exist, create it once:

```powershell
docker compose exec postgres createdb -U postgres file_service_db
```

Run the APIs in separate terminals:

```powershell
dotnet run --project backend/DirectoryService/src/DirectoryService.Web
```

```powershell
dotnet run --project backend/FileService/FileService.Web
```

DirectoryService applies EF Core migrations at startup. FileService applies them in Development when `Database:AutoMigrate` is enabled. Both launch profiles use Development by default.

### Start the frontend

```powershell
Set-Location frontend
npm ci
npm run dev
```

Open `http://localhost:3000`. The development defaults point to DirectoryService at `http://localhost:8090/api` and FileService at `http://localhost:8091`.

To use different API addresses, set the following values in `frontend/.env.local`:

```dotenv
NEXT_PUBLIC_API_BASE_URL=http://localhost:8090/api
NEXT_PUBLIC_FILE_SERVICE_BASE_URL=http://localhost:8091
```

## Local endpoints

| Component | Address |
| --- | --- |
| DirectoryService, source launch | `http://localhost:8090` |
| DirectoryService API reference | `http://localhost:8090/scalar` |
| DirectoryService, Compose | `http://localhost:8080` |
| FileService | `http://localhost:8091` |
| FileService Swagger UI | `http://localhost:8091/swagger` |
| Frontend | `http://localhost:3000` |
| Seq | `http://localhost:5341` |
| MinIO API / console | `http://localhost:9000` / `http://localhost:9001` |
| PostgreSQL / Redis | `localhost:5432` / `localhost:6379` |

## API overview

### DirectoryService

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/departments/roots` | List root departments |
| GET | `/api/departments/{parentId}/children` | List children of a department |
| GET | `/api/departments/{departmentId}` | Get department details |
| POST | `/api/departments/create` | Create a department |
| PATCH | `/api/departments/{departmentId}/update` | Update a department |
| PUT | `/api/departments/{departmentId}/parent` | Move a department in the hierarchy |
| PUT | `/api/departments/{departmentId}/locations` | Update location associations |
| GET / POST | `/api/locations` | List or create locations |
| GET / PATCH | `/api/locations/{locationId}` | Get or activate a location |
| PATCH | `/api/locations/{locationId}/update` | Update a location |
| GET / POST | `/api/positions` | List or create positions |
| GET / PATCH | `/api/positions/{positionId}` | Get or activate a position |
| PUT | `/api/positions/{positionId}/departments` | Update department associations |

DELETE routes for departments, locations, and positions deactivate the corresponding record. List routes support pagination where exposed by the request model. See Scalar for complete schemas and query parameters.

For example, create a root department with `POST /api/departments/create` and a JSON body:

```json
{
  "name": "Engineering",
  "identifier": "engineering",
  "parentId": null,
  "locationsIds": []
}
```

Use the returned identifier as the `parentId` when creating a child department. Existing location IDs can be passed in `locationsIds`.

### FileService

| Method | Path | Purpose |
| --- | --- | --- |
| POST | `/api/files/upload` | Upload a file using form data |
| POST | `/api/files/multipart/start` | Start a multipart upload |
| POST | `/api/files/multipart/url` | Request a URL for a part |
| POST | `/api/files/multipart/complete` | Complete the upload with part ETags |
| POST | `/api/files/multipart/abort` | Abort an upload |
| POST | `/api/files/multipart/cancel` | Cancel an upload |
| GET | `/api/files/{mediaAssetId}` | Get media asset information |
| POST | `/api/files/batch` | Get information for multiple assets |
| GET | `/api/files/{mediaAssetId}/exists` | Check whether an asset exists |
| GET | `/api/files/download/{id}` | Get a download URL for an asset |
| DELETE | `/api/files/delete/{id}` | Delete an asset |

A multipart upload starts with a request such as the following. Replace `contextId` with the ID of an existing owner.

```json
{
  "fileName": "intro.mp4",
  "assetType": "video",
  "contentType": "video/mp4",
  "size": 10485760,
  "context": "department",
  "contextId": "00000000-0000-0000-0000-000000000001"
}
```

The response contains the media asset ID, upload ID, part URLs, and chunk size. Upload each part to its URL, collect its ETag, and send the part numbers and ETags to the completion endpoint. Swagger UI describes the request and response models for each operation.

## Configuration

The web projects load `appsettings.json`, the environment-specific `appsettings.{Environment}.json`, and environment variables. Local defaults are in the Development files. Docker settings are in the Docker files.

| Setting | Used for |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | DirectoryService PostgreSQL database |
| `ConnectionStrings:Database` | FileService PostgreSQL database |
| `ConnectionStrings:Redis` | Redis connection |
| `ConnectionStrings:Seq` | Seq logging endpoint |
| `FileServiceOptions:Url` | FileService address used by DirectoryService |
| `FileStorageOptions` | S3 compatible storage settings |
| `Database:AutoMigrate` | FileService migration on startup in Development |
| `VideoProcessing` | FFmpeg and ffprobe paths, encoding options, and retry settings |

ASP.NET Core environment variables can override nested settings using double underscores, for example `FileServiceOptions__Url`. The video processing options include executable paths that must match the machine running the module.

## Database migrations

For a manual FileService update, install or use `dotnet-ef` version 9 and run the following from the repository root with the Development environment selected:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project backend/FileService/FileService.Infrastructure.Postgres --startup-project backend/FileService/FileService.Web --context DirectoryService.FileServiceDbContext
```

EF Core uses the connection string for the selected environment. DirectoryService migrations live in its PostgreSQL infrastructure project. FileService migrations live in `FileService.Infrastructure.Postgres/Migrations`.

## Tests

```powershell
dotnet test backend/FileService/tests/FileService.UnitTests
dotnet test backend/DirectoryService/tests/DirectoryService.IntegrationTests
dotnet test backend/FileService/tests/FileService.IntegrationTests
```

Unit tests cover domain behavior such as video processing steps and asset validation. Integration tests use Testcontainers to start PostgreSQL. FileService integration tests also start MinIO. Docker must be running for integration tests.

## Development notes

- DirectoryService separates HTTP endpoints, application handlers, domain models, and PostgreSQL persistence into projects under `src`.
- FileService keeps storage access behind an interface so the application can work with an S3 adapter.
- The video pipeline models ordered steps for initialization, metadata extraction, HLS generation and upload, preview generation, and cleanup. The pipeline and its web integration are still being developed.
- Frontend API defaults live in `frontend/src/shared/api` and the relevant entity API modules.
- The repository includes separate solution files for DirectoryService, FileService, and shared libraries.
