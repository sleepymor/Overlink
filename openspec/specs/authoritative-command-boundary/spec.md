# Authoritative Command Boundary Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Authoritative command boundary
The system SHALL The host-side command gate accepts commands only from the authenticated peer whose seat matches the command's player, and only at the expected revision. Peer IDs come from the authenticated transport callback, never from the client payload. Only accepted commands advance the revision; rejected commands do not mutate it. Seats must have different peer IDs.

#### Scenario: Wrong peer rejected
- **WHEN** a command arrives from an unauthenticated peer
- **THEN** it is rejected as InvalidCommand

#### Scenario: Revision gate
- **WHEN** a command carries a stale revision
- **THEN** it is rejected without advancing the revision


