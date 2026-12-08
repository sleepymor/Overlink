# Cloud Progression Delta (proposed 2026-12-07)

## ADDED Requirements

### Requirement: Server-write-only paid progression
Balances and payment fulfillment receipts SHALL have a server-write-only authoritative source. Client-writable legacy data SHALL NOT override that source after migration. Existing eligible test accounts SHALL retain their balance and progression through a one-time migration, and old clients SHALL be prevented from using unprotected mutation paths before checkout is enabled.

#### Scenario: Modified client writes a balance
- **WHEN** a client attempts to change its authoritative Signal Credits balance or fulfillment receipt directly
- **THEN** access is denied and subsequent cloud responses retain the server value

#### Scenario: Retry migration
- **WHEN** an eligible account's migration is retried after completion
- **THEN** existing balance and progression are preserved without repeating a credit grant or importing later legacy edits

### Requirement: Automatic independent Sandbox onboarding
Authenticated players SHALL initialize progression automatically in the test environment without buyer approval or Top Up. Gameplay SHALL NOT require payment storage, merchant secrets or webhook availability. Payment calls SHALL initialize the caller's ledger and route separately. Existing progression and receipts SHALL be preserved.

#### Scenario: Player without payment scene
- **WHEN** a player calls existing starter or gameplay APIs without payment storage/configuration or a Top Up scene
- **THEN** missing progression is initialized automatically and ordinary play remains available without payment setup

#### Scenario: Interrupted initialization
- **WHEN** initialization is retried after only some required records were initialized
- **THEN** existing records are preserved and missing records are completed without resetting balances, collections, decks, or payment receipts

#### Scenario: Test-only initialization limitation
- **WHEN** initial data is created automatically
- **THEN** initialization uses a process-local gate without claiming cross-instance create-if-absent safety, while subsequent progression mutations retain conditional read-time write locks

### Requirement: Atomic credit grant and receipt
A fulfillment's balance increase and durable deduplication receipt SHALL commit together. Overflow or invalid grant amounts SHALL leave both unchanged and flag the order for intervention. Receipts SHALL remain sufficient to reject payment replays after routine history trimming or service restarts.

#### Scenario: Interrupted grant
- **WHEN** fulfillment stops around the commit boundary and is retried
- **THEN** the outcome is either no committed grant or one grant with its receipt, never a grant without replay protection

#### Scenario: Balance would overflow
- **WHEN** adding an otherwise valid payment grant exceeds the supported balance range
- **THEN** no partial update occurs and the paid order remains recoverable for operator resolution

### Requirement: Conflict-safe progression mutation
Concurrent operations that modify the shared progression state SHALL preserve each accepted operation exactly once, including top-ups, pack purchases, starter grants, deck changes, pack openings, match updates, and migrations. Conflicts SHALL retry from current authoritative state or fail without partial success. Stale state SHALL NOT erase a payment receipt or restore spent credits.

#### Scenario: Purchase races top-up
- **WHEN** a valid pack purchase and verified top-up commit concurrently
- **THEN** the resulting balance reflects both the accepted purchase cost and one top-up grant, with their corresponding outcomes retained

#### Scenario: Deck save races top-up
- **WHEN** a stale deck-save request overlaps payment fulfillment
- **THEN** the accepted deck change cannot overwrite the new balance or fulfillment receipt

### Requirement: Authorized fulfillment boundary
The system SHALL permit payment grants only through verified backend fulfillment. A player SHALL NOT fulfill an order by supplying a payment-success flag, arbitrary player ID, or arbitrary credit amount. Authorized workers SHALL only fulfill stored orders belonging to their configured project and environment.

#### Scenario: Player calls grant endpoint
- **WHEN** a player invokes a backend fulfillment operation directly
- **THEN** the call is denied and the balance is unchanged
