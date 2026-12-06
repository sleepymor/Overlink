# VFX Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: UI bars and counters
The system SHALL UiBar and UiCounter are animated readouts: bars ease fill over 0.35s with a 0.16s ghost delay on decrease and a 0.6s catch-up pulse; counters ease over 0.55s ease-out with an overshoot pop on increase and no animation on same value. Reduced motion snaps them to the end state.

#### Scenario: Same value no animation
- **WHEN** a counter is set to its current value
- **THEN** it does not animate or pop

### Requirement: UI VFX
The system SHALL UiFxButton, UiFxPanel, UiFxBootstrap provide button hover/press/focus/shatter feedback, panel wake (0.96→1 scale over 0.22s with overshoot), and material shaders. UiVfxGate and UiVfxMaterials gate effects behind three accessibility preferences (reduce shake, reduce flash, reduced motion): reduce shake disables movement, reduce flash disables additive brightness, reduced motion disables idle loops and snaps tweens.

#### Scenario: Accessibility gate disables motion
- **WHEN** reduced motion is enabled
- **THEN** tweens snap to end and idle loops stop


