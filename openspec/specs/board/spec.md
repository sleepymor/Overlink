# Board Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Battlefield layout
The system SHALL A board has one Core battlefield per player: one Core Active slot in front and four Core Bench slots behind, plus one Protocol slot. There are four contested Nodes; each Node has one Active slot and two Bench slots per player. Each side owns its own Node sockets — a board can only see one half of a Node, so whether a Node is held uncontested is a question about two boards.

#### Scenario: Core battlefield shape
- **WHEN** a board is laid out
- **THEN** it has one Core Active slot, four Core Bench slots, and one Protocol slot per player

#### Scenario: Node battlefield shape
- **WHEN** a board is laid out
- **THEN** each of the four Nodes has one Active slot and two Bench slots per player

### Requirement: Slot hosting
The system SHALL Units may occupy Core Active, Core Bench, Node Active, or Node Bench slots. Relays may occupy Node Active or Node Bench slots but never Core slots. Protocols occupy only the single Protocol slot. Nothing else may occupy any slot.

#### Scenario: Units host in any combat slot
- **WHEN** a Unit is placed
- **THEN** it may occupy Core Active, Core Bench, Node Active, or Node Bench

#### Scenario: Relays host only on Nodes
- **WHEN** a Relay is placed
- **THEN** it may occupy Node Active or Node Bench slots only

#### Scenario: Protocols host only in Protocol slot
- **WHEN** a Protocol is placed
- **THEN** it occupies the single Protocol slot

### Requirement: Free slot selection
The system SHALL A card placed on a board finds the first free legal slot: Units fill Core Active first, then each Node Active in order, then Core Bench, then Node Benches. Relays and units fill Node slots and Node Benches after Core Actives are taken. Nothing is placed when the board is full.

#### Scenario: Units spread across battlefields
- **WHEN** units are placed on a fresh board
- **THEN** they fill Core Active, then each Node Active, then Core Bench, then Node Benches

### Requirement: Node control
The system SHALL A player holds a Node only where they occupy its Active socket and the opponent occupies neither. A Node both sides hold is contested and pays nothing to either. Controlled means uncontested occupation: both sides fielding every Node Active means both count zero controlled Nodes. Node control shifts when Actives die or are promoted.

#### Scenario: Contested node counts for neither
- **WHEN** both players occupy the same Node's Active socket
- **THEN** neither player controls that Node

#### Scenario: Control shifts on death or promotion
- **WHEN** a Node Active dies or is promoted
- **THEN** Node control for that Node is recomputed

### Requirement: Core active definition
The system SHALL Every occupied Core Active slot's unit is that player's "Active" group — what Relay and Protocol support effects mean when they refer to "Core Actives".

#### Scenario: Core Actives group
- **WHEN** an effect refers to Core Actives
- **THEN** it means every occupied Core Active unit belonging to that player


