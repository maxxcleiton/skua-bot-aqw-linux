/*
name: Rafael account preparation
description: Owned-item-aware gear and class preparation, with daily LoO progression.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/ShadowrealmMerge.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/ArchfiendDeathLord.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/StoneCrusher.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/ArchPaladin.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/LordOfOrder.cs
//cs_include Scripts/Other/Classes/DragonOfTime.cs
//cs_include Scripts/Legion/Revenant/CoreLR.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/AltForgePreparation.cs
using Newtonsoft.Json;
using Skua.Core.Interfaces;
using System;
using System.Linq;

public class RafaelPreparation
{
    public static readonly string[] Targets = {
        "Hollowborn Reaper's Scythe", "Archfiend DeathLord", "StoneCrusher", "ArchPaladin", "Lord of Order"
    };
    public static string[] GetTargets() => JsonConvert.DeserializeObject<string[]>(Environment.GetEnvironmentVariable("SKUA_PREPARATION_TARGETS") ?? "null") ?? Targets;
    public static bool Owns(IScriptInterface bot, string name) => AltForgePreparation.QuestIds.TryGetValue(name, out int quest) ? CoreBots.Instance.isCompletedBefore(quest, log: false) : bot.Inventory.Items.Concat(bot.Bank.Items)
        .Any(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
    public void Dailies(IScriptInterface bot)
    {
        if (GetTargets().Contains("Valiance") && !Owns(bot, "Valiance")
            && !CoreBots.Instance.CheckInventory("Drakath Armor")
            && !CoreBots.Instance.CheckInventory("Drakath the Eternal"))
            new CoreDailies().DagesScrollFragment();
        if (GetTargets().Contains("Lord of Order") && !Owns(bot, "Lord of Order")) new LordOfOrder().GetLoO(false);
    }
    public void NextItem(IScriptInterface bot)
    {
        string name = GetTargets().FirstOrDefault(n => n != "Lord of Order" && !Owns(bot, n));
        if (name == null) return;
        var core = CoreBots.Instance;
        // Keep finished gear available for SmartEnhance / BestGear on subsequent class swaps.
        core.BankingBlackList.AddRange(GetTargets());
        foreach (string gear in new[] { "Dark Star Cape", "Hollowborn Reaper's Scythe", "Archfiend DeathLord" })
            if (Owns(bot, gear)) core.Equip(gear);
        core.Logger("PREPARATION_STAGE: " + name);
        if (AltForgePreparation.QuestIds.ContainsKey(name)) new AltForgePreparation().Unlock(name);
        else switch (name)
        {
            case "Hollowborn Reaper's Scythe":
                new ShadowrealmMerge().BuyAllMerge(name);
                break;
            case "Archfiend DeathLord":
                new ArchfiendDeathLord().GetArm(true, ArchfiendDeathLord.RewardChoice.Archfiend_DeathLord);
                break;
            case "StoneCrusher": new StoneCrusher().GetSC(); break;
            case "ArchPaladin": new ArchPaladin().GetAP(); break;
            case "Dragon of Time": new DragonOfTime().GetDoT(true, false); break;
            case "Legion Revenant":
                if (!core.isCompletedBefore(793))
                    throw new InvalidOperationException("Legion entry is required; premium entry was not purchased automatically.");
                new CoreLR().GetLR(true);
                break;
            default: throw new InvalidOperationException("Unknown preparation target: " + name);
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
