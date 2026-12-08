using System.Collections.Generic;
using BTCPayServer.Plugins.B2PCentral.Models.Metadata;

namespace BTCPayServer.Plugins.B2PCentral.Models
{
    public class B2PViewModel
    {
        public B2PSettings Settings { get; set; }
        public List<B2PStoreSwap> Swaps { get; set; }
        public bool IsPayoutCreated { get; set; }

        public CatalogMetadata Catalog { get; set; } = new();
    }
}