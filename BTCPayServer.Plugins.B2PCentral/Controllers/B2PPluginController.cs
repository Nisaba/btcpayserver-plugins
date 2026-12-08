using BTCPayServer.Abstractions.Constants;
using BTCPayServer.Client;
using BTCPayServer.Data;
using BTCPayServer.Plugins.B2PCentral.Models;
using BTCPayServer.Plugins.B2PCentral.Models.Metadata;
using BTCPayServer.Plugins.B2PCentral.Models.P2P;
using BTCPayServer.Plugins.B2PCentral.Models.Swaps;
using BTCPayServer.Plugins.B2PCentral.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace BTCPayServer.Plugins.B2PCentral;

[Route("~/plugins/{storeId}/b2pcentral")]
[AutoValidateAntiforgeryToken]

public class B2PPluginController(B2PCentralPluginService pluginService,
                                 B2PCentralService b2pService,
                                 B2PMetadataService metadataService,
                                 UserManager<ApplicationUser> userManager) : Controller
{

    [HttpGet]
    [Authorize(AuthenticationSchemes = AuthenticationSchemes.Cookie, Policy = Policies.CanViewStoreSettings)]
    public async Task<IActionResult> Index(string storeId)
    {
        var model = new B2PViewModel
        {
            Settings = await pluginService.GetStoreSettings(storeId),
            Swaps = await pluginService.GetStoreSwaps(storeId),
            IsPayoutCreated = (TempData[WellKnownTempData.SuccessMessage] ?? "").ToString().Contains("Payout created!")
        };
        model.Catalog = await metadataService.GetCatalogAsync(model.Settings.ApiKey);
        if (!string.IsNullOrEmpty(model.Settings.ApiKey))
        {
            ValidateConfiguredProviders(model, storeId);
        }
        return View(model);
    }

    [HttpPost]
    [Authorize(AuthenticationSchemes = AuthenticationSchemes.Cookie, Policy = Policies.CanModifyStoreSettings)]
    public async Task<IActionResult> Index([FromRoute] string storeId, B2PSettings settings, string command)
    {
        if (ModelState.IsValid)
        {
            switch (command)
            {
                case "Save":
                    await pluginService.UpdateSettings(settings);
                    break;
                case "Test":
                    var sTest = await pluginService.TestB2P(settings);
                    if (sTest == "OK")
                    {
                        TempData[WellKnownTempData.SuccessMessage] = "Access to B2P Central API successful";
                    }
                    else
                    {
                        TempData[WellKnownTempData.ErrorMessage] = $"Access to B2P Central API failed: {sTest}";
                    }
                    break;
            }
        }
        var model = new B2PViewModel
        {
            Settings = settings,
            Swaps = await pluginService.GetStoreSwaps(storeId)
        };
        model.Catalog = await metadataService.GetCatalogAsync(model.Settings.ApiKey);
        if (!string.IsNullOrEmpty(model.Settings.ApiKey))
        {
            ValidateConfiguredProviders(model, storeId);
        }

        return View("Index", model);
    }

    private void ValidateConfiguredProviders(B2PViewModel model, string storeId)
    {
        if (model.Settings.CheckoutEnabled)
        {
            metadataService.ValidateSwapProvider(model.Catalog, model.Settings.OnChainCheckoutSwapProvider, "checkout (on-chain)", storeId);
            if (model.Settings.LightningCheckoutEnabled)
            {
                metadataService.ValidateSwapProvider(model.Catalog, model.Settings.LightningCheckoutSwapProvider, "checkout (lightning)", storeId, requireLightning: true);
            }
        }
        if (model.Settings.OnChainAutoSwapEnabled)
        {
            metadataService.ValidateSwapProvider(model.Catalog, model.Settings.OnChainAutoSwapProvider, "auto-swap (on-chain)", storeId);
        }
        if (model.Settings.LightningAutoSwapEnabled)
        {
            metadataService.ValidateSwapProvider(model.Catalog, model.Settings.LightningAutoSwapProvider, "auto-swap (lightning)", storeId, requireLightning: true);
        }
    }


    [HttpPost]
    [Authorize(AuthenticationSchemes = AuthenticationSchemes.Cookie, Policy = Policies.CanViewStoreSettings)]
    [Route("GetPartialB2PResult")]
    public async Task<IActionResult> GetPartialB2PResult([FromBody] B2PRequest req)
    {
        var model = new B2PResult { Rate = req.Rate };
        try
        {
            var ofrReq = new OffersRequest
            {
                Amount = (uint)req.Amount,
                CurrencyCode = req.CurrencyCode,
                IsBuy = false,
                IsLightningSelected = req.IsLightning ? true : false,
                IsOnChainSelected = req.IsLightning ? false : true,
                Providers = req.Providers
            };
            model.Offers = await b2pService.GetOffersListAsync(ofrReq, req.ApiKey);
        }
        catch (Exception ex)
        {
            model.ErrorMsg = ex.Message;
        }
        return PartialView("_B2PResults", model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.CanCreateNonApprovedPullPayments, AuthenticationSchemes = AuthenticationSchemes.Cookie)]
    [Authorize(Policy = Policies.CanManagePayouts, AuthenticationSchemes = AuthenticationSchemes.Cookie)]
    [Route("GetPartialB2PSwapResult")]
    public async Task<IActionResult> GetPartialB2PSwapResult([FromBody] SwapRateRequestJS req)
    {
        var model = new B2PSwapResult();
        try
        {
            var user = await userManager.GetUserAsync(User);
            var swapReq = new SwapRateRequest
            {
                FromCrypto = "BTC",
                FromNetwork = "Bitcoin",
                ToCrypto = req.ToCrypto.Split("-")[0],
                ToCryptoNetwork = B2PCatalog.SplitCryptoCode(req.ToCrypto).Network,
                ToNetwork = B2PCatalog.GetNetwork(req.ToCrypto),
                FromAmount = Math.Round(req.FromAmount, 8, MidpointRounding.AwayFromZero),
                ToAmount = req.ToAmount,
                FiatCurrency = req.FiatCurrency,
                Providers = req.Providers
            };
            model.Swaps = await b2pService.GetSwapsListAsync(swapReq, req.ApiKey);
            model.ToCrypto = swapReq.ToCrypto;
            model.ToNetwork = swapReq.ToNetwork;
            model.FiatCurrency = swapReq.FiatCurrency;
            model.RateRequest = swapReq;
            model.UserEmail = user?.Email ?? string.Empty;
        }
        catch (Exception ex)
        {
            model.ErrorMsg = ex.Message;
        }
        return PartialView("_B2PSwapResults", model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.CanCreateNonApprovedPullPayments, AuthenticationSchemes = AuthenticationSchemes.Cookie)]
    [Authorize(Policy = Policies.CanManagePayouts, AuthenticationSchemes = AuthenticationSchemes.Cookie)]
    [Route("CreateSwap")]
    public async Task<IActionResult> CreateSwap([FromRoute] string storeId, [FromForm] SwapCreationRequestJS req)
    {
        try
        {
            if (await pluginService.TestPayout())
            {
                var swap = new SwapCreationRequest
                {
                    Provider = req.Provider,
                    QuoteID = req.QuoteID ?? string.Empty,
                    IsFixed = req.IsFixed,
                    FromCrypto = "BTC",
                    FromNetwork = "Bitcoin",
                    ToCrypto = req.ToCrypto.Split("-")[0],
                    ToNetwork = B2PCatalog.GetNetwork(req.ToCrypto),
                    FromAmount = Math.Round(req.FromAmount, 8, MidpointRounding.AwayFromZero),
                    ToAmount = req.ToAmount,
                    NotificationEmail = req.NotificationEmail,
                    ToAddress = req.ToAddress,
                    FromRefundAddress = req.FromRefundAddress ?? string.Empty,
                    NotificationNpub = string.Empty
                };
                var createdSwap = await b2pService.CreateSwapAsync(swap, req.ApiKey);
                if (createdSwap != null && createdSwap.Success)
                {
                    var sProvider = req.Provider.GetDisplayName();
                    var (pullPaymentId, payoutId) = await pluginService.CreatePayout(storeId, sProvider, createdSwap, req.FromAmount);
                    var dbSwap = new B2PStoreSwap
                    {
                        StoreId = storeId,
                        DateT = DateTime.UtcNow,
                        Provider = req.Provider,
                        SwapId = createdSwap.SwapId,
                        FollowUrl = createdSwap.FollowUrl,
                        ProviderUrl = createdSwap.ProviderUrl,
                        FromAmount = req.FromAmount,
                        ToAmount = req.ToAmount,
                        ToCrypto = swap.ToCrypto,
                        ToNetwork = swap.ToNetwork,
                        BTCPayPullPaymentId = pullPaymentId,
                        BTCPayPayoutId = payoutId,
                        IsAutoSwap = false,
                        IsCheckoutSwap = false
                    };
                    await pluginService.AddSwapInDb(dbSwap);
                    TempData[WellKnownTempData.SuccessMessage] = $"Payout created! {sProvider} Swap ID: {createdSwap.SwapId}";
                }
                else
                {
                    TempData[WellKnownTempData.ErrorMessage] = $"Error during swap creation";
                }
            }
            else
            {
                TempData[WellKnownTempData.ErrorMessage] = "There is at least a pending payout. Please process them before creating a new swap...";
            }
        }
        catch (Exception ex)
        {
            TempData[WellKnownTempData.ErrorMessage] = ex.Message;
        }
        return RedirectToAction("Index", routeValues: new { storeId = storeId });
    }

    [HttpPost]
    [Authorize(Policy = Policies.CanCreateNonApprovedPullPayments, AuthenticationSchemes = AuthenticationSchemes.Cookie)]
    [Authorize(Policy = Policies.CanManagePayouts, AuthenticationSchemes = AuthenticationSchemes.Cookie)]
    [Route("GetTestSwapInfo")]
    public async Task<IActionResult> GetTestSwapInfo([FromForm] SwapRateRequestJS req)
    {
        try
        {
            var swapReq = new SwapRateRequest
            {
                FromCrypto = "BTC",
                FromNetwork = "Bitcoin",
                ToCrypto = req.ToCrypto.Split("-")[0],
                ToCryptoNetwork = B2PCatalog.SplitCryptoCode(req.ToCrypto).Network,
                ToNetwork = B2PCatalog.GetNetwork(req.ToCrypto),
                FromAmount = Math.Round(req.FromAmount, 8, MidpointRounding.AwayFromZero),
                ToAmount = req.ToAmount,
                FiatCurrency = req.FiatCurrency,
                Providers = req.Providers
            };
            var swap = await b2pService.GetSwapsListAsync(swapReq, req.ApiKey);
            if (swap.Count == 0)
            {
                return BadRequest("No swap found for the given parameters");
            }
            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
}