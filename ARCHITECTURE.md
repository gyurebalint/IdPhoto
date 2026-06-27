# Hungarian ID Photo Generator Architecture

## Product Goal

IdPhoto is a mobile-first Hungarian ID photo generator. The first milestone must produce useful downloadable outputs, not just prove persistence.

Milestone 1 flow:

1. User uploads a mobile photo.
2. User manually positions/resizes a fixed-ratio 35:45 crop.
3. App generates a preview.
4. App generates a digital 35:45 JPG output.
5. App generates a 10x15 cm print sheet with 4 copies.
6. User downloads both outputs.
7. User can return to the local job.

## Solution Structure

Keep Web, API, and processing as separate projects.

- `IdPhoto.Web`
  - Blazor Web App.
  - Mobile-first upload, crop, preview, and download UI.
  - Calls `IdPhoto.Api` over HTTP.
  - Uses shared DTOs from `IdPhoto.Contracts`.

- `IdPhoto.Api`
  - ASP.NET Core API endpoints/controllers.
  - EF Core persistence.
  - Local file storage through `IPhotoStorage`.
  - Job orchestration.
  - References `IdPhoto.Processing`.
  - References `IdPhoto.Contracts`.

- `IdPhoto.Contracts`
  - Shared project.
  - Contains API request/response DTOs and shared contract enums.
  - No EF entities.
  - No image processing logic.
  - No database or filesystem dependencies.

- `IdPhoto.Processing`
  - SkiaSharp image processing.
  - Image metadata inspection.
  - Crop validation.
  - Preview generation.
  - Digital JPG generation.
  - 10x15 cm print sheet generation.
  - No EF Core, ASP.NET, or storage dependencies.

- `IdPhoto.Tests`
  - Current test project.
  - Lives under `src`.
  - Can keep its current name for now.

- `IdPhoto.Processing.Tests`
  - Planned processing-specific test project.
  - Should cover crop validation, output dimensions, and print sheet layout.

## Technology Decisions

- Runtime: .NET 10.
- Frontend: Blazor Web App.
- API: ASP.NET Core controllers/endpoints.
- Architecture: monolith with separate Web/API/Processing projects.
- Image processing: SkiaSharp.
- Storage: local filesystem behind `IPhotoStorage`.
- Database: PostgreSQL in Docker Compose is acceptable for local development.
- SQLite is acceptable later if PostgreSQL setup slows product progress.
- No Aspire or distributed services in Milestone 1.

## Data Model

`PhotoJob` tracks the workflow:

- public job identifier
- status
- target document type
- 35:45 output ratio
- crop rectangle in original image pixels
- original file reference
- preview file reference
- digital output file reference
- print sheet file reference
- created/updated timestamps
- failure reason

`PhotoFile` tracks stored files:

- job id
- kind: `Original`, `Preview`, `DigitalOutput`, `PrintSheet`
- relative storage path
- content type
- filename
- byte size
- pixel dimensions
- SHA-256 hash
- created timestamp

## Storage Layout

Files are stored under a configured local root:

```text
App_Data/
  photo-jobs/
    yyyy/
      MM/
        {publicId}/
          original/
          preview/
          digital/
          print-sheet/
```

Only relative paths are stored in the database. The API resolves those paths through `IPhotoStorage` and prevents path traversal.

Local filesystem storage is enough for Milestone 1. Do not add S3/R2 until a later operations milestone.

## Database

Use EF Core for `PhotoJob` and `PhotoFile` persistence.

PostgreSQL runs locally through Docker Compose. The Docker volume keeps data across normal container restarts. Database setup should not dominate Milestone 1 work; product output generation is the milestone driver.

## API Surface

Current/near-term endpoints:

- `POST /api/photo-jobs`
- `GET /api/photo-jobs/{publicId}`
- `PUT /api/photo-jobs/{publicId}/crop`
- `POST /api/photo-jobs/{publicId}/preview`
- `POST /api/photo-jobs/{publicId}/digital-output`
- `POST /api/photo-jobs/{publicId}/print-sheet`
- `GET /api/photo-jobs/{publicId}/files/original`
- `GET /api/photo-jobs/{publicId}/files/preview`
- `GET /api/photo-jobs/{publicId}/files/digital`
- `GET /api/photo-jobs/{publicId}/files/print-sheet`

Endpoints are anonymous in Milestone 1.

## Processing Pipeline

1. User uploads an image in `IdPhoto.Web`.
2. `IdPhoto.Api` validates file size, content type, and decodability.
3. API stores the original file on local disk.
4. API creates/updates `PhotoJob` and `PhotoFile` records.
5. User manually selects a 35:45 crop.
6. API stores the crop rectangle in original image pixels.
7. Processing generates a preview.
8. Processing generates a digital 35:45 JPG.
9. Processing generates a 10x15 cm print sheet with 4 copies.
10. API stores generated files and exposes download endpoints.
11. Web shows generated output availability and download actions.

## Output Rules

Digital output:

- JPG.
- 35:45 aspect ratio.
- Generated from the selected crop.
- Exact pixel dimensions should live in `IdPhoto.Processing` settings.

Print sheet output:

- JPG for Milestone 1.
- Physical target: 10x15 cm.
- Contains 4 copies of the generated ID photo.
- Layout must be deterministic and covered by tests.

## Milestone 1 Boundaries

Milestone 1 excludes:

- payment
- AI
- background removal
- automatic face detection
- email
- admin screens
- S3/R2/object storage
- background workers
- Aspire
- distributed architecture
- quality scoring

Those belong to later milestones after the local product slice is complete.

## Next Task

Issue 4 is next: clarify the `PhotoJob` output model.

That means adding file kinds and job references for digital output and print sheet files, updating the job response, adding an EF migration, and keeping the existing upload/crop/preview flow working.
