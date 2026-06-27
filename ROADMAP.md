# Hungarian ID Photo Generator Roadmap

## Milestone 1: Local Product Slice

Goal: a mobile user can upload a photo, manually select a 35:45 crop, generate a preview, generate a digital JPG, generate a 10x15 cm print sheet with 4 copies, download both outputs, and return to that job locally.

Done means the app works locally end to end:

```text
upload -> manual crop -> preview -> digital download -> 10x15 print-sheet download -> return to job
```

Milestone 1 explicitly excludes payment, background removal, automatic face detection, AI, email, admin screens, S3/R2, background workers, distributed architecture, Aspire, and quality scoring.

## Milestone 1 Backlog

### [x] ~~Issue 1: Rewrite roadmap and architecture docs for product-first Milestone 1~~

Status: Done

Goal: make docs reflect the real first milestone: downloadable outputs, not just persistence.

Acceptance criteria:

- Milestone 1 done definition includes digital JPG and 10x15 print sheet downloads.
- Architecture keeps Web/API/Processing separate.
- Docs mention planned `IdPhoto.Contracts`.
- No payment, AI, S3/R2, or background-worker work appears in Milestone 1.

### [x] ~~Issue 2: Restructure solution test and contracts projects~~

Status: Done

Goal: add shared contracts and move tests into `src`.

Tasks:

- Add `src/IdPhoto.Contracts`.
- Move `tests/IdPhoto.Tests` to `src/IdPhoto.Tests`.
- Update `IdPhoto.slnx`.
- Add references:
  - `IdPhoto.Web -> IdPhoto.Contracts`
  - `IdPhoto.Api -> IdPhoto.Contracts`
  - `IdPhoto.Api -> IdPhoto.Processing`
  - `IdPhoto.Tests -> relevant tested projects`
- Keep existing tests passing.

Acceptance criteria:

- No top-level `tests` folder is needed.
- Solution builds.
- Existing tests pass.
- Web no longer defines duplicate private API response records where those belong in contracts.

### [x] ~~Issue 3: Move shared DTOs/enums into `IdPhoto.Contracts`~~

Status: Done

Goal: stop duplicating API response shapes in Blazor.

Tasks:

- Add DTOs for photo job creation, job response, file response, crop request, and crop response.
- Add DTO enums or string-safe response fields for job status and file kind.
- Update API to return contract types.
- Update Web to consume contract types.

Acceptance criteria:

- Upload response deserializes without local nested records in `Home.razor`.
- API/Web contract mismatch risk is reduced.
- Build and tests pass.

### [x] ~~Issue 4: Clarify PhotoJob output model~~

Status: Done

Goal: support preview, digital output, and print sheet output cleanly.

Tasks:

- Add file kinds: `Original`, `Preview`, `DigitalOutput`, `PrintSheet`.
- Add job references for digital output and print sheet files.
- Update job response with output availability.
- Add EF migration.

Acceptance criteria:

- Database can store all Milestone 1 output files.
- Existing upload/preview flow still works.
- New migration applies locally.

### [x] ~~Issue 5: Define processing settings for Hungarian ID output~~

Status: Done

Goal: centralize output dimensions and print settings.

Tasks:

- Add processing settings for 35:45 crop ratio, preview dimensions, digital JPG dimensions, 10x15 cm sheet dimensions, and JPEG quality.
- Keep settings in `IdPhoto.Processing`.
- Use named settings instead of magic numbers.

Acceptance criteria:

- Processing code uses one source of truth for dimensions.
- Tests can assert expected output sizes.

### [x] ~~Issue 6: Generate digital 35:45 JPG output~~

Status: Done

Goal: produce the actual downloadable digital ID photo.

Tasks:

- Add a processing method for final digital output.
- Use the selected crop rectangle.
- Encode as JPG.
- Store as `PhotoFileKind.DigitalOutput`.
- Add API endpoint to generate it.

Acceptance criteria:

