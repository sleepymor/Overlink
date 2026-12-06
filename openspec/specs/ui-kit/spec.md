# UI Kit Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: UI kit
The system SHALL UiKit holds shared UI styling: Primary and Accent UI blue, Danger red, and color roles used across buttons, links, text accents, highlights, destructive actions, and concede. These are the authored UI colors referenced by scene UI controllers.

#### Scenario: Color roles defined
- **WHEN** a UI controller needs a brand color
- **THEN** it reads from UiKit


