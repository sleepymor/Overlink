# Overlink — Player Guidebook

The complete player-facing rules reference, in English and Indonesian.

**Deliverables**

| File | What it is |
|---|---|
| `out/guidebook_en.pdf` | English edition |
| `out/guidebook_id.pdf` | Indonesian edition |

Both are generated from `guidebook_en.md` and `guidebook_id.md`.

## What the book covers

Factions · card types and rarity · board geometry · lineup setup · the six-phase
turn · the NP economy · combat, blocking and retreat · every damage path · all 16
keywords · all 16 effect types and 12 target kinds · Node control and effects ·
the four victory conditions · the full 150-card catalogue · glossary.

## Rebuilding

The PDFs are printed from styled HTML by headless Microsoft Edge. Markdown and
Edge must be available; nothing else is installed by the build.

```powershell
# 1. (optional) re-extract card data from the Unity project
python extract_cards.py      # reads Assets/Resources/Cards/CardCatalog.asset
python translate_cards.py    # applies the Indonesian ability-text map

# 2. print the PDFs
python build.py
```

`gen_catalogue.py` and `gen_toc.py` are one-shot generators: they replace the
`<!--CARD_CATALOGUE-->` placeholder and the Markdown contents list. Running them
again is a no-op once those markers are gone.

## Sources of truth

Everything here is derived from the shipping code, not from a design document:

| Rule | Code |
|---|---|
| Deck size and copy limit | `DeckValidator.MinDeckSize`, `.MaxDeckSize`, `.MaxCopiesPerCard` |
| NP economy | `PlayerState.StartingNP`, `MatchState.BaseNPIncome`, `PlayerState.NpCap` |
| Phase order | `TurnPhase`, `MatchState.AdvancePhase` |
| Board geometry | `Board.CoreActiveSlots`, `.CoreBenchSlots`, `.NodeActiveSlots`, `.NodeBenchSlots` |
| Combat | `MatchEngine.ExecuteDeclareAttack`, `ResolveCombat`, `DealCombatDamage` |
| Damage transfer | `MatchState.ApplyCoreDamageTransfer` |
| Node control | `MatchState.ControlsNode`, `.CountControlledNodes` |
| Victory | `MatchState.CheckVictoryConditions`, `.CheckNodeDomination`, `.Concede` |
| Vocabulary | `Assets/Scripts/Core/Enums.cs` |
| Card text | `Assets/Resources/Cards/CardCatalog.asset` |

If a page disagrees with the build, **the build is correct** and the page is stale.

## Branding

Palette and typography follow `docs/ART-DIRECTION.md`: Void `#090B10`,
Signal `#6FE3D0`, Primary `#2E7AD4`, Enemy `#F25B67`, Warm `#E8A33D`, FPB
`#2F3E5C` / `#8FB8E8`, set in **Chakra Petch** (`Assets/UI/Fonts/`).

The screenshots in `img/` were captured in Play Mode from the Gameplay and
MainMenu scenes.

## Known gaps

- `Persistent` and `Exhaust` are declared keywords that the engine does not yet
  auto-trigger each turn; `AddKeyword` has no payload. The book describes the
  card text, which is the rule players read.
- `SummoningDelay` and `Counter` are defined but appear on no card in the pool.
