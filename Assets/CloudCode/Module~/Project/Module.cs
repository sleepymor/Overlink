using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace OverlinkProgression;

public sealed class ModuleConfig : ICloudCodeSetup
{
    public void Setup(ICloudCodeConfig config) =>
        config.Dependencies.AddSingleton<IGameApiClient>(GameApiClient.Create());
}

// Preserve public function names/parameters. All runtime progression access is
// protected; legacy default storage is migration input only, never a fallback.
public sealed class ProgressionModule
{
    private readonly ILogger<ProgressionModule> logger;

    public ProgressionModule(ILogger<ProgressionModule> logger) => this.logger = logger;

    private ProgressionOperations Operations(IExecutionContext context, IGameApiClient api) =>
        new(new ProtectedProgressionRepository(new CloudSaveProtectedProgressionStore(context, api),
            afterCommit: async playerId =>
            {
                try
                {
                    await new CloudSaveProtectedProgressionStore(context, api).RepairProjectionsAsync(playerId);
                }
                catch (Exception)
                {
                    // The protected commit has already succeeded. Do not turn a
                    // projection failure into an ambiguous business-operation failure.
                    // GetState/next mutation retries repair from current authority.
                    logger.LogWarning("Protected progression projection repair is pending.");
                }
            }));

    private static async Task<string> RequirePlayer(IExecutionContext context, IGameApiClient api, string platform)
    {
        if (string.IsNullOrWhiteSpace(context.PlayerId) || string.IsNullOrWhiteSpace(context.AccessToken))
            throw new InvalidOperationException("An authenticated player is required.");
        await EmailVerificationModule.RequireVerifiedAsync(context, api, platform);
        await SandboxAccountOnboarding.EnsureProgressionAsync(context, api, context.PlayerId!);
        return context.PlayerId!;
    }

    [CloudCodeFunction("CheckClientVersion")]
    public ClientVersionResponse CheckClientVersion(string clientVersion)
    {
        const string minimum = "2026.12.1";
        bool supported = ClientVersionPolicy.IsSupported(clientVersion, minimum);
        return new ClientVersionResponse
        {
            Supported = supported,
            MinimumVersion = minimum,
            UpdateUrl = "https://github.com/sleepymor/Overlink/releases/latest",
            Message = supported ? "Version supported." : "Please update Overlink to continue."
        };
    }

    [CloudCodeFunction("GetState")]
    public async Task<CloudStateResponse> GetState(IExecutionContext context, IGameApiClient api, string clientPlatform = "") =>
        await Operations(context, api).GetState(await RequirePlayer(context, api, clientPlatform));

    [CloudCodeFunction("GetOwnBattleDeck")]
    public async Task<DeckDto> GetOwnBattleDeck(IExecutionContext context, IGameApiClient api, string clientPlatform = "") =>
        await Operations(context, api).GetOwnBattleDeck(await RequirePlayer(context, api, clientPlatform));

    [CloudCodeFunction("GrantStarter")]
    public async Task<CloudStateResponse> GrantStarter(IExecutionContext context, IGameApiClient api, string faction, string clientPlatform = "") =>
        await Operations(context, api).GrantStarter(await RequirePlayer(context, api, clientPlatform), faction);

    [CloudCodeFunction("SaveDeck")]
    public async Task<CloudStateResponse> SaveDeck(IExecutionContext context, IGameApiClient api, DeckDto deck, string clientPlatform = "") =>
        await Operations(context, api).SaveDeck(await RequirePlayer(context, api, clientPlatform), deck);

    [CloudCodeFunction("SetDeckSelection")]
    public async Task<CloudStateResponse> SetDeckSelection(IExecutionContext context, IGameApiClient api,
        string activeDeckId, string battleDeckId, string clientPlatform = "") =>
        await Operations(context, api).SetDeckSelection(await RequirePlayer(context, api, clientPlatform), activeDeckId, battleDeckId);

    [CloudCodeFunction("DeleteDeck")]
    public async Task<CloudStateResponse> DeleteDeck(IExecutionContext context, IGameApiClient api, string deckId, string clientPlatform = "") =>
        await Operations(context, api).DeleteDeck(await RequirePlayer(context, api, clientPlatform), deckId);

    [CloudCodeFunction("DeleteAllDecks")]
    public async Task<CloudStateResponse> DeleteAllDecks(IExecutionContext context, IGameApiClient api, string clientPlatform = "") =>
        await Operations(context, api).DeleteAllDecks(await RequirePlayer(context, api, clientPlatform));

    [CloudCodeFunction("OpenPack")]
    public async Task<CloudStateResponse> OpenPack(IExecutionContext context, IGameApiClient api,
        int packCount = 1, string requestId = "", string clientPlatform = "") =>
        await Operations(context, api).OpenPack(await RequirePlayer(context, api, clientPlatform), packCount, requestId);

    [CloudCodeFunction("OpenLoyaltyPack")]
    public async Task<CloudStateResponse> OpenLoyaltyPack(IExecutionContext context, IGameApiClient api,
        string requestId = "", string clientPlatform = "") =>
        await Operations(context, api).OpenLoyaltyPack(await RequirePlayer(context, api, clientPlatform), requestId);

    [CloudCodeFunction("PurchasePack")]
    public async Task<CloudStateResponse> PurchasePack(IExecutionContext context, IGameApiClient api,
        int packCount = 1, string requestId = "", string clientPlatform = "") =>
        await Operations(context, api).PurchasePack(await RequirePlayer(context, api, clientPlatform), packCount, requestId);

    [CloudCodeFunction("ReportMatch")]
    public async Task<CloudStateResponse> ReportMatch(IExecutionContext context, IGameApiClient api,
        string matchId, string result, bool versusAi, string opponentPlayerId = "", string clientPlatform = "") =>
        await Operations(context, api).ReportMatch(await RequirePlayer(context, api, clientPlatform), matchId, result, versusAi, opponentPlayerId);
}
