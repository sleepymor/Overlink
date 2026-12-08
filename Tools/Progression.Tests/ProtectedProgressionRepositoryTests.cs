using System;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class ProtectedProgressionRepositoryTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void MissingRecordOrLockNeverWrites(bool missingLock)
    {
        var store = new MemoryStore();
        if (missingLock) store.Lock = "";
        else store.Json = null;
        var repository = new ProtectedProgressionRepository(store);
        Assert.ThrowsAsync<ProvisioningRequiredException>(async () =>
            await repository.MutateAsync("player", state => ++state.SignalCredits));
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public async Task CommitsUsingOriginalReadLockAndIncrementsRevision()
    {
        var store = new MemoryStore();
        var repository = new ProtectedProgressionRepository(store);
        int result = await repository.MutateAsync("player", state => state.SignalCredits += 315);
        Assert.That(result, Is.EqualTo(2715));
        Assert.That(store.LastReadLock, Is.EqualTo("initial"));
        var saved = JsonSerializer.Deserialize<ProtectedProgressionRecord>(store.Json!)!;
        Assert.That(saved.Revision, Is.EqualTo(1));
        Assert.That(saved.State.SignalCredits, Is.EqualTo(2715));
    }

    [Test]
    public async Task ConflictReappliesAgainstFreshStateRatherThanResubmittingStaleValue()
    {
        var store = new MemoryStore();
        store.BeforeWrite = () =>
        {
            store.BeforeWrite = null;
            store.CommitOther(state => state.SignalCredits -= 100);
        };
        var repository = new ProtectedProgressionRepository(store);
        int calls = 0;
        int result = await repository.MutateAsync("player", state =>
        {
            calls++;
            return state.SignalCredits += 315;
        });
        Assert.That(calls, Is.EqualTo(2));
        Assert.That(result, Is.EqualTo(2615));
        Assert.That(store.Reads, Is.EqualTo(2));
        Assert.That(store.Writes, Is.EqualTo(2));
        Assert.That(JsonSerializer.Deserialize<ProtectedProgressionRecord>(store.Json!)!.Revision, Is.EqualTo(2));
    }

    [Test]
    public void ConflictsStopAtAttemptBudget()
    {
        var store = new MemoryStore { AlwaysConflict = true };
        string? before = store.Json;
        var repository = new ProtectedProgressionRepository(store, 3);
        Assert.ThrowsAsync<ProgressionConflictException>(async () =>
            await repository.MutateAsync("player", state => ++state.SignalCredits));
        Assert.That(store.Writes, Is.EqualTo(3));
        Assert.That(store.Reads, Is.EqualTo(3));
        Assert.That(store.Json, Is.EqualTo(before));
    }

    [Test]
    public void RevalidatesBusinessRuleAfterConflict()
    {
        var store = new MemoryStore();
        store.BeforeWrite = () =>
        {
            store.BeforeWrite = null;
            store.CommitOther(state => state.SignalCredits = 0);
        };
        var repository = new ProtectedProgressionRepository(store);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await repository.MutateAsync("player", state =>
        {
            if (state.SignalCredits < 100) throw new InvalidOperationException("Insufficient credits.");
            return state.SignalCredits -= 100;
        }));
        Assert.That(store.Writes, Is.EqualTo(1));
        Assert.That(JsonSerializer.Deserialize<ProtectedProgressionRecord>(store.Json!)!.State.SignalCredits, Is.Zero);
    }

    [Test]
    public void AmbiguousWriteFailureIsNotRetriedAsConflict()
    {
        var store = new MemoryStore { WriteFailure = new TimeoutException() };
        var repository = new ProtectedProgressionRepository(store);
        Assert.ThrowsAsync<TimeoutException>(async () =>
            await repository.MutateAsync("player", state => ++state.SignalCredits));
        Assert.That(store.Writes, Is.EqualTo(1));
    }

    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("{\"StorageVersion\":2}")]
    [TestCase("{\"State\":null}")]
    [TestCase("{\"Revision\":-1}")]
    [TestCase("{\"StorageVersion\":1,\"Revision\":-1,\"State\":{}}")]
    [TestCase("{\"StorageVersion\":2,\"Revision\":0,\"State\":{}}")]
    public void InvalidEnvelopeNeverWrites(string json)
    {
        var store = new MemoryStore { Json = json };
        Assert.ThrowsAsync<InvalidOperationException>(async () => await new ProtectedProgressionRepository(store)
            .MutateAsync("player", state => ++state.SignalCredits));
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public void RevisionOverflowNeverWrites()
    {
        var store = new MemoryStore
        {
            Json = JsonSerializer.Serialize(new ProtectedProgressionRecord { Revision = long.MaxValue, Provisioned = true })
        };
        Assert.ThrowsAsync<OverflowException>(async () => await new ProtectedProgressionRepository(store)
            .MutateAsync("player", state => ++state.SignalCredits));
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public void InvalidAttemptBudgetIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProtectedProgressionRepository(new MemoryStore(), 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProtectedProgressionRepository(new MemoryStore(), 11));
    }

    private sealed class MemoryStore : IProtectedProgressionStore
    {
        public string? Json = JsonSerializer.Serialize(new ProtectedProgressionRecord { Provisioned = true });
        public string Lock = "initial";
        public string? LastReadLock;
        public int Reads;
        public int Writes;
        public bool AlwaysConflict;
        public Action? BeforeWrite;
        public Exception? WriteFailure;

        public Task<ProtectedProgressionRead?> ReadAsync(string playerId)
        {
            Reads++;
            return Task.FromResult(Json == null ? null : new ProtectedProgressionRead(Json, Lock));
        }

        public Task<bool> TryReplaceAsync(string playerId, string json, string readWriteLock)
        {
            Writes++;
            LastReadLock = readWriteLock;
            BeforeWrite?.Invoke();
            if (WriteFailure != null) throw WriteFailure;
            if (AlwaysConflict || readWriteLock != Lock) return Task.FromResult(false);
            Json = json;
            Lock = Guid.NewGuid().ToString("N");
            return Task.FromResult(true);
        }

        public void CommitOther(Action<PlayerState> mutate)
        {
            var record = JsonSerializer.Deserialize<ProtectedProgressionRecord>(Json!)!;
            mutate(record.State);
            record.Revision++;
            Json = JsonSerializer.Serialize(record);
            Lock = Guid.NewGuid().ToString("N");
        }
    }
}
