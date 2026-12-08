# Midtrans Sandbox Payments Delta

## Purpose

Create and fulfill Midtrans Sandbox payments securely, including durable delivery and recovery when the game is not running.

Proposed on 2026-12-07 from user decisions, source inspection, and Midtrans integration documentation; not implemented behavior.

## ADDED Requirements

### Requirement: Server-controlled checkout creation
The backend SHALL derive package value, price, currency, player ownership, merchant, and environment from trusted configuration and authentication. Retrying the same purchase request SHALL recover the same logical order. Reusing its identifier for a different package SHALL be rejected. Secret keys SHALL never be distributed to the game or payment-return page.

#### Scenario: Client price tampering
- **WHEN** a client supplies an unknown package or attempts to override the price or credit grant
- **THEN** checkout is rejected or ignores untrusted overrides and uses only the approved package values

#### Scenario: Lost checkout response
- **WHEN** checkout creation succeeded but the client retries after losing the response
- **THEN** the same logical order is recovered without creating another chargeable order

#### Scenario: Concurrent first order
- **WHEN** two requests attempt the first order for a provisioned account
- **THEN** insertion uses the existing private ledger's write lock, conflicting requests retry from current state, and neither request can overwrite a committed order through initial-key creation

### Requirement: Hosted Sandbox checkout
The game SHALL open the order's HTTPS Midtrans Sandbox hosted checkout on Windows and WebGL. Checkout addresses SHALL be restricted to the expected Sandbox host and path. Browser restrictions SHALL produce a user-activated retry/open action rather than a false purchase-success message.

#### Scenario: Browser blocks automatic opening
- **WHEN** WebGL cannot open checkout after asynchronous order creation
- **THEN** the game offers an explicit Open payment action for the existing order

### Requirement: Backend payment verification
Before granting credits, the backend SHALL authenticate the notification and obtain authoritative status from Midtrans. Order, merchant, environment, IDR currency, and exact expected amount SHALL match the stored order. Only settlement, or card capture with accepted fraud status, SHALL qualify. Pending, challenged, denied, canceled, expired, refunded, and unknown states SHALL NOT trigger a new grant.

#### Scenario: Valid payment
- **WHEN** verified Midtrans status is settlement for the expected merchant, order, environment, currency, and amount
- **THEN** the order becomes eligible for its stored total-credit grant

#### Scenario: Challenged capture
- **WHEN** card capture has a challenged or rejected fraud status
- **THEN** no credits are granted

#### Scenario: Invalid notification or mismatched payment
- **WHEN** a notification fails authentication or verified amount, merchant, currency, order, or environment does not match
- **THEN** the request cannot grant credits and a redacted diagnostic identifies the failure

### Requirement: Idempotent durable fulfillment
Every paid order SHALL grant its total at most once. Fulfillment SHALL survive duplicate, concurrent, delayed, and out-of-order notifications and a lost response after commit. An older pending notification SHALL NOT downgrade a fulfilled order. A verified refund or chargeback SHALL be recorded for operator review without a new grant or automatic negative balance.

#### Scenario: Duplicate after response loss
- **WHEN** credits were committed but the caller lost the response and retries
- **THEN** fulfillment reports the existing receipt without adding credits again

#### Scenario: Late pending event
- **WHEN** a pending notification arrives after fulfillment
- **THEN** the fulfilled state and credit grant remain unchanged

#### Scenario: Post-payment reversal
- **WHEN** Midtrans verifies a refund or chargeback after fulfillment
- **THEN** the reversal is recorded and flagged for operator review without another grant or automatic credit subtraction

### Requirement: Public webhook and offline recovery
A deployed public HTTPS endpoint SHALL receive Midtrans notifications while the game is closed. Valid events SHALL be durably retained before acknowledgment, then retried with bounded backoff until processed or flagged for intervention. Status reconciliation SHALL recover missed notifications. The service SHALL expose a non-sensitive health check and redacted order-level failure diagnostics.

#### Scenario: Fulfillment backend unavailable
- **WHEN** an authentic notification arrives while fulfillment is unavailable
- **THEN** it remains recoverable in durable storage and is retried without requiring a player session

#### Scenario: Notification never arrives
- **WHEN** reconciliation finds an outstanding order that Midtrans confirms as paid
- **THEN** it invokes the same verified idempotent fulfillment flow

### Requirement: Sandbox-only deployment and isolation
Payment endpoints, merchant keys, order records, and grants SHALL be bound to an explicitly configured test environment. Missing or mismatched configuration SHALL disable checkout and fulfillment. Production player data SHALL NOT receive Sandbox credits. Deployment assets SHALL describe HTTPS setup, secrets, notification and return URLs, migrations, health checks, reconciliation, and rollback.

#### Scenario: Production environment attempts Sandbox top-up
- **WHEN** checkout or fulfillment runs against a production or unapproved environment
- **THEN** it fails closed without creating an order or modifying a balance

#### Scenario: Missing Server Key
- **WHEN** a required backend secret is absent
- **THEN** readiness fails and checkout is unavailable without exposing secret values
