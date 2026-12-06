# 06: Open questions and gaps

## Known engine gaps
1. [S] `Fast` and `Persistent` keywords are referenced by `CardValidator` but were not found acted on in the Core files read.
2. [S] `AddKeyword` effects are logged as unresolvable by `EffectInterpreter`.
3. [S] `Summon` places only Units and Relays. Protocols are not summoned by it.
4. [S] Upkeep-triggered Protocols are not evaluated in `OnUpkeepPhase`.

## Unverified in this pass
5. [U] `BoardSlot.CanHost` body. The Relay-on-Node and Protocol-on-Protocol-slot rules come from `AGENTS.md` and need confirming in code.
6. [U] Block path: `ExecuteDeclareBlock`, `CanBlock`, `GetPendingBlocker`, `IsBlocking`, `ConsumePendingBlocker`. Timing and `blockWindowSeconds` interaction not verified.
7. [U] Dispatch table in `MatchEngine.ExecuteCommand`. Only the private `Execute*` names were read, so the mapping from command type to handler is inferred.
8. [U] `DrawCardCommand` dispatch. The class exists in `GameCommand.cs`.
9. [U] `MatchState.DrainEvents()` consumer. Which presenter reads it, and when, was not traced.
10. [U] `MatchState.SecondPlayerNPBonus` (1): where it is applied was not located.
11. [U] `PlayerState.NpCap` body. The 30 to 40 range is from a doc comment.
12. [U] `MatchState.LineupRerollCost` scaling beyond base 2.
13. [U] `BattlefieldPresenter` and `BattlefieldHud` serialized field references to `Battlefield.prefab` children.

## Test coverage
14. [U] No rule has been mapped to its EditMode assertion yet. Likely files: `MatchStateTests`, `MatchEngineTests`, `CombatLegalityTests`, `CombatAndEffectsTests`, `BoardTests`, `EffectInterpreterTests`. Test names were not read.
15. [V] `AGENTS.md` states `Assets\Tests\Cards` is PlayMode-only and has never run in CI. `CardAssetTests` and `CardHandTests` are unverified.
16. [V] `AGENTS.md` states one UnitySkills test failure is pre-existing and not the project's.

## Not covered
17. [U] Scenes other than `Gameplay.unity`. `MainMenu`, `Deckbuilder`, `Collection`, `Gacha`, `RevealGacha`, `Tutorial`, `NetPresenceDemo`, `Settings`.
18. [U] Online path internals: `NetBootstrap`, `LobbyManager`, `AuthFlowController`, relay handshake. Only the command boundary was read.
19. [U] `Assets\Scripts\Cards` presentation scripts: `CardView`, `CardFacePresenter`, `CardFaceView`, `HandController` internals.
20. [U] `DeckbuilderController` and `DeckLibrary` save path internals.

## Tooling
21. [V] `scene-parse.ps1` is in this folder. It reads only. Re-run it on any other scene to extend file 05.
