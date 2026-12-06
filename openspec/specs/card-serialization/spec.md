# Card Serialization Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Card JSON wire format
The system SHALL Card definitions serialize to a JSON object with formatVersion (integer, currently 1) and a cards array. Each card object has id, name, faction (token fsti/frti/fpb), rarity, type, cost, atk, hp, shield, keywords (array of strings), abilityText, designNote, flavourText, effects (array of effect descriptors), and artPath. Unknown keys are skipped on parse; known keys with missing values are treated as null. Unsupported formatVersion (above 1) throws.

#### Scenario: Format version gate
- **WHEN** parsing card JSON with formatVersion above 1
- **THEN** parsing throws an unsupported-version error

### Requirement: Faction token mapping
The system SHALL Faction tokens are fsti, frti, fpb, mapping to the FSTI, FRTI, and FPB factions respectively. Token-to-faction and faction-to-token conversion are exact inverses; unknown tokens fail to parse.

#### Scenario: Token round-trips
- **WHEN** converting a faction to its token and back
- **THEN** the original faction is recovered

### Requirement: Card composition summary
The system SHALL Composition reports total card count and per-rarity and per-faction counts. It is computed by scanning cards, dropping null entries, and switching on each card's rarity and faction.

#### Scenario: Null cards dropped
- **WHEN** computing composition from a list with null entries
- **THEN** null entries are not counted


