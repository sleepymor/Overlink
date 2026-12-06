# Game Coordinator Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Match orchestration
The system SHALL GameCoordinator ties HandController, MatchEngine, and SimpleAI together. MatchState is authoritative; the hand is a pure view. A drag only requests a play — it never mutates state. Offline matches load a legal battle deck or build a starter deck; online matches exchange decks through Cloud Player Data Service and Relay. Setup opens with a lineup offer, a coin flip before lineups, and closes on confirmation. Domain reload restarts the match via a serialized boot flag.

#### Scenario: Offline starter deck
- **WHEN** no owned battle deck is selected offline
- **THEN** a starter deck is built for the faction

#### Scenario: Domain reload restarts match
- **WHEN** match state is lost to domain reload
- **THEN** the match reinitializes from the boot flag

### Requirement: Keyboard controls
The system SHALL 1-5 attack from Core/Node actives, P passes phase, E ends turn, L logs state, Q concedes. Concede is legal on either player's turn; phase controls are gated to the active player's turn.

#### Scenario: Concede ungated
- **WHEN** the concede key is pressed on the opponent's turn
- **THEN** concession is still accepted

### Requirement: Opening lineup picker
The system SHALL The player nominates one offered Unit per Active socket (Core then Nodes 1-4), leaving sockets empty with 0. Nominations are takeable-back until confirmation; nothing is spent and the engine is not consulted during nomination. Reroll buys a fresh offer at an escalating NP price and drops all nominations. Confirm submits the whole array at once; partial lineups are legal.

#### Scenario: Nomination takeable back
- **WHEN** a nominated card is clicked again during setup
- **THEN** it returns to the offer and the socket is empty

#### Scenario: Reroll drops nominations
- **WHEN** a reroll is purchased
- **THEN** all nominations are cleared


