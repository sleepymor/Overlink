# Accounts and Auth Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Mandatory login
The system SHALL The game always boots into the Auth scene. Login is mandatory — there is no guest tier and no "continue without signing in". A cached session with a complete profile goes straight to MainMenu; a cached session without one stops at profile setup; no session stops at sign-in. The game never creates a session by itself; it only restores whatever Unity Authentication cached on disk.

#### Scenario: Auth scene is the boot scene
- **WHEN** the game boots
- **THEN** it opens the Auth scene

#### Scenario: No guest tier
- **WHEN** a session exists
- **THEN** it must be a real login; anonymous or guest sessions are signed out on sight

### Requirement: Account kinds
The system SHALL A session is Google (Unity OAuth), Username/Password (Unity credentials), or Guest (legacy anonymous, rejected). Order of classification: Google link wins, then a non-null username, then provider type ids, then Guest as the unrecognisable-session catch-all. Signing in replaces the current session rather than linking — linking is permanent on Unity's side, so the only sane operation on the Auth screen is "replace".

#### Scenario: Session classification order
- **WHEN** an account is classified
- **THEN** Google wins, then username/password, then provider ids, then guest as catch-all

### Requirement: Sign-in paths
The system SHALL Google sign-in and username/password sign-in and sign-up. Any session already in place is signed out first. Google uses an ID token from a loopback OAuth flow; the token is sent once to the server to check email_verified, then discarded.

#### Scenario: Sign-in replaces session
- **WHEN** a player signs in with a different credential
- **THEN** the current session is signed out first

### Requirement: Platform availability
The system SHALL Google sign-in is offered on Windows and Editor builds only. WebGL implements the bridge but does not offer it — inside itch.io's web-play iframe the embedder delegates no credential permissions and the popup handback fails in silence. Offering a button that fails silently costs more than the convenience it buys, so WebGL signs in with username and password only.

#### Scenario: Google not offered on WebGL
- **WHEN** the build is WebGL
- **THEN** the Google button is hidden and sign-in is username and password only

### Requirement: Password policy
The system SHALL Passwords are checked locally before being sent: 8–30 characters, at least one uppercase letter, one lowercase letter, one digit, one symbol, no spaces. All failures are collected into one sentence naming everything missing, so fixing one rule does not turn into round trips. The service still has the final say; this exists because the service's rejection text names nothing.

#### Scenario: Password length
- **WHEN** a password is shorter than 8 or longer than 30 characters
- **THEN** it is rejected before it reaches the service

#### Scenario: Password character classes
- **WHEN** a password lacks an uppercase letter, a lowercase letter, a digit, or a symbol
- **THEN** validation names exactly what is missing

#### Scenario: No spaces
- **WHEN** a password contains a space
- **THEN** it is rejected

### Requirement: Email policy
The system SHALL An address is valid only when trimmed, ASCII-only, has exactly one @, a non-empty local part (≤64 chars), a domain with labels ≤63 chars and a letter-only TLD ≥2 chars, and totals ≤254 chars. Dots cannot lead, trail, or repeat. Stored trimmed and lower-cased.

#### Scenario: One at sign
- **WHEN** an address has zero or more than one @
- **THEN** it is refused

#### Scenario: Full domain required
- **WHEN** the domain is missing a dot or a top-level label
- **THEN** it is refused

#### Scenario: Stored form normalized
- **WHEN** an address is stored
- **THEN** it is trimmed and lower-cased

### Requirement: Email verification
The system SHALL Signed-in with an unverified email sends the player to a code step before profile setup can finish. The code step is the only place that can clear this state, and it fails closed: if the check cannot run, the player is asked for a code rather than let in. WebGL skips the code step — the server accepts that build without a verified record, which a modified client can exploit; this was accepted for the browser build.

#### Scenario: Unverified email blocks setup
- **WHEN** a player's email is not verified
- **THEN** profile setup cannot complete

#### Scenario: WebGL skips email code
- **WHEN** the build is WebGL
- **THEN** the code step is waived

### Requirement: Version check
The system SHALL Before the profile loads the client checks its version against the server. An unreachable version service sends the player to an error state asking them to check their connection; a client below the server minimum is told to update and given an update URL. Failure is not fatal to the check itself: without a verified record the routing asks for a code.

#### Scenario: Below minimum version
- **WHEN** the client is below the server minimum version
- **THEN** the player is told to update and given an update URL

### Requirement: Profile and identity
The system SHALL Profile setup collects username, tag, email, and starter faction. The username/tag identity lives in Cloud Save and is mirrored into AccountManager so other systems can read it without another round trip; Cloud Save owns the only authoritative copy. The player's username#tag is deliberately not Unity's player-name field.

#### Scenario: Identity is cloud-owned
- **WHEN** a profile loads
- **THEN** its identity is mirrored to AccountManager for local reads

### Requirement: Routing to ready
The system SHALL Protected scenes require signed in with a complete profile. The routing states are NeedsProfileSetup, NeedsEmailCode, NeedsTutorial, then Ready. The tutorial is part of routing: finishing it in its own scene continues to MainMenu. The single place that decides the last step before MainMenu prevents the email and tutorial gates from drifting apart. IsAccessGranted is true exactly when state is Ready and the account is signed in.

#### Scenario: Ready requires complete profile
- **WHEN** a profile is incomplete
- **THEN** the player stops at setup, not MainMenu

#### Scenario: Access grant condition
- **WHEN** IsAccessGranted is consulted
- **THEN** it is true only when state is Ready and the account is signed in

### Requirement: Session changes
The system SHALL Changing accounts is refused while the player is in a match or a lobby — tearing the session down underneath a live connection leaves the transport half-authorised. Device-local settings and preferences live in PlayerPrefs; anything expected to follow the player across devices belongs in Cloud Save.

#### Scenario: Session change blocked in match
- **WHEN** the player is in a match or lobby
- **THEN** changing accounts is refused


