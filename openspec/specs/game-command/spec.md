# Game Command Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Command types
The system SHALL Commands are DrawCard, PlayCard, Concede, DeclareAttack, DeclareBlock, ActivateAbility, SwitchPosition, PassPhase, EndTurn, Mulligan, RerollLineup, ConfirmLineup, Retreat. Every command carries the player who issued it and its type. ConfirmLineup names one card instance id per Active socket (Core Active plus one per Node); Retreat names an outgoing Active and incoming Bench instance id; Mulligan names hand cards to return to the deck.

#### Scenario: Confirm lineup length
- **WHEN** building a confirm-lineup command
- **THEN** it names Core Active plus one Active per Node instance ids

#### Scenario: Retreat names both units
- **WHEN** building a retreat command
- **THEN** it names the outgoing Active and incoming Bench unit


