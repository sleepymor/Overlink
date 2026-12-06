# Combat Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Unit attack
The system SHALL A ready unit in an active slot attacks for one NP during its Combat phase. Only units attack (Relays have no ATK). A core active may strike the opposing core regardless of blockers. A unit attack hits an enemy active or bench sharing its battlefield. Bench cards cannot attack or be attacked until promoted.

#### Scenario: Unit attack costs one NP
- **WHEN** a player's ready unit in an active slot attacks
- **THEN** one NP is spent

#### Scenario: Relay cannot attack
- **WHEN** a Relay in a node active slot attempts to attack
- **THEN** it cannot attack

#### Scenario: Core active strikes core
- **WHEN** a core active attacks the opposing core
- **THEN** the strike lands whether or not a blocker is present

#### Scenario: Unit attack hits same battlefield
- **WHEN** a unit attacks another card
- **THEN** the target shares the attacker's battlefield

### Requirement: Blocking
The system SHALL Blocking is the defender's move during the opponent's Combat phase. An active unit controlled by the defender may block if the engine accepts it; blocked by summoning delay, exhaustion, or the cannot-block flag. A core attack may only be met by a core active; a unit attack only by an active sharing the target's battlefield. One blocker per attacker — an attacker already standing in front of another blocker cannot be targeted again.

#### Scenario: Blocker is active
- **WHEN** a unit attempts to block
- **THEN** it must stand in an active slot

#### Scenario: Exhausted cannot block
- **WHEN** a blocker is exhausted
- **THEN** the block is refused

#### Scenario: Summoning delay cannot block
- **WHEN** a blocker has summoning delay
- **THEN** the block is refused

#### Scenario: Core blocker for core attack
- **WHEN** the opponent attacks the core
- **THEN** only a core active can block

#### Scenario: One blocker per attacker
- **WHEN** an attacker already has a pending blocker
- **THEN** another blocker cannot be nominated for that attacker

### Requirement: Summoning delay
The system SHALL Freshly deployed units arrive Summoned, not Ready, and cannot act until their controller's Upkeep clears the delay. Summoning delay bars attacking and switching position but does not bar blocking.

#### Scenario: Summoned cannot act
- **WHEN** a unit is newly deployed
- **THEN** it cannot attack, switch position, or fire an activate ability

#### Scenario: Upkeep clears delay
- **WHEN** the unit's controller's Upkeep runs
- **THEN** summoning delay is cleared and the unit becomes Ready

### Requirement: Exhaustion
The system SHALL Attacking, retreating, or being made to block leaves a unit Exhausted. Exhausted units cannot act until readied at their controller's next Upkeep. Readied units clear exhaustion and summoning delay at once.

#### Scenario: Act leaves exhausted
- **WHEN** a unit attacks or retreats
- **THEN** it becomes Exhausted

#### Scenario: Ready clears exhaustion
- **WHEN** a unit is readied
- **THEN** it is no longer Exhausted and any summoning delay is cleared

### Requirement: Damage and shield
The system SHALL Attacking units deal their attack stat as damage. Shield absorbs damage first — shield points are consumed one-for-one and any remaining damage applies to HP. Healing restores HP up to the printed maximum plus any node-two core-multiplier bonus. Damage that drives a unit's HP to zero destroys it.

#### Scenario: Shield absorbs first
- **WHEN** a unit with shield takes damage
- **THEN** shield points are consumed before HP

#### Scenario: Heal cap
- **WHEN** a unit is healed above its printed maximum
- **THEN** it stops at its printed maximum plus any node-two bonus

#### Scenario: Zero HP destroys
- **WHEN** a unit's HP reaches zero
- **THEN** it is destroyed

### Requirement: Destruction and core cost
The system SHALL Each core active destroyed by combat or an effect costs its owner exactly one core durability. Destruction is announced once per death with no killer recorded — the batch that follows already carries the damaging event with its source.

#### Scenario: Core active destruction costs one durability
- **WHEN** a player's core active is destroyed by combat or an effect
- **THEN** that player loses one core durability

### Requirement: Promotion
The system SHALL After destruction resolves, an emptied active slot is refilled from its owner's bench: core bench promotes to core active, node bench promotes to that node's active. The first available bench unit moves up. Killing a node's holder does not take the node unless the holder's bench for that node is also empty — the node changes hands only when the socket ends the batch unoccupied.

#### Scenario: Bench promotes to empty active
- **WHEN** an active slot is emptied
- **THEN** a bench unit from the same battlefield moves up

#### Scenario: Node holds until bench is empty
- **WHEN** a node's active holder is killed but its bench still holds a unit
- **THEN** the node does not change hands

### Requirement: Node bonuses
The system SHALL Controlled Node 1 grants +1 ATK and controlled Node 2 grants +1 HP to that player's core active units only. Node 3 (first strike) and Node 4 (draw on kill) are query-time bonuses resolved by the engine and not folded into unit stats.

#### Scenario: Node 1 attack bonus
- **WHEN** a player controls Node 1
- **THEN** their core active units gain +1 ATK

#### Scenario: Node 2 HP bonus
- **WHEN** a player controls Node 2
- **THEN** their core active units gain +1 HP

#### Scenario: Node bonuses are Core Actives only
- **WHEN** Node bonuses are applied
- **THEN** they apply to core active units, not node actives or benched units

### Requirement: Attack and block legality
The system SHALL Before any move exists, the permissible set is computed separately: which of my units may act, what they may hit, and which enemy attacks one of my units could answer. The engine is the sole authority on executing a move, and a refused command returns an opaque result with no enumeration of what would have worked. The click layer lights sockets from this computed set so it never offers a move the engine will ignore.

#### Scenario: Legality is pre-computed
- **WHEN** a front end asks what moves are permissible
- **THEN** the answer is computed without offering a command to the engine

#### Scenario: Refused command is opaque
- **WHEN** a command is refused
- **THEN** it returns an opaque result with no enumeration of what would have worked


