# Debug Console Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Debug console
The system SHALL DebugConsole is an in-game log overlay (self-installed via RuntimeInitializeOnLoad) that captures Application.logMessageReceived, deduplicates by line, keeps max 300 lines, and shows the most recent VisibleLines. Toggled with F1 or an invisible LOG hit zone; while closed the toggle is invisible. Rich text escapes angle brackets. The panel is a screen-space overlay canvas at sorting order 999 with no raycast interference.

#### Scenario: Line cap
- **WHEN** more than 300 lines are logged
- **THEN** oldest lines are dropped

### Requirement: Gameplay transition gate
The system SHALL GameplayTransitionGate prevents duplicate transitions and never enters gameplay after an unsuccessful save. RunAsync runs a prepare task, checks stillConnected, then calls enter. IsRunning guards re-entry; failures leave IsRunning false.

#### Scenario: No duplicate transition
- **WHEN** RunAsync is called while one is running
- **THEN** it returns false


