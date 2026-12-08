# AGENTS.md — Overlink (Unity TCG)

**Purpose:** this file is a **map**, not a source of truth. It tells you where things are and what not to disturb. It does not tell you what the game does — the code does that. If this file and the code disagree, the code wins and this file is wrong.

## 1. What this repo is

A Unity TCG called Overlink. Three MVP factions, card-driven combat, Active–Bench formations, four victory conditions. Builds ship through GitHub Actions only — Unity is **not** installed on the agent host.

**Source of truth:** the actual code at `E:\Games\Overlink`. The path `C:\Users\...\unity\overlink\...` is a stale stub with different faction names and a different deck data model — **do not read or write there.**

**There is no design document.** The GDD (`GDD - Overlink`, Google Doc) is **retired**: implementation drifted from it far enough that it stopped describing the game, and it will not be resynchronised. Do not look for it. Do not treat `GDD\GDD-Overlink-v0.17-PreDevDraft.pdf`, any `docs\*.md` plan, any report, or any spec as the ruleset.

**The C# source is the specification.** `Assets\Scripts\Core` is the authoritative rules layer; `Assets\Scripts\Match` and `Assets\Scripts\UI` also carry rule decisions, so when two files disagree, find which one `Assets\Tests` asserts before changing either. Where nothing in the code determines the answer, ask — that is the only remaining reason a human needs to be involved in a rules question.

## 2. Factions (locked, 3 only — enforced by `CardValidator.IdPattern`)

| Token | Name | Identity |
|---|---|---|
| `fsti` | Frontier Science and Technology Institute | Signal and data control — card draw, NP generation, Protocols, effect chaining |
| `frti` | Frontier Research and Technology Institute | Industrial combat — high ATK, durable frames, Relays as structures |
| `fpb` | Frontier Planning Bureau | Attrition and defence — Shield, HP, healing, Repair, Node holding |

**Rules:**
- These three tokens are the only legal faction strings anywhere — data, card ids, saved decks. The id pattern is `CardValidator.IdPattern`.
- MVP decks are single-faction only — mixed factions deferred to post-MVP.
- `KnownFactions = { Nexus, Vanguard, Cipher, Warden }` exists **only** in the stale `C:` stub — **not** in this repo. Do not cite or rely on it.

## 3. Card types

| Type | In code? | Notes |
|---|---|---|
| Unit | ✅ Yes | `CardType` enum; Units map to Active/Bench board positions |
| Ability | ✅ Yes | One-shot effect, no board slot |
| Relay | ✅ Yes | `CardType` enum; `Board.CanHost` allows Relay on Node slots; `EffectInterpreter` handles Relay effects |
| Protocol | ✅ Yes | `CardType` enum; `Board.CanHost` allows Protocol on the Protocol slot; `EffectInterpreter` handles Protocol effects |

Deck composition has **no** type-share validation. `CardValidator.ValidatePool` checks rarity budgets (`PoolBudget*`) only. A Relay/Protocol share target may have been a design intention, but it was never implemented — do not claim it is enforced.

## 4. Build & test conventions

**Builds:** GitHub Actions `release-build.yml` (`game-ci/unity-builder`, Ubuntu runners). Triggered by publishing a release or `workflow_dispatch`. Windows (`StandaloneWindows64`) + WebGL (itch.io via butler). Unity is not available locally — never attempt a local build.

**Tests:** EditMode NUnit is the closest thing this repo has to a readable specification — if you need to know what a rule actually does, read the test that asserts it before reading the implementation. Run the suite; do not trust a pass count written in a document, including this one. One standing failure inside the UnitySkills package is not yours.

`Assets\Tests\Cards` is PlayMode-only and **has never been executed in CI**. `CardAssetTests` and `CardHandTests` assert against code nobody has watched pass — treat their expectations as unverified, not as evidence.

**Do not move tags.** Tags are never moved. A stray tag named `master` collides with the `master` branch — use explicit refspecs (`refs/heads/master:refs/heads/master`) if pushing the branch.

## 5. Guardrails (what NOT to do without explicit approval)

