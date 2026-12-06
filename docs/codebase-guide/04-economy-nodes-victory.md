# 04: Economy, Nodes, victory

## NP economy
1. [V] Constants: `PlayerState.StartingNP` 20, `PlayerState.MaxNP` 30, `MatchState.BaseNPIncome` 4, `MatchState.RetreatNP` 1, `MatchState.AttackNP` 1.
2. [V] Income per Upkeep: `BaseNPIncome + CountControlledNodes(active)`, clamped to `PlayerState.NpCap(controlledNodes)`.
3. [S] Doc comment on `OnUpkeepPhase` gives the cap as 30 to 40, scaling with Nodes. `NpCap` body was not read. Verify before quoting the range.
4. [V] `PlayerState.CanAfford` and `SpendNP` gate the attack cost (`ExecuteDeclareAttack`). Other NP spends (Play, Switch, Retreat, Reroll) were not read, so their gating is [U]. `GainNP(amount, cap)` and `GainNP(amount)` are the two income paths.
5. [U] The lineup reroll cost is `MatchState.LineupRerollCost(who)` with base 2. Its scaling was not read.

## Node control
6. [V] `Board.HoldsNode(i, player)` is the raw check. The body was not read, so "has a unit in that Node's slots" is [U] until confirmed.
7. [V] `MatchState.ControlsNode(who, i)` is the contest rule. A Node counts as controlled only if `who` holds it and the opponent does not. A Node both sides hold is uncontrolled.
8. [V] `CountControlledNodes(who)` counts `ControlsNode` over all four Nodes.
9. [S] `BattlefieldPresenter.PaintNodes` (cited in a `MatchState` doc comment; the presenter was not read) renders a both-held Node as free and labels it CONTESTED. This matches `ControlsNode`. It is a presentation rule kept in line with the engine, not the source of the rule.

## Node effects
10. [V] Node 1 (index 0): +1 ATK to Core Active Units. Applied in `ApplyNodeMultipliers`.
11. [V] Node 2 (index 1): +1 HP to Core Active Units. Applied in `ApplyNodeMultipliers`.
12. [V] Node 3 (index 2): First Strike to Core Active Units. Queried in `MatchEngine.StrikesFirst`, not stored.
13. [V] Node 4 (index 3): draw on kill for Core Active Units. Resolved in `MatchEngine.DrawOnKill`.
14. [V] `RefreshNodeMultipliers()` recomputes Node 1 and 2 bonuses for both players. It runs after a position switch, which can change Core Active status without destroying anything.

## Victory and defeat
15. [V] `CheckVictoryConditions` runs after every phase advance and after each attack. Core destruction: a Core at 0 durability loses. `PlayerState.IsDefeated()` is the check.
16. [V] Both Cores destroyed in one batch: the active player wins. Reason `BOTH CORES DESTROYED`.
17. [V] `Concede(player)`: the conceding player loses immediately. No active-player tiebreak. Reason `YOU CONCEDED` or `OPPONENT CONCEDED`.
18. [V] `CheckNodeDomination()` runs in `OnUpkeepPhase`. The active player wins with 3 or more controlled Nodes (`Board.NodesForDomination`). It is skipped while `TurnNumber <= 1`.
19. [V] Deck-out: in `OnDrawPhase`, a failed draw with an empty hand loses. Reason `DECK-OUT`.

## Tests covering these rules
20. [U] `MatchStateTests.cs`, `MatchEngineTests.cs`, and `BoardTests.cs` are the likely assertions. Test names were not read in this pass.
