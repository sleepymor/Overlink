# Collection and Gacha Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Collection grid
The system SHALL The collection grid lays cards out as one tile per unique library + catalog card, with Cards/Decks tabs. Filters and sort are available, with reason-specific empty states. Owned vs unowned presentation shows "UNKNOWN SIGNAL" + dimming for unowned cards and an owned count badge. The detail panel includes duplicate count and "crafting not available" for missing cards. Rolling owned/fragment/deck-size readouts show collection progress.

#### Scenario: Owned vs unowned presentation
- **WHEN** a card is unowned
- **THEN** it shows "UNKNOWN SIGNAL" and is dimmed

### Requirement: Filters and sort
The system SHALL The collection grid supports type/faction/rarity/ownership filters and catalog/name/rarity sort. Empty states are reason-specific (no matches for the active filter, empty collection, etc.).

#### Scenario: Filter empty state
- **WHEN** a filter matches no cards
- **THEN** a reason-specific empty state is shown

### Requirement: Detail panel
The system SHALL The card detail panel shows duplicate count and "crafting not available" for missing cards.

#### Scenario: Crafting not available
- **WHEN** a missing card's detail panel is opened
- **THEN** it shows "crafting not available"

### Requirement: Progress persistence
The system SHALL Collection progress (cards, fragments, loyalty) persists — cloud when ready, local fallback otherwise. The reveal cursor resets while cards/fragments/loyalty survive.

#### Scenario: Progress survives reveal reset
- **WHEN** a reveal sequence completes
- **THEN** the reveal cursor resets but cards, fragments, and loyalty survive

### Requirement: Shared deck records
The system SHALL Collection progress shares deck records with the deck builder. Battle decks are marked. Drafts are refused if invalid.

#### Scenario: Deck shared with builder
- **WHEN** a deck is saved in the collection
- **THEN** it is visible to the deck builder

### Requirement: Pack opening
The system SHALL A single pack contains 5 cards; a ten-pack contains 10×5 = 50 cards. Duplicates convert to Data Fragments. Rarity-scaled reveal motion includes flash/rings/rays/particle bursts. Swipe/Space/Enter/submit/button inputs open packs, with a reduced-motion path. Queue strip shows progress/status text, and an auto-opening summary appears.

#### Scenario: Ten pack card count
- **WHEN** a ten-pack is opened
- **THEN** it contains 50 cards

#### Scenario: Duplicate to fragments
- **WHEN** a duplicate card is opened
- **THEN** it converts to Data Fragments

### Requirement: Loyalty
The system SHALL Loyalty: +1 per pack, +10 per ten-pack, free pack per 100, non-advancing bonus packs.

#### Scenario: Loyalty per pack
- **WHEN** a single pack is opened
- **THEN** loyalty increases by 1

### Requirement: Signal Credits gating
The system SHALL Signal Credits gate purchases in the signed-in flow. A derived offline demo balance exists for unsigned play.

#### Scenario: Signal Credits gate
- **WHEN** the player is signed in
- **THEN** Signal Credits are used for gacha purchases

### Requirement: Planned but unimplemented features
The system SHALL The following are planned but NOT implemented: premium currency, real-money bundles, crafting, duplicate protection, pity, ten-pack Epic-or-better guarantee, signature variants, player-facing rarity rates, loyalty inbox. Only Signal Credits (or the offline demo balance), packs, Data Fragments and loyalty progress exist. Pack cards are drawn uniformly from the whole library on the client; any guarantee or pity would have to be enforced outside this repository's client code.

#### Scenario: Planned features not implemented
- **WHEN** the gacha catalog is examined
- **THEN** premium currency, crafting, pity, and related monetisation features are absent


