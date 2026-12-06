# Spec Delta

## Purpose

Derived from the code on 2026-12-04. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## ADDED Requirements

### Requirement: Collection screen structure

The system SHALL The collection screen SHALL present a Cards tab and a Decks tab. The Cards tab SHALL show one tile for every unique card in the card library, plus any authored catalog entry the library does not already contain, and SHALL NOT list the same card twice when ids collide.

#### Scenario: Cards tab lists each card once

- **WHEN** the player opens the collection screen on the Cards tab
- **THEN** the grid shows one tile per unique card, merging the library and the authored catalog without duplicate entries

#### Scenario: Decks tab lists saved decks

- **WHEN** the player selects the Decks tab
- **THEN** the card grid is hidden and the saved deck list is shown

### Requirement: Collection filters and sort

The system SHALL The collection screen SHALL provide cycling filters for card type, faction, rarity and ownership (all, owned, missing), and a sort cycle of catalog order, name and rarity. Applying a filter or sort SHALL rebuild the grid, and an empty result SHALL show a message naming the reason.

#### Scenario: Ownership filter hides owned cards

- **WHEN** the player cycles ownership to MISSING
- **THEN** only cards with zero owned copies remain in the grid

#### Scenario: Empty result explains itself

- **WHEN** the active filters match no cards
- **THEN** the grid is empty and the empty message says no cards match the current filters

### Requirement: Owned versus unowned display

The system SHALL An owned card tile SHALL show its real name and full card face, with a visible count badge when at least one copy is owned. An unowned card tile SHALL show the label UNKNOWN SIGNAL and a dimmed card face, while still appearing in the grid unless the ownership filter hides it.

#### Scenario: Unowned card is masked

- **WHEN** a card has zero owned copies and is shown in the grid
- **THEN** its tile reads UNKNOWN SIGNAL and its card face is dimmed

#### Scenario: Owned card shows its count

- **WHEN** a card has one or more owned copies
- **THEN** its tile shows the real card name and a badge with the owned count

### Requirement: Card detail panel

The system SHALL Selecting a tile SHALL update the detail panel. An owned card SHALL show its name, owned badge, duplicate count, rarity, type and faction, deploy cost, unit combat stats and rules text. A missing card SHALL show UNKNOWN SIGNAL and state that a crafting path is not yet available.

#### Scenario: Detail follows selection

- **WHEN** the player selects a card tile
- **THEN** the detail panel shows that card's ownership, identity and rules information

#### Scenario: Missing card detail is honest

- **WHEN** the selected card has zero owned copies
- **THEN** the detail title reads UNKNOWN SIGNAL and the ownership line says crafting is not available

### Requirement: Rolling collection readouts

The system SHALL The collection screen SHALL show rolling readouts for owned unique cards, Data Fragments and active deck size, each easing from zero to its current value on entry. A refresh that does not change a readout's value SHALL leave that readout still.

#### Scenario: Counters roll up on entry

- **WHEN** the collection screen opens
- **THEN** the owned, fragment and deck-size readouts animate from zero to their current values

#### Scenario: Unchanged value does not re-animate

- **WHEN** a filter change leaves the owned unique count unchanged
- **THEN** the owned readout stays at its current value without replaying the roll

### Requirement: Collection progress persistence

The system SHALL Ownership, fragment balance and saved decks SHALL persist across screens and sessions, using the signed-in cloud state when it is ready and a local fallback otherwise. Leaving a pack reveal SHALL clear only the reveal cursor so the next entry starts face down, while owned cards, fragments and loyalty progress survive.

#### Scenario: Leaving reveal keeps collection progress

- **WHEN** the player leaves a pack reveal and returns to it later
- **THEN** the cards start face down again but owned cards, fragments and loyalty progress are unchanged

#### Scenario: Progress survives a restart

- **WHEN** the player relaunches the game
- **THEN** owned counts, fragments and saved decks are restored from the available store

### Requirement: Shared deck records

The system SHALL The collection screen SHALL read and write the same saved deck records as the deck builder. The Decks tab SHALL list every saved deck with its size, legality and battle marker, allow a legal deck to be marked for battle, and refuse a draft. The deck card view SHALL list one entry per unique card in the active deck.

- **NOTE** A helper for an in-deck copies badge exists but is never invoked, so per-card copy counts are not shown on the deck tiles.

#### Scenario: Collection and deck builder agree

- **WHEN** a deck is saved in the deck builder
- **THEN** the collection screen lists that same deck and its cards

#### Scenario: Draft cannot be marked for battle

- **WHEN** the player tries to mark an illegal draft deck for battle
- **THEN** the request is refused and the deck stays unmarked

### Requirement: Pack opening grants cards

