# Cloud Progression Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Cloud progression gateway
The system SHALL CloudPlayerDataService is the account-scoped progression gateway: all mutations go through server-authoritative Cloud Code; the client only caches the last server response. Operations cover version check, email verification, starter grant, deck save/selection, battle deck, match reporting, pack open/purchase. Platform-gated functions append clientPlatform for WebGL. Failed profile load falls back to setup. Legacy PlayerPrefs keys are purged on load.

#### Scenario: Profile load failure falls back to setup
- **WHEN** cloud profile load throws
- **THEN** setup is shown instead of locking the player out

#### Scenario: Starter grant
- **WHEN** GrantStarter is called with a faction
- **THEN** the server grants the starter collection for that faction

### Requirement: Cloud player state
The system SHALL CloudPlayerState is the JSON-safe DTO: schema version, starter granted/faction, fragments, purchased packs, loyalty granted, XP/level, wins/losses/draws, deck ids, battle deck snapshot, owned card copies (card id -> count), decks, match history, daily XP, signal credits (default 2400), pack results, purchase/pack-open receipts. OwnedCopies returns 0 for unknown cards.

#### Scenario: Default signal credits
- **WHEN** a new player state is created
- **THEN** signal credits default to 2400


