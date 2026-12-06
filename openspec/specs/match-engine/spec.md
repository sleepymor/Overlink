# Match Engine Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Match engine command execution
The system SHALL The match engine executes commands against MatchState through one entry point. During setup only RerollLineup, ConfirmLineup, and Concede are honoured; nothing else is playable. Outside setup, blocking and conceding are the only non-active-player commands. Each command validates phase, affordability, target legality, and unit state before mutating state; rejected commands return an opaque result. PassPhase advances phases and clears pending blocks. EndTurn hands over.

#### Scenario: Setup-only commands
- **WHEN** setup is in progress
- **THEN** only reroll, confirm lineup, and concede are accepted

#### Scenario: Direct core strike
- **WHEN** a Core Active attacks with no target declared
- **THEN** the opponent loses exactly 1 durability

#### Scenario: Pending blocks cleared
- **WHEN** Combat phase is left
- **THEN** all pending block declarations are dropped

#### Scenario: Summoning delay bars switch
- **WHEN** a unit under summoning delay attempts to switch position
- **THEN** it is refused


