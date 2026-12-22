//cs_include Scripts/CoreBots.cs
using System;
using System.Linq;
using Skua.Core.Interfaces;
using Skua.Core.Models;
using Skua.Core.Models.Items;

public class BengtOwnedBoosts
{
    public static void Reputation(IScriptInterface bot) => Enable(bot, BoostType.Reputation);
    public static void ClassPoints(IScriptInterface bot) => Enable(bot, BoostType.Class);

    private static void Enable(IScriptInterface bot, BoostType type)
    {
        string[] names = type == BoostType.Reputation
            ? new[] { "rep boost", "reputation boost" }
            : new[] { "class boost", "class points boost", "cp boost" };
        var item = bot.Inventory.Items.Concat(bot.Bank.Items)
            .Where(i => i.Category == ItemCategory.ServerUse && i.Quantity > 0
                && names.Any(n => i.Name.Contains(n, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(i => i.Quantity).FirstOrDefault();
        if (item == null)
        {
            if (type == BoostType.Reputation) bot.Boosts.UseReputationBoost = false;
            else bot.Boosts.UseClassBoost = false;
            if (!bot.Boosts.UsingBoosts) bot.Boosts.Stop();
            CoreBots.Instance.Logger("BENGT_BOOST: no owned " + type + " consumable.");
            return;
        }
        if (!CoreBots.Instance.CheckInventory(item.ID, 1)) return;
        CoreBots.Instance.BankingBlackList.Add(item.Name);
        if (type == BoostType.Reputation)
        {
            bot.Boosts.ReputationBoostID = item.ID;
            bot.Boosts.UseReputationBoost = true;
        }
        else
        {
            bot.Boosts.ClassBoostID = item.ID;
            bot.Boosts.UseClassBoost = true;
        }
        bot.Boosts.Start();
        bot.Wait.ForTrue(() => bot.Boosts.IsBoostActive(type), 50, 100);
        CoreBots.Instance.Logger($"BENGT_BOOST: {type}; active={bot.Boosts.IsBoostActive(type)}; item={item.Name}");
    }
}
