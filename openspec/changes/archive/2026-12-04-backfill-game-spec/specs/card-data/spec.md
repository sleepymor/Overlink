# Spec Delta

## Purpose

Derived from the code on 2026-12-04. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## ADDED Requirements

### Requirement: Card identity
The system SHALL Every card definition carries an id, name, faction, rarity, type, cost, attack, HP, shield, keywords, ability text, design note, flavour text, effects, and art path. The id must match card_<faction>_<nnn> (faction token fsti, frti, or fpb, then three digits). Ids are unique across the pool, and the id's faction token must agree with the card's faction field. Name, faction, rarity, and type are all required and must be defined values.

#### Scenario: Id format
- **WHEN** a card definition is validated against the pool
- **THEN** its id matches card_<faction>_<nnn> and its id faction token agrees with its faction

#### Scenario: Id uniqueness
- **WHEN** two card definitions share an id in the pool
- **THEN** validation reports the id as not unique

#### Scenario: Required fields missing
- **WHEN** name, faction, rarity, or type is absent or undefined
- **THEN** validation reports an error

### Requirement: Cost range
The system SHALL Card cost is between 0 and 10 NP inclusive. Negative or over-ten cost is an error.

#### Scenario: Cost ceiling
- **WHEN** a card's cost is below 0 or above 10
- **THEN** validation reports an error

### Requirement: Combat stats
The system SHALL Attack, HP, and shield cannot be negative. A Unit must have attack above zero, HP above zero, or at least one effect. Any non-Unit card (Ability, Relay, Protocol) must not have combat stats — any attack, HP, or shield on such a card is an error.

#### Scenario: Negative stats refused
- **WHEN** a card has negative attack, HP, or shield
- **THEN** validation reports an error

#### Scenario: Unit needs presence
- **WHEN** a Unit has no attack, no HP, and no effects
- **THEN** validation reports an error

#### Scenario: Non-unit combat stats refused
- **WHEN** an Ability, Relay, or Protocol carries attack, HP, or shield
- **THEN** validation reports an error

### Requirement: Rarity
The system SHALL Rarity is one of Common, Rare, Epic, Legendary. The library pools exactly 150 cards: 75 Common, 45 Rare, 22 Epic, 8 Legendary — 50 cards per faction.

#### Scenario: Pool budget
- **WHEN** the card pool is composed
- **THEN** it totals 150 cards split 75/45/22/8 across rarity and 50 per faction

### Requirement: Keywords
The system SHALL Keywords are Piercing, FirstStrike, Lifesteal, Draw, AoE, CannotBlock, Activate, Deploy, Fast, Shield, Heal, SummoningDelay, Persistent, Exhaust, Repair, Counter. A card's keyword list may be empty.

#### Scenario: Keyword list may be empty
- **WHEN** a card carries no keywords
- **THEN** validation accepts it

### Requirement: Effect vocabulary
The system SHALL Effects resolve from one of sixteen types (DealDamage, DealAoEDamage, Heal, Draw, GainNP, Buff, Debuff, GrantShield, Destroy, Summon, Move, Exhaust, AddKeyword, SwitchPosition, PreventBlock, Repair, plus AoE variants). Buff/Debuff apply attack/HP deltas; duration is recorded but not tracked per turn.

#### Scenario: Effect types bounded
- **WHEN** an effect descriptor is authored
- **THEN** its type is one of the sixteen supported types

#### Scenario: Duration not tracked per turn
- **WHEN** a Buff or Debuff carries a non-instant duration
- **THEN** the modifier is applied permanently and its duration is only recorded

#### Scenario: AddKeyword not resolvable
- **WHEN** an AddKeyword effect resolves
- **THEN** it is logged as unresolvable because the schema carries no keyword payload

### Requirement: Effect targeting
The system SHALL Targets are Self, Commander, EnemyCommander, AlliedActive, EnemyActive, AllAlliedActive, AllEnemyActive, Node, EnemyNode, Deck, Discard, Hand. Commander and enemy-commander targets carry no unit payload; zone targets (deck, discard, hand) carry no unit payload. Unit-targeting effects resolve onto allied or enemy core actives, all allied or enemy core actives, own node units, or enemy node units.

#### Scenario: Unit targets resolved
- **WHEN** a unit-targeting effect resolves
- **THEN** targets come from core actives, node units, or the equivalent enemy sets

#### Scenario: Commander and zone targets carry no units
- **WHEN** an effect targets Commander, EnemyCommander, Deck, Discard, or Hand
- **THEN** it resolves no unit payload

