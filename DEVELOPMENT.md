# Development

## Easiest Way To Run Everything

From the repository root:

```powershell
.\scripts\start-dev.ps1
```

That script starts PostgreSQL with Docker Compose, applies EF Core migrations, starts the API, starts the Blazor Web app, and opens the app in your browser.
In Development, the API applies EF Core migrations automatically on startup.
The script also waits for the API before starting the Web app, which prevents the upload screen from calling a closed API port.

Local URLs:

- Web app: http://localhost:5121
- API: http://localhost:5216
- OpenAPI JSON: http://localhost:5216/openapi/v1.json

After an upload, the Web app redirects to a job URL:

```text
http://localhost:5121/jobs/{publicId}
```

You can refresh or revisit that URL to return to the locally persisted job.

## Visual Studio

You do not need two Visual Studio windows.

Use one Visual Studio window and either:

- Run `.\scripts\start-dev.ps1` from the terminal, then edit/debug normally.
- Or configure multiple startup projects:
  - Right-click the solution.
  - Choose **Configure Startup Projects**.
  - Select **Multiple startup projects**.
  - Set `IdPhoto.Api` to **Start**.
  - Set `IdPhoto.Web` to **Start**.
  - Keep `IdPhoto.Processing` and `IdPhoto.Tests` as **None**.

PostgreSQL still needs to be running. Start it with:

```powershell
docker compose up -d postgres
```

If you start only `IdPhoto.Web`, uploads will fail with `connection actively refused` because the API is not running. Start both `IdPhoto.Api` and `IdPhoto.Web`, or use the script.

On a fresh database, the API may log a failed query against `__EFMigrationsHistory` immediately before applying the first migration. If the next lines say `Applying migration 'InitialCreate'` and `Application started`, this is expected and the database is ready. It should not repeat on later starts once the migration history table exists.

To stop the app processes started by the script:

```powershell
.\scripts\stop-dev.ps1
```

This also stops `IdPhoto.Api.exe` and `IdPhoto.Web.exe` processes started from Visual Studio or a terminal, which fixes build warnings like `The process cannot access the file ... because it is being used by another process`.

## PostgreSQL Data

The local database runs in Docker, but its data is stored in the named volume `idphoto_postgres_data`.

This means data survives:

- `docker compose stop`
- `docker compose restart`
- normal machine restarts
- recreating the Postgres container

Data is deleted only when the volume is removed, for example:

```powershell
docker compose down -v
```

Use `docker compose down` without `-v` if you want to stop containers but keep data.

Connection settings for a PostgreSQL client such as DBeaver, DataGrip, or pgAdmin:

- Host: `localhost`
- Port: `5432`
- Database: `idphoto_dev`
- Username: `idphoto`
- Password: `idphoto`
- Schema: `public`

Useful inspection queries:

```sql
SELECT *
FROM "PhotoJobs"
ORDER BY "CreatedAtUtc" DESC, "Id" DESC;

SELECT *
FROM "PhotoFiles"
ORDER BY "CreatedAtUtc" DESC, "Id" DESC;

SELECT pf."Id",
       pf."PhotoJobId",
       pf."Kind",
       pf."FileName",
       pf."StoragePath",
       pf."ByteSize",
       pf."PixelWidth",
       pf."PixelHeight",
       pf."CreatedAtUtc",
       pj."PublicId"
FROM "PhotoFiles" pf
JOIN "PhotoJobs" pj ON pj."Id" = pf."PhotoJobId"
ORDER BY pf."CreatedAtUtc" DESC, pf."Id" DESC;
```

You can also query through Docker:

```powershell
docker compose exec -T postgres psql -U idphoto -d idphoto_dev -c 'SELECT COUNT(*) FROM "PhotoJobs"; SELECT COUNT(*) FROM "PhotoFiles";'
```

## Local File Storage

In local development, files are stored under:

```text
src/IdPhoto.Api/App_Data/photo-jobs/yyyy/MM/{publicId}/
```

Expected folders:

```text
original/original.{ext}
preview/preview.jpg
digital/digital.jpg
print-sheet/print-sheet.jpg
```

Only relative paths are stored in PostgreSQL. The API resolves those paths through `IPhotoStorage` before serving files.

Generated outputs are replaceable artifacts. Regenerating preview, digital, or print-sheet output overwrites the stable file path and updates the linked `PhotoFile` row instead of creating a new linked output row.

## Milestone 1 Manual Test Script

1. Start everything:

   ```powershell
   .\scripts\start-dev.ps1
   ```

2. Open http://localhost:5121.
3. Upload a JPEG, PNG, or WebP photo.
4. Confirm the browser URL changes to `/jobs/{publicId}`.
5. Move and resize the 35:45 crop rectangle.
6. Click `Generate preview`.
7. Confirm the preview visually matches the crop rectangle.
8. Click `Download digital JPG`.
9. Confirm `hungarian-id-digital.jpg` downloads.
10. Click `Download 10x15 print sheet`.
11. Confirm `hungarian-id-print-sheet-10x15.jpg` downloads.
12. Refresh the `/jobs/{publicId}` page.
13. Confirm the original image, crop, preview, and download actions still work.
14. Inspect `"PhotoJobs"` and `"PhotoFiles"` in PostgreSQL.
15. Inspect the corresponding files under `src/IdPhoto.Api/App_Data/photo-jobs/...`.

Current Milestone 1 exclusions remain intentional: payment, background removal, automatic face detection, AI enhancement, email, admin screens, S3/R2, background workers, Aspire, and quality scoring.

## Manual Commands

Start PostgreSQL:

```powershell
docker compose up -d postgres
```

Apply migrations:

```powershell
dotnet ef database update --project src\IdPhoto.Api\IdPhoto.Api.csproj --startup-project src\IdPhoto.Api\IdPhoto.Api.csproj
```

This is optional for normal local startup because the API applies migrations automatically in Development.

If `dotnet ef` is not installed globally, use the local tool:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project src\IdPhoto.Api\IdPhoto.Api.csproj --startup-project src\IdPhoto.Api\IdPhoto.Api.csproj
```

Start the API:

```powershell
dotnet run --project src\IdPhoto.Api\IdPhoto.Api.csproj --launch-profile http
```

Start the Web app:

```powershell
dotnet run --project src\IdPhoto.Web\IdPhoto.Web.csproj --launch-profile http
```

## Deployment Direction

Early deployment can use an app container plus a PostgreSQL container with a persistent volume, but before charging money the preferred path is managed PostgreSQL with automated backups. The app should keep using EF Core migrations, and image files should later move from local disk to S3-compatible object storage.
