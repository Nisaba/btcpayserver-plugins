using BTCPayServer.Plugins.B2PCentral.Models;
using BTCPayServer.Plugins.B2PCentral.Models.Metadata;
using BTCPayServer.Plugins.B2PCentral.Models.P2P;
using BTCPayServer.Plugins.B2PCentral.Models.Swaps;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BTCPayServer.Plugins.B2PCentral.Services
{
    public class B2PCentralService(HttpClient httpClient, ILogger<B2PCentralService> logger)
    {
        // public const string BaseApiUrl = "https://localhost:7137/api/";
        public const string BaseApiUrl = "https://api.b2p-central.com/api/";


        public async Task<List<B2POffer>> GetOffersListAsync(OffersRequest req, string key)
        {
            try
            {
                var reqJson = JsonConvert.SerializeObject(req, Formatting.None);

                var webRequest = new HttpRequestMessage(HttpMethod.Post, "Offers")
                {
                    Content = new StringContent(reqJson, Encoding.UTF8, "application/json"),
                    Headers =
                {
                    { "B2P-API-KEY", key },
                },
                };

                using var rep = await httpClient.SendAsync(webRequest);
                rep.EnsureSuccessStatusCode();
                var sRep = await rep.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<B2POffer>>(sRep);

            }
            catch (Exception ex)
            {
                logger.LogError(ex, "B2PCentral:GetOffersListAsync()");
                throw;
            }
        }

        public async Task<List<B2PSwap>> GetSwapsListAsync(SwapRateRequest req, string key)
        {
            try
            {
                var reqJson = JsonConvert.SerializeObject(req, Formatting.None);

                var webRequest = new HttpRequestMessage(HttpMethod.Post, "swaps")
                {
                    Content = new StringContent(reqJson, Encoding.UTF8, "application/json"),
                    Headers =
                {
                    { "B2P-API-KEY", key },
                },
                };

                using var rep = await httpClient.SendAsync(webRequest);
                rep.EnsureSuccessStatusCode();
                var sRep = await rep.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<B2PSwapResponse>(sRep).Swaps;

            }
            catch (Exception ex)
            {
                logger.LogError(ex, "B2PCentral:GetSwapsListAsync()");
                throw;
            }
        }

        public async Task<SwapCreationResponse> CreateSwapAsync(SwapCreationRequest req, string key)
        {
            try
            {
                var reqJson = JsonConvert.SerializeObject(req, Formatting.None);
                var webRequest = new HttpRequestMessage(HttpMethod.Put, "swaps")
                {
                    Content = new StringContent(reqJson, Encoding.UTF8, "application/json"),
                    Headers =
                {
                    { "B2P-API-KEY", key },
                },
                };

                using var rep = await httpClient.SendAsync(webRequest);
                rep.EnsureSuccessStatusCode();
                var sRep = await rep.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<SwapCreationResponse>(sRep);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "B2PCentral:CreateSwapAsync()");
                throw;
            }
        }

        public async Task<SwapCreationResponse> CreateCheckoutSwapAsync(SwapCreationRequest req, string key)
        {
            try
            {
                var reqJson = JsonConvert.SerializeObject(req, Formatting.None);
                var webRequest = new HttpRequestMessage(HttpMethod.Put, "swaps")
                {
                    Content = new StringContent(reqJson, Encoding.UTF8, "application/json"),
                    Headers =
                    {
                        { "B2P-API-KEY", key },
                    },
                };

                using var rep = await httpClient.SendAsync(webRequest);
                var sRep = await rep.Content.ReadAsStringAsync();

                if (!rep.IsSuccessStatusCode)
                {
                    string errorMessage = "";

                    try
                    {
                        dynamic apiError = JsonConvert.DeserializeObject(sRep);
                        string fullErrorString = apiError?.error;

                        if (!string.IsNullOrEmpty(fullErrorString))
                        {
                            errorMessage = fullErrorString;

                            int jsonStartIndex = fullErrorString.IndexOf(" - {");
                            if (jsonStartIndex >= 0)
                            {
                                string innerJson = fullErrorString.Substring(jsonStartIndex + 3);
                                dynamic b2pError = JsonConvert.DeserializeObject(innerJson);

                                if (b2pError?.error != null)
                                {
                                    errorMessage = b2pError.error;
                                }
                            }
                        }
                        else
                        {
                            errorMessage = sRep;
                        }
                    }
                    catch
                    {
                        errorMessage = sRep;
                    }

                    throw new Exception(errorMessage);
                }

                return JsonConvert.DeserializeObject<SwapCreationResponse>(sRep);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "B2PCentral:CreateSwapAsync()");
                throw;
            }
        }

        public async Task<CatalogMetadata> GetCatalogAsync(string key, CancellationToken cancellationToken = default)
        {
            try
            {
                var webRequest = new HttpRequestMessage(HttpMethod.Get, "Metadata/catalog")
                {
                    Headers =
                    {
                        { "B2P-API-KEY", key },
                    },
                };

                using var rep = await httpClient.SendAsync(webRequest, cancellationToken);
                rep.EnsureSuccessStatusCode();
                var sRep = await rep.Content.ReadAsStringAsync(cancellationToken);
                return JsonConvert.DeserializeObject<CatalogMetadata>(sRep);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "B2PCentral:GetCatalogAsync()");
                throw;
            }
        }
    }
}