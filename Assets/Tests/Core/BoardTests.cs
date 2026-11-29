using NUnit.Framework;
using Overlink.Core;
using System.Collections.Generic;

namespace Overlink.Core.Tests
{
    [TestFixture]
    public sealed class BoardTests
    {
        [Test]
        public void Board_Construction_InitializesAllSlots()
        {
            var board = new Board();

            Assert.AreEqual(1, board.CoreActive.Length);
            Assert.AreEqual(4, board.CoreBench.Length);
            Assert.AreEqual(Board.NodeCount, board.NodeActive.Length);
            Assert.AreEqual(Board.NodeCount, board.NodeBench.Length);

            for (int node = 0; node < Board.NodeCount; node++)
            {
                Assert.AreEqual(Board.NodeActiveSlots, board.NodeActive[node].Length);
                Assert.AreEqual(Board.NodeBenchSlots, board.NodeBench[node].Length);
                Assert.IsNull(board.NodeActive[node][0].Card);
                Assert.IsNull(board.NodeBench[node][0].Card);
            }

            Assert.IsNull(board.CoreActive[0].Card);
            Assert.IsNull(board.CoreBench[0].Card);
            Assert.IsNull(board.Protocol);
        }

        [Test]
        public void BoardSlot_CanHost_UnitOnlyOnCore()
        {
            var slot = new BoardSlot(SlotType.CoreActive, 0);

            Assert.IsTrue(slot.CanHost(CardType.Unit));
            Assert.IsFalse(slot.CanHost(CardType.Relay));
            Assert.IsFalse(slot.CanHost(CardType.Ability));
            Assert.IsFalse(slot.CanHost(CardType.Protocol));
        }

        [Test]
        public void BoardSlot_CanHost_UnitAndRelayOnNode()
        {
            var active = new BoardSlot(SlotType.NodeActive, 0, 1);
            var bench = new BoardSlot(SlotType.NodeBench, 0, 1);

            foreach (var s in new[] { active, bench })
            {
                Assert.IsTrue(s.CanHost(CardType.Unit));
                Assert.IsTrue(s.CanHost(CardType.Relay));
                Assert.IsFalse(s.CanHost(CardType.Ability));
                Assert.IsFalse(s.CanHost(CardType.Protocol));
            }
        }

        [Test]
        public void BoardSlot_CanHost_ProtocolOnlyOnProtocolSlot()
        {
            var protocol = new BoardSlot(SlotType.Protocol, 0);

            Assert.IsTrue(protocol.CanHost(CardType.Protocol));
            Assert.IsFalse(protocol.CanHost(CardType.Unit));
            Assert.IsFalse(protocol.CanHost(CardType.Relay));
            Assert.IsFalse(protocol.CanHost(CardType.Ability));
        }

        [Test]
        public void BoardSlot_IsOccupied_AliveCardOnly()
        {
            var slot = new BoardSlot(SlotType.CoreActive, 0);
            var alive = new CardInstance(CreateTestCardDefinition("u1", "Alive", CardType.Unit), PlayerIndex.Player);
            var dead = new CardInstance(CreateTestCardDefinition("u2", "Dead", CardType.Unit), PlayerIndex.Player);
            dead.Destroy();

            Assert.IsFalse(slot.IsOccupied());
            Assert.IsTrue(slot.IsFree());

            slot.Card = alive;
            Assert.IsTrue(slot.IsOccupied());
            Assert.IsFalse(slot.IsFree());

            slot.Card = dead;
            Assert.IsFalse(slot.IsOccupied(), "a destroyed card does not occupy the slot");
            Assert.IsTrue(slot.IsFree());
        }

        [Test]
        public void BoardSlot_IsActive_IsBench()
        {
            Assert.IsTrue(new BoardSlot(SlotType.CoreActive, 0).IsActive());
            Assert.IsTrue(new BoardSlot(SlotType.NodeActive, 0, 0).IsActive());
            Assert.IsFalse(new BoardSlot(SlotType.CoreActive, 0).IsBench());
            Assert.IsFalse(new BoardSlot(SlotType.NodeActive, 0, 0).IsBench());

            Assert.IsTrue(new BoardSlot(SlotType.CoreBench, 0).IsBench());
            Assert.IsTrue(new BoardSlot(SlotType.NodeBench, 0, 0).IsBench());
            Assert.IsFalse(new BoardSlot(SlotType.CoreBench, 0).IsActive());
            Assert.IsFalse(new BoardSlot(SlotType.NodeBench, 0, 0).IsActive());
        }

        [Test]
        public void Board_HoldsNode_TrueWhenOwnUnitOnActiveSocket()
        {
            var board = new Board();
            var card = new CardInstance(CreateTestCardDefinition("u1", "Holder", CardType.Unit), PlayerIndex.Player);
            board.NodeActive[2][0].Card = card;

            Assert.IsTrue(board.HoldsNode(2, PlayerIndex.Player));
        }

