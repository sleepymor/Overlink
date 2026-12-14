using System;
using System.Collections.Generic;
using Overlink.Cards;
using Overlink.Core;
using UnityEngine;

namespace Overlink.Match
{
    /// <summary>
    /// Turns pointer clicks on the tabletop into match actions.
    /// <para>
    /// Three jobs, in this order of precedence: <b>attack</b> (click one of your Ready units, then click what
    /// it should hit), <b>block</b> (during the opponent's Combat step, click one of your units and then the
    /// attack it answers), and <b>inspect</b> (click anything on the table and read what is behind it). The
    /// keyboard bindings on <see cref="GameCoordinator"/> still work, so this is an addition rather than a
    /// replacement - but the legend on the board advertises the mouse first, because a player who has never
    /// seen the key list has no way to guess it.
    /// </para>
    /// <para>
    /// The split of responsibility is the one the drop targeting already uses. This component owns
    /// <em>dialogue state</em> - which unit is picked up, which pile is being read, and nothing else. It asks
    /// <see cref="BattlefieldPresenter"/> what is under the pointer (geometry, no rules) and
    /// <see cref="GameCoordinator"/> whether acting on it is legal (rules, no geometry). It never mutates
    /// <see cref="MatchState"/> itself, and it never treats a lit socket as proof a move is legal: the marks
    /// are rebuilt from these same queries on every change, and a query re-run against a stale state is what
    /// a mark is checked against before a command leaves.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class BattlefieldInput : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The match owner. Found automatically when left empty.")]
        public GameCoordinator coordinator;

        [Tooltip("The board view, which supplies the hit-test. Found automatically when left empty.")]
        public BattlefieldPresenter presenter;

        [Tooltip("The hand. Its drag state gates every click here: the fan sits inside the tabletop's " +
                 "footprint, so a click that picks up a card also lands on a socket behind it.")]
        public HandController hand;

        // Not serialized and not [SerializeField]: this is the rail's own four keys, and the HUD is the
        // coordinator's object to create. Found after it exists and re-found after a domain reload wipes it.
        BattlefieldHud hud;

        [Header("Keys")]
        [Tooltip("Puts the picked-up unit down and takes the details panel off screen. Does NOT end the " +
                 "opponent's block window - a reflexive Escape should not cost a player their only defensive " +
                 "move. Use the done-blocking key for that.")]
        public KeyCode cancelKey = KeyCode.Escape;

        [Tooltip("Browses backwards through the pile the details panel is showing.")]
        public KeyCode pilePrevKey = KeyCode.LeftArrow;

        [Tooltip("Browses forwards through the pile the details panel is showing.")]
        public KeyCode pileNextKey = KeyCode.RightArrow;

        [Tooltip("Lets the opponent's attacks land without waiting for the window's timeout.")]
        public KeyCode doneBlockingKey = KeyCode.Return;

        /// <summary>
        /// Why a unit is currently picked up. The two are not interchangeable: an attacker was nominated by a
        /// player who is swinging, a blocker by a player who is defending, and each is only valid while the
        /// half-turn that offered it is still running. Keeping them apart is what stops a blocker picked up
        /// during the opponent's Combat step from being re-read as an attacker the moment the window closes -
        /// which would offer the player an attack on the opponent's turn.
        /// </summary>
        enum PickMode
        {
            None,
            Attack,
            Retreat,
            Block,
        }

        PickMode mode;
        CardInstance selected;
        CardInstance inspected;
        readonly List<CardInstance> targets = new List<CardInstance>();

        /// <summary>
        /// Raised for every click the tabletop resolves, including clicks that only open the reader. The
        /// tutorial listens here because a lesson can ask the player to click a plate or an empty socket,
        /// which changes no match state and therefore cannot be observed by polling.
        /// </summary>
        public event Action<BoardHit> BoardClicked;

        /// <summary>
        /// Asked before a two-click deploy lands. Null outside a tutorial (every socket the engine accepts
        /// is allowed); the tutorial uses it so a lesson that needs one specific socket can refuse another
        /// without the player losing the card.
        /// </summary>
        public Func<CardData, BoardSlot, bool> deployGate;

        /// <summary>
        /// Asked before an attack is committed. Null outside a tutorial. The tutorial uses it to keep a
        /// Core-strike page from spending the unit's attack on a different target.
        /// </summary>
        public Func<CardInstance, CardInstance, bool> attackGate;

        // Two-click deploy: the player taps a card in the hand, which sets this, then taps a socket to
        // deploy it there. Cleared on deploy, cancel, or a click on anything that is not a legal deploy
        // socket. While set, board clicks go to deploy first and the attack/block/inspect paths sleep.
        CardData deployCard;

        // The Bench units the picked-up Active may be traded for: the second half of what an Attack pick
        // offers. Deliberately not a third PickMode - the player does not announce whether they mean to attack
        // or to retreat, they pick the unit up and both lists light at once, and the click on a red or a blue
        // socket is what decides it. A mode switch here would be a gesture performed twice for one choice.
        readonly List<CardInstance> retreats = new List<CardInstance>();

        // The discard being read, and how far into it. Kept here rather than in the presenter because "which
        // card am I looking at" is dialogue state, not board state, and it has to survive a repaint.
        CardInstance[] browsed;
        string browsedName;
        int browseIndex;

