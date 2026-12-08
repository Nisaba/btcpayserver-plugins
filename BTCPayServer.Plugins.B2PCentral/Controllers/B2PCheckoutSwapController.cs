using BTCPayServer.Client.Models;
using BTCPayServer.Plugins.B2PCentral.Models;
using BTCPayServer.Plugins.B2PCentral.Models.Metadata;
using BTCPayServer.Plugins.B2PCentral.Models.Swaps;
using BTCPayServer.Plugins.B2PCentral.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BTCPayServer.Plugins.B2PCentral.Controllers
{
    [Route("~/plugins/{storeId}/B2PCentralCheckoutSwap")]
    public class B2PCentralCheckoutSwap(B2PCentralService b2pCentralService,
                                          B2PCentralPluginService pluginService,
                                          B2PMetadataService metadataService,
                                          ILogger<B2PCentralCheckoutSwap> logger) : Controller
    {

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<SwapCheckoutCreationResponse> Index([FromRoute] string storeId, [FromForm] SwapCheckoutCreationRequestJS swapReq)
        {
#if DEBUG
            swapReq.ToAddress = "bc1qfksx4fuzm6xua093zhllzwmzadtzegyhpqn4au";
#endif
            var settings = await pluginService.GetStoreSettings(storeId);
            if (!settings.CheckoutEnabled)
            {
                return new SwapCheckoutCreationResponse
                {
                    Success = false,
                    StatusMessage = "Checkout swap is not enabled for this store"
                };
            }
            var invoice = await pluginService.GetInvoiceAsync(swapReq.InvoiceId);
            if (invoice == null || invoice.StoreId != storeId)
            {
                return new SwapCheckoutCreationResponse
                {
                    Success = false,
                    StatusMessage = "Invalid invoice"
                };
            }

            if (invoice.Status != InvoiceStatus.New)
            {
                return new SwapCheckoutCreationResponse
                {
                    Success = false,
                    StatusMessage = "Invoice already processed"
                };
            }

            var catalog = await metadataService.GetCatalogAsync(settings.ApiKey);
            var isLightningDestination = swapReq.ToNetwork == "Lightning";
            if (!metadataService.IsSwapProviderActive(catalog, swapReq.Provider, isLightningDestination))
            {
                logger.LogError(
                    "B2PCentral: swap provider #{ProviderId} requested at checkout for store {StoreId} is no longer active in the B2P catalog",
                    (int)swapReq.Provider, storeId);
                return new SwapCheckoutCreationResponse
                {
                    Success = false,
                    StatusMessage = "This payment method is temporarily unavailable"
                };
            }

            var createdSwap = new SwapCheckoutCreationResponse();
            try
            {
                var quoteReq = new SwapRateRequest
                {
                    FiatCurrency = string.Empty,
                    FromAmount = 0,
                    FromCrypto = swapReq.FromCrypto.Split("-")[0],
                    FromNetwork = B2PCatalog.GetNetwork(swapReq.FromCrypto),
                    ToAmount = swapReq.ToAmount,
                    ToCrypto = swapReq.ToCrypto,
                    ToNetwork = swapReq.ToNetwork,
                    Providers = [swapReq.Provider]
                };

                string vQuoteId = string.Empty;
                decimal vFromAmount = 0;
                if (SwapProviders.NeedQuotationProviders.Contains(swapReq.Provider))
                {
                    var quoteResult = await b2pCentralService.GetSwapsListAsync(quoteReq, swapReq.ApiKey);
                    var quote = quoteResult.FirstOrDefault();
                    if (quote == null)
                    {
                        throw new Exception("Such pair is not available for this amount");
                    }
                    vFromAmount = (decimal)quote.FromFixedAmount;
                    vQuoteId = quote.FixedQuoteId;
                }

                var swapCreateReq = new SwapCreationRequest
                {
                    Provider = swapReq.Provider,
                    QuoteID = vQuoteId,
                    ToCrypto = swapReq.ToCrypto,
                    FromAmount = vFromAmount,
                    FromCrypto = quoteReq.FromCrypto,
                    FromNetwork = quoteReq.FromNetwork,
                    FromRefundAddress = "",
                    ToAmount = swapReq.ToAmount,
                    ToAddress = swapReq.ToAddress,
                    ToNetwork = swapReq.ToNetwork,
                    IsFixed = swapReq.IsFixed,
                    NotificationEmail = swapReq.NotificationEmail,
                    NotificationNpub = ""
                };

                var swapResponse = await b2pCentralService.CreateCheckoutSwapAsync(swapCreateReq, swapReq.ApiKey);
                createdSwap = new SwapCheckoutCreationResponse
                {
                    SwapId = swapResponse.SwapId,
                    Success = swapResponse.Success,
                    StatusMessage = swapResponse.StatusMessage,
                    FollowUrl = swapResponse.FollowUrl,
                    ProviderUrl = swapResponse.ProviderUrl,
                    FromAddress = swapResponse.FromAddress,
                    TransactionHash = swapResponse.TransactionHash,
                    ProviderName = SwapProviders.GetDisplayName(swapReq.Provider),
                    Provider = swapReq.Provider,
                    FromAmount = vFromAmount,
                };

                await pluginService.AddSwapInDb(new B2PStoreSwap
                {
                    StoreId = storeId,
                    DateT = DateTime.UtcNow,
                    Provider = swapCreateReq.Provider,
                    SwapId = createdSwap.SwapId,
                    FollowUrl = createdSwap.FollowUrl,
                    ProviderUrl = createdSwap.ProviderUrl,
                    FromAmount = swapCreateReq.ToAmount,
                    ToAmount = swapCreateReq.FromAmount,
                    ToCrypto = swapCreateReq.FromCrypto,
                    ToNetwork = swapCreateReq.FromNetwork,
                    BTCPayPullPaymentId = swapReq.InvoiceId,
                    BTCPayPayoutId = string.Empty,
                    IsAutoSwap = false,
                    IsCheckoutSwap = true
                });
                createdSwap.Success = true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "B2PCentral:CheckoutSwap() - store {StoreId}", storeId);
                createdSwap.Success = false;
                createdSwap.StatusMessage = ex.Message;
            }

            return createdSwap;
        }
    }
}