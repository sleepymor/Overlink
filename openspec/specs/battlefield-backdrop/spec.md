# Battlefield Backdrop Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Battlefield backdrop
The system SHALL The backdrop is a flat sky image parented to the main camera at the far plane, rendered on its own culling layer so the board draws over it by depth testing. It scales to cover the screen at its depth (CSS background-size: cover) and refits on screen resize. A missing layer, sprite, or camera disables it and leaves a solid background.

#### Scenario: Missing layer disables
- **WHEN** the Backdrop layer does not exist
- **THEN** the backdrop disables and the board keeps a solid background


