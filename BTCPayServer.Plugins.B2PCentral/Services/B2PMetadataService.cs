using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using BTCPayServer.Plugins.B2PCentral.Models;
using BTCPayServer.Plugins.B2PCentral.Models.Metadata;
using BTCPayServer.Plugins.B2PCentral.Models.Swaps;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace BTCPayServer.Plugins.B2PCentral.Services;

public class B2PMetadataService(B2PCentralService b2pService, ILogger<B2PMetadataService> logger)
{
    private const int RefreshIntervalMinutes = 120;

    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private CatalogMetadata _catalog;
    private DateTime _lastRefreshUtc = DateTime.MinValue;

    public async Task<CatalogMetadata> GetCatalogAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        var cached = _catalog;
        if (cached is not null && (DateTime.UtcNow - _lastRefreshUtc) < TimeSpan.FromMinutes(RefreshIntervalMinutes))
            return cached;

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            // Double-check after acquiring the lock.
            if (_catalog is not null && (DateTime.UtcNow - _lastRefreshUtc) < TimeSpan.FromMinutes(RefreshIntervalMinutes))
                return _catalog;

            if (!string.IsNullOrEmpty(apiKey))
            {
                try
                {
                    var fresh = await b2pService.GetCatalogAsync(apiKey, cancellationToken);
                    if (fresh is not null)
                    {
                        _catalog = fresh;
                        _lastRefreshUtc = DateTime.UtcNow;
                        return fresh;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "B2PCentral: unable to refresh providers catalog; using last known catalog");
                }
            }

            return _catalog ??= new CatalogMetadata();
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public bool IsSwapProviderActive(CatalogMetadata catalog, SwapProvidersEnum provider, bool requireLightning = false) =>
        catalog?.Providers.Any(p =>
            p.Category == "swap" &&
            p.NumProvider == (int)provider &&
            (!requireLightning || p.SupportsLightning)) == true;

    public bool IsP2PProviderActive(CatalogMetadata catalog, int numProvider) =>
        catalog?.Providers.Any(p => p.Category == "p2p" && p.NumProvider == numProvider) == true;

    public void ValidateSwapProvider(CatalogMetadata catalog, SwapProvidersEnum provider, string context, string storeId, bool requireLightning = false)
    {
        if (provider == SwapProvidersEnum.NONE)
            return;
        if (!IsSwapProviderActive(catalog, provider, requireLightning))
        {
            var name = FindSwapProviderName(catalog, provider);
            logger.LogError(
                "B2PCentral: swap provider {ProviderName} (#{ProviderId}) configured in {Context} for store {StoreId} is no longer active in the B2P catalog",
                name, (int)provider, context, storeId);
        }
    }

    public void ValidateP2PProviders(CatalogMetadata catalog, int[] providerIds, string context, string storeId)
    {
        if (providerIds is null)
            return;
        foreach (var id in providerIds.Distinct())
        {
            if (!IsP2PProviderActive(catalog, id))
            {
                logger.LogError(
                    "B2PCentral: P2P provider #{ProviderId} selected in {Context} for store {StoreId} is no longer active in the B2P catalog",
                    id, context, storeId);
            }
        }
    }

    private static string FindSwapProviderName(CatalogMetadata catalog, SwapProvidersEnum provider)
    {
        var name = catalog?.Providers.FirstOrDefault(p => p.Category == "swap" && p.NumProvider == (int)provider)?.Name;
        if (!string.IsNullOrEmpty(name))
            return name;
        return Enum.IsDefined(provider) ? provider.GetDisplayName() : $"Unknown provider {(int)provider}";
    }
}