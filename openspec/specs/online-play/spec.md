# Online Play Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Matchmaking backing
The system SHALL Matchmaking runs on Unity Lobby + Relay. Exactly two players per match. Quick Play keeps searching for an open matchmaking lobby until one is found or the search is cancelled; Create makes a private lobby whose code is read out to the other player. Only the lobby code is shared between players; avatars stay named "Player {clientId}" — no display names come out of the lobby.

#### Scenario: Two players per match
- **WHEN** a lobby is created or joined
- **THEN** it seats exactly two players

#### Scenario: Only the lobby code is shared
- **WHEN** players connect
- **THEN** they exchange the lobby code, never a Relay code directly

### Requirement: Lobby lifecycle
The system SHALL Lobby states run Idle→Searching/Creating/Joining→InLobby→Starting→InGame. Quick Play searches for an open lobby; Create hosts a private lobby with a shared code; JoinLobbyByCode enters a friend's lobby. Heartbeat every 12s, poll every 5s carries the Relay code and seat-proof data. Host leaving deletes the lobby (freeing its code); guest leaving removes the player.

#### Scenario: Poll carries Relay code
- **WHEN** a client polls the lobby
- **THEN** it picks up the host's Relay code without seeing or typing it

#### Scenario: Leave frees code when host
- **WHEN** the host leaves
- **THEN** the lobby is deleted and the code freed immediately

### Requirement: Ready and start
The system SHALL A lobby starts when it is full and, for private lobbies, both players are ready; Quick Play starts when full. Ready state is a player's lobby data flag ("1"/"0"); missing data means not ready. The host allocates a Relay server, starts the host, and publishes the join code into lobby member-visible data. The match only begins once both seats are filled.

#### Scenario: Private lobby needs both ready
- **WHEN** a private lobby is full but not both ready
- **THEN** it does not start

#### Scenario: Host publishes Relay code
- **WHEN** the host starts the match
- **THEN** it allocates Relay, starts the host, and publishes the join code to lobby data

### Requirement: Seat proof and handshake
The system SHALL Each player publishes an ephemeral public key to their own lobby player record before trusting a connection — this does not authenticate Relay or start gameplay. Seat verification shares a signed snapshot instead of making additional reads. The challenge handshake must complete before either side trusts the connection.

#### Scenario: Seat proof published before trust
- **WHEN** a player joins a lobby
- **THEN** they publish their ephemeral public key to their own record

#### Scenario: Handshake before trusting connection
- **WHEN** a Relay connection is offered
- **THEN** the challenge handshake completes before either side trusts it

### Requirement: Net layer
The system SHALL The session uses Netcode for GameObjects with UnityTransport. NetBootstrap owns connection, disconnection, seat authentication, and status. The lobby owns the gameplay transition because it is the one object that knows both halves of the online handshake: the lobby is marked InGame and Netcode has a live Relay connection. The draft is saved before loading the Gameplay scene.

#### Scenario: Draft saved before gameplay
- **WHEN** the match is about to enter Gameplay
- **THEN** the player's draft is saved first