        void Awake()
        {
            if (coordinator == null)
            {
                coordinator = GetComponent<GameCoordinator>();
                if (coordinator == null)
                {
                    coordinator = FindObjectOfType<GameCoordinator>();
                }
            }

            if (presenter == null)
            {
                presenter = GetComponent<BattlefieldPresenter>();
                if (presenter == null)
                {
                    presenter = FindObjectOfType<BattlefieldPresenter>();
                }
            }

            // Found rather than required, because a scene with no hand still wants a clickable board - and
            // because the guard this feeds is only ever as good as the wiring. A null hand means "nothing is
            // blocking the pointer", which is the safe default for a board with no fan on it.
            if (hand == null)
            {
                hand = coordinator != null && coordinator.handController != null
                    ? coordinator.handController
                    : FindObjectOfType<HandController>();
            }

            WireHud();

            if (hand != null)
            {
                hand.CardClicked += OnHandCardClicked;

                // The fan and the board both live over the same sockets. This is the one question that
                // decides who gets a click aimed at one of them, and the hand asks it before it starts a
                // press - see HandController.pointerYieldsToBoard.
                hand.pointerYieldsToBoard = BoardCanActAtPointer;
            }
        }

        /// <summary>
        /// Subscribes to the rail's press event. The coordinator runs at execution order -100 against this
        /// component's 200, so by the time this Awake fires the HUD it binds to has already been Ensured and its
        /// rail built - a null here therefore means no HUD in the scene at all rather than a race, and the retry
        /// in <see cref="Update"/> exists for the case that actually produces one: a domain reload.
        /// <para>
        /// Only four of the rail's keys land here. The rest fire commands on the board and belong to the
        /// coordinator, which subscribes to the same event: a button presses at whoever is listening, and the
        /// split follows who owns the state the press acts on, not which object drew the button.
        /// </para>
        /// </summary>
        void WireHud()
        {
            hud = BattlefieldHud.Find();
            if (hud == null)
            {
                return;
            }

            hud.RailPressed -= OnRailPressed;
            hud.RailPressed += OnRailPressed;
        }

        void OnDestroy()
        {
            if (hud != null)
            {
                hud.RailPressed -= OnRailPressed;
            }

            if (hand != null)
            {
                hand.CardClicked -= OnHandCardClicked;

                // Only this component installs the seam, so a destroyed one has nothing to leave behind:
                // pointing the fan at a destroyed consumer would keep it asking about a board that is gone.
                hand.pointerYieldsToBoard = null;
                hand.PointerDeferred = false;
            }
        }

        void OnRailPressed(BattlefieldHud.RailKey key)
        {
            switch (key)
            {
                case BattlefieldHud.RailKey.SwingCore:
                    if (inspected != null && coordinator.CanPlayerAttackWith(inspected))
                    {
                        Pick(inspected, coordinator.TargetsForPlayerAttack(inspected), PickMode.Attack);
                        coordinator.ShowNotice("Choose an enemy target or the opposing Core (1 NP).");
                    }
                    break;
                case BattlefieldHud.RailKey.SwingNode1:
                    if (inspected != null)
                    {
                        var choices = coordinator.RetreatChoicesForPlayer(inspected);
                        if (choices.Count > 0)
                        {
                            Pick(inspected, choices, PickMode.Retreat);
                            coordinator.ShowNotice("Choose an allied Bench unit to retreat (1 NP).");
                        }
                    }
                    break;
                case BattlefieldHud.RailKey.DoneBlocking:
                    DoneBlocking();
                    break;

                // The same gesture the card itself offers: pick a unit up, then ask for its skill. Clearing the
                // selection first is not cosmetic - the activation exhausts the unit and repaints its socket, and
                // a mark left pointing at a card that no longer can act is the thing DropStaleSelection exists
                // to sweep up one frame later.
                case BattlefieldHud.RailKey.Activate:
                    if (inspected != null && coordinator.CanPlayerActivateWith(inspected))
                    {
                        CardInstance activator = inspected;
                        ClearSelection();
                        coordinator.TryPlayerActivateWith(activator);
                    }
                    break;

                case BattlefieldHud.RailKey.PilePrev:
                    StepBrowse(-1);
                    break;

                case BattlefieldHud.RailKey.PileNext:
                    StepBrowse(1);
                    break;
            }
        }