### Requirement: Damage and destroy
The system SHALL DealDamage and DealAoEDamage apply damage to each resolved target, consuming shield first and applying the remainder to HP; shield-less core actives transfer ten percent of damage rounded up to their controller's core. Destroy marks a unit dead; destruction is announced once per death by the board's collection pass, not by the effect itself.

#### Scenario: Shield consumed first
- **WHEN** damage strikes a shielded unit
- **THEN** shield points are consumed before HP

#### Scenario: Core transfer
- **WHEN** damage strikes a shield-less core active
- **THEN** ten percent of the damage rounded up transfers to its controller's core

#### Scenario: Destroy announced once
- **WHEN** an effect destroys a unit
- **THEN** the destruction is announced by the board's collection pass, not by the effect

### Requirement: Draw and NP gain
The system SHALL Draw draws cards from the deck, reshuffling discard when the deck is empty. GainNP adds NP up to the player's node-based cap (thirty to forty NP).

#### Scenario: Draw respects deck exhaustion
- **WHEN** a draw effect runs and the deck is empty
- **THEN** discard reshuffles and drawing continues

#### Scenario: NP capped
- **WHEN** NP gain would exceed the player's cap
- **THEN** it stops at the cap

### Requirement: Buff, debuff, shield
The system SHALL Buff adds attack and HP; Debuff subtracts attack and HP, floored at zero. GrantShield adds shield points that absorb future damage one-for-one. Healing restores HP up to printed maximum plus any node-two HP bonus.

#### Scenario: Stat changes floored at zero
- **WHEN** a debuff would take attack or HP below zero
- **THEN** it stops at zero

#### Scenario: Shield absorbs one for one
- **WHEN** a unit has shield and takes damage
- **THEN** each shield point absorbs one damage

### Requirement: Summon
The system SHALL Summon creates a Unit or Relay from a ReferenceId and places it in the first free legal slot on the summoner's own half of the board. An empty ReferenceId, an unknown id, a non-Unit/Relay definition, or a full board skips the summon and logs it instead of throwing. Move relocates one unit from bench to active or active to bench on the same half, never onto the opponent's side.

#### Scenario: Summon needs a resolvable Unit or Relay
- **WHEN** a Summon effect resolves
- **THEN** its ReferenceId names a Unit or Relay and a free slot exists on the summoner's half

#### Scenario: Failed summon is logged
- **WHEN** a Summon cannot place its card
- **THEN** it is skipped and logged rather than throwing

#### Scenario: Move stays on own half
- **WHEN** a Move effect relocates a unit
- **THEN** it never relocates onto the opponent's half

### Requirement: Exhaust and prevent block
The system SHALL Exhaust marks a unit exhausted. PreventBlock sets the cannot-be-blocked flag on a target for the current combat; it is cleared at the owner's Upkeep and is a combat-duration flag, not a stat.

#### Scenario: PreventBlock is combat duration
- **WHEN** PreventBlock is applied
- **THEN** it lasts until the target's controller's next Upkeep

### Requirement: Repair
The system SHALL Repair restores core durability, capped at three points per repair by CardValidator.MaxRepairAmount, and never above the starting core maximum. The validator permits Repair only against Self or Commander targets, so repair always resolves as core repair.

#### Scenario: Repair cap
- **WHEN** a Repair effect resolves
- **THEN** it restores at most three core durability

#### Scenario: Repair target restricted
- **WHEN** a Repair effect targets anything other than Self or Commander
- **THEN** validation rejects the target

### Requirement: Trigger timing
The system SHALL Ability effects resolve on play, then the card is discarded. A Unit or Relay with the Deploy keyword resolves its effects on deployment. A non-Deploy Unit's effects are not auto-triggered and wait for an explicit trigger keyword. Protocol effects resolve on play; Upkeep-triggered protocols are not evaluated each turn.

#### Scenario: Ability resolves on play then discards
- **WHEN** an Ability is played
- **THEN** its effects resolve and it is discarded

#### Scenario: Deploy resolves on deployment
- **WHEN** a Deploy Unit or Relay enters play
- **THEN** its effects resolve

#### Scenario: Non-Deploy unit waits
- **WHEN** a Unit without Deploy enters play
- **THEN** its effects do not auto-resolve

#### Scenario: Upkeep-triggered protocols not evaluated
- **WHEN** a Protocol with an Upkeep trigger is in play
- **THEN** its trigger is not evaluated each turn

