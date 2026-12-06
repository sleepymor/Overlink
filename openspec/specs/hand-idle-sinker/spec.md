# Hand Idle Sinker Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Hand idle sinker
The system SHALL HandIdleSinker moves the resting hand down to uncover the deck and discard piles when they sit under the fan's screen footprint. The drop is measured from the piles' visible bottom edge, capped at half the fan's height past which the sink is abandoned. The pile test outranks the band test (pointer over a pile wants the pile; over the fan wants to read a card). Zero displacement means whole. The sink travels exponentially in LateUpdate and retires when disabled.

#### Scenario: Sink cap at half fan
- **WHEN** uncovering a pile needs more than half the fan's height
- **THEN** the sink is abandoned for that frame

#### Scenario: Pile test outranks band
- **WHEN** the pointer is over a pile within the fan band
- **THEN** the hand stays sunk to uncover the pile


