# Audio and VFX Specification

## Purpose

Derived from the code on 2026-12-04. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Persistent looping music
The system SHALL Background music SHALL play on a persistent player that survives every scene load. Each track SHALL loop continuously, and a scene change SHALL transition between two audio sources instead of stopping or restarting the track from the top.

#### Scenario: Track loops forever

- **WHEN** a music track reaches its end
- **THEN** it restarts seamlessly because the source loops

#### Scenario: Scene change does not cut the music

- **WHEN** the game loads another scene
- **THEN** the player survives the load and transitions the music without a hard stop

### Requirement: Music crossfade
The system SHALL The music manager SHALL crossfade to the next track over a default of 0.7 seconds, easing the incoming volume up while easing the outgoing volume down on the same curve. When the crossfade finishes, only the incoming source SHALL be audible.

#### Scenario: Crossfade swaps sources

- **WHEN** a scene with a different track loads
- **THEN** the incoming track fades in and the outgoing track fades out across 0.7 seconds, leaving only the incoming track playing

- **NOTE** The first loaded scene requests a track before the clips have finished loading, so that scene can start silent until the next scene change.

### Requirement: Music selection per scene
The system SHALL The music manager SHALL choose a track by scene: a main-menu track, a gameplay track, a collection track shared by the deck builder, a signal-bay track for the gacha shop, and the menu track for settings. The sign-in screen SHALL have no track.

#### Scenario: Gacha shop uses the signal-bay track

- **WHEN** the player enters the gacha shop
- **THEN** the signal-bay track begins

#### Scenario: Sign-in runs without music

- **WHEN** the player enters the sign-in screen
- **THEN** the current music fades out and no new track starts

- **NOTE** A comment claims a scene with no mapped track keeps the current music playing, but the code fades the current track out instead.

### Requirement: Music volume persistence
The system SHALL The music volume SHALL default to 0.5, be adjustable between silent and full, be saved to player preferences, and be applied to the audio sources on change and on load.

#### Scenario: Volume change persists

- **WHEN** the player changes the music volume
- **THEN** the new level applies immediately to playback and is restored on the next launch

### Requirement: Rolling UI counters
The system SHALL A UI number readout SHALL ease from its previous value to a new target over 0.55 seconds by default using an ease-out curve, composing its text through a formatter. An increase SHALL add a small overshoot pop, and setting the same value SHALL leave the readout unchanged.

#### Scenario: Counter rolls to a new value

- **WHEN** a readout receives a higher value
- **THEN** it rolls upward to the new number over 0.55 seconds and gives a small overshoot pop

#### Scenario: Same value stays still

- **WHEN** a readout is set to the value it already shows
- **THEN** it does not animate or pop

### Requirement: Animated stat bars
The system SHALL An animated stat bar SHALL ease its fill to the new ratio over 0.35 seconds. On a decrease a ghost bar SHALL lag behind after a 0.16-second delay and catch up over 0.6 seconds while the fill pulses brighter; on an increase the bar SHALL pop.

#### Scenario: Loss leaves a trailing ghost

- **WHEN** a bar's value drops
- **THEN** the fill eases down, the ghost bar follows after a short delay, and the fill gives a brightness pulse

#### Scenario: Gain pops the bar

- **WHEN** a bar's value rises
- **THEN** the fill eases up and the bar briefly overshoots in scale

### Requirement: Tween easing and reduced motion
The system SHALL UI tweens SHALL support linear, ease-out cubic, ease-in cubic, in-out sine, ease-out back and ease-out elastic curves, running on unscaled time. When reduced motion is enabled, a tween SHALL jump straight to its end state and still report completion instead of animating.

#### Scenario: Reduced motion snaps to the end

- **WHEN** reduced motion is enabled and a tween is started
- **THEN** the target reaches its end state immediately and its completion callback still runs

#### Scenario: Tweens ignore paused game time

- **WHEN** the game is paused or time is scaled
- **THEN** UI tweens continue using unscaled time

### Requirement: Panel wake animation
The system SHALL A panel SHALL wake from a slightly smaller scale and, when it has a canvas group, fade in with an overshoot over 0.22 seconds. Under reduced motion the panel SHALL appear instantly at rest.

#### Scenario: Panel arrives with a beat

- **WHEN** a panel with the wake effect is enabled
- **THEN** it scales up from 0.96 with an overshoot while fading in over 0.22 seconds

### Requirement: Button feedback
The system SHALL Buttons SHALL scale up on hover or focus, squash on press, and emit accent rails plus a short shard burst on activation. This feedback SHALL be applied automatically to every button in every scene, except scrim buttons and the specified battle-phase controls.

#### Scenario: Press squash and release

- **WHEN** the player presses and releases a button
- **THEN** it shrinks on press and springs back on release

#### Scenario: Activation shatters into shards

- **WHEN** the player clicks or submits a button
- **THEN** the button emits accent rails and a brief burst of shards that fade out

#### Scenario: Scrims are not decorated

- **WHEN** the feedback layer is applied across a scene
- **THEN** buttons whose names mark them as scrims are skipped

### Requirement: Accessibility gates
The system SHALL A single accessibility gate SHALL read three saved preferences: reduce shake, reduce flash and reduced motion. It SHALL disable movement when shake reduction or reduced motion is on, disable additive brightness when flash reduction or reduced motion is on, and disable idle loops when reduced motion is on.

#### Scenario: Reduce flash suppresses brightness effects

- **WHEN** the reduce-flash preference is on
- **THEN** brightness pulses, shard bursts and additive flashes do not play

#### Scenario: Reduced motion stills idle loops

- **WHEN** reduced motion is on
- **THEN** idle breathing loops and all transform motion are disabled


