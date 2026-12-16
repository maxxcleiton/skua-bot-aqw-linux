/*
name: Rafael account preparation
description: Owned-item-aware gear and class preparation, with daily LoO progression.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/ShadowrealmMerge.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/ArchfiendDeathLord.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/StoneCrusher.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/ArchPaladin.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/LordOfOrder.cs
using Skua.Core.Interfaces;
using System;
using System.Linq;

public class RafaelPreparation
{
    public static readonly string[] Targets = {
        "Hollowborn Reaper's Scythe", "Archfiend DeathLord", "StoneCrusher", "ArchPaladin", "Lord of Order"
    };
    public static bool Owns(IScriptInterface bot, string name) => bot.Inventory.Items.Concat(bot.Bank.Items)
        .Any(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
    public void Dailies(IScriptInterface bot)
    {
        if (!Owns(bot, "Lord of Order")) new LordOfOrder().GetLoO(false);
    }
    public void NextItem(IScriptInterface bot)
    {
        string name = Targets.FirstOrDefault(n => n != "Lord of Order" && !Owns(bot, n));
        if (name == null) return;
        var core = CoreBots.Instance;
        // Keep finished gear available for SmartEnhance / BestGear on subsequent class swaps.
        core.BankingBlackList.AddRange(Targets);
        foreach (string gear in new[] { "Dark Star Cape", "Hollowborn Reaper's Scythe", "Archfiend DeathLord" })
            if (Owns(bot, gear)) core.Equip(gear);
        core.Logger("PREPARATION_STAGE: " + name);
        switch (name)
        {
            case "Hollowborn Reaper's Scythe":
                new ShadowrealmMerge().BuyAllMerge(name);
                break;
            case "Archfiend DeathLord":
                new ArchfiendDeathLord().GetArm(true, ArchfiendDeathLord.RewardChoice.Archfiend_DeathLord);
                break;
            case "StoneCrusher": new StoneCrusher().GetSC(); break;
            case "ArchPaladin": new ArchPaladin().GetAP(); break;
        }
        if (!bot.ShouldExit && !Owns(bot, name))
            throw new InvalidOperationException("Preparation step returned without the requested item: " + name);
        if (!bot.ShouldExit)
        {
            if (name == "Hollowborn Reaper's Scythe" || name == "Archfiend DeathLord") core.Equip(name);
            core.Logger("PREPARATION_OBTAINED: " + name);
        }
    }
}