        [Test]
        public void Board_HoldsNode_FalseForOpponentOrEmpty()
        {
            var board = new Board();

            var mine = new CardInstance(CreateTestCardDefinition("u1", "Mine", CardType.Unit), PlayerIndex.Player);
            var theirs = new CardInstance(CreateTestCardDefinition("u2", "Theirs", CardType.Unit), PlayerIndex.Opponent);
            board.NodeActive[0][0].Card = theirs;

            Assert.IsFalse(board.HoldsNode(0, PlayerIndex.Player));
            Assert.IsTrue(board.HoldsNode(0, PlayerIndex.Opponent));
            Assert.IsFalse(board.HoldsNode(1, PlayerIndex.Player));
            Assert.IsFalse(board.HoldsNode(-1, PlayerIndex.Player));
            Assert.IsFalse(board.HoldsNode(Board.NodeCount, PlayerIndex.Player));
        }

        [Test]
        public void Board_FindSlot_LocatesCardAnywhere()
        {
            var board = new Board();
            var coreActive = new CardInstance(CreateTestCardDefinition("a", "Core Active", CardType.Unit), PlayerIndex.Player);
            var coreBench = new CardInstance(CreateTestCardDefinition("b", "Core Bench", CardType.Unit), PlayerIndex.Player);
            var nodeActive = new CardInstance(CreateTestCardDefinition("c", "Node Active", CardType.Unit), PlayerIndex.Player);
            var nodeBench = new CardInstance(CreateTestCardDefinition("d", "Node Bench", CardType.Unit), PlayerIndex.Player);
            var protocol = new CardInstance(CreateTestCardDefinition("p", "Protocol", CardType.Protocol), PlayerIndex.Player);

            board.CoreActive[0].Card = coreActive;
            board.CoreBench[1].Card = coreBench;
            board.NodeActive[3][0].Card = nodeActive;
            board.NodeBench[1][0].Card = nodeBench;
            board.Protocol = protocol;

            Assert.AreSame(board.CoreActive[0], board.FindSlot(coreActive));
            Assert.AreSame(board.CoreBench[1], board.FindSlot(coreBench));
            Assert.AreSame(board.NodeActive[3][0], board.FindSlot(nodeActive));
            Assert.AreSame(board.NodeBench[1][0], board.FindSlot(nodeBench));
            Assert.AreSame(protocol, board.FindSlot(protocol).Card);
            Assert.IsNull(board.FindSlot(null));
            Assert.IsNull(board.FindSlot(new CardInstance(CreateTestCardDefinition("x", "Nowhere", CardType.Unit), PlayerIndex.Player)));
        }

        [Test]
        public void Board_GetAllUnits_ReturnsEveryOwnedUnit()
        {
            var board = new Board();
            var core = new CardInstance(CreateTestCardDefinition("c", "Core", CardType.Unit), PlayerIndex.Player);
            var bench = new CardInstance(CreateTestCardDefinition("b", "Bench", CardType.Unit), PlayerIndex.Player);
            var nodeAct = new CardInstance(CreateTestCardDefinition("n1", "Node Active", CardType.Unit), PlayerIndex.Player);
            var nodeBench = new CardInstance(CreateTestCardDefinition("n2", "Node Bench", CardType.Unit), PlayerIndex.Player);
            var opponent = new CardInstance(CreateTestCardDefinition("o", "Opponent", CardType.Unit), PlayerIndex.Opponent);

            board.CoreActive[0].Card = core;
            board.CoreBench[0].Card = bench;
            board.NodeActive[0][0].Card = nodeAct;
            board.NodeBench[0][0].Card = nodeBench;
            board.CoreBench[1].Card = opponent;

            var units = board.GetAllUnits(PlayerIndex.Player);

            Assert.AreEqual(4, units.Count);
            Assert.Contains(core, units);
            Assert.Contains(bench, units);
            Assert.Contains(nodeAct, units);
            Assert.Contains(nodeBench, units);
            CollectionAssert.DoesNotContain(units, opponent);
        }

