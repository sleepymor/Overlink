# Scene System Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Scene index and loader
The system SHALL SceneIndex holds scene name constants; SceneLoader loads scenes by name. The auth assembly depends on plain strings rather than SceneIndex to avoid closing a dependency cycle between UI and Net assemblies.

#### Scenario: Cross-assembly scene names
- **WHEN** the auth assembly references a scene
- **THEN** it uses a plain string, not SceneIndex


