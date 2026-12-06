# Net Bootstrap Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Relay session ownership
The system SHALL NetBootstrap owns the Relay session: signs in via Unity Services, allocates a Relay server, starts the NGO host or client, and spawns one avatar per connected player on the NetworkManager GameObject. Host and join create/join allocations; the join code is normalized (trimmed, uppercased). Leave shuts down the session and releases seats. ForceManagedTransportFallback disables Burst compilation at boot.

#### Scenario: Leave releases seats
- **WHEN** a player leaves a session
- **THEN** their seat is returned to the free pool

#### Scenario: Join code normalized
- **WHEN** a join code is entered
- **THEN** it is trimmed and uppercased

### Requirement: Seat authentication handshake
The system SHALL Before any match traffic, seats complete a challenge-response handshake: publish seat proof to Lobby, host challenges guest, guest signs, host proves, both accepted. IsSeatAuthenticated is false until both proofs are verified. Seat announcements retry with exponential backoff on rate limits.

#### Scenario: Handshake before match traffic
- **WHEN** a match command arrives before authentication
- **THEN** it is rejected

### Requirement: Match traffic channels
The system SHALL Match commands travel as bounded envelopes (request id + encoded command, max 8+64 bytes) over ReliableFragmentedSequenced named messages. Guest views are encoded snapshots (version 2, max 16KB). Battle decks are JSON, size-checked, and round-trip validated byte-for-byte against ToJson. One in-flight command request at a time per guest.

#### Scenario: Battle deck byte-exact
- **WHEN** a battle deck is validated on receive
- **THEN** it must round-trip exactly through DeckData.ToJson

### Requirement: Deck exchange
The system SHALL Online matches exchange battle decks through NetBootstrap: host starts the match only when both decks arrive (60s deadline). Remote decks are validated through TryReadBattleDeck before use. A guest that fails to send its deck cannot start.

#### Scenario: Opponent deck deadline
- **WHEN** the opponent's deck does not arrive within 60s
- **THEN** the match cannot start


