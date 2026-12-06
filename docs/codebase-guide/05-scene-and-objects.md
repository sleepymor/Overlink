# 05: Scenes and GameObjects

## Scene index
[V] `Assets\Scripts\UI\SceneIndex.cs` names: Auth, MainMenu, Gameplay, Deckbuilder, Collection, Gacha, RevealGacha, Settings, Tutorial, NetPresenceDemo, CardPresentationPreview.

[V] Scene files under `Assets\Scenes\`: Gameplay, MainMenu, Deckbuilder, Collection, Gacha, RevealGacha, Settings, Tutorial, SampleScene, NetPresenceDemo, and `Preview\` (card preview scenes). Only `Gameplay.unity` was parsed in this pass.

## Gameplay.unity: project MonoBehaviours
Parsed by `scene-parse.ps1`. Each row is `GameObject (fileID): component`.

| GameObject (fileID) | Project script | Notes |
|---|---|---|
| `Match` (397533430) | `GameCoordinator` | Runs the match. `[DefaultExecutionOrder(-100)]` |
| `Match` (397533430) | `BattlefieldInput` | Pointer input to commands |
| `Match` (397533430) | `BattlefieldPresenter` | Draws the board from engine state and events |
| `Match` (397533430) | `HandController` | Hand view and drag |
| `Match` (397533430) | `DeckController` | Deck and discard piles |
| `Match` (397533430) | `HandIdleSinker` | Hand idle motion |
| `Match` (397533430) | `MatchFeedback` | Match feedback |
| `Battlefield HUD` (1723947089) | `BattlefieldHud` | HUD. Also has `CanvasScaler` (built-in) |
| `Main Camera` (885214149) | `BattlefieldCameraController` | Also has `UniversalAdditionalCameraData` (built-in) |
| `CoreMeter` (1755594826, 1933542447) | `UiBar` (x2) | Two instances. Both active |
| `NpMeter` (1046653866, 1782801989) | `UiBar` (x2) | Both inactive (`m_IsActive: 0`) |

[V] The `Match` GameObject has no other `MonoBehaviour` beyond the seven above.

## Gameplay.unity: built-in components of note
- `Gameplay EventSystem` (698761401): `EventSystem`, `StandaloneInputModule`.
- `GlobalVolume` (1515051943): `Volume`.
- `PhaseControls` (1597697688): `GraphicRaycaster` x2.
- `CardFace` (1809821020): `Outline` and `Image`. `Outline` is a built-in, not a project script.
- `Button` and `Image` pairs on: ActivateButton, AttackButton, EndTurnButton, EndPhaseButton, RetreatButton, ConcedeButton, RerollLineupButton, ConfirmLineupButton, DoneBlockingButton, PilePrevButton, PileNextButton, ReturnToMenuButton, StateButton, SwingNode2/3/4Button.

## Inactive at scene load
[V] These start inactive (`m_IsActive: 0`). Their visibility is set at runtime: ActivateButton, AttackButton, EndTurnButton, RetreatButton, StateButton, SwingNode2/3/4Button, ReaderPanel, NpMeter (x2), `Deployment count`, `BackdropVoid` (in the prefab).

## Battlefield prefab
[V] `Assets\Resources\Prefabs\Battlefield.prefab` is instanced in `Gameplay.unity` (prefab instance `1594041668`). It is loaded through `Resources`, so the scene does not reference it directly.

[V] Inside the prefab: 505 GameObjects. Its 43 MonoBehaviours are all `TextMeshPro` `Label` components with no project script.

[U] Which field on `BattlefieldPresenter` or `BattlefieldHud` points at each prefab child was not decoded. The parser matched component type and script GUID only. Serialized references are not verified.

## Serialized keys and tunables
[S] From an earlier read of `GameCoordinator`:
- Keys: `attackCoreKey` (1), `attackNode1Key` to `attackNode4Key` (2 to 5), `passPhaseKey` (P), `endTurnKey` (E), `logStateKey` (L), `concedeKey` (Q).
- Tunables: `enableAI` (true), `aiSeed` (42), `matchSeed` (0 means fresh), `blockWindowSeconds` (4), `autoAdvanceNonInteractivePhases` (true).

## Not yet parsed
[U] `MainMenu`, `Deckbuilder`, `Collection`, `Gacha`, `RevealGacha`, `Tutorial`, `NetPresenceDemo`, and the `Preview\` scenes. Their `Gameplay`-style parse has not been run.
