# Match Rules Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Match phase order
The system SHALL A match advances through six phases in fixed order: Upkeep, Draw, Main, Combat, End, Cleanup, then hands to the opponent whose turn begins again at Upkeep. The clean phase switches the active player and increments the turn number only when control returns to the first player. Match start through setup opens on the active player's first Upkeep with no prior turn having run; match start direct deals opening hands and runs the active player's first Upkeep immediately.

#### Scenario: Phase order advances
- **WHEN** a turn is underway and each phase completes
- **THEN** the next phase runs in order Upkeep, Draw, Main, Combat, End, Cleanup, then the opponent's Upkeep

#### Scenario: Turn number increments
- **WHEN** control passes from the second player back to the first
- **THEN** the turn number increases by one

### Requirement: Setup and opening lineup
The system SHALL A match may open through lineup setup: both decks load and shuffle, and each player is offered five units costing at most three NP, searched for in deck order. Nothing is playable while setup runs. On confirmation, unfielded cards return to their decks, both players draw five-card opening hands, the coin winner's Upkeep runs, and every fielded unit begins Ready.

#### Scenario: Offer cost ceiling
- **WHEN** the opening offer is dealt from a deck
- **THEN** only units costing at most three NP enter the offer

#### Scenario: Unfielded cards return
- **WHEN** setup closes and cards were offered but not fielded
- **THEN** they are returned to their decks and reshuffled

#### Scenario: Opening hand size
- **WHEN** setup closes
- **THEN** both players draw five cards into their opening hand

#### Scenario: Opening units are Ready
- **WHEN** a unit is fielded from the opening lineup
- **THEN** it starts Ready and can act immediately

### Requirement: Coin flip
The system SHALL The opening match decides who moves first with a coin flip during setup. The flip is idempotent: calling it again returns the same winner instead of re-tossing. The coin winner takes the first Upkeep; the coin loser starts the match with one bonus NP as compensation for going second. Outside setup there is no first turn left to decide and the flip is refused rather than defaulting.

#### Scenario: Flip is idempotent
- **WHEN** the coin has already been flipped during setup
- **THEN** a second flip returns the same winner

#### Scenario: Second player bonus
- **WHEN** setup closes after a coin flip
- **THEN** the coin loser starts with one bonus NP

### Requirement: NP income and cap
The system SHALL At the start of the active player's Upkeep every unit readies and the active player gains NP: four base NP plus one per node they control uncontested, up to a cap of thirty NP with no nodes, rising by one per controlled node up to a cap of forty NP at three or more nodes. Unspent NP carries over between turns. The second player's bonus NP is applied once before the match starts.

#### Scenario: Upkeep grants base plus node NP
- **WHEN** the active player's Upkeep runs
- **THEN** they gain four base NP plus one per controlled node

#### Scenario: NP cap scales with nodes
- **WHEN** a player controls zero nodes
- **THEN** their NP cap is thirty

#### Scenario: NP cap at three nodes
- **WHEN** a player controls three or more nodes
- **THEN** their NP cap is forty

#### Scenario: NP carries over
- **WHEN** a turn ends with unspent NP
- **THEN** that NP remains available on the player's next turn

### Requirement: Card draw
The system SHALL Draws one card at the start of each turn after the first. The opening hand already covers the first round, so the very first turn skips its draw. When the deck is empty its discard reshuffles into a new deck. Deck-out is a loss only when the player cannot draw during Draw and holds no cards in hand.

#### Scenario: First turn skips draw
- **WHEN** Turn Number is one
- **THEN** no card is drawn

#### Scenario: Later turns draw one card
- **WHEN** the Draw phase runs after Turn Number one
- **THEN** one card is drawn

#### Scenario: Deck reshuffles discard
- **WHEN** the deck is empty when a card is drawn
- **THEN** the discard pile reshuffles into the deck

#### Scenario: Deck-out loss
- **WHEN** a player cannot draw and holds no cards in hand during Draw
- **THEN** that player loses

