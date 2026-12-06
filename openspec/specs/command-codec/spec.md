# Command Codec Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Command wire codec
The system SHALL MatchCommandCodec encodes commands to a bounded binary envelope (max 64 bytes): version byte, revision, command type, then command-specific fields. Draw/Pass/EndTurn/Concede/Reroll carry no payload; PlayCard/SwitchPosition write slot fields; attacks and blocks write instance ids; ActivateAbility writes one id; Retreat writes two ids; Mulligan/ConfirmLineup write id arrays. Malformed packets return false without reaching the engine.

#### Scenario: Envelope size bound
- **WHEN** encoding a command above 64 bytes
- **THEN** encoding throws

#### Scenario: Malformed packet rejected
- **WHEN** a packet has truncated fields
- **THEN** decoding returns false

### Requirement: Command transport envelope
The system SHALL MatchCommandTransport wraps a codec payload with a request id (8 bytes) to form a request (max 8+64 bytes) and a fixed 18-byte response (version byte 1, request id, revision, result code). TryExecute decodes, runs through AuthoritativeCommandBoundary, and returns a response even for rejected commands; rejected stale commands also trigger a guest view send.

#### Scenario: Response is fixed size
- **WHEN** reading a command response
- **THEN** it is exactly 18 bytes

### Requirement: Guest view encoder
The system SHALL MatchViewEncoder encodes a redacted MatchViewSnapshot to binary (version 2, max 16KB, strings length-prefixed capped at 128 bytes). Encoding requires viewer Opponent, two players, empty player hand/offer. Card instance ids must be positive and unique; board slots validated against legal ranges.

#### Scenario: Guest view must be redacted
- **WHEN** encoding a non-redacted view
- **THEN** encoding throws


