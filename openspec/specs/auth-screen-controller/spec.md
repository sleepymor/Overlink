# Auth Screen Controller Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Auth screen controller
The system SHALL The Auth screen is the boot scene's UI: it hosts sign-in (Google where supported, username/password), profile setup (username, tag, age, email), email code entry, and tutorial. It never loads scenes itself — it calls into AuthFlowController (OnPlayerSignedIn, OnProfileSetupComplete, OnPlayerSignedOut), which is the single place that decides transitions. Google button is hidden on platforms where SupportsGoogle is false (WebGL). Version check failures show an update URL.

#### Scenario: Single transition authority
- **WHEN** the auth UI needs to change scenes
- **THEN** it calls AuthFlowController, never SceneManager directly

### Requirement: Protected scene guard
The system SHALL ProtectedSceneGuard consults AuthFlowController.IsAccessGranted on scene load; unsigned or incomplete profiles are kept out of protected scenes (MainMenu, Gameplay, Collection, Deckbuilder, Gacha, Settings). Card preview scenes bypass auth entirely (matched by prefix).

#### Scenario: Preview scenes bypass auth
- **WHEN** a CardPresentation* scene loads
- **THEN** auth is skipped


