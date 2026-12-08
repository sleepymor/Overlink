# Top-up Navigation Delta

## Purpose

Provide a discoverable route from Signal Credits to an authored top-up screen consistent with Overlink's existing interface.

Proposed on 2026-12-07 from user decisions and source inspection; not implemented or a backfill of shipped behavior.

## ADDED Requirements

### Requirement: Signal Credit top-up shortcut
The game SHALL show an actionable `+` button beside the Signal Credits balance in Signal Bay. It SHALL open Top Up without starting a pack purchase. The shortcut SHALL NOT imply that Data Fragments can be purchased.

#### Scenario: Open from Signal Bay
- **WHEN** the player activates the `+` beside Signal Credits
- **THEN** Top Up opens and no pack purchase is submitted

#### Scenario: Fragment display remains unchanged
- **WHEN** the player views the collection's Data Fragments readout
- **THEN** it does not offer a paid-fragment shortcut

### Requirement: Registered scene and return navigation
Top Up SHALL be included in Windows and WebGL builds and SHALL return to the launching screen through Back. Direct entry without a launching screen SHALL use Signal Bay as the fallback. Leaving Top Up SHALL NOT cancel an already-created payment order.

#### Scenario: Return to caller
- **WHEN** the player opens Top Up from Signal Bay and presses Back
- **THEN** Signal Bay opens without creating or canceling an order

#### Scenario: Direct scene entry
- **WHEN** Top Up was entered without return context and Back is activated
- **THEN** Signal Bay opens

### Requirement: Consistent accessible top-up presentation
Top Up SHALL use the existing tactical UI's typography, credit icon, panel and button treatment. Package values, confirmation, sandbox notice, and order status SHALL remain legible without overlap at supported aspect ratios. Purchases, confirmation, status checks, and Back SHALL support pointer and keyboard navigation with visible focus.

#### Scenario: Keyboard purchase selection
- **WHEN** a keyboard user navigates the package list and activates a package
- **THEN** focus remains visible and the confirmation identifies the selected package

#### Scenario: Narrower supported display
- **WHEN** the game is displayed at a supported narrower aspect ratio
- **THEN** all packages and navigation remain reachable without clipped price or total-credit text
