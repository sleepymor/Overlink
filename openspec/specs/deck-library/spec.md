# Deck Library Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Deck library
The system SHALL DeckLibrary is the saved-deck storage: deck index (semicolon-separated ids), per-deck name/data keys, active deck id, battle deck id, sequence counter, and migration flags. It has no validation — decks can be partial drafts. CloudPlayerDataService sets itself as the backend on ready and syncs all mutations to Cloud Code. Legacy offline pack/deck keys are purged on cloud load.

#### Scenario: No validation in library
- **WHEN** a deck is saved to the library
- **THEN** it is not validated