- Digital JPG is generated from crop.
- File is stored locally.
- `PhotoJobResponse` shows it is available.
- Processing test verifies dimensions and decodability.

### [x] ~~Issue 7: Add digital output download endpoint~~

Status: Done

Goal: let the user download the digital JPG.

Tasks:

- Add `GET /api/photo-jobs/{publicId}/files/digital`.
- Return `File(...)` with a stable filename.
- Update Web to show a download button after generation.

Acceptance criteria:

- User can download digital JPG from browser.
- Download works after app restart if file/database still exist.

### [x] ~~Issue 8: Generate 10x15 cm print sheet with 4 copies~~

Status: Done

Goal: produce a print-ready sheet output.

Tasks:

- Add print sheet generator in `IdPhoto.Processing`.
- Sheet target: 10x15 cm.
- Place 4 copies of the generated ID photo.
- Use deterministic spacing/margins.
- Encode as JPG for Milestone 1.
- Store as `PhotoFileKind.PrintSheet`.

Acceptance criteria:

- Print sheet image dimensions match selected DPI/settings.
- Exactly 4 copies are rendered.
- Layout test verifies copy rectangles/positions.
- Output is a decodable JPG.

### [x] ~~Issue 9: Add print sheet generation and download endpoints~~

Status: Done

Goal: expose print sheet generation and download through API.

Tasks:

- Add `POST /api/photo-jobs/{publicId}/print-sheet`.
- Add `GET /api/photo-jobs/{publicId}/files/print-sheet`.
- Update job response with print sheet availability.

Acceptance criteria:

- API can generate print sheet after crop is selected.
- User can download print sheet.
- Works after app restart.

### [x] ~~Issue 10: Upgrade Blazor flow for output generation/download~~

Status: Done

Goal: make the product flow understandable.

Tasks:

- Keep upload and visual cropper.
- Show preview.
- Add one-click "Download digital JPG" action that generates first.
- Add one-click "Download 10x15 print sheet" action that generates first.
- Show clear loading/error states.

Acceptance criteria:

- User can complete full flow without knowing API details.
- Buttons appear only when the previous step is complete.
- Mobile layout remains usable.

### [x] ~~Issue 11: Add return-to-job route~~

Status: Done

Goal: user can return to a locally persisted job.

Tasks:

- Add a route like `/jobs/{publicId}`.
- Load job from API.
- Show original, preview, and generated outputs if available.
- Rehydrate crop state if crop exists.
- Keep `/` as the new-job start.

Acceptance criteria:

- Refreshing or revisiting the job URL shows the saved job.
- Generated outputs remain downloadable.
- Missing/invalid job id shows a friendly state.

### [x] ~~Issue 12: Harden storage path behavior~~

Status: Done

Goal: make local file storage boring and safe.

Tasks:

- Add tests for relative path generation.
- Ensure paths stay under the configured root.
- Confirm generated output folders: `original`, `preview`, `digital`, `print-sheet`.
- Ensure filenames are stable.

Acceptance criteria:

- Storage tests pass.
- No absolute paths are stored in the database.
- File-serving endpoints resolve only through `IPhotoStorage`.

### [x] ~~Issue 13: Add processing tests for all output types~~

Status: Done

Goal: lock down the parts most likely to break.

Tasks:

- Test crop rectangle validation.
- Test preview dimensions.
- Test digital output dimensions.
- Test print sheet dimensions.
- Test print sheet has 4 expected placements.
- Keep tests independent of web/database where possible.

Acceptance criteria:

- Tests run without PostgreSQL.
- Tests create synthetic images in memory.
- Processing failures are caught before manual clicking.

### [x] ~~Issue 14: Update local development docs~~

Status: Done

Goal: make local use clear and low-friction.

Tasks:

- Document Docker Compose PostgreSQL.
- Document `start-dev.ps1` and `stop-dev.ps1`.
- Document DB inspection connection settings.
- Document where files are stored.
- Document Milestone 1 manual test script.

Acceptance criteria:

