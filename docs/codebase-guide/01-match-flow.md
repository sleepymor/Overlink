# 01: Match flow

## Boot
1. [V] `CardLibraryBootstrap.RegisterFromResources` runs under `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`. It loads `Resources/Cards/CardCatalog`, converts each `CardAsset` with `ToDefinition()`, and calls `MvpCardLibrary.Register`. Art is cached in `s_art`, the card back in `s_cardBack`. A missing catalog logs an error and leaves the pool empty.
2. [V] `MvpCardLibrary` drops null entries. `All()` and `ByFaction()` read the pool. `IsRegistered` is the readiness flag that `CollectionData` checks.

## Scene entry
3. [V] `GameCoordinator` sits on the `Match` GameObject in `Gameplay.unity`. It carries `[DefaultExecutionOrder(-100)]`.
4. [S] `Start` launches the `InitializeMatch()` coroutine, which first yields `WaitForSeconds(0.5f)`.

## Deck resolution
5. [S] Signed in: requires `CloudPlayerDataService.Instance.IsReady`, otherwise aborts. Online opponent deck comes from `GetOwnBattleDeckAsync()`.
6. [S] Local: `DeckLibrary.LoadBattleDeck()` then `BattleDeckSnapshot.TryCreate`. Signed out with no battle deck: `MatchDeckBuilder.BuildStarterDeck`. A signed-in player with no legal deck is refused. There is no starter-deck fallback for signed-in players.

## Setup
7. [S] `new MatchState(matchSeed)`, then `InitializeSetup(player, opponent)`, then `new MatchEngine(state, pool)`, then `FlipCoin()`, then lineup, then `SetupInProgress` clears, then `SyncHand()`, then `RevealCoinFlip()`.
8. [V] Constants: `MatchState.StartingHandSize` 5, `LineupOfferSize` 5, `LineupMaxCost` 3, `LineupRerollBaseCost` 2. `PlayerState.StartingNP` 20, `StartingCoreDurability` 20. `MatchState.SecondPlayerNPBonus` 1 (where it is applied is [U]).

## Command pipeline
9. [V] Every player action is a `GameCommand` subclass passed to `MatchEngine.ExecuteCommand`, which returns `CommandResult`. Private handlers exist for: Concede, PlayCard, DeclareAttack, ActivateAbility, DeclareBlock, SwitchPosition, Retreat, PassPhase, EndTurn, Mulligan, RerollLineup, ConfirmLineup. The body of `ExecuteCommand` (the dispatch switch) was not read, so which command reaches which handler is [U]. `DrawCardCommand` is defined; whether it is dispatched is [U].
10. [V] Host side: `AuthoritativeCommandBoundary.Execute(peer, expectedRevision, command)` maps the peer to a seat, rejects a stale revision, and increments `Revision` only on success.
11. [S] Guest side: `NetBootstrap.SendMatchCommand(requestId, revision, command)`. The guest does not mutate local state. The host publishes a `MatchViewSnapshot` through `NetBootstrap.SendGuestView`.
12. [V] Events: `MatchState.LogEvent(BattleEvent, msg)` appends to `PendingEvents` and `EventLog`. `DrainEvents()` returns a snapshot and clears the queue. The consumer of `DrainEvents` is [U].

## Phase machine (`MatchState.AdvancePhase`)
13. [V] Order: Upkeep, Draw, Main, Combat, End, Cleanup, then `SwitchActivePlayer`, then Upkeep. `CheckVictoryConditions()` runs after every advance.
14. [V] Upkeep (`OnUpkeepPhase`): calls `SetReady()` and clears `CannotBeBlocked` on every unit the active player owns. Gains `BaseNPIncome + controlled Nodes` NP, passing `PlayerState.NpCap` as the cap to `GainNP`. The clamp inside `GainNP` was not read. Then calls `CheckNodeDomination()`.
15. [V] Draw (`OnDrawPhase`): skipped when `TurnNumber == 1`. Otherwise draws one card. Deck-out is a loss only when the draw fails and `Hand.Count == 0`.
16. [V] Main, Combat, and End do no state work beyond logging. Combat actions are gated by command checks, for example `ExecuteDeclareAttack` requires `CurrentPhase == Combat`.
17. [V] `SwitchActivePlayer` increments `TurnNumber` only when control returns to `PlayerIndex.Player`. It sets `CurrentPhase = Upkeep` and calls `OnUpkeepPhase()` directly, so the new active player's Upkeep runs without an extra advance.
