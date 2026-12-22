# IAA-73: Build XTB Transaction Importer

## Status
IMPLEMENTED

## Context/problem

IAA-73 must import XTB CSV and XLSX exports and normalize supported operations
into the provider-independent domain transaction model. The implementation also
must preserve source-row details and report unknown operations or malformed
rows instead of throwing or silently dropping them.

IAA-004 (IAA-75) provides the account and transaction domain model. IAA-009
(IAA-70) owns import preview, cancellation, and reporting. IAA-010 (IAA-74)
owns deduplication. This task provides the broker-specific parsing and
normalization boundary that those tasks can reuse.

## Intended outcome

Provide an XTB importer that accepts each export file separately, maps supported
closed-position, open-position, and cash-operation rows to typed domain
transactions, and returns structured malformed-row and unknown-operation
diagnostics.

## Scope

- Detect whether an input is a supported XTB CSV or XLSX export.
- Parse XTB closed-position CSV exports.
- Parse XTB open-position CSV exports.
- Parse XTB cash-operation CSV exports.
- Add XLSX support for equivalent XTB worksheet layouts using ClosedXML.
- Normalize supported operations into IAA-004 transaction types.
- Preserve source row details and import provenance in the importer result.
- Return one diagnostic per unknown operation or malformed row.
- Keep parsing independent from persistence and UI concerns.
- Add focused infrastructure or application tests for the provided samples and
  malformed/unknown rows.

## Non-goals

- Persist imported transactions.
- Implement import preview, cancellation, or UI.
- Implement import deduplication.
- Import a folder or archive as one combined input.
- Implement generic CSV column mapping.
- Implement importers for other brokers.
- Infer missing instrument metadata beyond the approved XTB rules.
- Execute or calculate portfolio valuations, taxes, or returns.

## Agreed behavior and approach

### Input handling

The importer accepts one export file per invocation:

- CSV files using the provided XTB layouts.
- XLSX files containing the equivalent worksheet layouts.

Batch-folder input, ZIP input, and mixed multi-file input are deferred. CSV
sample layouts are:

- Closed positions: `Position,Symbol,Type,Volume,Open time,Open price,
  Close time,Close price,Purchase value,Sale value,Commission,Swap,Rollover,
  Gross P/L,Net P/L,Comment`
- Open positions: `Position,Symbol,Type,Volume,Open time,Open price,
  Market price,Purchase value,Commission,Swap,Rollover,Gross P/L,Net P/L,
  Comment`
- Cash operations: `ID,Type,Time,Comment,Symbol,Amount`

CSV parsing must use invariant decimal handling and the XTB date format
`dd.MM.yyyy HH:mm:ss`. Currency values must not be inferred from locale
formatting; where a symbol suffix determines the instrument currency, use the
approved symbol rules below.

XTB timestamps are exported as Europe/Warsaw local time. Convert them using the
zone's CET/CEST rules. Ambiguous or nonexistent local times must produce a
row-level diagnostic rather than an assumed instant.

### Operation mapping

Map each supported row or position to typed domain transactions:

- Closed XTB position:
  - create a purchase transaction at `Open time` using `Volume`, `Open price`,
    and `Commission`;
  - create a sale transaction at `Close time` using `Volume`, `Close price`,
    and `Commission`, swap, or fee fields only where a valid domain mapping
    exists;
- Open XTB position:
  - create a purchase transaction at `Open time` using `Volume`, `Open price`,
    and `Commission`;
- Cash `deposit`:
  - create a contribution transaction;
- Cash `withdrawal`:
  - create a withdrawal transaction;
- Cash `Stock purchase`:
  - create a purchase transaction;
- Cash `close trade`:
  - create a sale transaction;
- Cash `DIVIDENT`:
  - create a dividend transaction;
- Cash `Withholding tax`:
  - create a fee transaction;
- Cash `Free-funds Interest`:
  - create an interest transaction.

Cash `Stock purchase` and `close trade` comments contain the trade quantity and
unit price in the sample format `BUY <quantity> @ <price>`. Parse those values
from the comment using invariant decimals. Rows that do not match the supported
comment format are malformed rather than mapped using the cash amount as a
fabricated quantity or unit price.

