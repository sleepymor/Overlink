# Match Deck Builder Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Starter deck builder
The system SHALL Builds a legal 30-card single-faction match deck from the pool: cards of the faction are taken in registered order, up to 3 copies each, cycling through the pool until 30 cards are reached. An empty faction source yields an empty deck.

#### Scenario: 30 cards max 3 copies
- **WHEN** building a starter deck
- **THEN** it contains 30 cards with at most 3 copies of any card

#### Scenario: Empty faction yields empty deck
- **WHEN** the pool has no cards of the faction
- **THEN** the deck is empty


