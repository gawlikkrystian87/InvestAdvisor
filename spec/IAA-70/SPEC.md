# IAA-70: Import Preview, Cancellation, and Reporting

## Status
IMPLEMENTED

## Context and intended outcome

The XTB importer delivered by IAA-73 parses one CSV or XLSX export
synchronously and returns normalized transactions, row diagnostics, and source
rows. It does not persist transactions or provide a preview, cancellation, or
job status.

IAA-70 adds the server-side workflow that makes importing explicit and
recoverable: stage one XTB file, parse it as a background job, expose a preview
before any transaction is written, then persist supported transactions only
after confirmation. The PWA screens belong to IAA-98; this task supplies the
workflow and server contracts they use.

## Scope

- Add an application-level import workflow for one XTB CSV or XLSX file per job.
- Add durable PostgreSQL-backed job state and background processing.
- Stage uploaded file bytes in PostgreSQL so jobs can run after the upload
  request ends and recover after a server restart.
- Add the minimal account persistence and read capability needed to validate
  and resolve an account for an import; account management operations remain
  outside this task.
- Provide server operations/contracts to create a job, inspect its preview and
  progress, confirm import, and request cancellation.
- Summarize supported operation count and date range and expose row-level
  diagnostics for malformed or unrecognized rows.
- Persist supported transactions only after explicit confirmation.
- Make transaction persistence atomic with job completion.
- Enforce a 25 MiB maximum file size before creating a job or staging bytes.
- Delete staged bytes when a confirmed import commits, when cancellation or
  failure completes, or when an unconfirmed preview expires after 24 hours.

## Non-goals

- PWA upload, preview, progress, cancellation, or account screens; IAA-98 owns
  these.
- Generic CSV mapping or support for other brokers.
- Combining multiple files into a single import job.
- Transaction deduplication, which belongs to IAA-74.
- Account creation, editing, and deactivation operations, which belong to
  IAA-69.
- Automatically importing any parsed transactions without user confirmation.

## Agreed behavior and approach

### Job and preview lifecycle

1. The server validates the selected account, supported XTB file format, and
   the 25 MiB size limit. An oversized or unsupported input is rejected before
   creating a job or storing file bytes.
2. The accepted file is staged in PostgreSQL and a durable job is queued.
   Background processing invokes the existing XTB importer.
3. Before any transaction write, the job exposes a preview containing the
   number and date range of supported transactions and row-level diagnostics.
   Diagnostic details must identify the source row and explain why it was not
   imported; expose only the source details needed for owner-facing inspection.
   Persist the normalized supported transaction set and preview data so they
   remain available while awaiting confirmation.
4. The job waits for an explicit confirmation or cancellation. If confirmed,
   only supported transactions are persisted; malformed and unrecognized rows
   remain reported as skipped diagnostics. Repeated confirmation requests for
   the same job must not write its transactions more than once.
5. Job state and progress survive server restarts. A worker recovers work that
   was queued or interrupted before its database transaction committed.

### Cancellation, persistence, and progress

- Cancellation before the import transaction commits must leave the account's
  transaction state unchanged. If cancellation is requested during persistence
  but before commit, the transaction is rolled back.
- The database transaction that writes imported transactions also records
  successful job completion and clears staged file bytes. A cancellation
  arriving after the commit has succeeded cannot undo the import; the job
  reports its completed state.
- Persist transactions in a relational table-per-hierarchy model with a type
  discriminator and subtype-specific columns.
- Report workflow stages and completed/total row counts where known rather
  than an estimated percentage. Stages include queued, parsing, awaiting
  confirmation, committing, and terminal outcomes (completed, cancelled,
  failed, or expired).
- Keep job status and required preview/diagnostic data durable. Do not log
  staged file bytes or raw financial row payloads.
- Remove staged bytes in the successful import commit, or when cancellation or
  failure completes. An unconfirmed preview expires after 24 hours. Failed jobs
  require a new upload rather than retaining their source for retry.

## Acceptance criteria

- A supported XTB CSV or XLSX file up to 25 MiB creates a durable import job;
  larger files are rejected without creating a job or storing file contents.
- The job preview reports the supported transaction count, minimum and maximum
  operation dates when available, and identifiable diagnostics for every
  malformed or unrecognized row.
- No imported transaction is written before explicit confirmation.
- Confirming a preview with diagnostics imports only supported transactions
  and reports the skipped rows; the user cannot mistake the partial result for
  a complete import.
- Cancellation before commit leaves all previously persisted account
  transactions unchanged. Cancellation during an uncommitted write rolls back
  the entire import; successful commit produces a completed result.
- Transaction writes and the job's completed state are atomic. Persistence
  failures do not leave partial imported transactions.
- Job status and stage/count progress remain available across server restarts,
  and eligible queued/interrupted work is recoverable.
- Staged file bytes are cleared on successful commit, cancellation, or failure,
  and are removed with any unconfirmed preview when it expires after 24 hours.
- Upload data and financial row contents are not written to logs.
- Focused tests cover size/type validation, preview details, partial import
  confirmation, cancellation and rollback, atomic persistence, job recovery,
  and source-byte cleanup/expiry. Persistence atomicity is validated against
  PostgreSQL rather than EF Core's non-transactional InMemory provider.

## Constraints, dependencies, and risks

- IAA-73 supplies the existing XTB CSV/XLSX parser and row diagnostics.
- IAA-69 owns account creation, editing, and deactivation. IAA-70 adds only
  the account persistence and read path required by its import workflow.
- IAA-68 supplies owner authentication. Import operations and preview details
  must remain behind the authenticated server boundary.
- The architecture uses PostgreSQL as the durable source of truth and requires
  long-running jobs to execute outside HTTP request lifetimes.
- PostgreSQL integration tests use Testcontainers and require Docker.
- Source files and row diagnostics can contain sensitive financial details.
  PostgreSQL staging, strict cleanup, bounded upload size, and log redaction are
  required.
- IAA-74 owns deduplication. Re-importing the same file is not guaranteed to be
  deduplicated by this workflow.
- IAA-98 currently names generic CSV flows in addition to XTB. Generic CSV is
  outside this IAA-70 scope and needs a separate allocation before that flow can
  be delivered.

## Open questions

- Confirm where generic CSV parsing and its workflow integration will be
  implemented before IAA-98 delivers the generic CSV flow. This does not block
  implementing the agreed XTB-only workflow.

## Implementation and verification notes

- Implementation status: complete.
- Verification:
  - `dotnet format InvestAdvisor.sln --verify-no-changes --include ...`: passed
    for all changed C# files.
  - `dotnet build InvestAdvisor.sln --no-restore`: passed with 0 warnings and
    0 errors.
  - Infrastructure.Tests: passed, 17/17, including PostgreSQL/Testcontainers
    workflow and migration coverage.
  - Server.Tests: passed, 10/10.
  - `dotnet ef migrations has-pending-model-changes` reported no pending model
    changes.