        [Test]
        public void Board_GetActiveUnits_OnlyActiveSockets()
        {
            var board = new Board();
            var coreAct = new CardInstance(CreateTestCardDefinition("a", "Core Active", CardType.Unit), PlayerIndex.Player);
            var coreBench = new CardInstance(CreateTestCardDefinition("b", "Core Bench", CardType.Unit), PlayerIndex.Player);
            var nodeAct = new CardInstance(CreateTestCardDefinition("c", "Node Active", CardType.Unit), PlayerIndex.Player);
            var nodeBench = new CardInstance(CreateTestCardDefinition("d", "Node Bench", CardType.Unit), PlayerIndex.Player);

            board.CoreActive[0].Card = coreAct;
            board.CoreBench[0].Card = coreBench;
            board.NodeActive[2][0].Card = nodeAct;
            board.NodeBench[2][0].Card = nodeBench;

            var units = board.GetActiveUnits(PlayerIndex.Player);

            Assert.AreEqual(2, units.Count);
            Assert.Contains(coreAct, units);
            Assert.Contains(nodeAct, units);
            CollectionAssert.DoesNotContain(units, coreBench);
            CollectionAssert.DoesNotContain(units, nodeBench);
        }

        [Test]
        public void Board_GetCoreActiveUnits_OnlyCoreActive()
        {
            var board = new Board();
            var coreAct = new CardInstance(CreateTestCardDefinition("a", "Core Active", CardType.Unit), PlayerIndex.Player);
            var nodeAct = new CardInstance(CreateTestCardDefinition("c", "Node Active", CardType.Unit), PlayerIndex.Player);

            board.CoreActive[0].Card = coreAct;
            board.NodeActive[1][0].Card = nodeAct;

            var units = board.GetCoreActiveUnits(PlayerIndex.Player);

            Assert.AreEqual(1, units.Count);
            Assert.Contains(coreAct, units);
            CollectionAssert.DoesNotContain(units, nodeAct);
        }

        [Test]
        public void Board_GetNodeUnits_AcrossAllNodes()
        {
            var board = new Board();
            var n0 = new CardInstance(CreateTestCardDefinition("n0", "Node 0", CardType.Unit), PlayerIndex.Player);
            var n1b = new CardInstance(CreateTestCardDefinition("n1b", "Node 1 Bench", CardType.Unit), PlayerIndex.Player);
            var n2 = new CardInstance(CreateTestCardDefinition("n2", "Node 2", CardType.Unit), PlayerIndex.Player);
            var core = new CardInstance(CreateTestCardDefinition("c", "Core", CardType.Unit), PlayerIndex.Player);

            board.NodeActive[0][0].Card = n0;
            board.NodeBench[1][0].Card = n1b;
            board.NodeActive[2][0].Card = n2;
            board.CoreActive[0].Card = core;

            var units = board.GetNodeUnits(PlayerIndex.Player);

            Assert.AreEqual(3, units.Count);
            Assert.Contains(n0, units);
            Assert.Contains(n1b, units);
            Assert.Contains(n2, units);
            CollectionAssert.DoesNotContain(units, core);
        }

        [Test]
        public void Board_GetSlot_ResolvesByTypeAndIndex()
        {
            var board = new Board();
            var card = new CardInstance(CreateTestCardDefinition("u1", "Unit", CardType.Unit), PlayerIndex.Player);
            board.NodeActive[1][0].Card = card;

            Assert.AreSame(board.CoreActive[0], board.GetSlot(SlotType.CoreActive, 0));
            Assert.AreSame(board.CoreBench[3], board.GetSlot(SlotType.CoreBench, 3));
            Assert.AreSame(board.NodeActive[1][0], board.GetSlot(SlotType.NodeActive, 0, 1));
            Assert.AreSame(board.NodeBench[2][1], board.GetSlot(SlotType.NodeBench, 1, 2));
            Assert.IsNull(board.GetSlot(SlotType.CoreActive, 5));
            Assert.IsNull(board.GetSlot(SlotType.NodeActive, 0, 99));
            Assert.IsNull(board.GetSlot(SlotType.NodeBench, 9, 0));
        }

        [Test]
        public void Board_GetSlot_ProtocolReturnsProtocolSlot()
        {
            var board = new Board();
            var proto = new CardInstance(CreateTestCardDefinition("p", "Protocol", CardType.Protocol), PlayerIndex.Player);
            board.Protocol = proto;

            var slot = board.GetSlot(SlotType.Protocol, 0);

            Assert.IsNotNull(slot);
            Assert.AreEqual(SlotType.Protocol, slot.Type);
            Assert.AreSame(proto, slot.Card);
        }

        [Test]
        public void Board_TryFindFreeSlot_SpreadsAcrossBattlefields()
        {
            var board = new Board();

            // First Unit goes to Core Active
            Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var s1));
            board.CoreActive[0].Card = new CardInstance(CreateTestCardDefinition("u1", "One", CardType.Unit), PlayerIndex.Player);
            Assert.AreEqual(SlotType.CoreActive, s1.Type);
            Assert.AreEqual(0, s1.Index);
            Assert.AreEqual(-1, s1.NodeIndex);

