# Match Feedback Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Match feedback
The system SHALL MatchFeedback is a view-only feedback director: camera trauma, impact flash, and slot bursts layered over resolved events. It never mutates MatchState or time scale. Trauma decays exponentially; flash fades; both are scaled by player preferences (reduce shake, reduce flash, flash intensity). Deploy/attack/block/damage/destroyed/core-impact/turn-change each add calibrated trauma and flash. Slot bursts are short overlay quads on a socket face.

#### Scenario: Feedback respects preferences
- **WHEN** reduce shake is enabled
- **THEN** camera trauma is reduced to 35%

#### Scenario: Camera untouched with controller
- **WHEN** a BattlefieldCameraController exists on the camera
- **THEN** feedback does not move the camera directly


