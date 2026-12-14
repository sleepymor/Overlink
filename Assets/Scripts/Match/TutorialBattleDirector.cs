using System;
using System.Collections.Generic;
using Overlink.Cards;
using Overlink.Core;
using Overlink.Net;
using UnityEngine;

namespace Overlink.Match
{
    /// <summary>
    /// Runs the interactive battle tutorial on the real battlefield. It builds one scripted
    /// <see cref="MatchState"/>, hands it to <see cref="GameCoordinator"/> through
    /// <see cref="GameCoordinator.AdoptTutorialState"/>, then walks
    /// <see cref="TutorialBattleContent.Steps"/> — preparing the board the page needs, watching the real
    /// board and hand for the action it asks for, and only then unlocking the next page.
    /// <para>
    /// The coordinator owns the rules; this class owns the lesson. It never sets a card's stats or resolves
    /// combat itself. It does set <c>CurrentPhase</c> directly between pages, because a lesson is not a turn:
    /// the card-reading pages use Draw so a tap reads a card instead of arming it, and the NP page uses Main
    /// so the Ability can actually be played.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]
    public sealed class TutorialBattleDirector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] GameCoordinator coordinator;
        [SerializeField] BattlefieldPresenter presenter;
        [SerializeField] BattlefieldInput input;
        [SerializeField] HandController hand;
        [SerializeField] TutorialCoach coach;

        MatchState state;
        MatchEngine engine;
        TutorialBattleStep step;
        int stepIndex;
        bool stepSatisfied;
        bool starting;
        bool finishing;

        readonly HashSet<string> readCards = new HashSet<string>();
        readonly HashSet<string> hits = new HashSet<string>();
        readonly HashSet<string> calloutsDone = new HashSet<string>();

        CardInstance focusCard;
        int phaseAdvances;
        int npAtStep;
        int enemyCoreAtStep;
        TurnPhase lastPhase;
        bool phaseSeen;

        BattlefieldPresenter.Tile focusedTile;
        RectTransform focusedScreen;
        Transform focusedWorld;

        Func<CardData, bool> innerPlay;
        Func<CardData, BoardSlot, bool> innerPlaySlot;
        Func<CardData, bool> gatedPlay;
        Func<CardData, BoardSlot, bool> gatedPlaySlot;

        int StepCount => TutorialBattleContent.Steps.Length;

        void Awake()
        {
            if (coordinator == null) coordinator = GetComponent<GameCoordinator>();
            if (coordinator == null) coordinator = FindObjectOfType<GameCoordinator>();
            if (presenter == null && coordinator != null) presenter = coordinator.GetComponent<BattlefieldPresenter>();
            if (presenter == null) presenter = FindObjectOfType<BattlefieldPresenter>();
            if (input == null && coordinator != null) input = coordinator.GetComponent<BattlefieldInput>();
            if (hand == null && coordinator != null) hand = coordinator.handController;
            if (hand == null) hand = FindObjectOfType<HandController>();
            if (coach == null) coach = FindObjectOfType<TutorialCoach>();
        }

        void Start()
        {
            if (!ValidateReferences()) return;

            hand.CardClicked += OnCardClicked;
            input.BoardClicked += OnBoardClicked;
            coach.NextPressed += OnNext;
            coach.SkipPressed += OnSkip;
            coach.PhasePressed += OnPhase;
            coach.CalloutPressed += OnCallout;
            coordinator.pointerOverOverlay = coach.PointerOverUI;
            input.deployGate = GateDeploy;
            input.attackGate = GateAttack;

            gatedPlay = GatePlay;
            gatedPlaySlot = GatePlaySlot;
            Begin();
        }

        void OnDestroy()
        {
            if (hand != null) hand.CardClicked -= OnCardClicked;
            if (input != null)
            {
                input.BoardClicked -= OnBoardClicked;
                input.deployGate = null;
                input.attackGate = null;
            }
            if (coach != null)
            {
                coach.NextPressed -= OnNext;
                coach.SkipPressed -= OnSkip;
                coach.PhasePressed -= OnPhase;
                coach.CalloutPressed -= OnCallout;
            }
        }

        void Begin()
        {
            if (starting) return;
            starting = true;

            IReadOnlyList<CardDefinition> pool;
            try
            {
                pool = MvpCardLibrary.All();
            }
            catch (InvalidOperationException)
            {
                Debug.LogError("[Tutorial] The card pool is not registered; the practice board cannot be built.");
                starting = false;
                return;
            }

            state = TutorialBattleSetup.Build(pool);
            coordinator.AdoptTutorialState(state);
            engine = coordinator.GetMatchEngine();

            // AdoptTutorialState has just re-pointed the hand at the coordinator's gates; take those as the
            // gates the tutorial wraps rather than replacing them wholesale.
            innerPlay = hand.playResolver;
            innerPlaySlot = hand.playResolverWithSlot;

            if (presenter != null && presenter.hud != null)
            {
                presenter.hud.SetLogVisible(false);
                presenter.hud.SetHintVisible(false);
                presenter.hud.SetNodeListVisible(false);
                presenter.hud.SetReaderChromeVisible(false);
                presenter.hud.HideRail();
            }

            stepIndex = 0;
            starting = false;
            PrepareStep();
        }

        void Update()
        {
            // A script reload wipes the state but not the scene. Rebuild the practice board rather than
            // leaving the player on a board whose coordinator has forgotten it.
            if (state == null && !starting)
            {
                Begin();
                return;
            }

            if (state == null || step == null) return;

            InstallResolvers();
            KeepCalloutCardOpen();
            UpdatePhaseReadout();

            bool satisfied = Evaluate();
            if (satisfied != stepSatisfied)
            {
                stepSatisfied = satisfied;
                coach.SetNextEnabled(satisfied);
            }

            coach.SetHint(HintForPage());
            UpdateFocus();
        }

        // ── Steps ───────────────────────────────────────────────────────────────────────────

        void PrepareStep()
        {
            step = TutorialBattleContent.Steps[stepIndex];
            readCards.Clear();
            hits.Clear();
            calloutsDone.Clear();
            stepSatisfied = false;
            focusCard = null;
            phaseAdvances = 0;
            phaseSeen = false;
            lastPhase = state.CurrentPhase;
            npAtStep = state.Players[0].CurrentNP;
            enemyCoreAtStep = state.Players[1].CoreDurability;

            ClearFocus();
            presenter.ClearMarks();
            presenter.ClearDetails();
            coach.ClearCallouts();

            CardInstance pageFocus = null;
            switch (stepIndex)
            {
                case 0: // welcome: the board is already in Draw for the card pages
                case 1:
                    SetPhase(TurnPhase.Draw);
                    break;
                case 2: // cost / ATK / HP
                case 3: // shield
                    SetPhase(TurnPhase.Draw);
                    pageFocus = ResolveFocusCard(step.FocusCardId);
                    break;
                case 4: // battlefield
                case 5: // active / bench
                case 6: // nodes
                    SetPhase(TurnPhase.Draw);
                    break;
                case 7: // take Node 1
                    SetPhase(TurnPhase.Main);
                    break;
                case 8: // NP
                    SetPhase(TurnPhase.Main);
                    npAtStep = state.Players[0].CurrentNP;
                    break;
                case 9: // phases
                    SetPhase(TurnPhase.Upkeep);
                    break;
                case 10: // combat
                    PrepareCombat();
                    break;
                case 11: // finish
                    break;
            }

            npAtStep = step.Gate == TutorialGate.AbilityPlayed ? npAtStep : state.Players[0].CurrentNP;
            enemyCoreAtStep = state.Players[1].CoreDurability;

            coach.ShowStep(stepIndex, StepCount, step, step.Gate == TutorialGate.Continue);

            // After the page, because ShowStep lays the page out and the callouts need the page's dock.
            if (pageFocus != null)
            {
                focusCard = pageFocus;
                ShowFocusCard();
                coach.SetCallouts(BuildCallouts(focusCard.Definition));
            }

            coach.SetPhase(state.CurrentPhase, step.ShowsPhaseTrack);
            if (step.ShowsPhaseTrack)
            {
                coach.SetPhaseButtonEnabled(true);
                coach.SetHint(TutorialBattleContent.PhaseBlurb(state.CurrentPhase));
            }

            if (step.Gate == TutorialGate.Continue)
            {
                stepSatisfied = true;
            }
        }

        void SetPhase(TurnPhase phase)
        {
            if (state == null || state.CurrentPhase == phase) return;
            // The lesson is not a turn: changing the page should not run an Upkeep or draw a card. The
            // rules that do belong to a turn are driven by commands in the phase and combat pages.
            state.CurrentPhase = phase;
            lastPhase = phase;
            coordinator.SyncHand();
            if (presenter != null) presenter.Repaint(state, engine);
        }

        /// <summary>
        /// Walks whatever turn state the phase page left behind to the player's Combat step. Commands, not
        /// direct writes: the Upkeep that readies the units and pays NP is part of what the combat page is
        /// about to use.
        /// </summary>
        void PrepareCombat()
        {
            int guard = 0;
            while (state.ActivePlayer != PlayerIndex.Player && guard++ < 20)
            {
                if (coordinator.ExecuteTutorialCommand(new EndTurnCommand(state.ActivePlayer)) != CommandResult.Success)
                {
                    break;
                }
            }

            guard = 0;
            while (state.CurrentPhase != TurnPhase.Combat && guard++ < 8)
            {
                if (coordinator.ExecuteTutorialCommand(new PassPhaseCommand(PlayerIndex.Player)) != CommandResult.Success)
                {
                    break;
                }
            }

            if (state.Players[0].Board.CoreActive[0].Card != null)
            {
                state.Players[0].Board.CoreActive[0].Card.SetReady();
            }
            if (state.Players[0].CurrentNP < MatchState.AttackNP)
            {
                state.Players[0].CurrentNP = MatchState.AttackNP;
            }

            lastPhase = state.CurrentPhase;
            coordinator.SyncHand();
            if (presenter != null) presenter.Repaint(state, engine);
        }

        // ── Gates ───────────────────────────────────────────────────────────────────────────

        bool Evaluate()
        {
            switch (step.Gate)
            {
                case TutorialGate.Continue:
                    return true;
                case TutorialGate.ReadCards:
                    return ContainsAll(step.Required, readCards);
                case TutorialGate.TapCallouts:
                    return ContainsAll(step.Required, calloutsDone);
                case TutorialGate.BoardHits:
                    return ContainsAll(step.Required, hits);
                case TutorialGate.NodeTaken:
                    return TutorialBattleSetup.PlayerControlsNode(state, TutorialBattleSetup.NodeOne);
                case TutorialGate.AbilityPlayed:
                    return state.Players[0].CurrentNP < npAtStep
                        || TutorialBattleSetup.HandCard(state, PlayerIndex.Player, TutorialBattleSetup.AbilityId) == null;
                case TutorialGate.PhasesSeen:
                    return phaseAdvances >= TutorialBattleContent.PhaseStepCount;
                case TutorialGate.CoreStruck:
                    return state.Players[1].CoreDurability < enemyCoreAtStep;
                default:
                    return false;
            }
        }

        static bool ContainsAll(string[] required, HashSet<string> found)
        {
            for (int i = 0; i < required.Length; i++)
            {
                if (!found.Contains(required[i])) return false;
            }
            return true;
        }

        static int CountFound(string[] required, HashSet<string> found)
        {
            int count = 0;
            for (int i = 0; i < required.Length; i++)
            {
                if (found.Contains(required[i])) count++;
            }
            return count;
        }

        string HintForPage()
        {
            if (stepSatisfied)
            {
                return stepIndex == StepCount - 1 ? "Tap FINISH to record the tutorial." : "Done. Tap CONTINUE.";
            }

            switch (step.Gate)
            {
                case TutorialGate.ReadCards:
                    return $"Cards read {CountFound(step.Required, readCards)} / {step.Required.Length}. Tap each card in your hand.";
                case TutorialGate.TapCallouts:
                    return $"Numbers read {CountFound(step.Required, calloutsDone)} / {step.Required.Length}. Tap the callout on the card.";
                case TutorialGate.BoardHits:
                    return $"Objects found {CountFound(step.Required, hits)} / {step.Required.Length}. Click the highlighted object.";
                case TutorialGate.NodeTaken:
                    return "Drag a Unit onto the glowing Node 1 Active socket. Tap the card, then the socket, also works.";
                case TutorialGate.AbilityPlayed:
                    return "Tap the Ability in your hand. It costs 1 NP.";
                case TutorialGate.PhasesSeen:
                    return $"{phaseAdvances} / {TutorialBattleContent.PhaseStepCount} phases — {TutorialBattleContent.PhaseBlurb(state.CurrentPhase)}";
                case TutorialGate.CoreStruck:
                    return input.Selected == null
                        ? "Click your Core Active unit first."
                        : "Now click the enemy Core plate.";
                default:
                    return string.Empty;
            }
        }

        // ── Input ───────────────────────────────────────────────────────────────────────────

        void OnCardClicked(CardData data)
        {
            if (data == null || step == null) return;

            if (step.Gate == TutorialGate.ReadCards && Array.IndexOf(step.Required, data.id) >= 0)
            {
                readCards.Add(data.id);
            }

            // The card pages sit in Draw, where a tap is not a play. Show what was tapped: reading is the
            // interaction, and without this the only feedback would be the checkmark in the hint.
            if (data.Instance != null)
            {
                presenter.ShowCard(data.Instance, state, "YOUR HAND  //  " + data.title);
            }
        }

        void OnBoardClicked(BoardHit hit)
        {
            if (hit == null || step == null || step.Gate != TutorialGate.BoardHits) return;

            string described = hit.Describe();
            if (Array.IndexOf(step.Required, described) >= 0)
            {
                hits.Add(described);
            }
        }

        void OnCallout(string key)
        {
            if (step == null || step.Gate != TutorialGate.TapCallouts) return;
            if (Array.IndexOf(step.Required, key) >= 0) calloutsDone.Add(key);
        }

        void OnPhase()
        {
            if (step == null || step.Gate != TutorialGate.PhasesSeen) return;
            if (phaseAdvances >= TutorialBattleContent.PhaseStepCount) return;
            if (state == null || state.ActivePlayer != PlayerIndex.Player) return;

            CommandResult result = coordinator.ExecuteTutorialCommand(new PassPhaseCommand(PlayerIndex.Player));
            if (result != CommandResult.Success)
            {
                coordinator.ShowNotice($"The phase did not pass ({result}).");
                return;
            }

            phaseAdvances++;
            lastPhase = state.CurrentPhase;
            coach.SetPhase(state.CurrentPhase, true);
            if (phaseAdvances >= TutorialBattleContent.PhaseStepCount)
            {
                coach.SetPhaseButtonEnabled(false);
            }
        }

        void OnNext()
        {
            if (finishing || step == null) return;
            if (!Evaluate()) return;

            if (stepIndex >= StepCount - 1)
            {
                Finish();
                return;
            }

            stepIndex++;
            PrepareStep();
        }

        void OnSkip()
        {
            if (finishing) return;
            Finish();
        }

        // ── Resolvers ───────────────────────────────────────────────────────────────────────

        void InstallResolvers()
        {
            if (hand == null) return;
            if (hand.playResolver != gatedPlay) hand.playResolver = gatedPlay;
            if (hand.playResolverWithSlot != gatedPlaySlot) hand.playResolverWithSlot = gatedPlaySlot;
        }

        bool GatePlay(CardData data)
        {
            if (step != null && step.Gate == TutorialGate.NodeTaken)
            {
                coordinator.ShowNotice("A Unit has to go on Node 1's Active socket, not above the play line.");
                return false;
            }

            return innerPlay != null && innerPlay(data);
        }

        bool GatePlaySlot(CardData data, BoardSlot slot)
        {
            if (step != null && step.Gate == TutorialGate.NodeTaken)
            {
                bool rightSocket = slot != null
                    && slot.Type == SlotType.NodeActive
                    && slot.NodeIndex == TutorialBattleSetup.NodeOne
                    && slot.Index == 0;
                if (!rightSocket)
                {
                    coordinator.ShowNotice("Not that socket — drop the Unit on Node 1's Active.");
                    return false;
                }
            }

            return innerPlaySlot != null && innerPlaySlot(data, slot);
        }

        /// <summary>
        /// The two-click deploy path bypasses the hand's play resolver, so it asks this before the play is
        /// committed. A refused socket keeps the card armed, which is what lets the player try again.
        /// </summary>
        bool GateDeploy(CardData data, BoardSlot slot)
        {
            if (step == null || step.Gate != TutorialGate.NodeTaken) return true;

            bool rightSocket = slot != null
                && slot.Type == SlotType.NodeActive
                && slot.NodeIndex == TutorialBattleSetup.NodeOne
                && slot.Index == 0;
            if (!rightSocket)
            {
                coordinator.ShowNotice("Not that socket — put the Unit on Node 1's Active.");
            }
            return rightSocket;
        }

        /// <summary>
        /// Keeps the Core-strike page from spending the once-per-Combat attack on a unit instead of the
        /// Core the page is teaching. A refused target leaves the attacker picked up.
        /// </summary>
        bool GateAttack(CardInstance attacker, CardInstance target)
        {
            if (step != null && step.Gate == TutorialGate.CoreStruck && target != null)
            {
                coordinator.ShowNotice("For this lesson, strike the enemy Core itself.");
                return false;
            }
            return true;
        }

        // ── Focus and callouts ──────────────────────────────────────────────────────────────

        void UpdateFocus()
        {
            if (presenter == null) return;

            switch (step.Gate)
            {
                case TutorialGate.BoardHits:
                    FocusBoardHitStep();
                    break;
                case TutorialGate.NodeTaken:
                    FocusTile(presenter.TileForSlot(SlotType.NodeActive, 0, TutorialBattleSetup.NodeOne, PlayerIndex.Player));
                    FocusHandCard(TutorialBattleSetup.DeployUnitId);
                    break;
                case TutorialGate.AbilityPlayed:
                    FocusHandCard(TutorialBattleSetup.AbilityId);
                    break;
                case TutorialGate.PhasesSeen:
                    FocusScreen(presenter.hud != null ? presenter.hud.BannerRect : null);
                    break;
                case TutorialGate.CoreStruck:
                    if (input != null && input.Selected != null)
                    {
                        FocusTile(presenter.CorePlateTile(PlayerIndex.Opponent));
                    }
                    else
                    {
                        FocusTile(presenter.TileForSlot(SlotType.CoreActive, 0, -1, PlayerIndex.Player));
                    }
                    break;
                default:
                    ClearFocus();
                    break;
            }
        }

        void FocusBoardHitStep()
        {
            if (Need("YOUR CORE")) { FocusTile(presenter.CorePlateTile(PlayerIndex.Player)); return; }
            if (Need("NODE 1")) { FocusTile(presenter.NodePlateTile(TutorialBattleSetup.NodeOne)); return; }
            if (Need("YOUR PROTOCOL")) { FocusTile(presenter.TileForSlot(SlotType.Protocol, 0, -1, PlayerIndex.Player)); return; }
            if (Need("YOUR CORE ACTIVE")) { FocusTile(presenter.TileForSlot(SlotType.CoreActive, 0, -1, PlayerIndex.Player)); return; }
            if (Need("YOUR CORE BENCH 1")) { FocusTile(presenter.TileForSlot(SlotType.CoreBench, 0, -1, PlayerIndex.Player)); return; }
            if (Need("NODE 2")) { FocusTile(presenter.NodePlateTile(TutorialBattleSetup.NodeTwo)); return; }
            ClearFocus();
        }

        bool Need(string described)
        {
            return Array.IndexOf(step.Required, described) >= 0 && !hits.Contains(described);
        }

        void FocusTile(BattlefieldPresenter.Tile tile)
        {
            if (tile == null || tile.Body == null)
            {
                ClearFocus();
                return;
            }

            if (focusedTile != tile)
            {
                if (focusedTile != null && focusedTile.Mark == BattlefieldPresenter.PickMark.Tutorial)
                {
                    focusedTile.Mark = BattlefieldPresenter.PickMark.None;
                }
                focusedTile = tile;
                focusedScreen = null;
                focusedWorld = null;
                coach.SetWorldFocus(tile.Body.transform, tile.Size);
            }

            if (tile.Mark == BattlefieldPresenter.PickMark.None)
            {
                presenter.Mark(tile, BattlefieldPresenter.PickMark.Tutorial);
            }
        }

        void FocusScreen(RectTransform target)
        {
            if (target == null)
            {
                ClearFocus();
                return;
            }
            if (focusedScreen == target) return;

            ClearFocus();
            focusedScreen = target;
            coach.SetScreenFocus(target);
        }

        void FocusHandCard(string definitionId)
        {
            if (hand == null) return;
            IReadOnlyList<CardView> cards = hand.Cards;
            for (int i = 0; i < cards.Count; i++)
            {
                CardView view = cards[i];
                if (view == null || view.Data == null || view.Data.id != definitionId) continue;
                if (focusedWorld == view.transform) return;
                if (focusedTile != null && focusedTile.Mark == BattlefieldPresenter.PickMark.Tutorial)
                {
                    focusedTile.Mark = BattlefieldPresenter.PickMark.None;
                }
                focusedTile = null;
                focusedScreen = null;
                focusedWorld = view.transform;
                coach.SetWorldFocus(view.transform, view.Size);
                return;
            }
        }

        void ClearFocus()
        {
            if (focusedTile != null && focusedTile.Mark == BattlefieldPresenter.PickMark.Tutorial)
            {
                focusedTile.Mark = BattlefieldPresenter.PickMark.None;
            }
            focusedTile = null;
            focusedScreen = null;
            focusedWorld = null;
            if (coach != null) coach.ClearFocus();
        }

        void KeepCalloutCardOpen()
        {
            if (step == null || step.Gate != TutorialGate.TapCallouts || focusCard == null) return;
            if (presenter == null || presenter.hud == null) return;
            if (!presenter.hud.IsReaderVisible) ShowFocusCard();
        }

        void ShowFocusCard()
        {
            if (presenter == null || focusCard == null) return;
            presenter.ShowCard(focusCard, state, "YOUR HAND  //  " + focusCard.Definition.Name);
        }

        CardInstance ResolveFocusCard(string definitionId)
        {
            CardInstance card = TutorialBattleSetup.HandCard(state, PlayerIndex.Player, definitionId);
            if (card != null) return card;

            // A pool reshuffle can drop the named example. Fall back to the hand card that still shows the
            // feature the page is teaching, so the callout never points at a card that is not there.
            IReadOnlyList<CardInstance> handCards = state.Players[0].Hand;
            if (definitionId == TutorialBattleSetup.ShieldUnitId)
            {
                for (int i = 0; i < handCards.Count; i++)
                {
                    if (handCards[i].Definition.Type == CardType.Unit && handCards[i].Definition.Shield > 0) return handCards[i];
                }
            }
            return handCards.Count > 0 ? handCards[0] : null;
        }

        IReadOnlyList<TutorialCallout> BuildCallouts(CardDefinition definition)
        {
            CardFaceView.FaceZones zones = CardFaceView.ZonesFor(definition.Rarity);
            var list = new List<TutorialCallout>(step.Required.Length);

            for (int i = 0; i < step.Required.Length; i++)
            {
                switch (step.Required[i])
                {
                    case "Cost":
                        list.Add(new TutorialCallout("Cost", "COST " + definition.Cost,
                            Normalize(zones.Cost)));
                        break;
                    case "Atk":
                        list.Add(new TutorialCallout("Atk", "ATK " + definition.Atk,
                            Normalize(zones.Atk)));
                        break;
                    case "Hp":
                        list.Add(new TutorialCallout("Hp", "HP " + definition.Hp,
                            Normalize(zones.Hp)));
                        break;
                    case "Shield":
                        list.Add(new TutorialCallout("Shield", "SHIELD " + definition.Shield,
                            Normalize(zones.Shield), rightSide: true));
                        break;
                }
            }

            return list;
        }

        static Vector2 Normalize(CardFaceView.LabelZone zone)
        {
            return new Vector2(zone.X / 832f, zone.Y / 1216f);
        }

        void UpdatePhaseReadout()
        {
            if (step == null || !step.ShowsPhaseTrack) return;
            if (phaseSeen && lastPhase == state.CurrentPhase) return;
            phaseSeen = true;
            lastPhase = state.CurrentPhase;
            coach.SetPhase(state.CurrentPhase, true);
        }

        // ── Completion ──────────────────────────────────────────────────────────────────────

        async void Finish()
        {
            if (finishing) return;
            finishing = true;

            try
            {
                PlayerProfileService service = PlayerProfileService.Instance;
                if (service != null && service.CurrentProfile != null)
                {
                    AuthResult result = await service.MarkTutorialCompletedAsync();
                    if (!result.Success)
                    {
                        Debug.LogWarning("[Tutorial] Could not record completion; it will show again next launch.");
                        finishing = false;
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Tutorial] Completion save failed: {e.Message}");
                finishing = false;
                return;
            }

            if (coach != null) coach.HidePanel();
            AuthFlowController.Instance?.OnTutorialCompleted();
        }

        bool ValidateReferences()
        {
            bool valid = true;
            valid &= Check(coordinator, nameof(coordinator));
            valid &= Check(presenter, nameof(presenter));
            valid &= Check(input, nameof(input));
            valid &= Check(hand, nameof(hand));
            valid &= Check(coach, nameof(coach));
            return valid;
        }

        static bool Check(UnityEngine.Object value, string fieldName)
        {
            if (value != null) return true;
            Debug.LogError($"[{nameof(TutorialBattleDirector)}] Assign {fieldName} in the Inspector.");
            return false;
        }
    }
}
