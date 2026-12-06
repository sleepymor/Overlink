# Background Music Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Background music
The system SHALL BgmManager manages persistent, looping music across scene loads with a two-source crossfade (default 0.7s). Tracks are chosen per scene: main menu, gameplay, collection/deck builder, signal bay (gacha shop), settings (menu track). The sign-in screen has no track. Volume defaults to 0.5, is adjustable, and persists. The first scene can start silent because the track request happens before clips load; an unmapped scene fades music out rather than keeping it.

#### Scenario: First scene can start silent
- **WHEN** the first scene requests a track before clips load
- **THEN** it starts silent until the next scene change


