using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;
using BTCPayServer.Plugins.B2PCentral.Models.Swaps;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BTCPayServer.Plugins.B2PCentral.Models.Metadata
{
    public static class B2PCatalog
    {
        private const string LogoBasePath = "/Resources/img/providers";

        public static List<ProviderMetadata> P2PProviders(CatalogMetadata catalog, bool onChain) =>
            Filter(catalog, "p2p", p => onChain ? p.SupportsOnchain : p.SupportsLightning);

        public static List<ProviderMetadata> SwapProviders(CatalogMetadata catalog, Func<ProviderMetadata, bool> predicate = null) =>
            Filter(catalog, "swap", predicate ?? (_ => true));

        private static List<ProviderMetadata> Filter(CatalogMetadata catalog, string category, Func<ProviderMetadata, bool> predicate) =>
            catalog?.Providers
                .Where(p => p.Category == category)
                .Where(predicate)
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToList() ?? [];

        public static ProviderMetadata FindSwapProvider(CatalogMetadata catalog, SwapProvidersEnum provider) =>
            catalog?.Providers.FirstOrDefault(p =>
                p.Category == "swap" && p.NumProvider == (int)provider);

        public static ProviderMetadata FindP2PProvider(CatalogMetadata catalog, P2P.ProvidersEnum provider) =>
            catalog?.Providers.FirstOrDefault(p =>
                p.Category == "p2p" && p.NumProvider == (int)provider);

        public static bool TryGetCrypto(CatalogMetadata catalog, string storedCode, out SwapCryptoMetadata crypto)
        {
            crypto = null;
            if (string.IsNullOrEmpty(storedCode) || catalog?.SwapCryptos is null)
                return false;

            var (code, network) = SplitCryptoCode(storedCode);
            if (string.IsNullOrEmpty(network))
                return false;

            crypto = catalog.SwapCryptos.FirstOrDefault(c =>
                c.Code.Equals(code, StringComparison.OrdinalIgnoreCase) &&
                c.Network.Equals(network, StringComparison.OrdinalIgnoreCase));
            return crypto != null;
        }

        public static string GetCryptoName(CatalogMetadata catalog, string storedCode)
        {
            var (code, network) = SplitCryptoCode(storedCode);
            var found = TryGetCrypto(catalog, storedCode, out var crypto);
            var displayName = found ? crypto.Name : code;

            if (found)
            {
                var category = GetCryptoCategory(catalog, crypto);
                var cryptoCode = crypto.Code;

                if ((category == "Stablecoins USD" || category == "Stablecoins EUR") &&
                    !displayName.StartsWith($"{cryptoCode} ", StringComparison.OrdinalIgnoreCase) &&
                    !displayName.Equals(cryptoCode, StringComparison.OrdinalIgnoreCase))
                {
                    displayName = $"{cryptoCode} {displayName}";
                }

                network = crypto.Network;
            }

            return string.IsNullOrEmpty(network) || network.Equals(code, StringComparison.OrdinalIgnoreCase)
                ? displayName
                : $"{displayName} ({network})";
        }
        public static string GetCryptoCategory(CatalogMetadata catalog, SwapCryptoMetadata crypto)
        {
            if (crypto is null)
                return "Altcoins";
            var code = crypto.Code.ToUpperInvariant();
            if (code is "USDT" or "USDC" or "DAI" or "TUSD" or "PYUSD")
                return "Stablecoins USD";
            if (code.StartsWith("EUR") || code.EndsWith("EUR") || code is "DEURO")
                return "Stablecoins EUR";
            return "Altcoins";
        }

        /// <summary>
        /// Convertit un (Code, Network) de l'API vers le code persistant du plugin ("USDT-ETH").
        /// </summary>
        public static string GetCryptoStorageCode(SwapCryptoMetadata crypto)
        {
            if (crypto is null)
                return string.Empty;
            if (crypto.Code.Equals(crypto.Network, StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(crypto.Network))
                return crypto.Code;
            if (crypto.Code == "BTC")
                return crypto.Network switch
                {
                    "Lightning" => "BTC-LIGHT",
                    "Liquid" => "BTC-LIQ",
                    _ => "BTC"
                };
            var networkShort = GetNetworkShortCode(crypto.Network);
            return $"{crypto.Code}-{networkShort}";
        }

        public static string GetNetwork(string storedCode)
        {
            var (_, network) = SplitCryptoCode(storedCode);
            return network ?? string.Empty;
        }

        public static (string Code, string Network) SplitCryptoCode(string storedCode)
        {
            if (string.IsNullOrEmpty(storedCode))
                return (string.Empty, string.Empty);

            if (storedCode == "BTC-LIGHT") return ("BTC", "Lightning");
            if (storedCode == "BTC-LIQ") return ("BTC", "Liquid");

            var parts = storedCode.Split('-');
            if (parts.Length == 1)
                return (parts[0], MapExactNetwork(parts[0]));

            var code = parts[0];
            var shortNetwork = parts[^1];
            return (code, ShortCodeToNetwork(shortNetwork) ?? shortNetwork);
        }

        private static string MapExactNetwork(string code) => code.ToUpperInvariant() switch
        {
            "XMR" => "Monero",
            "BCH" => "Bitcoin Cash",
            "LTC" => "Litecoin",
            "DOGE" => "Doge",
            "BTC" => "Bitcoin",
            "ETH" => "Ethereum",
            "TRX" => "Tron",
            "SOL" => "Solana",
            "ADA" => "Cardano",
            "GRAM" or "TON" => "Ton",
            "USDT" => "Ethereum",
            "USDC" => "Ethereum",
            _ => code
        };

        private static string ShortCodeToNetwork(string shortCode) => shortCode.ToUpperInvariant() switch
        {
            "ETH" => "Ethereum",
            "TRX" => "Tron",
            "SOL" => "Solana",
            "MATIC" => "Polygon",
            "BSC" => "Binance",
            "LIQ" => "Liquid",
            "TON" => "Ton",
            "LIGHT" => "Lightning",
            "AVAXC" => "Avalanche",
            "NEAR" => "Near",
            _ => null
        };

        private static string GetNetworkShortCode(string network) => network switch
        {
            "Ethereum" => "ETH",
            "Tron" => "TRX",
            "Solana" => "SOL",
            "Polygon" => "MATIC",
            "Binance" => "BSC",
            "Liquid" => "LIQ",
            "Ton" => "TON",
            "Lightning" => "LIGHT",
            "Avalanche" => "AVAXC",
            _ => Regex.Replace(network, "[^A-Za-z0-9]", string.Empty).ToUpperInvariant()
        };

        public static string GetLogoPath(ProviderMetadata provider) =>
            $"{LogoBasePath}/{provider.Key}.webp";

        public static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "?";
            var words = name.Split([' ', '-', '.'], StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2)
                return $"{words[0][0]}{words[1][0]}".ToUpperInvariant();
            return name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
        }

        public static IEnumerable<SelectListItem> BuildSwapProviderOptions(
            CatalogMetadata catalog,
            SwapProvidersEnum selected,
            Func<ProviderMetadata, bool> predicate = null,
            string disableIfSelectedMessage = null)
        {
            var providers = SwapProviders(catalog, predicate);
            var selectedMeta = FindSwapProvider(catalog, selected);
            var selectedExists = selectedMeta is not null && (predicate?.Invoke(selectedMeta) ?? true);

            var options = providers
                .Select(p => new SelectListItem(p.Name, p.NumProvider.ToString(), (int)selected == p.NumProvider))
                .ToList();

            if (selected != SwapProvidersEnum.NONE && !selectedExists)
            {
                var label = selectedMeta?.Name ?? GetLegacyProviderName(selected);
                options.Add(new SelectListItem($"{label} (provider unavailable)", ((int)selected).ToString(), true)
                {
                    Disabled = true
                });
            }
            return options;
        }

        public static IEnumerable<SelectListItem> BuildCryptoOptions(CatalogMetadata catalog, string selectedCode, string excludeCode = null)
        {
            var cryptos = catalog?.SwapCryptos ?? [];
            var groups = cryptos
                .GroupBy(c => GetCryptoCategory(catalog, c))
                .OrderBy(g => g.Key);

            var options = new List<(string Group, SelectListItem Item)>();
            foreach (var group in groups)
            {
                foreach (var crypto in group.OrderBy(c => c.Name))
                {
                    var storageCode = GetCryptoStorageCode(crypto);
                    if (storageCode == excludeCode)
                        continue;
                    var label = GetCryptoName(catalog, storageCode);
                    options.Add((group.Key, new SelectListItem(label, storageCode, storageCode == selectedCode)));
                }
            }

            if (!string.IsNullOrEmpty(selectedCode) && options.All(o => o.Item.Value != selectedCode))
            {
                options.Add(("Unvailable", new SelectListItem($"{GetCryptoName(catalog, selectedCode)} (unavailable)", selectedCode, true)
                {
                    Disabled = true
                }));
            }

            return options.Select(o => o.Item);
        }

        public static string GetLegacyProviderName(SwapProvidersEnum provider) => provider.GetDisplayName();
    }
}