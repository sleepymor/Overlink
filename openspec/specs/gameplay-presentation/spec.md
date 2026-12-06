# Gameplay Presentation Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Board presentation
The system SHALL The board is a pitched, lightly-perspective tabletop of thin cube tiles: one Core battlefield (1 Active + 4 Bench per player) and four corner Nodes (1 Active + 2 Bench per player). Units act only within their own battlefield. The view is read-only—it paints MatchState and never mutates it.

#### Scenario: Five battlefields
- **WHEN** the board is presented
- **THEN** it shows one Core battlefield and four Node battlefields

#### Scenario: Read-only view
- **WHEN** the board paints
- **THEN** it reads MatchState and never mutates it

### Requirement: Board surfaces
The system SHALL Surface skins cover the table, slot tiles (Active/Bench/Protocol, all five battlefields), rank plates, deck/discard piles, Active rims, and Node-to-Core X-link filaments, each with its own albedo tint. Pointer and block marks are code constants (cool vs warm), not skinned surfaces.

#### Scenario: Surface families skinned
- **WHEN** board skins are applied
- **THEN** table, sockets, plates, piles, rims and links each take their family's material

#### Scenario: Pointer marks are code constants
- **WHEN** pointer and block marks are shown
- **THEN** they are cool-versus-warm code colours, not materials

### Requirement: HUD event log
The system SHALL The match event log is screen-space UI in its own overlay canvas, pinned to the screen and crisp at any zoom — it is not geometry on the tabletop. It keeps the four most recent events; older lines scroll off. It is deliberately not interactable: no raycaster, no EventSystem, so it cannot swallow a mouse-down and break card dragging. It receives strings read out of MatchState.EventLog and never touches match state itself.

#### Scenario: Four log lines
- **WHEN** the log paints
- **THEN** it shows the four most recent events

#### Scenario: Log never touches match state
- **WHEN** the log paints
- **THEN** it only reads MatchState.EventLog

### Requirement: Status panels
The system SHALL Turn banner, two player chips (each showing CORE, NP, NODES, HAND, DECK counters), node list, notice line, and result overlay. The chips hang in the near corners — the one region the hand fan does not own. Neither chip is anywhere near a tile: the nearest clickable thing is the near Node Bench rank.

#### Scenario: Player chips show five counters
- **WHEN** a player chip paints
- **THEN** it shows CORE, NP, NODES, HAND, DECK

### Requirement: Floating card preview
The system SHALL A floating card preview reader enlarges a board or discard card in the centre when inspected. It is display-only: the transparent overlay has no raycaster, so card dragging still works behind it.

#### Scenario: Reader does not block drags
- **WHEN** the reader is open
- **THEN** card dragging still works behind it

### Requirement: Pointer interaction on the tabletop
The system SHALL Three pointer jobs take precedence: attack (click a Ready unit, then its target), block (opponent's Combat: click your unit, then the attack it answers), and inspect (click anything to read behind it). Keyboard bindings still work. The input layer owns dialogue state only—it asks the presenter for geometry and GameCoordinator for legality, never mutates MatchState.

#### Scenario: Attack is two clicks
- **WHEN** a player clicks a Ready unit then a target
- **THEN** an attack is offered

#### Scenario: Block is two clicks
- **WHEN** during the opponent's Combat step a player clicks one of their units then the attack it answers
- **THEN** a block is offered

#### Scenario: Inspect reads behind a card
- **WHEN** a player clicks anything on the table
- **THEN** they read what is behind it

### Requirement: Two-click deploy
The system SHALL During the opening lineup the player taps a card in the hand (sets a deploy card), then taps a socket to deploy it there. While a deploy card is set, board clicks go to deploy first and the attack/block/inspect paths sleep. Cleared on deploy, cancel, or a click on anything that is not a legal deploy socket.

#### Scenario: Deploy taps card then socket
- **WHEN** the player taps a hand card then a socket during setup
- **THEN** the card is fielded on that socket

### Requirement: Camera and play slot
The system SHALL The board camera is pitched 52 degrees, so a card parked flat on the tabletop is read at a steep angle and its text is unusable during a resolve. A played card can be flown in front of the match camera rig and held facing the lens instead — it rides every zoom and pan and squares to the screen at any pitch. Distance is measured against the rig's 38-degree field of view.

#### Scenario: Camera pitched 52 degrees
- **WHEN** the board camera is set up
- **THEN** it is pitched 52 degrees

#### Scenario: Played card faces the lens
- **WHEN** a card is flown to the play camera
- **THEN** it holds facing the lens

### Requirement: Presentation verification status
The system SHALL Gameplay presentation (BattlefieldPresenter, BattlefieldHud, BattlefieldInput) has no executing tests at all — not EditMode, not PlayMode. The spec describes implementation only; nothing here is verified behaviour, and a future rule change can move through the presenter without any test catching it.

#### Scenario: No gameplay presentation tests
- **WHEN** gameplay presentation tests are considered
- **THEN** none exist


