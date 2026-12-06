# Match View Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Match view snapshot
The system SHALL A match view snapshot is detached presentation data sent to guests, not a rules state. It captures NP, core durability, deck/hand/discard/offer counts, board cards, lineup state, phase, turn, result, and setup state. Player indices keep host-side meaning; the viewer's own hand and offer are visible, the opponent's are redacted. Deck identities, opponent hand identities, randomness, and event logs are never captured. The coin flip is hidden until both lineups are confirmed.

#### Scenario: Opponent hand redacted
- **WHEN** a guest view is built for the opponent
- **THEN** the opponent's hand and offer are empty

#### Scenario: Coin hidden during setup
- **WHEN** setup is in progress
- **THEN** the coin flip result is not revealed

### Requirement: Guest view wire encoding
The system SHALL Guest views encode to a binary payload with version byte 2, bounded at 16KB. Strings are length-prefixed with a 1-byte length and capped at 128 bytes. Card instance ids must be positive and unique across the snapshot. Board slot coordinates are validated against legal slot ranges; duplicate slots are rejected. Encoding requires a redacted guest view (viewer Opponent, two players, empty player hand/offer).

#### Scenario: Payload size bound
- **WHEN** encoding a snapshot above 16KB
- **THEN** encoding throws

#### Scenario: Duplicate instance id rejected
- **WHEN** decoding a snapshot with a repeated card instance id
- **THEN** decoding fails

### Requirement: Guest view receiver
The system SHALL The receiver accepts the first view for a seat, then only strictly newer revisions. Revision gaps are allowed — a full snapshot supersedes missed intermediate views. A view for the wrong viewer or a non-increasing revision is rejected.

#### Scenario: Newer revision accepted
- **WHEN** a newer revision arrives for the same viewer
- **THEN** it replaces the current view


