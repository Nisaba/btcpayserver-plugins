using System.ComponentModel;
using System.Reflection;

namespace BTCPayServer.Plugins.B2PCentral.Models.Swaps
{
    public enum SwapProvidersEnum
    {
        NONE = 0,
        
        [Description("Exchange.net")]
        EXCH_NET = 1,

        [Description("Fixed Float")]
        FIXED_FLOAT = 2,

        [Description("SideShift")]
        SIDE_SHIFT = 3,

        [Description("Swaponix")]
        SWAPONIX = 4,

        [Description("Trocador")]
        TROCADOR = 5,

        [Description("StealthEx")]
        STEALTH_EX = 6,

        [Description("SimpleSwap")]
        SIMPLE_SWAP = 7,

        [Description("ChangeNow")]
        CHANGE_NOW = 8,

        [Description("BitcoinVN")]
        BITCOIN_VN = 9,

        [Description("ChangeHero")]
        CHANGE_HERO = 10,

        [Description("Godex")]
        GODEX = 11,

        [Description("SwapSpace")]
        SWAP_SPACE = 12,

        [Description("Changelly")]
        CHANGELLY = 13,

        [Description("Exolix")]
        EXOLIX = 14,

        [Description("EasyBit")]
        EASY_BIT = 15,

        [Description("AvanChange")]
        AVAN_CHANGE = 16,

        [Description("PegasusSwap")]
        PEGASUS_SWAP = 17,

        [Description("MajesticBank")]
        MAJESTIC_BANK = 18,

        [Description("CCE.Cash")]
        CCE_CASH = 19,

        [Description("SageSwap")]
        SAGE_SWAP = 20,

        [Description("Bitania")]
        BITANIA = 21,

        [Description("StereoSwap")]
        STEREO_SWAP = 22,

        [Description("QuickEx")]
        QUICK_EX = 23,

        [Description("ElCapo")]
        EL_CAPO = 24,

        [Description("omenswap")]
        OMEN_SWAP = 25,

        [Description("LetsExchange")]
        LETS_EXCHANGE = 26,

        [Description("TheChange")]
        THE_CHANGE = 27,

    }

    public static class SwapProviders
    {
/*        public static readonly SwapProvidersEnum[] InactiveProviders = [
            SwapProvidersEnum.NONE,
            SwapProvidersEnum.EXCH_NET,
            SwapProvidersEnum.TROCADOR,
            SwapProvidersEnum.FIXED_FLOAT,
            SwapProvidersEnum.CHANGE_NOW,
            SwapProvidersEnum.SWAP_SPACE,
            SwapProvidersEnum.AVAN_CHANGE,
            SwapProvidersEnum.MAJESTIC_BANK
        ];

        public static readonly SwapProvidersEnum[] ActiveProviders = [
            SwapProvidersEnum.SIDE_SHIFT,
            SwapProvidersEnum.SWAPONIX,
            SwapProvidersEnum.STEALTH_EX,
            SwapProvidersEnum.SIMPLE_SWAP,
            SwapProvidersEnum.CHANGE_HERO,
            SwapProvidersEnum.GODEX,
            SwapProvidersEnum.CHANGELLY,
            SwapProvidersEnum.EXOLIX,
            SwapProvidersEnum.EASY_BIT,
            SwapProvidersEnum.PEGASUS_SWAP,
            SwapProvidersEnum.CCE_CASH,
            SwapProvidersEnum.SAGE_SWAP,
            SwapProvidersEnum.BITANIA,
            SwapProvidersEnum.STEREO_SWAP,
            SwapProvidersEnum.BITCOIN_VN,
            SwapProvidersEnum.QUICK_EX,
            SwapProvidersEnum.EL_CAPO,
            SwapProvidersEnum.OMEN_SWAP,
            SwapProvidersEnum.LETS_EXCHANGE,
            SwapProvidersEnum.THE_CHANGE
        ];

        public static readonly SwapProvidersEnum[] KYCProviders = [
            SwapProvidersEnum.NONE,
            SwapProvidersEnum.CHANGELLY,
            SwapProvidersEnum.SIMPLE_SWAP,
            SwapProvidersEnum.CHANGE_HERO,
            SwapProvidersEnum.STEALTH_EX,
            SwapProvidersEnum.EASY_BIT,
            SwapProvidersEnum.QUICK_EX
        ];*/

        public static readonly SwapProvidersEnum[] NeedQuotationProviders = [
            SwapProvidersEnum.BITCOIN_VN,
            SwapProvidersEnum.GODEX,
            SwapProvidersEnum.CHANGELLY,
            SwapProvidersEnum.SIDE_SHIFT,
//            SwapProvidersEnum.SIMPLE_SWAP,
            SwapProvidersEnum.STEALTH_EX,
            SwapProvidersEnum.QUICK_EX,
            SwapProvidersEnum.CHANGE_HERO,
            SwapProvidersEnum.EL_CAPO,
            SwapProvidersEnum.SAGE_SWAP,
            SwapProvidersEnum.SWAPONIX,
            SwapProvidersEnum.BITANIA,
            SwapProvidersEnum.CCE_CASH,
            SwapProvidersEnum.PEGASUS_SWAP,
            SwapProvidersEnum.LETS_EXCHANGE,
            SwapProvidersEnum.THE_CHANGE
        ];

        public static string GetDisplayName(this SwapProvidersEnum provider)
        {
            var field = provider.GetType().GetField(provider.ToString());
            var attribute = field?.GetCustomAttribute<DescriptionAttribute>();
            return attribute?.Description ?? provider.ToString();
        }
    }
}
