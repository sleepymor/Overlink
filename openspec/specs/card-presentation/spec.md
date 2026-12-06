# Card Presentation Specification

## Purpose

Derived from the code on 2026-12-04. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Card frame canvas
The system SHALL Every card frame is authored on the same 832 x 1216 portrait canvas, so every tier keeps that aspect. Card face views select the per-tier inner art window instead of resizing the card; the root size never varies by tier.

#### Scenario: Canvas aspect fixed
- **WHEN** card frames are authored
- **THEN** every tier uses the 832 x 1216 portrait canvas

### Requirement: Two card lanes
The system SHALL Cards exist in two lanes: interactive hand cards (solid, raycast-picked, with a box collider sized to the card footprint) and tabletop board cards (no collider, parked in a caller-owned sorting lane, decoration on top of a socket). Board clicks resolve geometrically against the socket; a board card with a collider would put a solid slab in front of its socket and steal clicks meant for an attack or a retreat.

#### Scenario: Hand cards are solid
- **WHEN** a card is built for the hand
- **THEN** it has a box collider sized to its footprint

#### Scenario: Board cards have no collider
- **WHEN** a card is built for the tabletop
- **THEN** it has no box collider

### Requirement: Fan layout
The system SHALL The hand arranges its cards as an overlapping arched and yawed fan — the in-match hand — or as an uncrowded gallery grid (collection preview, one card per cell, no overlap or rotation). Fan cards are rolled about their own middle or folded onto a single rivet; the pivoted form makes every neighbouring pair congruent so overlap is identical along the row. The row centres squeeze when the hand passes a maximum span instead of walking off the table.

#### Scenario: Fan arc and yaw
- **WHEN** cards fan
- **THEN** they arch and yaw into an overlapping row

#### Scenario: Gallery grid
- **WHEN** the gallery layout is active
- **THEN** cards sit one per cell with no overlap

#### Scenario: Span squeeze
- **WHEN** the hand passes its maximum span
- **THEN** spacing closes up instead of the row walking off the table

### Requirement: Hand motion
The system SHALL A drawn card starts small at the deck pile and tweens into its slot over 0.38 seconds ease-out. Layout passes tween over 0.28 seconds. Hover lifts a card by 0.45 units, scales it to 1.12x, and moves it along the hand's depth axis over 0.12 seconds. A held card (hold to zoom, 0.35 seconds) scales to 1.85x and rides the topmost sorting slice so no neighbour cuts across its art. Inspect pulls a card aside on its own depth plane.

#### Scenario: Draw tween
- **WHEN** a card is drawn
- **THEN** it starts small at the deck pile and eases into its slot over 0.38 seconds

#### Scenario: Hover lifts and scales
- **WHEN** a card is hovered
- **THEN** it lifts 0.45 units, scales to 1.12x, and moves along the depth axis

#### Scenario: Hold to zoom
- **WHEN** a card is held still for 0.35 seconds
- **THEN** it magnifies to 1.85x on the topmost slice

#### Scenario: Layout tween
- **WHEN** the hand relays out
- **THEN** cards tween into place over 0.28 seconds

### Requirement: Pointer interaction
The system SHALL Cards are raycast-picked. Holding starts hold-to-zoom; past a 14-pixel drag threshold starts a drag. Release above the play line offers play to an external resolver (the hand never decides cost or legality). Drop on a board socket nominates instead—no NP, no engine call.

#### Scenario: Drag threshold
- **WHEN** the pointer moves past 14 pixels after press
- **THEN** a drag begins

#### Scenario: Play decided externally
- **WHEN** a card is released above the play line
- **THEN** an external resolver decides cost and legality

#### Scenario: Nomination spends nothing
- **WHEN** a dragged card is dropped on a board socket
- **THEN** it is nominated: no NP spent, no engine consulted, no discard

### Requirement: Played card presentation
The system SHALL Optionally a played card flies in front of the match camera rig and holds facing the lens (the board is pitched 52 degrees so a flat card on the tabletop is unreadable), then flies to the discard pile after a hold of 0.45 seconds plus resolve duration. The card occupies its own play sorting slice while presented.

#### Scenario: Played card faces the lens
- **WHEN** a card is played with a camera parent set
- **THEN** it flies in front of the camera and squares to the lens

#### Scenario: Played card hold time
- **WHEN** a played card holds before discard
- **THEN** it holds 0.45 seconds plus resolve duration

### Requirement: Card refresh
The system SHALL A hand card's face was read once at creation and nothing afterwards changes it. A tabletop card is re-projected from its bound data on every repaint pass — an equality guard means it only repaints when the projection has actually moved — so the board shows live numbers without either view keeping a second copy of the card's appearance. The frame template is keyed on type and rarity, both immutable on the definition, so a refresh can never need a different border.

#### Scenario: Tabletop card repaints live
- **WHEN** a tabletop card's underlying numbers change
- **THEN** its face re-projects on the next repaint pass

### Requirement: Shade and face down
The system SHALL A colour multiplier over the whole face channels spent, summoned-this-step, and not-yet-a-body nominations, and the flash a just-hit card runs through. Cards can show the shared card back in place of the face (opponent hand, deck pile) — the back sits on the same plane as the face.

#### Scenario: Shade channels state
- **WHEN** a card is shaded
- **THEN** the multiplier covers its whole face

#### Scenario: Face down shows back
- **WHEN** a card is face down
- **THEN** the shared card back replaces the face on the same plane

### Requirement: Idle sink
The system SHALL The whole hand can be asked to sink toward the bottom of the frame by a viewport fraction, travelled exponentially in LateUpdate with a 0.18-second time constant. The sink follows a target handed to it by the match layer's idle sinker; a scene with no sinker keeps zero displacement. A hand rooted off the shipped camera rig should not be sunk by anything that has not checked its axes.

#### Scenario: Hand sinks on request
- **WHEN** an idle sink target is set
- **THEN** the hand travels toward it exponentially over 0.18 seconds

### Requirement: Sorting
The system SHALL Overlapping cards need one slice of global sorting space per card, stride 100, so labels and frames do not bleed across neighbours. A lifted card clears the hand on the focus slice. Resting order decides which card covers which; focused cards keep their raised slice until released.

#### Scenario: Sorting slices per card
- **WHEN** cards overlap
- **THEN** each occupies its own slice of the global sorting space

### Requirement: Presentation verification status
The system SHALL These presentation behaviours are asserted by a PlayMode suite (CardAssetTests, CardHandTests) that has never executed in CI. The spec describes implementation, not verified behaviour — the suite's expectations are unrun and must not be treated as evidence.

#### Scenario: PlayMode suite unrun
- **WHEN** the hand and card presentation tests are considered
- **THEN** they have never executed in CI


