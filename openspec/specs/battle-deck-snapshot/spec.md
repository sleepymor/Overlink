# Battle Deck Snapshot Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Battle deck snapshot
The system SHALL A battle deck snapshot is a validated, detached copy of DeckData for a future match. TryCreate validates every card id against a lookup, checks each count is 1-3, verifies each card's id and faction match the deck declaration, and runs DeckValidator.ValidateCounts. Rejected drafts return false with no snapshot. ToDeckData returns an independent copy so callers cannot mutate the stored snapshot.

#### Scenario: Invalid card rejected
- **WHEN** creating a snapshot with an unknown card id
- **THEN** creation returns false

#### Scenario: Copy is independent
- **WHEN** ToDeckData is called
- **THEN** the returned DeckData is a separate copy

#### Scenario: Faction mismatch rejected
- **WHEN** a card's faction differs from the deck's faction
- **THEN** creation returns false