The system SHALL The gacha shop SHALL offer a single pack and a ten-pack. Opening a single pack SHALL resolve five cards; opening a ten-pack SHALL resolve ten packs of five, fifty cards total, as a fresh resolution that is not reused from a previous visit.

#### Scenario: Single pack yields five cards

- **WHEN** the player opens a single pack
- **THEN** the reveal contains exactly five cards

#### Scenario: Ten-pack yields fifty cards

- **WHEN** the player opens a ten-pack
- **THEN** the reveal contains ten groups of five cards, fifty in total

### Requirement: Duplicate conversion

The system SHALL When pack cards are committed, every card SHALL increase its owned count. A card already owned before the current resolution, or repeated earlier in it, SHALL count as a duplicate and award its rarity's Data Fragment value, while a new card SHALL be presented as added to the collection.

#### Scenario: Duplicate awards fragments

- **WHEN** a resolved card was already owned before the current pack
- **THEN** its ownership increases by one and its Data Fragment value is added to the balance

#### Scenario: New card is marked as new

- **WHEN** a resolved card was not owned and is not repeated in the pack
- **THEN** the reveal marks it as a new card added to the collection

### Requirement: Pack reveal motion

The system SHALL A pack reveal SHALL flip cards one at a time: the back rotates away, the face appears after ninety degrees, the card rides a sine lift and lands with an overshoot scale, then settles to full brightness. Rarity SHALL scale the motion and layered effects, from a restrained common flip up to a legendary reveal with a wider lift, roll, flash, rings, rays and a denser particle burst.

#### Scenario: Card flips and lands

- **WHEN** the player reveals the next card
- **THEN** the back rotates away, the face appears past halfway, and the card lands with a brief overshoot before settling

#### Scenario: Rarity changes the intensity

- **WHEN** a legendary card is revealed compared with a common card
- **THEN** the legendary card uses a longer, stronger lift, a roll, rings, rays and a larger particle burst, while the common card uses a restrained flip

### Requirement: Reveal input and reduced motion

The system SHALL A pack reveal SHALL accept an upward swipe, Space, Enter, the submit action, a Reveal Next button and a Reveal Remaining button. When reduced motion is enabled, cards SHALL reveal immediately without flip, hover or burst effects, and the instruction text SHALL switch to the reduced-motion wording.

#### Scenario: Swipe reveals the next card

- **WHEN** the player swipes upward past the threshold on the reveal surface
- **THEN** the next card is revealed as if the Reveal Next button were pressed

#### Scenario: Reduced motion skips animation

- **WHEN** reduced motion is enabled and the player reveals a card
- **THEN** the face appears immediately with no flip, hover or particle burst

### Requirement: Reveal progress, queue and summary

The system SHALL The reveal SHALL show progress and collection readouts, a pack header and a status line. A resolution larger than one pack SHALL show a queue strip with sealed, open and done states. On completion the summary SHALL open automatically and group each pack with every card marked new or duplicate, plus the loyalty totals.

#### Scenario: Multi-pack queue shows pack state

- **WHEN** a ten-pack reveal starts
- **THEN** the queue strip shows one capsule per pack, marking the current pack open and later packs sealed

#### Scenario: Summary opens on completion

- **WHEN** the final card of a resolution is revealed
- **THEN** the summary opens and lists each pack boundary with its cards and their new or duplicate results

### Requirement: Loyalty counter and bonus packs

The system SHALL Each purchased pack SHALL advance the loyalty counter by one, so a ten-pack advances it by ten. Every one hundred purchased packs SHALL grant one free bonus pack, which SHALL NOT advance the counter. The shop and reveal SHALL display lifetime progress toward the threshold and any bonus packs granted.

#### Scenario: Ten-pack advances loyalty by ten

- **WHEN** the player opens a ten-pack
- **THEN** the loyalty counter advances by ten purchased packs

#### Scenario: Threshold grants a bonus pack

- **WHEN** a purchase crosses a multiple of one hundred purchased packs
- **THEN** one free bonus pack is granted per threshold crossed and the reveal includes those bonus cards

### Requirement: Planned but unimplemented features

The system SHALL The following are planned but NOT implemented: premium currency, real-money bundles, crafting, duplicate protection, pity, ten-pack Epic-or-better guarantee, signature variants, player-facing rarity rates, loyalty inbox. Only Signal Credits/demo balance, packs, Data Fragments and loyalty progress exist.

- **NOTE** Pack cards are drawn uniformly from the whole library on the client; any guarantee or pity would have to be enforced outside this repository's client code.

#### Scenario: Planned systems stay absent

- **WHEN** the player opens the gacha shop and the collection screen
- **THEN** no premium currency, crafting action, rarity rate table, pity meter or reward inbox is offered

