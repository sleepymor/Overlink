using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class ProgressionProjectionTests
{
    [Test]
    public async Task OldRepairCannotPublishOlderOwnershipOrDeck()
    {
        var store = new Store();
        store.BeforeProject = async () =>
        {
            store.Revision = 2;
            await new ProgressionProjectionRepair(store).RepairAsync("a");
        };
        await new ProgressionProjectionRepair(store).RepairAsync("a");
        Assert.That(store.PublishedRevision, Is.EqualTo(2));
        Assert.That(store.PublishedOwned, Is.EqualTo(2));
        Assert.That(store.PublishedDeck, Is.EqualTo("deck-2"));
        Assert.That(store.Calls, Is.EqualTo(3));
    }

    [Test]
    public async Task FailedProjectionCanBeRepairedFromCurrentAuthority()
    {
        var store = new Store { Fail = true };
        Assert.ThrowsAsync<TimeoutException>(() => new ProgressionProjectionRepair(store).RepairAsync("a"));
        Assert.That(store.PublishedRevision, Is.Zero);
        store.Revision = 3;
        store.Fail = false;
        await new ProgressionProjectionRepair(store).RepairAsync("a");
        Assert.That(store.PublishedRevision, Is.EqualTo(3));
    }

    [Test]
    public void PersistentConflictsAreBounded()
    {
        var store = new Store { AlwaysConflict = true };
        Assert.ThrowsAsync<ProgressionConflictException>(() => new ProgressionProjectionRepair(store).RepairAsync("a"));
        Assert.That(store.Calls, Is.EqualTo(ProtectedProgressionRepository.DefaultMaxAttempts));
    }

    private sealed class Store : IProgressionProjectionStore
    {
        public int Revision = 1;
        public long PublishedRevision;
        public int PublishedOwned;
        public string PublishedDeck = "";
        public int Calls;
        public bool Fail;
        public bool AlwaysConflict;
        public Func<Task>? BeforeProject;

        public Task<ProgressionProjectionSnapshot> ReadProjectionAsync(string playerId)
        {
            var record = new ProtectedProgressionRecord
            {
                Revision = Revision, Provisioned = true,
                State = new PlayerState
                {
                    Owned = new() { ["card_fsti_001"] = Revision },
                    BattleDeckId = "deck-" + Revision,
                    BattleDeckSnapshot = new DeckDto { Id = "deck-" + Revision }
                }
            };
            return Task.FromResult(new ProgressionProjectionSnapshot(record, new Dictionary<string, string>(), JsonSerializer.Serialize(record)));
        }

        public async Task<bool> TryProjectAsync(string playerId, ProgressionProjectionSnapshot snapshot)
        {
            Calls++;
            var hook = BeforeProject;
            BeforeProject = null;
            if (hook != null) await hook();
            if (Fail) throw new TimeoutException();
            if (AlwaysConflict || snapshot.Record.Revision != Revision) return false;
            PublishedRevision = snapshot.Record.Revision;
            PublishedOwned = snapshot.Record.State.Owned["card_fsti_001"];
            PublishedDeck = snapshot.Record.State.BattleDeckSnapshot!.Id;
            return true;
        }
    }
}
