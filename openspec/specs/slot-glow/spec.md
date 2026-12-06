# Slot Glow Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Slot glow
The system SHALL SlotGlow draws short-lived overlay quads on socket faces: Flash (bright pulse that fades) and Scan (band crossing once). Both use the Overlink/SlotGlow additive shader, black at rest. Pulses are destroyed when they end. Reduce-flash preference cuts strength to 35%. Nothing glows at rest; each call starts one pulse and the presenter ticks the list.

#### Scenario: Reduce flash dims
- **WHEN** reduce flash is enabled
- **THEN** glow strength is 35% of normal


