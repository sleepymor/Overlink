# Card Presentation Core Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Card face rendering
The system SHALL CardFaceView paints one card face from CardFaceData: art clipped into a measured window (Standard) or edge-to-edge (Legendary full art), frame sprite from CardFrameCatalog, labels in measured pixel zones on the 832x1216 canvas, and a whole-face colour multiplier for spent/summoned/nominated/hit states. Every layer is co-planar at z=0; sorting is by per-card baseline offset. Labels use shrink-to-fit for multi-line text and horizontal squeeze for single-line plates.

#### Scenario: Full art is unmasked
- **WHEN** a Legendary full-art card is painted
- **THEN** art fills the canvas and no mask is applied

#### Scenario: Co-planar layers
- **WHEN** a card face is built
- **THEN** every layer sits on z=0 and depth offsets are never used

### Requirement: Card face data
The system SHALL CardFaceData is an immutable presentation projection: id, display name, type, faction, rarity, cost, art sprite, optional atk/hp/shield, and ability text. SameAs compares every field exactly (ReferenceEquals for art sprite) so a re-bind only happens when something actually changed — a card never shows last turn's stats while its owner believes them current.

#### Scenario: Exact equality
- **WHEN** two face data instances share every field
- **THEN** SameAs returns true

### Requirement: Card frame catalog
The system SHALL CardFrameCatalog maps (type, faction, rarity) to a frame sprite, with a neutral fallback. A missing key logs a warning and returns the fallback; HasExactlyOne reports whether exactly one entry matches a key.

#### Scenario: Missing key uses fallback
- **WHEN** a frame key has no entry
- **THEN** the neutral fallback sprite is returned

### Requirement: Card template catalog
The system SHALL CardTemplateCatalog maps (type, rarity) to a CardFaceView prefab, with a neutral fallback. A missing key logs a warning and returns the fallback.

#### Scenario: Missing template uses fallback
- **WHEN** a template key has no entry
- **THEN** the neutral fallback prefab is returned

### Requirement: Card tier materials
The system SHALL CardTierMaterialSet resolves a material by rarity: basic for Common, per-tier material for Rare/Epic/Legendary. Tier effects can be disabled or custom materials disabled, falling back to static fallbacks.

#### Scenario: Common uses basic material
- **WHEN** resolving a material for Common rarity
- **THEN** the basic material is returned

### Requirement: Card tween
The system SHALL CardTween plays position/rotation/scale tweens with Linear, OutCubic, OutBack, or InOutSine easing, one at a time (playing stops the previous). Duration of zero snaps immediately. OnDisable stops the active tween.

#### Scenario: New tween stops old
- **WHEN** a new tween starts while one is playing
- **THEN** the old tween is stopped


