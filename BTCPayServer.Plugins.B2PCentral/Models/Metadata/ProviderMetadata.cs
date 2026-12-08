using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BTCPayServer.Plugins.B2PCentral.Models.Metadata
{
    public class ProviderMetadata
    {
        public int NumProvider { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("vCategory")]
        public int CategoryValue { get; set; }

        public string Category { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool NoKycClaimed { get; set; }
        public bool IsNonCustodial { get; set; }
        public string KycColor { get; set; } = string.Empty;
        public bool SupportsOnchain { get; set; }
        public bool SupportsLightning { get; set; }
        public bool SupportsLiquid { get; set; }
        public string Website { get; set; } = string.Empty;
        public string[] TermsConditionsUrls { get; set; } = [];
        public string ReliabilityDescription { get; set; } = string.Empty;
        public string ToSDescription { get; set; } = string.Empty;
        public string PrivacyDescription { get; set; } = string.Empty;
        public string KYCDescription { get; set; } = string.Empty;
    }

    public class SwapCryptoMetadata
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Network { get; set; } = string.Empty;
    }

    public class CatalogMetadata
    {
        public List<ProviderMetadata> Providers { get; set; } = [];
        public List<SwapCryptoMetadata> SwapCryptos { get; set; } = [];
    }
}