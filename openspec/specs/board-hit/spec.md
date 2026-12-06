# Board Hit Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Board hit types
The system SHALL BoardHit describes what a pointer landed on: Socket, Protocol, Plate, DeckPile, DiscardPile, PlayerCore, OpponentCore. It carries owner, slot coordinates, the card standing there, and the tile. It is a description, not a verdict — legality (attack, deploy, block) is decided separately by GameCoordinator. Describe() produces a short human name (DECK, DISCARD, YOUR CORE, NODE N, etc.) for reader titles and rejection notices.

#### Scenario: Hit describes itself
- **WHEN** a pointer lands on the opponent's core
- **THEN** Describe returns "OPPONENT CORE"