            // Second Unit goes to Node 0 Active
            Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var s2));
            board.NodeActive[0][0].Card = new CardInstance(CreateTestCardDefinition("u2", "Two", CardType.Unit), PlayerIndex.Player);
            Assert.AreEqual(SlotType.NodeActive, s2.Type);
            Assert.AreEqual(0, s2.NodeIndex);

            // Third Unit goes to Node 1 Active, etc.
            Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var s3));
            board.NodeActive[1][0].Card = new CardInstance(CreateTestCardDefinition("u3", "Three", CardType.Unit), PlayerIndex.Player);
            Assert.AreEqual(SlotType.NodeActive, s3.Type);
            Assert.AreEqual(1, s3.NodeIndex);

            Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var s4));
            board.NodeActive[2][0].Card = new CardInstance(CreateTestCardDefinition("u4", "Four", CardType.Unit), PlayerIndex.Player);
            Assert.AreEqual(SlotType.NodeActive, s4.Type);
            Assert.AreEqual(2, s4.NodeIndex);

            Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var s5));
            board.NodeActive[3][0].Card = new CardInstance(CreateTestCardDefinition("u5", "Five", CardType.Unit), PlayerIndex.Player);
            Assert.AreEqual(SlotType.NodeActive, s5.Type);
            Assert.AreEqual(3, s5.NodeIndex);

            // Then Core Bench
            Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var s6));
            board.CoreBench[0].Card = new CardInstance(CreateTestCardDefinition("u6", "Six", CardType.Unit), PlayerIndex.Player);
            Assert.AreEqual(SlotType.CoreBench, s6.Type);
        }

        [Test]
        public void Board_TryFindFreeSlot_RelaysGoToNodeSlotsOnly()
        {
            var board = new Board();

            // Fill all Core Active slots first (only 1 exists)
            Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var core));
            board.CoreActive[0].Card = new CardInstance(CreateTestCardDefinition("u1", "One", CardType.Unit), PlayerIndex.Player);
            Assert.AreEqual(SlotType.CoreActive, core.Type);

            // A Relay cannot use Core Active
            Assert.IsTrue(board.TryFindFreeSlot(CardType.Relay, out var relay));
            board.NodeActive[0][0].Card = new CardInstance(CreateTestCardDefinition("r1", "Relay1", CardType.Relay), PlayerIndex.Player);
            Assert.AreEqual(SlotType.NodeActive, relay.Type);

            // Fill all Node Active slots
            for (int node = 1; node < Board.NodeCount; node++)
            {
                Assert.IsTrue(board.TryFindFreeSlot(CardType.Relay, out _));
                board.NodeActive[node][0].Card = new CardInstance(CreateTestCardDefinition($"r{node}", $"Relay{node}", CardType.Relay), PlayerIndex.Player);
            }

            // Then Node Bench
            Assert.IsTrue(board.TryFindFreeSlot(CardType.Relay, out var bench));
            board.NodeBench[0][0].Card = new CardInstance(CreateTestCardDefinition("rb", "RelayBench", CardType.Relay), PlayerIndex.Player);
            Assert.AreEqual(SlotType.NodeBench, bench.Type);
        }

        [Test]
        public void Board_TryFindFreeSlot_ReturnsFalseWhenFull()
        {
            var board = new Board();

            // Fill every Unit-capable slot: 1 Core Active + 4 Node Active + 4 Core Bench + 8 Node Bench = 17
            for (int i = 0; i < 17; i++)
            {
                Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var slot));
                slot.Card = new CardInstance(CreateTestCardDefinition($"u{i}", $"Unit {i}", CardType.Unit), PlayerIndex.Player);
            }

            Assert.IsFalse(board.TryFindFreeSlot(CardType.Unit, out _));
        }

        [Test]
        public void Board_TryFindFreeSlot_RelayCannotUseCoreSlots()
        {
            var board = new Board();

            // Fill Core Bench so Units would go there, but Relays skip Core entirely
            for (int i = 0; i < Board.CoreBenchSlots; i++)
            {
                Assert.IsTrue(board.TryFindFreeSlot(CardType.Unit, out var slot));
                slot.Card = new CardInstance(CreateTestCardDefinition($"cb{i}", $"CB {i}", CardType.Unit), PlayerIndex.Player);
            }

            Assert.IsTrue(board.TryFindFreeSlot(CardType.Relay, out var relay));
            Assert.AreEqual(SlotType.NodeActive, relay.Type, "Relays skip Core Bench and go to Node Active");
        }

        private CardDefinition CreateTestCardDefinition(string id, string name, CardType type = CardType.Unit)
        {
            return new CardDefinition
            {
                Id = id,
                Name = name,
                Faction = Faction.Fsti,
                Rarity = Rarity.Common,
                Type = type,
                Cost = 1,
                Atk = 1,
                Hp = 1,
                Shield = 0
            };
        }
    }
}