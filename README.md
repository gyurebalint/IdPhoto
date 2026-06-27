# Hungarian ID Photo Generator

Mobile-first Hungarian ID photo generator built with .NET 10, Blazor Web App, ASP.NET Core API, EF Core, PostgreSQL, and SkiaSharp.

This is currently a developer MVP for the first local product slice. The goal is to prove the core flow works before spending serious time on UI polish, payment, automation, or production hosting.

## Current Status

Milestone 1 is complete locally:

- Upload a photo from the browser.
- Manually position a locked 35:45 crop frame.
- Generate a preview image.
- Generate and download a digital JPG output.
- Generate and download a 10x15 cm print sheet with 4 copies.
- Store job/file metadata in PostgreSQL.
- Store image files on local disk behind a storage abstraction.
- Return to a saved local job with `/jobs/{publicId}`.

Milestone 1 intentionally does not include payment, AI, background removal, automatic face detection, email, admin screens, S3/R2, background workers, Aspire, or quality scoring.

## Solution Shape

- `src/IdPhoto.Web` - Blazor Web App UI.
- `src/IdPhoto.Api` - ASP.NET Core API, EF Core, local storage, upload/download endpoints.
- `src/IdPhoto.Contracts` - shared DTOs between Web and API.
- `src/IdPhoto.Processing` - SkiaSharp image processing, crop/export generation.
- `src/IdPhoto.Tests` - unit tests for processing, storage, and slice behavior.

## Run Locally

Requirements:

- .NET 10 SDK
- Docker Desktop

From the repository root:

```powershell
.\scripts\start-dev.ps1
```

Local URLs:

- Web app: http://localhost:5121
- API: http://localhost:5216
- OpenAPI JSON: http://localhost:5216/openapi/v1.json

To stop the API/Web processes:

```powershell
.\scripts\stop-dev.ps1
```

PostgreSQL data is stored in the Docker volume `idphoto_postgres_data`, so it survives normal container restarts. See `DEVELOPMENT.md` for database inspection queries and more detailed setup notes.

## What Is Ahead

- Milestone 2: quality-assisted manual ID-photo tool with official-feeling crop guides, warnings, and a clearer result page.
- Milestone 3: paid MVP, after the app provides real value beyond manual cropping.
- Later: more document presets, stronger quality checks, admin/support tooling, production storage, and production hardening.

See `ROADMAP.md` and `ARCHITECTURE.md` for the fuller plan.
