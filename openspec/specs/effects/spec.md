# Effects Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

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

### Requirement: Effect resolution order
The system SHALL Every effect on a card resolves in source order. After the batch, destruction and promotion settle once so promotion order stays stable across multi-effect cards.

#### Scenario: Source order
- **WHEN** a card has multiple effects
- **THEN** they resolve in source order

#### Scenario: One settlement pass
- **WHEN** a batch empties slots
- **THEN** destruction and promotion settle once at the end

### Requirement: Damage
The system SHALL Damage effects apply damage to each resolved target, consuming shield first and applying the remainder to HP. Shield-less core actives transfer ten percent of damage rounded up to their controller's core. Each target is logged as damaged.

#### Scenario: Shield first then HP
- **WHEN** damage strikes a shielded unit
- **THEN** shield is consumed before HP

#### Scenario: Core transfer
- **WHEN** damage strikes a shield-less core active
- **THEN** ten percent rounded up transfers to its controller's core

### Requirement: Healing
The system SHALL Healing restores HP up to the printed maximum plus any node-two HP bonus. Healing a destroyed unit does nothing.

#### Scenario: Heal cap
- **WHEN** healing would exceed printed HP plus node-two bonus
- **THEN** it stops at that cap

#### Scenario: Destroyed unit not healed
- **WHEN** healing targets a destroyed unit
- **THEN** nothing happens

### Requirement: Draw and NP gain
The system SHALL Draw draws cards from the controller's deck, reshuffling discard when empty. GainNP adds NP up to the controller's node-based cap.

#### Scenario: Draw reshuffles
- **WHEN** a draw runs and the deck is empty
- **THEN** discard reshuffles and drawing continues

#### Scenario: NP capped
- **WHEN** NP gain exceeds the node-based cap
- **THEN** it stops at the cap

### Requirement: Buff and debuff
The system SHALL Buff applies attack and HP deltas; Debuff applies negative deltas. Attack and HP are floored at zero. Non-instant durations are recorded but not tracked per turn — the modifier is applied permanently.

#### Scenario: Stat floored at zero
- **WHEN** a debuff would take attack or HP below zero
- **THEN** it stops at zero

#### Scenario: Duration not tracked
- **WHEN** a buff carries a non-instant duration
- **THEN** the modifier applies permanently and only its duration is recorded

### Requirement: Shield
The system SHALL GrantShield adds shield points that absorb future damage one-for-one.

#### Scenario: Shield absorbs one for one
- **WHEN** a shielded unit takes damage
- **THEN** each shield point absorbs one damage

### Requirement: Destroy
The system SHALL Destroy marks a unit dead and bypasses shield. The destruction is announced once by the board's collection pass, not by the effect itself.

#### Scenario: Destroy bypasses shield
- **WHEN** Destroy targets a shielded unit
- **THEN** it is destroyed regardless of shield

### Requirement: Summon
The system SHALL Summon creates a Unit or Relay from a ReferenceId and places it in the first free legal slot on the summoner's own half. An empty ReferenceId, unknown id, non-Unit/Relay definition, or full board skips and logs instead of throwing.

#### Scenario: Summon skipped on failure
- **WHEN** a Summon cannot place its card
- **THEN** it is logged and skipped rather than throwing

### Requirement: Move
The system SHALL Move relocates one unit from bench to active or active to bench on the same half, never onto the opponent's side.

#### Scenario: Move stays on own half
- **WHEN** a Move effect resolves
- **THEN** it never relocates onto the opponent's half

### Requirement: Exhaust and prevent block
The system SHALL Exhaust marks a unit exhausted. PreventBlock sets the cannot-be-blocked flag on a target for the current combat, cleared at the owner's Upkeep.

#### Scenario: PreventBlock cleared at Upkeep
- **WHEN** PreventBlock is applied
- **THEN** it clears at the target's controller's next Upkeep

### Requirement: Repair
The system SHALL Repair restores core durability, capped at three points per repair, never above the starting core maximum. Repair targets Self or Commander only and always resolves as core repair.

#### Scenario: Repair capped at three
- **WHEN** a Repair effect resolves
- **THEN** it restores at most three core durability

### Requirement: AddKeyword not resolvable
The system SHALL AddKeyword is logged as not resolvable because the effect schema carries no keyword payload. The ReferenceId field exists but cannot name which keyword to grant.

#### Scenario: AddKeyword unresolvable
- **WHEN** an AddKeyword effect resolves
- **THEN** it is logged as not resolvable