- A developer can run the app locally from a clean checkout.
- A developer can inspect `PhotoJobs` and `PhotoFiles`.
- A developer can find generated image files.

### [x] ~~Issue 15: Milestone 1 acceptance pass~~

Status: Done

Goal: verify the full product slice.

Tasks:

- Run app locally.
- Upload mobile photo.
- Adjust 35:45 crop.
- Generate preview.
- Generate digital JPG.
- Generate 10x15 sheet.
- Download both.
- Restart API/Web.
- Return to job URL.
- Confirm downloads still work.

Acceptance criteria:

- The full done definition passes manually.
- Build passes.
- Tests pass.
- No Milestone 2 or Milestone 3 features are mixed in.

Completion notes:

- Build passed with no warnings.
- Tests passed: 24/24.
- Verified a fresh job through upload, 35:45 crop save, preview generation, digital JPG generation/download, and 10x15 print-sheet generation/download.
- Restarted API/Web and confirmed the return-to-job URL, persisted job metadata, and downloads still work.

## Milestone 2: Quality-Assisted Beta

Goal: make the app useful as an assisted manual Hungarian ID-photo tool, not just a generic cropper and not a fully automated editor.

Core UX:

```text
upload -> crop with ID-photo guides -> warnings -> result page -> digital + print sheet outputs
```

The user still controls the crop. The app provides visual guides, warnings, and result-page clarity, but it does not automatically solve the photo.

Likely work:

- Add Hungarian ID / passport-style 35x45 mm document preset.
- Add crop UI rule overlays:
  - 35:45 frame
  - head height guide
  - eye line guide
  - top margin guide
  - center line
- Add manual correction guidance:
  - move face higher
  - crop is too tight
  - face may be too small
  - image may be too low resolution
- Add basic quality checks:
  - input resolution
  - output resolution
  - crop dimensions
  - aspect ratio
  - simple blur/sharpness heuristic if cheap
  - simple brightness/contrast heuristic if cheap
- Add a persistent result page:
  - document type
  - warnings/problems
  - digital output availability
  - 10x15 print sheet availability
  - return-to-job URL
- Improve mobile crop UX so it feels like an official ID photo positioning tool.
- Optionally add face detection only as a non-blocking helper if cheap/simple.

Explicitly excluded from Milestone 2:

- payment
- required face detection
- automatic crop completion
- background removal
- AI enhancement
- S3/R2
- background workers
- full compliance scoring

Done means the user still manually positions the photo, but the app guides them like an ID-photo-specific tool rather than a generic cropper.

## Milestone 3: Paid MVP

Goal: introduce payment only after the app provides real ID-photo-specific value beyond manual cropping.

Likely work:

- Add order/payment model connected to `PhotoJob`.
- Integrate one payment provider.
- Keep unpaid preview/result page available.
- Gate final high-quality downloads behind successful payment.
- Paid outputs include:
  - final digital 35x45 JPG
  - final 10x15 cm print sheet with 4 copies
- Add receipt or email delivery link.
- Add basic support visibility for jobs/orders.
- Add cleanup policy for unpaid/expired jobs and old local files.
- Add integration tests around job/payment/download state.

Done means the app can safely charge for ID-photo-specific outputs backed by guidance/validation value, not just manual crop generation.

## Milestone 4: Production Storage and Operations

Goal: make the system production-safe.

Likely work:

- Move image storage to S3/R2-compatible object storage.
- Use managed PostgreSQL.
- Add backups and retention.
- Add monitoring/logging.
- Add cleanup jobs.
- Add deployment pipeline.
- Add secrets management.

Done means the app can be operated safely beyond a local/VPS prototype.

## Milestone 5: Visafoto-Level Full App

Goal: mature, automated, scalable ID photo product.

Likely work:

- Automatic face detection.
- Background removal/replacement.
- Compliance scoring.
- More output formats and print layouts.
- User accounts/order history if useful.
- Admin workflows.
- Background workers for expensive processing.

Done means the product feels competitive with mature online ID photo tools while staying maintainable.