        void Update()
        {
            if (presenter == null || coordinator == null)
            {
                return;
            }

            // A match that has not booted yet, or one that has ended, has no moves to offer. The details panel
            // is left alone so a player who conceded can still read what was on the table.
            if (coordinator.GetMatchState() == null)
            {
                return;
            }

            // A script recompile while the game is running wipes this non-serialized reference and every event
            // subscription with it, and Awake is not called again. Without the retry the rail's dialogue keys
            // would go on being drawn and stop answering, so recovery costs one FindObjectsOfType on the frame
            // after the reload rather than one per frame.
            if (hud == null)
            {
                WireHud();
            }

            PublishPointerDisposition();

            DropStaleSelection();
            DropStaleDeploy();

            Hover();

            if (Input.GetKeyDown(cancelKey))
            {
                // Cancel means "put the unit down", not "give up my blocks". The window is closed by Enter, or
                // by its timeout: a player who hits Escape reflexively still has their answer to give, which is
                // the same reasoning that keeps an off-table misclick from closing it in Click().
                ClearSelection();
                ClearBrowse();
                ClearDeployMode();
                inspected = null;
                presenter.ClearDetails();
            }
            else if (Input.GetKeyDown(doneBlockingKey))
            {
                DoneBlocking();
            }

            BrowsePile();
            PublishDialogueRail();

            // One question for every click: is this one the board's? UI that merely occupies the screen (the
            // fan, a dimmed button, the preview card) loses to a socket the current gesture can actually use,
            // and keeps every click it cannot. The old shape asked three separate guards and a click over the
            // preview silently cancelled the pick instead of reaching the target behind it.
            if (Input.GetMouseButtonDown(0))
            {
                // A tutorial panel or callout owns its click. Letting the board read it as well would close
                // the card the player is being asked to read, or fire the socket behind the panel.
                if (coordinator != null && coordinator.IsPointerOverOverlay(Input.mousePosition))
                {
                    return;
                }

                if (ClickBelongsToBoard())
                {
                    Click();
                }
                else if (presenter.IsPointerOverInspect(Input.mousePosition))
                {
                    // The card held up for reading is not a wall. A click that could not reach a socket goes
                    // to the card itself: it puts the preview down, and with it whatever pick was standing.
                    ClearSelection();
                    ClearBrowse();
                    inspected = null;
                    presenter.ClearDetails();
                }
            }
        }

        /// <summary>
        /// True while the player is half-way through placing something: a hand card armed for deployment, or a
        /// unit picked up to attack, retreat or block. Both gestures are the same contract - the next click
        /// chooses where, and everything drawn over the board is in the way until it does.
        /// </summary>
        bool Placing => deployCard != null || selected != null;

        /// <summary>
        /// Tells the hand whether it is in the way this frame. Written every frame rather than raised on
        /// enter and exit, because the gesture can end without anybody calling back: a unit dies, the phase
        /// rolls over, the match ends. The hand reads this as "drop the fan clear of the board".
        /// </summary>
        void PublishPointerDisposition()
        {
            if (hand != null)
            {
                hand.PointerDeferred = Placing;
            }
        }

        /// <summary>
        /// Whether a mouse-down belongs to the board rather than to something drawn over it.
        /// <para>
        /// The UI is offered the pointer first, and that is the right default: the hand fan lies inside the
        /// tabletop's footprint, the rail sits over the player's own Bench rank, and the preview card stands
        /// in front of the lens. None of them is an <em>offer</em> while the player is aiming, though - the
        /// sockets they are being asked to tap are precisely the ones those three cover - so a click the
        /// current gesture can use is taken back from them. A button that still does something keeps its
        /// click: ending a turn is not something to lose to a socket behind the button.
        /// </para>
        /// </summary>
        bool ClickBelongsToBoard()
        {
            Vector2 pointer = Input.mousePosition;

            if (coordinator != null && coordinator.IsPointerOverOverlay(pointer))
            {
                return false;
            }

            BattlefieldHud controls = hud != null ? hud : BattlefieldHud.Find();

            // A button that still does something always wins. Ending a turn is not something to lose to a
            // socket that happens to be behind the button.
            if (controls != null && controls.IsPointerOverControls(pointer, true))
            {
                return false;
            }

            if (presenter == null)
            {
                return false;
            }

            // Everything below this point is drawn over the table without being an offer: the fan lies inside
            // the tabletop's footprint, the rail's dimmed buttons hang over the player's Bench rank, and the
            // preview card stands in front of the lens. A click that lands on none of them is simply a click
            // on the board, which is the ordinary case and has to stay free.
            bool overInertUi = (controls != null && controls.IsPointerOverControls(pointer))
                || (hand != null && hand.IsPointerOverHand())
                || presenter.IsPointerOverInspect(pointer);

            if (!overInertUi)
            {
                return true;
            }

            // Over one of them, the board only takes the click if the gesture in flight can use what is under
            // it - and then it takes it back, because a lit socket the player cannot reach through a card is
            // a socket the player cannot use at all.
            return BoardCanActAtPointer(pointer);
        }

        /// <summary>
        /// Whether the current gesture has something to do at <paramref name="pointer"/>. This is the same
        /// judgement the click itself makes a moment later, which is the point: a pointer the board claims
        /// and then finds nothing to do with would have stolen the click from the hand for no reason.
        /// </summary>
        bool BoardCanActAtPointer(Vector2 pointer)
        {
            if (presenter == null || coordinator == null)
            {
                return false;
            }

            BoardHit hit = presenter.FindHitAt(Camera.main, pointer);
            if (hit == null)
            {
                return false;
            }

            if (deployCard != null)
            {
                return IsDeploySocket(hit);
            }

            if (selected == null)
            {
                return false;
            }

            switch (mode)
            {
                case PickMode.Attack:
                    // The Core is the one target that is not a card, so it is asked about separately - the
                    // same way TryCommitAttack asks it.
                    if (hit.Kind == BoardHitKind.OpponentCore)
                    {
                        return coordinator.CanPlayerAttackCore(selected);
                    }
                    return hit.Card != null && (targets.Contains(hit.Card) || retreats.Contains(hit.Card));

                case PickMode.Retreat:
                    return hit.Card != null && targets.Contains(hit.Card);

                case PickMode.Block:
                    return hit.Card != null && targets.Contains(hit.Card);

                default:
                    return false;
            }
        }

