# Card Library Bootstrap Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Card pool registration
The system SHALL The MVP card pool is registered once into MvpCardLibrary from CardAsset files in Resources/Cards/CardCatalog.asset. Null entries are dropped. Registration replaces any previously registered pool. All() returns the registered pool and throws if none has been registered. ByFaction filters by faction.

#### Scenario: Registration replaces pool
- **WHEN** registering a new card pool
- **THEN** it replaces the previously registered pool

#### Scenario: Null entries dropped
- **WHEN** registering cards with null entries
- **THEN** null entries are not included

#### Scenario: Unregistered pool throws
- **WHEN** All() is called before registration
- **THEN** it throws

### Requirement: Card catalog asset
The system SHALL The CardCatalog ScriptableObject holds a list of CardAsset definitions and one card-back sprite. CardLibraryBootstrap loads it from Resources/Cards/CardCatalog at runtime, converts each asset to a CardDefinition, registers art sprites by card id, sets the card back sprite, and registers the full pool with MvpCardLibrary. A missing catalog logs an error and leaves the pool empty.

#### Scenario: Missing catalog error
- **WHEN** CardCatalog.asset is absent
- **THEN** an error is logged and the pool is empty