Cash operation amounts use the supplied account's base currency. Instrument
currency is still inferred from symbol suffixes for normalized instruments.

The exact handling of XTB commission, swap, rollover, gross P/L, and net P/L
fields must not invent domain amounts. Position rows may carry fees only in
fields that map directly to an existing typed domain property.

Malformed rows remain in the result with a row or record identifier and a
readable reason. Unknown operation types remain in the result as unknown
operation diagnostics. The importer must not throw for a recognized file layout
containing an unknown operation or malformed record.

### Instrument normalization

Normalize an instrument from the XTB symbol:

- `InstrumentId` and ticker use the normalized symbol.
- Instrument name initially uses the ticker unless a stable metadata source is
  later introduced.
- Derive the domain's Guid-based `InstrumentId` deterministically from the
  normalized symbol so repeated imports retain the same instrument identity.
- Currency is inferred from the ticker suffix:
  - `.PL` -> PLN
  - `.US` -> USD
  - `.UK` -> GBP
  - `.DE` -> EUR
- Instrument type is inferred using the provided sample rules:
  - `CSPX` and `EUNL` -> ETF
  - `CDR`, `NVDA`, `PKO`, and `AAPL` -> Stock
  - every other symbol with a supported suffix -> Other

A symbol with an unknown suffix does not silently acquire a currency or
instrument type and produces a malformed/unsupported-instrument diagnostic.

### Provenance and raw source data

Every normalized transaction uses `SourceKind.File`. Its source reference
must identify the input file without storing personal account numbers or full
private payloads. The observed timestamp is the source row timestamp.

The importer result retains source row details for later inspection as
non-domain importer data. Raw details must not be exposed in logs or public
provider contracts. The transaction domain model must not gain provider-specific
CSV or XLSX fields.

## Acceptance criteria

- The provided closed-position, open-position, and cash-operation CSV samples
  import successfully.
- Cash stock trades use quantity and unit price parsed from the sample comment
  format; cash-operation amounts use the supplied account's base currency.
- A closed-position row produces purchase and sale transactions with the
  XTB open and close timestamps.
- An open-position row produces a purchase transaction.
- Cash deposits, withdrawals, purchases, sales, dividends, withholding-tax
  fees, and free-funds interest map to their domain transaction types.
- Supported operations use `decimal` values and retain file provenance.
- Unknown operation types and malformed rows return row-level diagnostics.
- The importer performs no silent drop of unknown or malformed rows.
- XLSX inputs are read by ClosedXML and normalize layouts equivalent to the
  supported CSV layouts.
- CSV and XLSX parsing do not depend on UI or persistence types.
- Provider-specific XLSX/CSV models remain inside the Infrastructure importer
  implementation.
- The importer exposes no secret or personal account data.
- Technical files and documentation use English.
- Focused tests cover valid sample rows, unknown operations, malformed required
  fields, and repeated/multiple independent file calls.

## Constraints, dependencies, and risks

- IAA-001 and IAA-71 provide the .NET and Docker foundation.
- IAA-75 (IAA-004) is implemented and supplies accounts and transaction types.
- IAA-73 does not implement IAA-70 preview/reporting or IAA-74 deduplication.
- ClosedXML is selected for XLSX parsing.
- The provided CSV samples must be retained as test fixtures before
  implementation verification.
- XTB XLSX and CSV layouts can vary by export type or locale. Initial support
  is limited to layouts equivalent to the provided samples.
- Instrument metadata is incomplete in XTB position exports. The approved
  suffix/type rules are necessary normalization fallbacks, not a complete
  instrument catalog.
- Row-level diagnostics must include enough source location to identify the
  problem without retaining full private payloads.
- No PWA, HTTP endpoint, or persistence behavior is introduced by this task.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: complete. The Infrastructure importer detects and
  parses the supported CSV and XLSX layouts, returns normalized transactions,
  row-level diagnostics, and retained source rows.
- The sample CSV fixtures are in `tests/Infrastructure.Tests/TestData/XTB/`.
- Verification passed:
  - `dotnet test tests\Infrastructure.Tests\InvestAdvisor.Infrastructure.Tests.csproj --filter FullyQualifiedName~XtbTransactionImporterTests`
  - `dotnet test InvestAdvisor.sln --no-restore`
