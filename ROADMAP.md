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
upload/start -> crop with ID-photo guides -> deterministic warnings -> clearer result/review area -> digital + print sheet outputs
```

Milestone 2 is feature-first, not a full UI rebuild. Keep the current simple flow for now:

- no job: upload/start mode
- job exists: crop/review workspace
- preview/output exists: result/download section becomes visible

The user still controls the crop. The app provides official-feeling visual guides, deterministic warnings, progress feedback, and result clarity, but it does not automatically solve the photo.

Deterministic warnings come first. These warnings use image metadata, crop dimensions, output dimensions, simple pixel analysis, and job state. They do not require face detection or AI. Examples:

- original image may be too small
- selected crop may be too small for a clean output
- crop is close to the source image edge
- image may be too dark or too bright
- image may be blurry if a cheap sharpness heuristic is good enough
- downloads were generated from an older crop and should be refreshed

Optional face detection can be investigated later as a non-blocking helper, but Milestone 2 must still work without it.

Future payment UX note: when payment arrives in Milestone 3, the result area may expand/slide down into payment options instead of always navigating to a separate payment page. Do not build payment in Milestone 2.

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

## Milestone 2 Backlog

### [x] ~~Issue 1: Refresh roadmap and docs for Milestone 2 direction~~

Status: Done

Goal: make the docs reflect the feature-first assisted manual direction before coding.

Tasks:

- Update roadmap wording for deterministic warnings, crop guides, result clarity, and performance timing.
- Keep payment clearly deferred to Milestone 3.
- Confirm Milestone 1 remains unchanged.
- Add any small architecture note only if needed for warnings/result models.

Acceptance criteria:

- Milestone 2 reads as assisted manual tooling, not automation.
- No payment, AI, or required face detection appears in Milestone 2.
- The next implementation issue is clear.

Completion notes:

- Updated Milestone 2 to be feature-first instead of a full UI rebuild.
- Added deterministic warnings, crop guides, result clarity, performance timing, and future inline payment UX notes.
- Generated the Milestone 2 implementation backlog.

### [x] ~~Issue 2: Add upload and processing progress states~~

Status: Done

Goal: make the app feel responsive after file selection and during generation.

Tasks:

- Replace generic busy text with specific states such as uploading, preparing photo, saving crop, generating preview, generating digital JPG, and generating print sheet.
- Show the current state near the action that triggered it.
- Keep the UI usable on mobile.

Acceptance criteria:

- Selecting a file gives immediate visible feedback.
- Long operations no longer look like the app is frozen.
- Existing upload, preview, and download flow still works.

Completion notes:

- Added specific progress messages for loading jobs, preparing/uploading photos, saving crop, generating preview, generating digital JPG, generating print sheet, and starting downloads.
- Progress messages render near the upload input, preview action, or output action that triggered the work.
- Kept the existing manual crop and output flow unchanged.

### [x] ~~Issue 3: Add structured quality warning contracts~~

Status: Done

Goal: create a shared warning model that API and Web can use consistently.

Tasks:

- Add warning DTOs/contracts with code, severity, message, and related area.
- Add warning collection to the job response.
- Keep warnings non-blocking in Milestone 2.

Acceptance criteria:

- API can return warnings with a job.
- Web can render warnings without hard-coded private response shapes.
- Existing clients still deserialize job responses.

Completion notes:

- Added shared quality warning contracts with code, severity, message, and related area.
- Added a warning collection to `PhotoJobResponse` without changing its existing constructor.
- API now returns the warning collection, currently empty until deterministic rules are added.
- Web renders warning rows from the shared contract when warnings are present.

### [x] ~~Issue 4: Implement deterministic crop and resolution warnings~~

Status: Done

Goal: provide useful guidance without face detection.

Tasks:

- Warn when original image dimensions are below useful thresholds.
- Warn when selected crop dimensions are small.
- Warn when crop is close to the source image edge.
- Warn when outputs were generated from an older crop.
- Add unit tests for warning rules.

Acceptance criteria:

- Warnings are repeatable for the same job state.
- Warnings do not block preview or downloads.
- Tests cover normal, warning, and boundary cases.

Completion notes:

- Added deterministic warning evaluation for original image resolution, selected crop print resolution, high-resolution digital upscaling, crop near the source edge, and stale digital/print-sheet outputs.
- Split crop resolution feedback into a 300 DPI print warning and a softer informational note for crops that are print-ready but below the high-resolution digital target.
- Added `CropUpdatedAtUtc` so stale output warnings can compare generated files against the latest saved crop.
- API responses now include evaluated non-blocking warnings.
- Added unit tests covering normal, warning, boundary, and stale-output cases.

### [x] ~~Issue 5: Add basic brightness and sharpness analysis~~

Status: Done

Goal: add cheap image-quality hints if they are reliable enough.

Tasks:

- Add simple brightness/contrast analysis using SkiaSharp pixel data.
- Add a simple blur/sharpness heuristic if implementation stays lightweight.
- Return warnings for very dark, very bright, low-contrast, or blurry images.
- Keep thresholds conservative to avoid noisy warnings.

Acceptance criteria:

- Synthetic image tests cover dark, bright, and normal images.
- Sharpness warning is included only if the heuristic is stable enough.
- No AI, cloud API, or face detection dependency is introduced.

Completion notes:

- Added SkiaSharp-based image analysis for average brightness, contrast, and a simple Laplacian sharpness heuristic.
- Added conservative warnings for very dark, very bright, low-contrast, and possibly blurry images.
- Image analysis is best-effort and does not block job responses if analysis fails.
- Added synthetic image tests for dark, bright, low-contrast, and low-sharpness warning behavior.

### [x] ~~Issue 6: Add official-feeling crop guide overlays~~

Status: Done

Goal: make the cropper feel like an ID-photo positioning tool instead of a generic crop rectangle.

Tasks:

- Add center line, eye-line band, top-margin guide, and head-height guide overlays.
- Keep the 35:45 frame draggable and resizable.
- Make guides visual aids only; do not require face detection.

Acceptance criteria:

- Guides scale with the crop rectangle.
- Guides remain readable on mobile.
- Crop behavior remains unchanged.

Completion notes:

- Replaced generic rule-of-thirds crop lines with ID-photo guide overlays.
- Added center line, eye-line band, top-margin marker, and head-height bracket inside the existing crop frame.
- Softened the guide opacity and added a compact guide key so the overlays read as hints rather than strict requirements.
- Adjusted the top-space and head-height hints to use 35x45-style crop proportions; they remain manual visual aids, not automatic compliance checks.
- Kept crop movement and resize behavior unchanged; guides are visual aids only.

### [ ] Issue 7: Improve mobile crop ergonomics

Status: Planned

Goal: make manual positioning easier on phones.

Tasks:

- Improve touch target sizes for crop handles.
- Reduce accidental movement/resizing problems.
- Keep crop metrics visible but not dominant.
- Verify the crop box remains usable on narrow screens.

Acceptance criteria:

- Crop can be moved and resized comfortably on mobile viewport sizes.
- Text and buttons do not overlap.
- Existing crop values still map correctly to original image pixels.

### [ ] Issue 8: Add clearer result/review section

Status: Planned

Goal: make generated outputs feel like a real result, not just a preview panel.

Tasks:

- Show document type and 35x45 mm profile.
- Show warning summary.
- Show preview, digital output availability, and 10x15 print sheet availability.
- Keep download actions in the same page for now.

Acceptance criteria:

- User can understand what is ready and what needs attention.
- Result section can later become or contain an inline payment area.
- No payment UI is added.

### [ ] Issue 9: Handle output freshness after crop changes

Status: Planned

Goal: avoid stale downloads when the user changes the crop after generating outputs.

Tasks:

- Track whether preview, digital output, and print sheet match the current crop.
- Regenerate automatically on download or clearly mark stale outputs.
- Prefer simple latest-crop behavior.

Acceptance criteria:

- Downloads reflect the current crop.
- User is not misled by old preview/output state.
- Job response exposes enough state for the Web app to communicate freshness.

### [ ] Issue 10: Add performance timing logs

Status: Planned

Goal: understand whether perceived slowness comes from startup, upload, decode, storage, database, or processing.

Tasks:

- Log timings for upload save, image metadata inspection, crop save, preview generation, digital generation, and print sheet generation.
- Keep logs structured and not too noisy.
- Do not add external monitoring yet.

Acceptance criteria:

- Console logs show useful operation durations.
- Static/framework request noise remains low.
- Timing logs help diagnose slow first upload versus consistently slow processing.

### [ ] Issue 11: Milestone 2 acceptance pass

Status: Planned

Goal: verify the assisted manual product slice.

Tasks:

- Upload a mobile photo.
- Confirm progress states appear.
- Adjust crop with ID-photo guides.
- Confirm deterministic warnings render.
- Generate preview and outputs.
- Confirm result/review section is clear.
- Confirm downloads use the current crop.

Acceptance criteria:

- App still works end to end locally.
- Build and tests pass.
- User gets guidance beyond a generic cropper.
- No payment or required automation is included.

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