        /// <summary>
        /// Whether an armed card could actually be deployed onto this hit. Asked without the player having
        /// clicked yet, so it must not paint anything - it re-derives legality from the coordinator rather
        /// than trusting the glow, which is the rule the whole click layer is built on.
        /// </summary>
        bool IsDeploySocket(BoardHit hit)
        {
            if (deployCard == null || hit == null)
            {
                return false;
            }

            if (hit.Kind != BoardHitKind.Socket && hit.Kind != BoardHitKind.Protocol)
            {
                return false;
            }

            if (hit.Owner != PlayerIndex.Player || hit.Card != null)
            {
                return false;
            }

            var slot = new BoardSlot(hit.SlotType, hit.SlotIndex, hit.NodeIndex);
            return coordinator.CanDeployTo(deployCard, slot);
        }

        /// <summary>
        /// Lets the opponent's attacks land instead of waiting out the window. The body of the Enter key and of
        /// the rail's DONE BLOCKING button, and both share its refusal: outside the window there is nothing to
        /// be done early, and saying so would be a notice about a thing the player did not do.
        /// </summary>
        void DoneBlocking()
        {
            if (coordinator == null || !coordinator.PlayerBlockWindowOpen)
            {
                return;
            }

            ClearSelection();
            coordinator.CloseBlockWindow();
        }

        /// <summary>
        /// Publishes the rail keys that act on dialogue state rather than on the board: the picked-up unit's
        /// skill, and the two steps through a pile the reader is open on. Derived every frame from the same
        /// queries the click path asks, so a button and the gesture it duplicates disagree only if this file
        /// stops asking the coordinator.
        /// </summary>
        void PublishDialogueRail()
        {
            if (hud == null)
            {
                return;
            }

            bool inspecting = inspected != null && mode == PickMode.None;
            bool canAttack = inspecting && coordinator.CanPlayerAttackWith(inspected)
                && (coordinator.TargetsForPlayerAttack(inspected).Count > 0 || coordinator.CanPlayerAttackCore(inspected));
            bool canRetreat = inspecting && coordinator.RetreatChoicesForPlayer(inspected).Count > 0;
            hud.SetRail(BattlefieldHud.RailKey.SwingCore, canAttack, true, "ATTACK - 1 NP");
            hud.SetRail(BattlefieldHud.RailKey.SwingNode1, canRetreat, true, "RETREAT - 1 NP");
            hud.SetRail(BattlefieldHud.RailKey.Activate,
                inspecting && coordinator.CanPlayerActivateWith(inspected));

            // One card in a pile has nowhere to step to, so the pair leaves rather than sitting dimmed.
            bool browsing = browsed != null && browsed.Length > 1;
            hud.SetRail(BattlefieldHud.RailKey.PilePrev, browsing);
            hud.SetRail(BattlefieldHud.RailKey.PileNext, browsing);
        }

        /// <summary>
        /// Releases a picked-up unit the moment it stops being able to do what it was picked up for. A unit
        /// that exhausted itself, died, or was promoted off its Active socket all end up here, and the
        /// selection drops rather than lingering on a socket that no longer means anything.
        /// </summary>
        void DropStaleSelection()
        {
            if (selected == null)
            {
                return;
            }

            bool stillValid = mode == PickMode.Attack ? coordinator.CanPlayerAttackWith(selected)
                : mode == PickMode.Retreat ? coordinator.RetreatChoicesForPlayer(selected).Count > 0
                : coordinator.PlayerBlockWindowOpen && coordinator.CanPlayerBlockWith(selected);

            if (!stillValid)
            {
                ClearSelection();
            }
        }

        /// <summary>
        /// Releases an armed card the moment the half-turn that offered it is gone. Without this an arm taken
        /// in Main would survive into Combat or into the opponent's turn, and every click after it would be
        /// spent on a play the engine is guaranteed to refuse - with the sockets still glowing at the player.
        /// </summary>
        void DropStaleDeploy()
        {
            if (deployCard == null)
            {
                return;
            }

            MatchState state = coordinator.GetMatchState();
            bool stillOffered = state != null
                && !state.IsMatchOver()
                && state.CurrentPhase == TurnPhase.Main
                && state.ActivePlayer == PlayerIndex.Player;

            if (!stillOffered)
            {
                ClearDeployMode();
            }
        }

        // ---- Hover ---------------------------------------------------------------------

        /// <summary>
        /// Sheens the tile under the pointer when it is something the player could act on. Deliberately subtle,
        /// and deliberately not a rules verdict: it answers "is there a clickable thing here", which is why it
        /// consults the same queries the click does instead of keeping its own notion of affordance.
        /// </summary>
        void Hover()
        {
            // The sheen follows the click exactly: a tile the board would not be given a click over is not a
            // tile to light up either, or the pointer would advertise a move the button cannot make.
            if (!ClickBelongsToBoard())
            {
                presenter.SetHover(null);
                return;
            }

            BoardHit hit = presenter.FindHitAt(Camera.main, Input.mousePosition);
            presenter.SetHover(hit != null && IsActionable(hit) ? hit.Tile : null);
        }

        bool IsActionable(BoardHit hit)
        {
            switch (hit.Kind)
            {
                case BoardHitKind.DeckPile:
                case BoardHitKind.DiscardPile:
                case BoardHitKind.Plate:
                case BoardHitKind.PlayerCore:
                    return true;

                case BoardHitKind.OpponentCore:
                    // Only while an attacker is picked up: otherwise it is a counter to read, not a target,
                    // and Inspect handles the read.
                    return mode == PickMode.Attack;

                case BoardHitKind.Socket:
                case BoardHitKind.Protocol:
                    // A card is worth reading, and an empty socket of ours is worth dropping into; the
                    // opponent's empties are neither, so they stay dull under the pointer.
                    return hit.Card != null || hit.IsOwnSocket;

                default:
                    return false;
            }
        }

