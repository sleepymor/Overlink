# Deck Builder Controller Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Deck builder controller
The system SHALL DeckbuilderController builds its whole UI at runtime (no authored prefab layout) and saves into the shared DeckLibrary. New deck UI should extend this screen rather than adding a second one. The binder deliberately does not validate — decks can be grown as partial drafts; validation is the builder's save gate (DeckValidator). CloudPlayerDataService syncs deck creates/saves/deletes to Cloud Code.

#### Scenario: Single deck builder screen
- **WHEN** deck UI is needed
- **THEN** it extends DeckbuilderController, not a second screen


