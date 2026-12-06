# Card Data Model Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Card data adapter
The system SHALL CardData is a hand-view adapter for CardInstance: id, title, cost, description, accent color, plus optional Definition and Instance references. Identity is reference-based, never value-based — two physical copies of the same definition must stay distinct objects in the hand's HashSet. No Equals/GetHashCode override exists.

#### Scenario: Reference identity
- **WHEN** two CardData objects wrap the same definition
- **THEN** they are distinct objects

### Requirement: Deck controller
The system SHALL DeckController manages a draw pile (queue) and discard pile (list). Draw dequeues, reshuffling discard when empty; Discard enqueues to discard. Shuffle uses Unity Random. No draw when both piles are empty.

#### Scenario: Reshuffle on empty draw
- **WHEN** drawing with an empty draw pile and non-empty discard
- **THEN** discard reshuffles into the draw pile

### Requirement: Card presentation fixture
The system SHALL CardPresentationFixture is a ScriptableObject holding named face data for preview scenes: display name, cost, ability text, art sprite, faction, rarity, type, atk, hp, shield, id. ToFaceData builds a CardFaceData, setting combat stats only for Units.

#### Scenario: Non-unit has no stats
- **WHEN** building face data for a non-Unit type
- **THEN** atk, hp, and shield are null

### Requirement: Card presentation preview
The system SHALL CardPresentationPreviewScene is a marker for standalone card preview scenes with no auth dependency. It shows a title/header, hint text, and gallery captions naming faction and tier. It is a login bypass — no ProtectedSceneGuard or AuthFlow routing.

#### Scenario: Login bypass
- **WHEN** a preview scene loads
- **THEN** no authentication flow is started