        // ---- Click ---------------------------------------------------------------------

        void Click()
        {
            HandleBoardClick(presenter.FindHitAt(Camera.main, Input.mousePosition));
        }

        // Also used by runtime tests so they exercise the same action precedence as a pointer click.
        void HandleBoardClick(BoardHit hit)
        {
            if (hit == null)
            {
                // Off the table. Cancel the selection, the arm and the reader, but leave the opponent's block
                // window alone: a player who missed the board by a pixel has not decided to give up their
                // blocks. An armed card counts as cancelled too - the player has just dismissed the whole
                // gesture, and staying armed would make the next stray click a deployment.
                ClearSelection();
                ClearBrowse();
                ClearDeployMode();
                inspected = null;
                presenter.ClearDetails();
                return;
            }

            BoardClicked?.Invoke(hit);

            // Two-click deploy takes priority: a card was tapped in the hand and the player is now
            // choosing which socket to deploy it to. A click on a free, player-owned socket deploys;
            // anything else cancels the deploy and returns to ordinary clicks.
            if (deployCard != null)
            {
                // Any own, empty socket is *tried*, not just the ones IsDeploySocket accepts: the engine's
                // refusal is what tells the player "not enough NP" or "that socket cannot host a Relay", and
                // swallowing the click because the answer is no would leave them guessing why the glow and
                // the click disagree.
                bool ownEmptySocket = (hit.Kind == BoardHitKind.Socket || hit.Kind == BoardHitKind.Protocol)
                    && hit.Owner == PlayerIndex.Player && hit.Card == null;

                if (ownEmptySocket)
                {
                    var slot = new BoardSlot(hit.SlotType, hit.SlotIndex, hit.NodeIndex);
                    if (deployGate != null && !deployGate(deployCard, slot))
                    {
                        // The gate has explained itself. Stay armed so another socket can still be tried.
                        return;
                    }

                    if (coordinator.TryPlayFromUISlot(deployCard, slot))
                    {
                        ClearDeployMode();
                        inspected = null;
                        presenter.ClearDetails();
                        return;
                    }

                    // The engine rejected the play - keep deploy mode active so the player can try another
                    // socket without re-selecting the card.
                    return;
                }

                ClearDeployMode();
                inspected = null;
                presenter.ClearDetails();
                return;
            }

            // 1. Setup owns the click while it is open. The only thing on the table a player can act on is a
            //    Unit they have nominated and changed their mind about; picking a fighter up, committing a
            //    block and reading a socket all wait until the lineup is confirmed, because none of them have
            //    anything to act on yet - no body is on the board and no turn has been taken.
            if (coordinator.IsSetupInProgress)
            {
                if (hit.Card != null && hit.Owner == PlayerIndex.Player)
                {
                    coordinator.ReturnLineupNomination(hit.Card);
                }
                else if (hit.Card != null)
                {
                    Inspect(hit);
                }
                return;
            }

            // 2. An in-flight selection gets first refusal, so a lit socket is always actionable from the
            //    keyboard-free path and never silently falls through to "show me this card instead".
            if (selected != null && mode == PickMode.Block && TryCommitBlock(hit))
            {
                return;
            }

            if (selected != null && mode == PickMode.Attack && TryCommitAttack(hit))
            {
                return;
            }

            if (selected != null && mode == PickMode.Retreat && hit.Card != null && targets.Contains(hit.Card))
            {
                CardInstance outgoing = selected;
                ClearSelection();
                inspected = null;
                coordinator.TryPlayerRetreatWith(outgoing, hit.Card);
                presenter.ClearDetails();
                return;
            }

            // 2b. The picked-up unit clicked a second time. AttackPickNotice has promised this gesture since
            //     the notice was written - "Click the same card to use its SKILL" - and it is the only way a
            //     unit whose whole point is its skill gets to use it with the mouse. No skill means the click
            //     is read as "put it down", which is also how a player takes back a pick without Escape.
            if (selected != null && hit.Card == selected)
            {
                CardInstance picked = selected;
                ClearSelection();
                inspected = null;

                if (coordinator.CanPlayerActivateWith(picked))
                {
                    presenter.ClearDetails();
                    coordinator.TryPlayerActivateWith(picked);
                }
                else
                {
                    presenter.ShowCard(picked, coordinator.GetMatchState(), hit.Describe());
                    inspected = picked;
                }
                return;
            }

            if (mode != PickMode.None) ClearSelection();

            // 3. Picking a unit up.
            if (TrySelect(hit))
            {
                inspected = null;
                presenter.ShowCard(hit.Card, coordinator.GetMatchState(), hit.Describe());
                return;
            }

            // 4. Nothing to do, so read the table instead.
            Inspect(hit);
        }

