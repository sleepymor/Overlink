# Player Profile Service Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Player profile service
The system SHALL PlayerProfileService reads/writes the player's profile (Username#Tag, age confirmed, email, completion, version, created at, tutorial) to Unity Cloud Save. Setup is staged: BeginSetup opens a draft, screens edit it, CommitSetupAsync writes in one SaveAsync. Editing email revokes verification. Age gate is compliance — it follows the account across devices. On account change, the profile is cleared. MarkTutorialCompletedAsync writes the whole profile with the flag set.

#### Scenario: Email change revokes verification
- **WHEN** a profile's email is edited
- **THEN** emailVerified is reset to false

#### Scenario: Account change clears profile
- **WHEN** the account changes to signed out
- **THEN** the current profile is cleared

### Requirement: Player profile
The system SHALL PlayerProfile holds identity (username, tag), age gate, completion, version stamp, email (unverified promise), created at, tutorial completed. IsComplete requires username, tag, age confirmed, profile completed, and non-empty email. Identity returns a PlayerIdentity wrapper.

#### Scenario: Incomplete profile blocks access
- **WHEN** a profile lacks any required field
- **THEN** IsComplete returns false

### Requirement: Player identity
The system SHALL PlayerIdentity wraps username and tag with validation: ValidateUsername and ValidateTag return errors for invalid values. Tag is uppercased on save.

#### Scenario: Tag uppercased
- **WHEN** a tag is saved
- **THEN** it is stored uppercased


