# IAA-75: Define Account and Transaction Domain Model

## Status
IMPLEMENTED

## Context/problem

IAA-75 defines the normalized domain types for accounts, brokers, currencies,
instruments, and investment transactions. These types are the foundation for
portfolio persistence, transaction import, holdings, portfolio valuation,
returns, backup, and other downstream IAA tasks.

The model must represent Polish account types and operations without depending
on broker file formats or provider SDK types.

## Intended outcome

Provide strongly typed, provider-independent domain types that validate account
and transaction combinations and retain source provenance for every transaction.

## Scope

- Define account types for ordinary brokerage, IKE, IKZE, and OKI accounts.
- Define broker and currency identifiers.
- Define typed instruments with instrument type and currency.
- Define transaction operation types for purchase, sale, dividend,
  contribution, withdrawal, fee, interest, and currency exchange.
- Define mandatory structured provenance for transactions.
- Define readable domain validation for invalid account and operation combinations.
- Add focused Domain.Tests coverage for supported types and invalid combinations.

## Non-goals

- Persist the domain model or create EF Core migrations.
- Implement account management or transaction import workflows.
- Implement broker-specific parsing or provider adapters.
- Implement holdings, portfolio valuation, FIFO, tax, or return calculations.
- Implement PWA or API representations of the model.
- Use provider-specific identifiers or SDK types in the domain model.

## Agreed behavior and approach

### Accounts

Represent accounts with a shared account abstraction and separate types:

- Ordinary brokerage account
- IKE account
- IKZE account
- OKI account

An account identifies its account ID, broker, base currency, and account-number
label. The broker is represented by a stable broker ID, display name, and
optional account-number label. The account-number label must not imply storage
of a full secret or credential.

### Currencies and instruments

Represent base and instrument currencies with a `CurrencyCode` enum.

Represent instruments as typed instrument records containing a stable
instrument ID, instrument type, currency, and display metadata needed to identify
the instrument. Define an `InstrumentType` enum.

Domain code must not reference provider SDK models or broker file formats.

### Transactions

Represent transactions through separate operation types sharing a common
transaction abstraction. The supported operations are:

- Purchase
- Sale
- Dividend
- Contribution
- Withdrawal
- Fee
- Interest
- Currency exchange

Every operation retains account, operation date, instrument or currency fields
where applicable, monetary decimal values, and mandatory source provenance.

The operation-specific types must make valid combinations explicit and prevent
invalid combinations through domain constructors or factories. Invalid domain
states must produce readable validation errors that identify the invalid field
or combination.

Use `decimal` for all financial amounts and enforce the validation boundary
inside the Domain project.

### Provenance

Every transaction requires structured provenance with:

- Source kind: file, integration, or manual
- Source reference
- Observed timestamp

The source reference is provider-independent. Broker filenames and integration
record IDs may be retained only as normalized reference values. Secrets,
personal account numbers, and raw private payloads must not be stored in
provenance.

## Acceptance criteria

- The Domain project exposes account types for ordinary brokerage, IKE, IKZE,
  and OKI accounts.
- The model supports the broker, base-currency, instrument, and instrument-type
  concepts.
- The model supports typed purchase, sale, dividend, contribution, withdrawal,
  fee, interest, and currency-exchange operations.
- A transaction cannot be created without source-kind, source-reference, and
  timestamp provenance.
- Invalid combinations are rejected with readable validation errors.
- Supported operation combinations compile and validate in Domain.Tests.
- Domain types contain no provider SDK or broker-format dependencies.
- Financial amounts use `decimal`.
- Technical files use English; no application UI text is introduced by this task.

## Constraints, dependencies, and risks

- IAA-001 and IAA-71 are implemented and provide the architecture and .NET
  foundation.
- IAA-75 blocks IAA-007, IAA-008, IAA-011, IAA-012, IAA-013, IAA-020, IAA-022,
  and IAA-054.
- Exact persistence mappings are intentionally deferred.
- The model must be extensible to future account types and operation types
  without encoding XTB or other broker formats.
- Overly permissive optional fields can permit invalid combinations. Keep
  operation-specific required fields explicit.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: complete.
- Verification:
  - `dotnet test tests/Domain.Tests/InvestAdvisor.Domain.Tests.csproj --configuration Release`
    passed with 5 domain model tests.
  - `dotnet format InvestAdvisor.sln --verify-no-changes --include src/Domain tests/Domain.Tests`
    passed for IAA-75 source and test areas.
  - `dotnet build InvestAdvisor.sln --configuration Release` passed with 0
    warnings and 0 errors.
  - The full solution format check remains blocked by pre-existing end-of-line
    diagnostics in unrelated repository files.
