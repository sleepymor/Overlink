using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class PaymentOrderRepositoryTests
{
    [Test]
    public async Task NoPaymentUsersIsAnEmptyWorkQueueNotProvisioningFailure()
    {
        var store = new MemoryPaymentStore();
        store.Items.Clear();
        Assert.That(await new PaymentOrderRepository(store).AccountsAsync(), Is.Empty);
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public async Task RegistryTraversalIsBoundedAndByteBudgetCannotDiscardOrders()
    {
        var store = new MemoryPaymentStore();
        var registry = new SandboxAccountRegistry();
        for (int i = 0; i < 23; i++)
        {
            string route = i.ToString("x12");
            registry.Accounts.Add(route, new() { PlayerId = "p-" + i, LedgerId = "overlink_orders_" + route });
        }
        store.Seed(SandboxProvisioningPolicy.RegistryId, SandboxProvisioningPolicy.RegistryKey, registry);
        var repository = new PaymentOrderRepository(store);
        Assert.That((await repository.AccountsAsync(0)).Length, Is.EqualTo(10));
        Assert.That((await repository.AccountsAsync(10)).Length, Is.EqualTo(10));
        Assert.That((await repository.AccountsAsync(20)).Length, Is.EqualTo(3));
        Assert.That((await repository.ForPlayerAsync("p-22")).RoutingId, Is.EqualTo(22.ToString("x12")));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => repository.AccountsAsync(0, 11));

        store = new MemoryPaymentStore();
        repository = new PaymentOrderRepository(store);
        var account = await repository.ForPlayerAsync("a");
        var order = MidtransVerificationTests.Order();
        order.LastDiagnostic = new string('x', PaymentOrderRepository.MaxLedgerBytes);
        Assert.ThrowsAsync<InvalidOperationException>(() => repository.MutateAsync(account,
            ledger => { ledger.Add(order.OrderId, order); return true; }));
        Assert.That(await repository.ReadAsync(account), Is.Empty);
        Assert.That(store.Writes, Is.Zero);
    }
    [Test]
    public async Task ConcurrentFirstOrderInsertionPreservesBoth()
    {
        var store = new MemoryPaymentStore();
        var repository = new PaymentOrderRepository(store);
        var account = await repository.ForPlayerAsync("a");
        var second = MidtransVerificationTests.Order(suffix: new string('2', 32));
        store.BeforeWrite = () => repository.MutateAsync(account, orders => { orders.Add(second.OrderId, second); return true; });
        var first = MidtransVerificationTests.Order();
        await repository.MutateAsync(account, orders => { orders.Add(first.OrderId, first); return true; });
        Assert.That((await repository.ReadAsync(account)).Select(x => x.OrderId), Is.EquivalentTo(new[] { first.OrderId, second.OrderId }));
    }

    [Test]
    public async Task LeaseSurvivesRestartAndExpiresAndOldOwnerCannotClaim()
    {
        var store = new MemoryPaymentStore();
        var repository = new PaymentOrderRepository(store);
        var account = await repository.ForPlayerAsync("a");
        var order = MidtransVerificationTests.Order();
        await repository.MutateAsync(account, orders => { orders.Add(order.OrderId, order); return true; });
        string? lease = await repository.ClaimAsync(account, order.OrderId, 1000);
        Assert.That(lease, Is.Not.Null);
        repository = new PaymentOrderRepository(store);
        Assert.That(await repository.ClaimAsync(account, order.OrderId, 1001), Is.Null);
        string? renewed = await repository.ClaimAsync(account, order.OrderId, 1120);
        Assert.That(renewed, Is.Not.Null.And.Not.EqualTo(lease));
    }

    [Test]
    public async Task UnknownPlayerOrRouteAndMissingLedgerNeverCreateStorage()
    {
        var store = new MemoryPaymentStore();
        var repository = new PaymentOrderRepository(store);
        Assert.ThrowsAsync<ProvisioningRequiredException>(() => repository.ForPlayerAsync("other"));
        Assert.ThrowsAsync<InvalidOperationException>(() => repository.ForOrderAsync(MidtransVerificationTests.Order("000000000000").OrderId));
        var account = await repository.ForPlayerAsync("a");
        store.Items.Remove((account.LedgerId, SandboxProvisioningPolicy.LedgerKey));
        Assert.ThrowsAsync<ProvisioningRequiredException>(() => repository.MutateAsync(account, _ => true));
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public async Task MissingLockRefusedAndAmbiguousFailureNotRetried()
    {
        var store = new MemoryPaymentStore();
        var repository = new PaymentOrderRepository(store);
        var account = await repository.ForPlayerAsync("a");
        store.BeforeWrite = () => throw new TimeoutException();
        Assert.ThrowsAsync<TimeoutException>(() => repository.MutateAsync(account, _ => true));
        Assert.That(store.Writes, Is.EqualTo(1));
        var location = (account.LedgerId, SandboxProvisioningPolicy.LedgerKey);
        store.Items[location] = store.Items[location] with { WriteLock = "" };
        Assert.ThrowsAsync<ProvisioningRequiredException>(() => repository.MutateAsync(account, _ => true));
        Assert.That(store.Writes, Is.EqualTo(1));
    }

    [Test]
    public async Task WrongAccountOrderCannotEnterLedgerAndLedgerLimitIsPermanent()
    {
        var store = new MemoryPaymentStore();
        var repository = new PaymentOrderRepository(store);
        var account = await repository.ForPlayerAsync("a");
        var wrong = MidtransVerificationTests.Order("000000000000");
        Assert.ThrowsAsync<InvalidOperationException>(() => repository.MutateAsync(account, orders => { orders.Add(wrong.OrderId, wrong); return true; }));
        Assert.That(store.Writes, Is.Zero);
        Assert.ThrowsAsync<InvalidOperationException>(() => repository.MutateAsync(account, orders =>
        {
            for (int i = 0; i <= PaymentOrderRepository.MaxOrders; i++)
            {
                var order = MidtransVerificationTests.Order(suffix: i.ToString("x32"));
                orders.Add(order.OrderId, order);
            }
            return true;
        }));
        Assert.That(store.Writes, Is.Zero);
    }
}

internal sealed class MemoryPaymentStore : IPrivatePaymentStore
{
    public readonly Dictionary<(string, string), PrivatePaymentItem> Items = new();
    public Func<Task>? BeforeWrite;
    public int Writes;
    public bool LoseWriteResponse;
    public int FailWriteAt = -1;
    public bool FailAfterCommit;
    public MemoryPaymentStore()
    {
        var registry = new SandboxAccountRegistry();
        registry.Accounts.Add("abcdef012345", new() { PlayerId = "a", LedgerId = "overlink_orders_abcdef012345" });
        Seed(SandboxProvisioningPolicy.RegistryId, SandboxProvisioningPolicy.RegistryKey, registry);
        Seed("overlink_orders_abcdef012345", SandboxProvisioningPolicy.LedgerKey,
            new SandboxOrderLedger { PlayerId = "a", RoutingId = "abcdef012345" });
    }
    public void Seed(string id, string key, object value) => Items[(id, key)] = new(JsonSerializer.Serialize(value), Guid.NewGuid().ToString("N"));
    public Task<PrivatePaymentItem?> ReadAsync(string customId, string key) =>
        Task.FromResult(Items.TryGetValue((customId, key), out var value) ? value : null);
    public async Task<bool> TryReplaceAsync(string customId, string key, string json, string readWriteLock)
    {
        Writes++;
        bool fail = Writes == FailWriteAt;
        if (fail && !FailAfterCommit) throw new TimeoutException();
        var hook = BeforeWrite;
        BeforeWrite = null;
        if (hook != null) await hook();
        if (Items[(customId, key)].WriteLock != readWriteLock) return false;
        Items[(customId, key)] = new(json, Guid.NewGuid().ToString("N"));
        if (LoseWriteResponse || fail) throw new TimeoutException();
        return true;
    }
}