### Requirement: Victory by core destruction
The system SHALL A player wins when the opponent's core durability reaches zero. Each player's core starts at twenty durability and cannot exceed that maximum through repair. When both cores are destroyed in the same atomic batch, the active player wins rather than the match drawing — the only victory path with no tiebreak.

#### Scenario: Core destruction wins
- **WHEN** an opponent's core durability reaches zero
- **THEN** the player wins by core destruction

#### Scenario: Repair cap
- **WHEN** core durability is repaired above its starting maximum
- **THEN** it stops at the starting maximum

#### Scenario: Batch tiebreak
- **WHEN** both cores are destroyed in the same atomic batch
- **THEN** the active player wins

### Requirement: Node domination
The system SHALL Controlling three of the four nodes at the start of a player's Upkeep wins immediately. Control means occupying a node's active socket while the opponent holds neither. Both-held nodes are contested and count for neither. Turn one is exempt; a partial opening lineup can leave nodes open to first-upkeep domination.

#### Scenario: Three uncontested nodes wins
- **WHEN** a player's Upkeep starts and they control three or more nodes
- **THEN** that player wins by node domination

#### Scenario: Contested node counts for neither
- **WHEN** both players occupy the same node's active socket
- **THEN** neither player controls that node

#### Scenario: Turn one exemption
- **WHEN** Turn Number is one
- **THEN** node domination cannot fire

### Requirement: Concession
The system SHALL Either player may concede at any time, ending the match immediately regardless of phase or turn. The conceding player loses and the opponent wins; concession is a single player's decision and can never be satisfied by both sides at once, so it carries no active-player tiebreak.

#### Scenario: Concession ends match
- **WHEN** a player concedes at any phase
- **THEN** that player loses immediately and the opponent wins

### Requirement: Core damage transfer
The system SHALL When a core active unit with no shield takes damage, ten percent of that damage rounded up transfers to its controller's core as durability loss. Only core actives transfer; actives at a node do not. A core active that still had shield standing when the damage landed does not transfer.

#### Scenario: Transfer without shield
- **WHEN** a core active with zero shield takes damage
- **THEN** ten percent of the damage rounded up transfers to its controller's core

#### Scenario: Shield blocks transfer
- **WHEN** a core active with shield takes damage
- **THEN** no damage transfers to the core

#### Scenario: Node actives do not transfer
- **WHEN** a node active takes damage
- **THEN** no damage transfers to any core

### Requirement: Core active destruction costs durability
The system SHALL Each core active unit destroyed — by combat or by an effect — costs its owner exactly one core durability, separately from any direct-core or transferred loss.

#### Scenario: Core active destroyed costs durability
- **WHEN** a player's core active unit is destroyed
- **THEN** that player loses one core durability

### Requirement: Retreat
The system SHALL During their own Combat phase a unit's controller may retreat: an active unit trades places with one of its owner's bench units in the same battlefield for one NP, and both end the exchange Exhausted. Retreat requires the outgoing unit able to act, neither side under summoning delay, the incoming card genuinely benched, and the player able to pay the NP cost.

#### Scenario: Retreat costs one NP
- **WHEN** a player retreats an active unit
- **THEN** one NP is spent

#### Scenario: Both units end exhausted
- **WHEN** a retreat completes
- **THEN** both units are Exhausted

#### Scenario: Same battlefield only
- **WHEN** a retreat is considered
- **THEN** the bench unit must be in the same battlefield (Core Core, or the same Node)

#### Scenario: Summoning delay bars retreat
- **WHEN** either side of a retreat has summoning delay
- **THEN** the retreat is refused

### Requirement: Match local identifiers
The system SHALL Card instances carry globally unique identifiers within a match so shuffles, deck-out races, and hands replay identically when seeded. The random stream is shared between both players' shuffles and the coin flip, so a replay depends only on the seed and the order operations happened in.

#### Scenario: Seeded replay
- **WHEN** a match is run with the same seed and the same command order
- **THEN** it replays identically


