# Main Menu Controller Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Main menu controller
The system SHALL MainMenuController owns the main menu UI: scene loading (Gameplay, Collection, Deckbuilder, Gacha, Settings), featured card display (FeaturedCardPicker), gacha entry, and play commands. It reads the featured card from the picker and shows it on the menu. Scene names are plain strings to avoid circular assembly references with SceneIndex.

#### Scenario: Featured card shown
- **WHEN** the main menu opens
- **THEN** a featured card from FeaturedCardPicker is displayed

### Requirement: Scene loader
The system SHALL SceneLoader loads scenes by name; SceneIndex is a constant holder for scene names used across assemblies. The auth controller uses plain strings rather than SceneIndex to avoid a circular dependency between the UI assembly and Net.

#### Scenario: Scene names are strings
- **WHEN** scenes are referenced across assemblies
- **THEN** they are plain strings, not SceneIndex constants


