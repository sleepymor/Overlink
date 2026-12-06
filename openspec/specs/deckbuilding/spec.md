# Deckbuilding Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Deck size
The system SHALL Constructed decks contain between 30 and 40 cards inclusive. Below thirty or above forty is an error.

#### Scenario: Size bounds
- **WHEN** a deck is validated
- **THEN** it must contain 30 to 40 cards

### Requirement: Copy limit
The system SHALL No card may appear more than three times in a deck. A fourth copy of any card is an error.

#### Scenario: Max three copies
- **WHEN** a deck contains four copies of one card
- **THEN** validation reports an error

### Requirement: Single faction
The system SHALL A deck may contain cards of only one faction. Mixing factions is an error.

#### Scenario: Mixed factions refused
- **WHEN** a deck contains more than one faction
- **THEN** validation reports an error

### Requirement: Deck serialization
The system SHALL Decks are stored as DeckData: a version number, the deck's faction as a token (fsti/frti/fpb), and a card-id-to-count map where each count is 1 to 3. Serialization writes JSON manually because Unity's JsonUtility does not handle dictionaries; deserialization parses the same shape and returns null on malformed input without throwing.

#### Scenario: Deck data round-trips
- **WHEN** a deck is serialized and deserialized
- **THEN** version, faction, and card counts survive

#### Scenario: Malformed deck data returns null
- **WHEN** deck JSON is malformed
- **THEN** deserialization returns null without throwing

### Requirement: Deck validation entry points
The system SHALL Decks can be validated as a flat list where each entry is one copy of a card, or as counts per card id resolved through a lookup function. Counts must be positive, every id must resolve, copy limits and size bounds apply to the resolved totals, and the single-faction rule applies across resolved copies. Null decks and null entries are errors.

#### Scenario: Null deck is an error
- **WHEN** validation receives a null deck
- **THEN** it reports an error

#### Scenario: Null entry is an error
- **WHEN** a deck list contains a null entry
- **THEN** validation reports an error

#### Scenario: Resolved totals apply
- **WHEN** counts per id are validated
- **THEN** size, copy limits, and faction rules apply to the resolved card totals

### Requirement: Deck library persistence
The system SHALL Saved decks live in a shared deck library. The deck builder and the binder share one deck store; the binder deliberately does not validate, so a deck can be grown as a partial draft and validated only when the builder saves it.

#### Scenario: One deck store
- **WHEN** both the builder and the binder save decks
- **THEN** they share one deck store

#### Scenario: Binder does not validate
- **WHEN** the binder saves a deck
- **THEN** it does not run validation


