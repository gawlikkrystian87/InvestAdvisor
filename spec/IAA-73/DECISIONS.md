# IAA-73 Decisions

## 2026-12-22: Accept each export file separately

**Decision:** The IAA-73 importer accepts one CSV or XLSX export file per
invocation.

**Rationale:** The supplied XTB examples are separate closed-position,
open-position, and cash-operation exports. Separate-file input keeps the
provider contract simple and avoids combining semantics that are owned by later
import workflow tasks.

**Consequences:** IAA-73 does not merge a batch or infer relationships across
separate files. The later import workflow may invoke the importer for each file
and aggregate results.

**Alternatives considered:**

- Folder or archive batch input: convenient for users, but that behavior belongs
  to import orchestration and IAA-70 rather than a single broker parser.
- Separate-file input: chosen approach.

## 2026-12-22: Use ClosedXML for XLSX parsing

**Decision:** Use ClosedXML for reading XTB XLSX exports.

**Rationale:** ClosedXML provides an easier typed workbook API for the
spreadsheet layouts and is compatible with the .NET implementation.

**Consequences:** A ClosedXML package dependency is added to the appropriate
Infrastructure implementation project during implementation. XLSX parsing
support is added to IAA-73 instead of deferring it to a later task.

**Alternatives considered:**

- NPOI: Apache 2.0 and capable, but lower-level for this use case.
- EPPlus: capable, but licensing terms require project-specific verification.
- ClosedXML: chosen approach.
- CSV-only implementation: rejected because IAA-73 requires XLSX support.

## 2026-12-22: Map withholding tax to FeeTransaction

**Decision:** A cash-operation row of type `Withholding tax` maps to
`FeeTransaction`.

**Rationale:** The IAA-004 model does not define a separate withholding-tax
operation type. A fee is the existing typed operation that represents a
negative cash adjustment required by the import.

**Consequences:** The dividend row and withholding-tax row remain separate
transactions. The importer must convert the tax amount to a positive fee amount
and retain the original source row.

**Alternatives considered:**

- Exclude withholding tax: rejected because that loses source and tax data.
- Keep it as an unknown/raw row: rejected because it is a recognized supported
  cash adjustment.
- `FeeTransaction`: chosen approach.

## 2026-12-22: Infer instruments from sample ticker rules

**Decision:** Infer instrument currency by ticker suffix and classify the
provided sample symbols using explicit known rules.

**Rationale:** The samples contain symbols but no instrument catalog or
instrument-type metadata. Suffix rules provide stable currency inference for
the listed exports, while explicit sample rules preserve ETF classification for
`CSPX` and `EUNL`.

**Consequences:** `.PL`, `.US`, `.UK`, and `.DE` currencies are inferred.
`CSPX` and `EUNL` are ETFs; `CDR`, `NVDA`, `PKO`, and `AAPL` are stocks;
other symbols are normalized as `Other` and unknown suffixes produce
diagnostics.

**Alternatives considered:**

- Require a metadata file: more accurate but outside this task's accepted
  XTB export scope.
- Map every symbol to `Other`: avoids unsupported guesses but loses useful
  instrument classification.
- Approved ticker/suffix rules: chosen approach.

## 2026-12-22: Parse cash trade quantity and price from Comment

**Decision:** For cash `Stock purchase` and `close trade` rows, parse quantity
and unit price from comments in the sample format `BUY <quantity> @ <price>`.
Return a malformed-row diagnostic when the comment does not provide both
values in that format.

**Rationale:** The cash export contains the trade values in `Comment`, while
its `Amount` field is only a cash total. The domain purchase and sale types
require quantity and unit price, so using the cash total for either field would
fabricate transaction data.

**Consequences:** Trade parsing uses invariant decimal values from the comment.
The cash amount is retained in source-row details but is not used to invent a
quantity or unit price.

**Alternatives considered:**

- Treat the cash total as a one-unit trade: rejected because it invents
  quantity.
- Ignore or mark all cash trades unknown: rejected because the supplied sample
  provides quantity and unit price in the comment.
- Parse the documented sample comment format: chosen approach.

## 2026-12-22: Use account base currency for cash-operation amounts

**Decision:** Assign the supplied account's base currency to all cash-operation
transactions, including symbol-linked dividend and withholding-tax rows.
Normalized instrument currency continues to follow the approved ticker suffix
rules.

**Rationale:** Cash operation exports have no currency column, and the importer
already receives the account to which transactions belong.

**Consequences:** Dividend and fee transaction currency is the account base
currency; instrument metadata still reflects the symbol's inferred currency.

**Alternatives considered:**

- Infer transaction currency from a symbol suffix when available: not chosen
  for cash operations.
- Use the supplied account's base currency for every cash operation: chosen
  approach.

## 2026-12-22: Interpret XTB timestamps in Europe/Warsaw

**Decision:** Parse XTB timestamps as Europe/Warsaw local time and apply the
zone's CET/CEST offset for the transaction date.

**Rationale:** XTB sample timestamps have no explicit offset; the developer
selected the broker-export interpretation as Poland local time, including
daylight-saving transitions.

**Consequences:** Invalid or ambiguous local timestamps produce row-level
diagnostics because the source does not identify a unique instant.

**Alternatives considered:**

- Treat timestamps as UTC or use a fixed UTC+01:00 offset: not chosen because
  neither represents Europe/Warsaw local time year-round.
- Europe/Warsaw with CET/CEST: chosen approach.

## 2026-12-22: Derive stable InstrumentId values from normalized symbols

**Decision:** Derive the domain's Guid-based `InstrumentId` deterministically
from the normalized XTB symbol. Keep the normalized symbol as the instrument
ticker and initial name.

**Rationale:** IAA-004 requires `InstrumentId` to be a Guid, whereas the XTB
normalization rule identifies instruments by symbol. A stable mapping keeps the
same symbol's identity consistent across independent imports.

**Consequences:** Repeated imports of the same symbol produce the same
instrument ID. This is identity normalization only; it does not add inferred
instrument metadata.

**Alternatives considered:**

- Generate a new Guid for each import: rejected because the same instrument
  would receive different identities.
- Derive a stable Guid from the normalized symbol: chosen approach.
