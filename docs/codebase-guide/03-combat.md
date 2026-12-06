# 03: Combat

## Attack path (`MatchEngine.ExecuteDeclareAttack`)
1. [V] Gate: `CurrentPhase == Combat`, else `InvalidPhase`. Attacker is found by `FindActiveCardInstance` and must pass `CanAct()`, else `UnitCannotAct`.
2. [V] Attacker must be `CardType.Unit`. Relays and Protocols return `InvalidTarget`.
3. [V] Target rules:
   - With `DefenderInstanceId > 0`: target must be alive and share a battlefield group with the attacker (`CombatLegality.SameBattlefieldGroup`). Otherwise `InvalidTarget`.
   - With no defender: the attacker's slot must be `CoreActive`. Otherwise `InvalidTarget`. This is a direct Core attack.
4. [V] Cost: `AttackNP` (1) is checked with `CanAfford`, then spent with `SpendNP`.
5. [V] `ConsumePendingBlocker(attacker, target)` returns a blocker if one was declared. If so, the blocker replaces the target.
6. [V] Resolution branches:
   - Blocker or target present: `ResolveCombat(attacker, unit)`.
   - Direct Core attack: `opponent.TakeDamage(1)`. Fixed 1 durability, regardless of ATK.
7. [V] After resolution: `attacker.Exhaust()`, then `ResolveDestructionAndPromotion()`, then `CheckVictoryConditions()`.

## Exchange (`ResolveCombat`)
8. [V] `StrikesFirst` is computed for both sides before any damage.
9. [V] Without `Keyword.Counter` on the defender, only the attacker deals damage.
10. [V] With `Counter`, order depends on First Strike:
    - Attacker first strike only: attacker hits. Defender retaliates only if alive.
    - Defender first strike only: defender hits. Attacker retaliates only if alive.
    - Neither, or both: simultaneous. Each side calls `DealCombatDamage` in turn.
11. [V] `DrawOnKill` runs for each side after the exchange. It draws for the killer's owner only when the killer is a Core Active and the owner `ControlsNode(3)`. A killer that died in the same exchange still draws.

## Damage (`DealCombatDamage`)
12. [V] `damage = source.CurrentAtk`. `shieldBefore` is snapshotted from `target.CurrentShield`.
13. [V] `Keyword.Piercing`: subtracts from `CurrentHp` directly, bypassing `TakeDamage`. Shield is skipped. HP clamps at 0, and the unit is marked `Destroyed`.
14. [V] Otherwise: `target.TakeDamage(damage)`.
15. [V] Core transfer: `MatchState.ApplyCoreDamageTransfer(target, damage, shieldBefore)` runs after damage. Only a Core Active, with `shieldBefore == 0`, transfers `ceil(damage / 10)` durability to its owner's Core. Node Actives do not transfer.
16. [V] `Keyword.Lifesteal`: if `damage > 0`, the source calls `Heal(damage)`.

## Keywords and stats
17. [V] `CardInstance.TakeDamage` and `Heal`, `AddShield`, `ModifyAtk`, `ModifyHp`, `SetReady`, `Exhaust`, `Destroy` are the mutation surface. `HasKeyword(Keyword)` is the query.
18. [V] `MatchEngine.StrikesFirst(unit)` returns true for the `FirstStrike` keyword, plus the Node 3 grant to Core Actives. The Node 3 half is documented as the same logic the AI uses to predict trades.
19. [V] `MatchState.ApplyNodeMultipliers` writes `NodeAtkBonus` (+1 ATK from Node 1) and `NodeHpBonus` (+1 HP from Node 2) into `CurrentAtk` and `CurrentHp`. Both apply only to Core Actives. Removing a Node reverses the bonus in the same call.

## Blocking (not verified in this pass)
20. [U] `ExecuteDeclareBlock`, `CanBlock`, `GetPendingBlocker`, `IsBlocking`, and `ConsumePendingBlocker` exist. Their bodies were not read. `CombatLegality.CanBlock` and `BlockableAttackers` are the derived queries. Verify before describing block timing.

## Tests covering combat
21. [U] `CombatAndEffectsTests.cs` and `CombatLegalityTests.cs` are the likely assertions. Their test names were not read in this pass.