        bool TrySelect(BoardHit hit)
        {
            if (hit.Card == null)
            {
                return false;
            }

            string name = hit.Card.Definition.Name;

            if (coordinator.PlayerBlockWindowOpen && coordinator.CanPlayerBlockWith(hit.Card))
            {
                List<CardInstance> blockable = coordinator.AttackersBlockableBy(hit.Card);
                if (blockable.Count == 0)
                {
                    // Legal to commit, useless to commit: nothing in its battlefield is swinging. Rather than
                    // lighting a target list that is empty, fall through to the card's details and say why.
                    coordinator.ShowNotice($"{name} is ready, but no enemy in its battlefield is attacking.");
                    Inspect(hit);
                    return true;
                }

                Pick(hit.Card, blockable, PickMode.Block);
                coordinator.ShowNotice($"{name} is ready to block. Click the attacker it should meet, " +
                    "or Enter to let them swing.");
                return true;
            }

            // The gesture the legend on the board has always advertised - "Click a Ready unit, then a red
            // socket to attack or a blue one to retreat" - and the half of it that was missing: a click on
            // one of your own Ready Units is what picks it up. Both lists light at once because the player
            // has not announced which they mean; the colour of the socket they click is the answer.
            if (hit.Owner == PlayerIndex.Player && coordinator.CanPlayerAttackWith(hit.Card))
            {
                Pick(hit.Card, coordinator.TargetsForPlayerAttack(hit.Card), PickMode.Attack,
                    coordinator.RetreatChoicesForPlayer(hit.Card));
                coordinator.ShowNotice(AttackPickNotice(name, hit.Card));
                return true;
            }

            return false;
        }

        /// <summary>
        /// The single place a unit is picked up: state first, marks second, so the lit sockets are always
        /// derived from the same lists the next click will be judged against.
        /// </summary>
        void Pick(CardInstance card, List<CardInstance> list, PickMode forMode,
            List<CardInstance> retreatChoices = null)
        {
            selected = card;
            mode = forMode;
            if (hud != null) hud.SetTargetingPreview(forMode == PickMode.Attack || forMode == PickMode.Retreat);
            targets.Clear();
            if (list != null)
            {
                targets.AddRange(list);
            }

            retreats.Clear();
            if (retreatChoices != null)
            {
                retreats.AddRange(retreatChoices);
            }

            ClearBrowse();

            if (forMode == PickMode.Attack)
            {
                presenter.ShowAttack(card, targets, coordinator.CanPlayerAttackCore(card), retreats);
            }
            else if (forMode == PickMode.Retreat)
            {
                presenter.ShowAttack(card, new List<CardInstance>(), false, targets);
            }
            else
            {
                presenter.ShowBlockPick(card, targets);
            }
        }

        /// <summary>
        /// One line saying what the picked-up unit can still be made to do. Built from clauses rather than
        /// written out per case, because the three are independent - a unit can have attack targets, a printed
        /// skill, somewhere to retreat, and any subset of that list, and four hardcoded sentences get one of
        /// them wrong the first time a card has a skill and nowhere to retreat.
        /// <para>
        /// The retreat clause carries its price, because the price is the reason anybody declines it, and it
        /// appears at all only when the list is non-empty - which <see cref="CombatLegality.RetreatChoices"/>
        /// already filtered on affordability. A blue socket is therefore never a promise the NP balance cannot
        /// keep, which is the same reason the rail dims an unaffordable REROLL instead of lying about it.
        /// </para>
        /// </summary>
        string AttackPickNotice(string name, CardInstance card)
        {
            // The Core clause is offered only when a direct strike is actually available. Saying "click the
            // opponent's Core" over a Core the rules refuse would be a notice pointing at nothing, and the
            // Core's own glow is the one place the player would go looking.
            bool canCore = coordinator.CanPlayerAttackCore(card);
            string moves;
            if (targets.Count > 0)
            {
                moves = canCore
                    ? $"{name} is selected. Click a red socket, or the opponent's Core, to attack."
                    : $"{name} is selected. Click a red socket to attack.";
            }
            else
            {
                moves = canCore
                    ? $"{name} has nothing to attack. Click the opponent's Core instead."
                    : $"{name} has nothing it can attack right now.";
            }

            if (retreats.Count > 0)
            {
                moves += $" Click a blue socket to trade places for {MatchState.RetreatNP} NP.";
            }

            if (coordinator.CanPlayerActivateWith(card))
            {
                moves += " Click the same card to use its SKILL.";
            }

            return moves;
        }

        bool TryCommitAttack(BoardHit hit)
        {
            CardInstance attacker = selected;

            if (hit.Kind == BoardHitKind.OpponentCore && coordinator.CanPlayerAttackCore(attacker))
            {
                if (attackGate != null && !attackGate(attacker, null)) return true;
                ClearSelection();
                inspected = null;
                coordinator.TryPlayerAttackWith(attacker, null);
                presenter.ClearDetails();
                return true;
            }

            // A blue socket is a trade rather than a strike: the picked-up unit goes back to the Bench and the
            // bench unit takes its place, both of them exhausted. It is the same gesture as an attack and a
            // different command, which is why it is judged against its own list rather than folded into
            // targets - the two lists point at opposite halves of the table and only one of them is legal to
            // hit, so merging them would need a rule to unmerge them again on the way out.
            if (hit.Card != null && retreats.Contains(hit.Card))
            {
                CardInstance outgoing = attacker;
                ClearSelection();
                coordinator.TryPlayerRetreatWith(outgoing, hit.Card);
                return true;
            }

            if (hit.Card == null || !targets.Contains(hit.Card))
            {
                return false;
            }

            if (attackGate != null && !attackGate(attacker, hit.Card)) return true;

            CardInstance target = hit.Card;
            ClearSelection();
            inspected = null;
            coordinator.TryPlayerAttackWith(attacker, target);
            presenter.ClearDetails();
            return true;
        }

