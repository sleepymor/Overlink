# Featured Card Picker Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Featured card selection
The system SHALL Picks one featured card index from a count using a supplied random-below function. Count must be positive and the random function must return a value in [0, count). The picker also maps each faction to its short token (FSTI/FRTI/FPB) and full name.

#### Scenario: Random index in range
- **WHEN** picking an index from a count
- **THEN** the result is between 0 and count-1

#### Scenario: Invalid count throws
- **WHEN** count is zero or negative
- **THEN** picking throws

#### Scenario: Faction token and name
- **WHEN** mapping a faction to its short token and full name
- **THEN** FSTI/FRTI/FPB and the full institute names are returned


