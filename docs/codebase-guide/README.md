# Overlink: technical guide (derived)

**Snapshot:** 2026-12-06, repo `E:\Games\Overlink`.
**Status: derived map, not a spec.** The code wins. If this guide and the code disagree, the code is right and this guide is stale. Nothing here is a ruleset.

## Tags

| Tag | Meaning |
|---|---|
| [V] | Read from source or scene/prefab YAML in this pass |
| [S] | Carried from an earlier read in the same session. Re-verify before relying on it |
| [U] | Unverified. Recorded so it is not forgotten |

## Conventions

- Citations use symbol names (`MatchState.AdvancePhase`), never line numbers.
- Scene and prefab component mapping was produced by `scene-parse.ps1` in this folder. It resolves each `m_Script` GUID against every `.cs.meta` under `Assets\` and `Library\PackageCache\`, then links components to GameObjects through `m_GameObject` fileIDs.
- This folder is the only change made to the repo. No existing script, scene, prefab, or spec was modified.

## Index

| File | Covers |
|---|---|
| [01-match-flow.md](01-match-flow.md) | Boot, scene entry, deck resolution, command pipeline, phase machine |
| [02-board-and-slots.md](02-board-and-slots.md) | Board geometry, slot types, hosting rules |
| [03-combat.md](03-combat.md) | Attack, block, damage, keywords, Core transfer |
| [04-economy-nodes-victory.md](04-economy-nodes-victory.md) | NP, Node control, Node multipliers, victory and defeat paths |
| [05-scene-and-objects.md](05-scene-and-objects.md) | `Gameplay.unity` GameObject-to-component map and the `Battlefield` prefab instance |
| [06-open-questions.md](06-open-questions.md) | Gaps, unverified areas, and known engine limits |