        bool TryCommitBlock(BoardHit hit)
        {
            if (hit.Card == null || !targets.Contains(hit.Card))
            {
                return false;
            }

            CardInstance blocker = selected;
            CardInstance attacker = hit.Card;
            ClearSelection();
            coordinator.TryPlayerBlockWith(blocker, attacker);

            // Committing one block does not close the window. A player with two units in two contested
            // battlefields has two answers to give, and ending the window on the first would silently take
            // the second away. The remaining blockers are re-offered from the rules rather than from what was
            // lit a moment ago, so a blocker spent on this commit cannot light again.
            if (coordinator.PlayerBlockWindowOpen)
            {
                presenter.ShowBlocks(coordinator.ReadyBlockers(), null);
                coordinator.ShowNotice($"{blocker.Definition.Name} stands in front of " +
                    $"{attacker.Definition.Name}. Enter when you are done blocking.");
            }

            return true;
        }

        // ---- Inspection -----------------------------------------------------------------

        /// <summary>
        /// Reads the table out to the player: a card's full text, a pile's contents, a Node's bonus, a Core's
        /// durability. This is the fallback for every click that is not a move, which is what makes the board
        /// explorable without a tutorial.
        /// </summary>
        void Inspect(BoardHit hit)
        {
            inspected = (hit.Kind == BoardHitKind.Socket || hit.Kind == BoardHitKind.Protocol) ? hit.Card : null;
            switch (hit.Kind)
            {
                case BoardHitKind.DeckPile:
                    presenter.ShowDeck(coordinator.GetMatchState().Players[0].Deck.Count);
                    ClearBrowse();
                    return;

                case BoardHitKind.DiscardPile:
                    OpenBrowse(coordinator.GetMatchState().Players[0].Discard, "DISCARD");
                    return;

                case BoardHitKind.Plate:
                    ShowNode(hit.NodeIndex);
                    return;

                case BoardHitKind.PlayerCore:
                    ShowCore(PlayerIndex.Player);
                    return;

                case BoardHitKind.OpponentCore:
                    ShowCore(PlayerIndex.Opponent);
                    return;

                case BoardHitKind.Socket:
                case BoardHitKind.Protocol:
                    if (hit.Card != null)
                    {
                        presenter.ShowCard(hit.Card, coordinator.GetMatchState(), hit.Describe());
                        ClearBrowse();
                        return;
                    }

                    ShowEmptySocket(hit);
                    return;
            }
        }

        /// <summary>
        /// Opens the discard browser on the most recently spent card. The list is copied rather than held:
        /// <see cref="PlayerState.Discard"/> is live state, and a browser reading a mutating list shows the
        /// same card twice or walks off the end.
        /// </summary>
        void OpenBrowse(List<CardInstance> pile, string name)
        {
            if (pile == null || pile.Count == 0)
            {
                presenter.ShowPileEntry(name, null, 0, 0);
                ClearBrowse();
                return;
            }

            browsed = pile.ToArray();
            browsedName = name;
            // The newest discard is the end of the list, so browsing starts there and walks back in time.
            browseIndex = browsed.Length - 1;
            ShowBrowseEntry();
        }

        void ShowBrowseEntry()
        {
            if (browsed == null || browsed.Length == 0)
            {
                return;
            }

            presenter.ShowPileEntry(browsedName, browsed[browseIndex], browseIndex, browsed.Length);
        }

        void BrowsePile()
        {
            int step = 0;
            if (Input.GetKeyDown(pilePrevKey)) step = -1;
            if (Input.GetKeyDown(pileNextKey)) step = 1;
            StepBrowse(step);
        }

        /// <summary>
        /// Steps the reader through the pile it is open on. The body of the arrow keys and of the rail's two
        /// steps alike. It clamps rather than wrapping, because the ends of a pile are real ends: the oldest
        /// card spent is as far back in this match as anybody knows anything.
        /// </summary>
        void StepBrowse(int step)
        {
            if (browsed == null || browsed.Length <= 1 || step == 0)
            {
                return;
            }

            browseIndex = Mathf.Clamp(browseIndex + step, 0, browsed.Length - 1);
            ShowBrowseEntry();
        }

        void ClearBrowse()
        {
            browsed = null;
            browsedName = null;
            browseIndex = 0;
        }

        void ShowNode(int nodeIndex)
        {
            MatchState state = coordinator.GetMatchState();
            bool mine = state.Players[0].Board.HoldsNode(nodeIndex, PlayerIndex.Player);
            bool theirs = state.Players[1].Board.HoldsNode(nodeIndex, PlayerIndex.Opponent);

            // A Node is held by whoever has a unit in its Active socket, and both players have one per Node, so
            // "contested" is a real state rather than a contradiction.
            string owner = mine && theirs ? "contested" : mine ? "yours" : theirs ? "theirs" : "unheld";
            string label = $"NODE {nodeIndex + 1}";

            presenter.ShowInfo(label,
                $"{NodeBonus(nodeIndex)}\n\nHeld by: {owner}\n" +
                "A Node is held by a unit in its Active socket. Its bonus - and its count toward the three of " +
                "four that wins outright (GDD 2.1.8 Node Domination) - belongs only to the player who holds it " +
                "while the opponent does not, so a Node both sides hold pays neither.",
                label);
            ClearBrowse();
        }

