# InvestAdvisor Implementation Tasks

Identifiers are in implementation order. Dependencies are direct prerequisites.

| Task | Title | Dependencies |
| --- | --- | --- |
| [IAA-001](IAA-001.md) | Establish architecture and ADRs | None |
| [IAA-002](IAA-002.md) | Set up repository and containerized development | IAA-001 |
| [IAA-003](IAA-003.md) | Implement decimal money and rounding primitives | IAA-001 |
| [IAA-004](IAA-004.md) | Define account and transaction domain model | IAA-001 |
| [IAA-005](IAA-005.md) | Implement configuration and secret management | IAA-001 |
| [IAA-006](IAA-006.md) | Implement owner authentication | IAA-005 |
| [IAA-007](IAA-007.md) | Implement account management and persistence | IAA-004, IAA-006 |
| [IAA-008](IAA-008.md) | Build XTB transaction importer | IAA-004 |
| [IAA-009](IAA-009.md) | Add import preview, cancellation, and reporting | IAA-008 |
| [IAA-010](IAA-010.md) | Implement import deduplication | IAA-008 |
| [IAA-011](IAA-011.md) | Add generic CSV importer and column mapping | IAA-004 |
| [IAA-012](IAA-012.md) | Implement transaction importer plugin contract | IAA-004 |
| [IAA-013](IAA-013.md) | Implement FIFO and sale lot calculation | IAA-003, IAA-004 |
| [IAA-014](IAA-014.md) | Implement market-data provider interface | IAA-001, IAA-005 |
| [IAA-015](IAA-015.md) | Integrate NBP exchange-rate provider | IAA-014 |
| [IAA-016](IAA-016.md) | Integrate MVP market-data providers | IAA-014 |
| [IAA-017](IAA-017.md) | Add provider failover and source provenance | IAA-014, IAA-016 |
| [IAA-018](IAA-018.md) | Add instrument identity mapping | IAA-014 |
| [IAA-019](IAA-019.md) | Add local market-data cache | IAA-014 |
| [IAA-020](IAA-020.md) | Implement current holdings and portfolio valuation | IAA-004, IAA-013, IAA-016, IAA-019 |
| [IAA-021](IAA-021.md) | Implement allocation and target allocation comparison | IAA-020 |
| [IAA-022](IAA-022.md) | Implement TWR and MWR/XIRR calculations | IAA-003, IAA-004 |
| [IAA-023](IAA-023.md) | Implement rebalancing simulation | IAA-013, IAA-020, IAA-021 |
| [IAA-024](IAA-024.md) | Implement daily portfolio valuation job | IAA-020 |
| [IAA-025](IAA-025.md) | Implement investor profile | IAA-006 |
| [IAA-026](IAA-026.md) | Implement externalized tax parameters | IAA-001, IAA-003 |
| [IAA-027](IAA-027.md) | Implement Belka tax calculation for PIT-38 | IAA-013, IAA-015, IAA-026 |
| [IAA-028](IAA-028.md) | Implement foreign dividend tax | IAA-015, IAA-026, IAA-027 |
| [IAA-029](IAA-029.md) | Implement IKE and IKZE contribution limits | IAA-007, IAA-026 |
| [IAA-030](IAA-030.md) | Implement OKI estimate and historical valuation | IAA-024, IAA-026 |
| [IAA-031](IAA-031.md) | Implement investment-wrapper comparison | IAA-022, IAA-027, IAA-029, IAA-030 |
| [IAA-032](IAA-032.md) | Add step-by-step calculation explanations | IAA-003, IAA-013 |
| [IAA-033](IAA-033.md) | Build the Polish PWA application shell | IAA-002, IAA-006 |
| [IAA-034](IAA-034.md) | Implement portfolio overview screens | IAA-020, IAA-021, IAA-033 |
| [IAA-035](IAA-035.md) | Implement import and account management screens | IAA-007, IAA-009, IAA-033 |
| [IAA-036](IAA-036.md) | Implement tax and calculation-result screens | IAA-027, IAA-031, IAA-032, IAA-033 |
| [IAA-037](IAA-037.md) | Implement glossary and concept links | IAA-032 |
| [IAA-038](IAA-038.md) | Implement editable lesson and quiz content | IAA-032, IAA-037 |
| [IAA-039](IAA-039.md) | Implement interactive financial lessons | IAA-022, IAA-031, IAA-038 |
| [IAA-040](IAA-040.md) | Implement LLM provider abstraction | IAA-001, IAA-005 |
| [IAA-041](IAA-041.md) | Integrate Claude and local LLM providers | IAA-040 |
| [IAA-042](IAA-042.md) | Integrate OpenAI and Azure OpenAI providers | IAA-040 |
| [IAA-043](IAA-043.md) | Implement streaming chat and conversation state | IAA-033, IAA-040, IAA-041 |
| [IAA-044](IAA-044.md) | Add deterministic calculation tools for chat | IAA-020, IAA-027, IAA-031, IAA-043 |
| [IAA-045](IAA-045.md) | Add prompt-injection and number-grounding safeguards | IAA-043, IAA-044 |
| [IAA-046](IAA-046.md) | Implement MCP server for local external agents | IAA-020, IAA-027, IAA-031, IAA-032 |
| [IAA-047](IAA-047.md) | Add LLM usage and monthly limits | IAA-040 |
| [IAA-048](IAA-048.md) | Implement assistant quality-test suite | IAA-041, IAA-042, IAA-044 |
| [IAA-049](IAA-049.md) | Implement news and source plugin interface | IAA-001 |
| [IAA-050](IAA-050.md) | Integrate GPW RSS and IR site sources | IAA-049, IAA-020 |
| [IAA-051](IAA-051.md) | Add manual news sources and LLM summaries | IAA-049, IAA-040 |
| [IAA-052](IAA-052.md) | Implement push notification preferences | IAA-006, IAA-033 |
| [IAA-053](IAA-053.md) | Implement tax and portfolio notifications | IAA-024, IAA-029, IAA-052 |
| [IAA-054](IAA-054.md) | Implement backup and restore | IAA-004, IAA-007 |
| [IAA-055](IAA-055.md) | Implement security hardening for remote access | IAA-006, IAA-033 |
| [IAA-056](IAA-056.md) | Implement container deployment and remote access | IAA-002, IAA-055 |
| [IAA-057](IAA-057.md) | Implement PWA offline mode | IAA-033 |
| [IAA-058](IAA-058.md) | Implement accessibility and Polish localization checks | IAA-033 |
| [IAA-059](IAA-059.md) | Add performance and reliability tests | IAA-020, IAA-024, IAA-027 |
| [IAA-060](IAA-060.md) | Publish open-source documentation and sample data | IAA-002, IAA-008, IAA-056 |