- **Do not treat a spec as authority.** `openspec/specs/` holds a dated, derived backfill of the game as implemented. It is subordinate to code: where a spec and the code disagree, the code is right and the spec is stale. Correct the spec, never the code. A backfill is not design intent and must never be treated as one.
- **Do not create a design document.** No GDD successor, no prose ruleset beyond the capability backfill in `openspec/specs/`. A restatement of behaviour that nothing verifies is exactly the artefact this project already discarded once. Capture *decisions* in a change proposal; let behaviour stay in code and tests.
- **The deck builder exists; do not rebuild it.** `Deckbuilder.unity` carries `DeckbuilderController`, which builds its whole UI at runtime and saves into the shared `DeckLibrary`. New deck UI should extend that screen, not add a second one.
- **`DeckValidator` exists — do not claim it doesn't.** `Assets\Scripts\Core\DeckValidator.cs` defines `MinDeckSize`, `MaxDeckSize`, `MaxCopiesPerCard` and is the deck builder's save gate. The binder deliberately does not validate: both screens share one deck store and a deck can be grown as a partial draft.
- **Do not push tags or move existing tags.**
- **Do not add a fourth faction.** Three factions for MVP.
- **Do not cite `Assets\Overlink\Core\Cards\DeckValidator.cs`** — that path does not exist. Deck-related C# files live at `Assets\Scripts\Core\`, and saved-deck storage lives at `Assets\Scripts\Persistence\DeckLibrary.cs`.

## 6. Where things live

Paths only, no line numbers — a line number is a fact that breaks on the next commit.

```
E:\Games\Overlink\
  Assets\Scripts\Core\        RULES. CardDefinition, CardJson, CardValidator, DeckValidator,
                              Board, MatchState, MatchEngine, CombatLegality,
                              EffectInterpreter, GameCommand, CardInstance
  Assets\Scripts\Match\       PRESENTATION + ORCHESTRATION, but also carries rule decisions:
                              GameCoordinator, SimpleAI, BattlefieldPresenter,
                              BattlefieldHud, BattlefieldInput
  Assets\Scripts\UI\          MainMenuController, OfflineCollectionController, AuthFlowController
  Assets\Scripts\Cards\       CardAsset, CardView, DeckController, HandController (presentation only)
  Assets\Scripts\Net\         AuthFlowController, LobbyManager, GoogleTokenProvider
  Assets\Scripts\VFX\         UiBar, UiCounter, UiFx*, UiTween, shaders
  Assets\Scripts\Persistence\ DeckLibrary (saved decks)
  Assets\Scenes\              Gameplay, MainMenu, Deckbuilder, Collection, Gacha
  Assets\Cards\Data\          CardAsset definitions, collected in Assets\Resources\Cards\CardCatalog.asset
  Assets\Tests\Core\ / Match\ / Net\   EditMode NUnit — the behavioural record
  Assets\Tests\Cards\         PlayMode-only, never executed in CI — unverified
  Tools\mneme-review\card_pool.json    Card pool; schema in Assets\Examples\Cards\card_examples.json;
                              validate with Tools\validate_card_pool.py (backup at Archive\cards\card_pool.json)
  openspec\                   OpenSpec root. specs\ stays empty on purpose — the code is the spec.
                              changes\ holds proposals for work not yet built.
  GDD\                        Retired export. Historical only. Not a description of the game.
  .github\workflows\release-build.yml   Build pipeline
```

## 7. Deck construction — read it from the code

These are constants. Cite the symbol, never a line number or a copied value:

- `DeckValidator.MinDeckSize`, `DeckValidator.MaxDeckSize`, `DeckValidator.MaxCopiesPerCard` — deck size and copy limit
- `CardValidator.MaxCost`, `CardValidator.MaxRepairAmount`, `CardValidator.MaxFlavourLength` — card limits
- `CardValidator.PoolBudgetSize`, `PoolBudgetCommon`, `PoolBudgetRare`, `PoolBudgetEpic`, `PoolBudgetLegendary` — library budget
- `CardValidator.IdPattern` — card id format
- Starting hand size and the reference 30-card type split are not represented as constants; read the deck-construction path in `MatchState` / `MatchEngine` if you need them.
