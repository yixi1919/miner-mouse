namespace MinerMouse.Economy;

public enum CurrencyType
{
    Coin,
    Gem,
    MagicParticle
}

public static class CurrencyTypeExtensions
{
    public static string GetDisplayName(this CurrencyType currency) => currency switch
    {
        CurrencyType.Coin => "钱币",
        CurrencyType.Gem => "宝石",
        CurrencyType.MagicParticle => "魔法微粒",
        _ => "未知资源"
    };
}
