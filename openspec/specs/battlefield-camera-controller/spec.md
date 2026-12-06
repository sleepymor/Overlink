# Battlefield Camera Controller Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Battlefield camera controller
The system SHALL The camera rig frames the pitched tabletop with zoom, bird's-eye crane past the ceiling, and pan. It is view-only: it never touches match state, and the left mouse button is free for card dragging. Zoom past maxDistance lifts toward bird's-eye rather than retreating. Pan slack scales with board size. Public controls are unit-testable without simulating input.

#### Scenario: Zoom past ceiling cranes
- **WHEN** zooming out past maxDistance
- **THEN** the camera lifts toward bird's-eye instead of retreating

#### Scenario: View only
- **WHEN** the camera rig runs
- **THEN** it never mutates match state


