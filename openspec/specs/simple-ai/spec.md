# Simple AI Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: AI opponent behaviour
The system SHALL SimpleAI is a deterministic, seeded AI that makes only legal moves through MatchEngine. It passes Upkeep/Draw, plays affordable cards (biggest first), attacks with every Ready unit, then ends the turn. Combat stops before attacking for a block window. The AI fields its whole opening lineup ordered by HP+ATK then cost, never rerolls, and blocks preferring a survivor-killer then the weakest. Attack priority: open Core, then favourable trades, then Activate ability, then random.

#### Scenario: AI fields full lineup
- **WHEN** the AI chooses its opening lineup
- **THEN** it fills every Active socket and never rerolls

#### Scenario: AI attack priority
- **WHEN** the AI attacks
- **THEN** it targets the open Core, then favourable trades, then abilities, then random

#### Scenario: AI stops before combat for block window
- **WHEN** the AI takes its turn
- **THEN** it pauses before Combat to allow defender blocks


