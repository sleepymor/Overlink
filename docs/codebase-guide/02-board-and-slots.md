# 02: Board and slots

## Geometry (`Board`)
1. [V] Per seat: `CoreActive[1]` (`CoreActiveSlots` = 1), `CoreBench[4]` (`CoreBenchSlots` = 4).
2. [V] Four Nodes (`NodeCount` = 4). Each Node has `NodeActive[i][1]` (`NodeActiveSlots` = 1) and `NodeBench[i][2]` (`NodeBenchSlots` = 2).
3. [V] `Board.Protocol` is a single `CardInstance`, not a `BoardSlot`. It is the only Protocol slot.
4. [V] `BoardSlot` exposes `Type`, `Index`, `NodeIndex`, and `Card`. Predicates: `IsOccupied`, `IsFree`, `IsActive`, `IsBench`, `CanHost(CardType)`.
5. [V] Slot lookup: `GetSlot(SlotType, index, nodeIndex = -1)`, `FindSlot(CardInstance)`, `TryFindFreeSlot(CardType, out BoardSlot)`.
6. [V] Unit queries: `GetAllUnits`, `GetActiveUnits`, `GetCoreActiveUnits`, `GetNodeUnits`.
7. [V] `HoldsNode(nodeIndex, player)` is the raw holding check. Contest logic is not in `Board`. It lives in `MatchState.ControlsNode` (see file 04).

## Hosting
8. [U] The body of `BoardSlot.CanHost` was not read this pass. `AGENTS.md` says Relays go on Node slots and Protocols on the Protocol slot. That is a repo map, not source, so verify it in `CanHost` before relying on it.

## Battlefield prefab
9. [V] `Assets\Resources\Prefabs\Battlefield.prefab` is instanced once in `Gameplay.unity` (prefab instance `1594041668`).
10. [V] The prefab holds 505 GameObjects. Its 43 MonoBehaviours are all TextMeshPro `Label` components. It has no project script. Logic lives on the `Match` and `Battlefield HUD` GameObjects in the scene.
11. [V] Hierarchy names match the Board constants: `PlayCoreActive0`, `PlayCoreBench0` to `PlayCoreBench3`, `NodePlayActive{0..3}_0`, `NodePlayBench{0..3}_{0,1}`, plus the `Opp*` mirrors on the opposing side. `PlayProtocol` and `OppProtocol` are probably the Protocol slot views [U]; the binding to `Board.Protocol` was not read. `NodePlate0` to `NodePlate3` and `PlayCorePlate` / `OppCorePlate` are slot plates.
12. [U] Which serialized fields on `BattlefieldPresenter` and `BattlefieldInput` point at these prefab children was not decoded. The parser only matched component type and script GUID, not field references.