        /// <summary>
        /// The four Node bonuses, in the order <see cref="Board.NodeCount"/> lays them out. Hard-coded here
        /// because the multipliers themselves are applied inside <see cref="MatchState"/> against the same
        /// fixed indices - there is no data-driven Node table to read yet, and inventing one to answer a
        /// tooltip would be a second source of truth for the same fact.
        /// </summary>
        static string NodeBonus(int nodeIndex)
        {
            switch (nodeIndex)
            {
                case 0: return "+1 ATK to your Core Active";
                case 1: return "+1 HP to your Core Active";
                case 2: return "First Strike in the Core";
                case 3: return "Draw a card on a kill";
                default: return "No bonus";
            }
        }

        void ShowCore(PlayerIndex who)
        {
            MatchState state = coordinator.GetMatchState();
            PlayerState p = state.GetPlayer(who);
            string label = who == PlayerIndex.Player ? "YOUR CORE" : "OPPONENT CORE";

            presenter.ShowInfo(label,
                $"Durability {p.CoreDurability} / {PlayerState.StartingCoreDurability}\n" +
                $"NP {p.CurrentNP} / {PlayerState.NpCap(state.CountControlledNodes(who))}\n" +
                $"Hand {p.Hand.Count}   Deck {p.Deck.Count}   Discard {p.Discard.Count}\n\n" +
                "An attack that reaches this Core unblocked costs exactly one durability, whatever the " +
                "attacker's ATK (GDD 2.1.6 Step 4). At zero, its owner loses.",
                label);
            ClearBrowse();
        }

        void ShowEmptySocket(BoardHit hit)
        {
            string hint = hit.IsOwnSocket
                ? "Drag a card here to deploy it."
                : "The opponent's socket. Nothing you can play there.";

            presenter.ShowInfo(hit.Describe(), "Empty.\n\n" + hint, hit.Describe());
            ClearBrowse();
        }

        // ---- Teardown --------------------------------------------------------------------

        /// <summary>
        /// Drops the picked-up unit and every mark with it. Called on a cancelled click, a resolved move, and a
        /// stale selection, so a lit socket never outlives the moment it was offered.
        /// </summary>
        public void ClearSelection()
        {
            selected = null;
            mode = PickMode.None;
            if (hud != null) hud.SetTargetingPreview(false);
            targets.Clear();
            retreats.Clear();
            if (presenter != null)
            {
                presenter.ClearMarks();
            }
        }

        /// <summary>The unit currently picked up to attack or block, if any.</summary>
        public CardInstance Selected => selected;

        /// <summary>What the picked-up unit may currently hit (or answer, while blocking).</summary>
        public IReadOnlyList<CardInstance> CurrentTargets => targets;

        /// <summary>Whether the current pick is an attack or a block. Diagnostic and test surface.</summary>
        public bool PickedToBlock => mode == PickMode.Block;

        // ---- Two-click deploy ------------------------------------------------------------------------

        /// <summary>
        /// The hand's tap, and the first half of point-and-click deployment: the card is armed here, the
        /// socket it goes to is chosen by the next board click. Drag deployment is unchanged and still the
        /// right gesture for aiming at a specific corner of a battlefield; this is the one that works when
        /// the socket is behind the fan.
        /// </summary>
        void OnHandCardClicked(CardData cardData)
        {
            // Two-click deploy is a Main-phase, player-turn gesture. Setup and the opponent's turn
            // have their own click flows and must not be interrupted by a hand tap.
            if (coordinator == null) return;
            var state = coordinator.GetMatchState();
            if (state == null || state.CurrentPhase != TurnPhase.Main
                || state.ActivePlayer != PlayerIndex.Player) return;

            if (cardData == null) return;

            // Re-arming on a second tap is how a player changes their mind, so the previous arm and the
            // marks it lit are retired before this one is drawn.
            ClearDeployMode();

            // An Ability takes no socket, so there is no second question for the tap to answer. Playing it
            // where the finger already is saves the only click in the flow that could not change anything.
            // The coordinator still owns the verdict - it is asked, and it says why if the answer is no.
            if (cardData.Definition.Type == CardType.Ability)
            {
                inspected = null;
                if (presenter != null)
                {
                    presenter.ClearDetails();
                }
                coordinator.TryPlayFromUISlot(cardData, null);
                return;
            }

            // The card being read is the one thing standing between the player and the sockets they have to
            // tap, and it belongs to a different gesture now.
            inspected = null;
            if (presenter != null)
            {
                presenter.ClearDetails();
            }

            int lit = presenter != null ? presenter.ShowDeployTargets(cardData.Definition.Type) : 0;
            if (lit == 0)
            {
                // Nothing lit means the glow would be a lie, so the card is not armed. Say why rather than
                // letting every following click bounce off an empty gesture.
                coordinator.ShowNotice($"Nothing on the board can take {cardData.title} right now.");
                return;
            }

            deployCard = cardData;
            coordinator.ShowNotice($"Tap a glowing socket to deploy {cardData.title}  (ESC cancel).");
        }

        void ClearDeployMode()
        {
            deployCard = null;
            if (presenter != null)
            {
                presenter.ClearMarks();
            }
        }
    }
}
