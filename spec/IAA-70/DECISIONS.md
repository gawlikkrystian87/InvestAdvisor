# IAA-70 Decisions

## Confirmed decisions

### 2026-12-22: Support one XTB file per import

**Decision:** An import job accepts one XTB CSV or XLSX file. Generic CSV,
multi-file batches, and other brokers are outside IAA-70.

**Rationale:** IAA-73's parser accepts one export file per invocation. Keeping
the initial workflow aligned with that boundary keeps its preview and
transaction atomicity explicit.

**Consequences:** IAA-70 integrates the existing XTB parser only. The generic
CSV flow mentioned in IAA-98 needs a separate implementation allocation.

**Alternatives considered:** Multiple XTB files per job and generic CSV support
in this task were considered but not selected.

### 2026-12-22: Permit explicit partial import when diagnostics exist

**Decision:** A user may confirm an import that contains malformed or
unrecognized rows. Only supported transactions are persisted; every skipped
row remains visible in the preview and final report.

**Rationale:** This preserves valid parsed operations without silently losing
unknown data, while the confirmation gate makes partial import an explicit
choice.

**Consequences:** Preview and completion responses must distinguish imported
transactions from skipped diagnostics.

**Alternatives considered:** Blocking all imports whenever any diagnostic
exists was not selected.

### 2026-12-22: Persist imported transactions in IAA-70

**Decision:** IAA-70 owns the transaction write path needed to commit confirmed
imports. The complete write set and job completion state are committed
atomically in PostgreSQL.

**Rationale:** The ticket requires transactions not to be written until
confirmation and requires cancellation to leave prior account state unchanged.

**Consequences:** Account creation/editing remains with IAA-69, while IAA-70
must provide the transaction persistence boundary and tests for rollback and
all-or-nothing writes.

**Alternatives considered:** Defining only a preview contract and deferring all
transaction persistence was not selected because it would leave the ticket's
confirmation and cancellation behavior incomplete.

### 2026-12-22: Use durable PostgreSQL-backed import jobs

**Decision:** Persist import job state and staged XTB file bytes in PostgreSQL.
Jobs and progress must survive server restarts.

**Rationale:** Durable state lets the PWA retrieve stable progress and preview
results after an HTTP request ends or the server restarts. PostgreSQL is the
project's accepted durable data store and already has a persistent deployment
volume.

**Consequences:** The workflow must support job recovery, keep staged data
private, persist normalized operations and preview data while awaiting
confirmation, and clean up staged source bytes on terminal outcomes or expiry.
No external queue service is introduced by this decision.

**Alternatives considered:** An in-process-only queue was not selected because
queued or running work and its status could be lost on restart. A separate
persistent file volume was not selected.

### 2026-12-22: Define cancellation through the transaction commit

**Decision:** Honor cancellation until the import transaction commits. A
cancellation before commit rolls back every write; a request after a successful
commit returns the completed state and does not undo committed transactions.

**Rationale:** This makes cancellation's no-partial-write guarantee precise
while respecting PostgreSQL's commit boundary.

**Consequences:** Cancellation checks must be coordinated with transaction
commit, and job status must be updated atomically with imported transactions.

**Alternatives considered:** Disabling cancellation for the entire persistence
phase was not selected.

### 2026-12-22: Report stage and row-count progress

**Decision:** Progress exposes a workflow stage and completed/total row counts
where known; it does not promise a percentage.

**Rationale:** Counts provide useful, verifiable progress without implying a
precise estimate across parsing and persistence.

**Consequences:** IAA-98 can render stage-based and determinate row-count
progress; it should not assume a percentage field.

**Alternatives considered:** A 0–100 percentage across parsing and persistence
was not selected.

### 2026-12-22: Bound file size and minimize source retention

**Decision:** Limit each file to 25 MiB; reject oversized uploads before job
creation or staging. Clear staged bytes as part of a confirmed import commit,
when cancellation or failure completes, or when an unconfirmed preview expires
after 24 hours.

**Rationale:** The existing importer buffers input, and source files can contain
sensitive financial details. A bounded size limits memory and database
consumption; short retention limits stored source data.

**Consequences:** Failed jobs cannot be retried from the old upload. An
unconfirmed preview must be confirmed or cancelled within 24 hours, otherwise
the job expires and its staged bytes are removed.

**Alternatives considered:** 100 MiB and no application-level cap were not
selected. Retaining failed job files until expiry was not selected.

### 2026-12-22: Keep PWA screens in IAA-98

**Decision:** IAA-70 provides server-side import operations and durable
workflow contracts; IAA-98 owns upload, preview, progress, cancellation, and
account-management screens.

**Rationale:** IAA-98 explicitly owns the PWA import preview and progress
screens and depends on IAA-70.

**Consequences:** IAA-70 must expose the operations and status/preview data
needed by the later PWA without introducing UI behavior into this task.

## Open questions

- IAA-98 also mentions generic CSV support. Decide whether to add a separate
  generic CSV implementation task or adjust IAA-98's scope before delivering
  that flow.

### 2026-12-22: Add only import-required account persistence

**Decision:** IAA-70 includes the minimal account persistence and read
capability required to resolve the selected account for an import. Account
creation, editing, and deactivation remain in IAA-69.

**Rationale:** IAA-69's account persistence is not yet implemented, but IAA-70
must validate an account and construct domain transactions against it.

**Consequences:** IAA-70 may add the persistence boundary required for imports,
but must not add account-management operations or screens.

**Alternatives considered:** Pausing IAA-70 until IAA-69 is implemented would
preserve the dependency boundary but prevent delivery of the agreed import
workflow. Implementing import against an account contract with no runnable
adapter would leave the server workflow incomplete.

### 2026-12-22: Store transactions using relational table-per-hierarchy mapping

**Decision:** Persist transactions in a relational table-per-hierarchy model
with a type discriminator and subtype-specific columns.

**Rationale:** This preserves queryable transaction fields while representing
the existing transaction inheritance hierarchy in one persistence table.

**Consequences:** The persistence mapping must handle the domain transaction
types and their subtype-specific values without changing domain behavior.

**Alternatives considered:** A JSONB payload was not selected because it would
make subtype fields less directly queryable.

### 2026-12-22: Test persistence atomicity against PostgreSQL

**Decision:** Use PostgreSQL integration tests via Testcontainers for database
transaction and rollback behavior.

**Rationale:** EF Core's InMemory provider does not exercise relational
transactions or PostgreSQL commit behavior.

**Consequences:** Running the database integration tests requires Docker, and
the infrastructure test project must include the container test dependency.

**Alternatives considered:** Relying on an externally configured PostgreSQL
instance or on EF Core's InMemory provider was not selected.
