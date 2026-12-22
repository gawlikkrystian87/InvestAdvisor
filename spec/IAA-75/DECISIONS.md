# IAA-75 Decisions

## 2026-12-22: Separate account types

**Decision:** Represent ordinary brokerage, IKE, IKZE, and OKI accounts as
separate account types under a shared account abstraction.

**Rationale:** The developer chose explicit account types so valid account
behavior and future account-specific rules can be represented in the domain
model instead of branching on a generic enum.

**Consequences:** The domain project needs a common account abstraction and four
concrete account types. Each concrete type may add account-specific invariants
later.

**Alternatives considered:**

- Single account with `AccountType` enum: simpler initially, but pushes
  account-specific validity rules into external conditionals.
- Separate polymorphic account types: chosen approach.

## 2026-12-22: Separate transaction operation types

**Decision:** Represent purchase, sale, dividend, contribution, withdrawal,
fee, interest, and currency exchange as separate transaction-operation types
under a common transaction abstraction.

**Rationale:** The developer selected typed operations to make required fields
and invalid combinations explicit.

**Consequences:** Operation-specific constructors or factories own validation,
and downstream import and calculation code can pattern-match or dispatch by
operation type without inspecting a generic optional-field bag.

**Alternatives considered:**

- Single transaction with `TransactionType` and optional fields: less code
  initially, but easier to construct invalid combinations.
- Separate typed operations: chosen approach.

## 2026-12-22: Required structured transaction provenance

**Decision:** Require every transaction to contain structured source provenance
with source kind, source reference, and observed timestamp.

**Rationale:** The developer requires provenance to be retained as first-class
domain data rather than as an optional text field.

**Consequences:** Every transaction operation must accept provenance. Domain
validation rejects missing source metadata. Provider-independent normalized
references replace raw broker or integration payloads.

**Alternatives considered:**

- Optional string source-reference fields: weaker traceability and less
  structured validation.
- Required structured provenance: chosen approach.

## 2026-12-22: Typed instrument records

**Decision:** Represent instruments as typed instrument records with a stable
instrument ID, `InstrumentType`, currency, and display metadata.

**Rationale:** The developer selected a typed instrument model to distinguish
instrument kinds while keeping provider formats outside the domain.

**Consequences:** Instruments and instrument operations can validate against
instrument type and currency instead of raw strings or provider identifiers.

**Alternatives considered:**

- Generic instrument ID plus currency code and name: simpler but does not
  explicitly model instrument kind.
- Typed instrument records with `InstrumentType`: chosen approach.

## 2026-12-22: Stable broker representation

**Decision:** Represent brokers with a stable broker ID, display name, and
optional account-number label.

**Rationale:** The developer selected a normalized broker identity while
excluding broker-specific file schemas from the domain model.

**Consequences:** Accounts reference brokers through a stable domain identity.
The optional account-number label is descriptive and must not represent a secret
or credential.

**Alternatives considered:**

- Broker as a record with configuration: would introduce provider configuration
  details into domain state and was rejected.
- Broker enum: too restrictive for future broker additions.
- Stable broker ID and name: chosen approach.

## 2026-12-22: CurrencyCode enum

**Decision:** Represent currencies with a `CurrencyCode` enum.

**Rationale:** The developer selected an enum to provide a compile-time set of
supported currencies for the domain model.

**Consequences:** Adding a currency requires an enum change. Unsupported
currencies are rejected or remain outside the initial supported set.

**Alternatives considered:**

- ISO 4217 `CurrencyCode` value object: flexible, but this task chose compile-time
  enum validation.
- Currency string with validation: rejected because it relies on runtime
  validation for a fixed set of supported values.
- `CurrencyCode` enum: chosen approach.

## Open questions

- None.
