# Signal Credit Top-up Delta

## Purpose

Let authenticated players acquire the approved Signal Credit packages through recoverable Sandbox checkout without adding a new currency.

Proposed on 2026-12-07 from user decisions and source inspection; not implemented or a backfill of shipped behavior.

## ADDED Requirements

### Requirement: Approved Signal Credit package catalog
The system SHALL offer exactly the six packages in the following scenario table. Each package SHALL display IDR price, base credits, bonus credits, and total credits. A verified payment SHALL grant the total. Data Fragments SHALL NOT be sold, and package values SHALL come from the backend catalog.

#### Scenario: Display approved packages
- **WHEN** the package catalog loads successfully
- **THEN** the offered packages are exactly:

  | Price (IDR) | Base | Bonus | Total |
  | ---: | ---: | ---: | ---: |
  | 15,000 | 60 | 0 | 60 |
  | 75,000 | 300 | 15 | 315 |
  | 150,000 | 600 | 60 | 660 |
  | 300,000 | 1,200 | 180 | 1,380 |
  | 750,000 | 3,000 | 600 | 3,600 |
  | 1,500,000 | 6,000 | 1,500 | 7,500 |

#### Scenario: No bonus on smallest package
- **WHEN** a verified Rp15,000 order is fulfilled
- **THEN** the account receives exactly 60 Signal Credits

### Requirement: Explicit Sandbox purchase confirmation
Before checkout is created, the player SHALL confirm the package's price, base, bonus, total, and receiving account. Top Up and confirmation SHALL visibly state that this is Midtrans Sandbox and no real money is charged. Dismissing confirmation SHALL NOT create an order.

#### Scenario: Confirm bonus package
- **WHEN** the player selects the Rp300,000 package
- **THEN** confirmation shows 1,200 base, 180 bonus, 1,380 total, the account identity, and the Sandbox notice

#### Scenario: Dismiss confirmation
- **WHEN** the player dismisses confirmation
- **THEN** no checkout order is created

### Requirement: Authenticated cloud-only checkout
Order creation and order access SHALL require an authenticated account in the configured test environment. Offline/demo play SHALL NOT create orders or receive payment grants. An unavailable catalog or backend SHALL disable purchase with a clear retry message rather than simulating success.

#### Scenario: Offline attempt
- **WHEN** an offline player enters Top Up
- **THEN** sign-in is required and purchase is disabled

#### Scenario: Backend unavailable
- **WHEN** catalog loading or order creation fails
- **THEN** the game explains the failure and offers retry without changing the balance

### Requirement: Recoverable account-bound payment orders
Players SHALL be able to see their recent orders, resume eligible unpaid checkout, and request a status check after restarting. Pending, denied, canceled, expired, verification-delayed, paid-awaiting-credit, and fulfilled states SHALL be distinguishable. Closing checkout SHALL NOT be treated as a canceled payment. Another account SHALL NOT access the order.

#### Scenario: Restart while payment is pending
- **WHEN** the same account restarts and opens Top Up with an eligible pending order
- **THEN** the order and its Resume payment and Check status actions are restored from the backend

#### Scenario: Switch account during checkout
- **WHEN** the signed-in account changes before an asynchronous checkout response completes
- **THEN** the old account's response cannot open checkout or update the new account's balance

### Requirement: Authoritative balance refresh
The UI SHALL show the account's cloud Signal Credits balance and refresh it after fulfillment. A checkout redirect or browser callback SHALL NOT add credits locally. Top-up grants SHALL NOT change Data Fragments, pack entitlements, purchased-pack count, or pack-purchase loyalty progress.

#### Scenario: Browser reports success before verification
- **WHEN** checkout reports success but server verification has not completed
- **THEN** the game shows verification pending without increasing the balance

#### Scenario: Completed top-up
- **WHEN** a verified Rp75,000 order is fulfilled
- **THEN** the refreshed balance includes exactly 315 additional Signal Credits and pack-purchase loyalty is unchanged
