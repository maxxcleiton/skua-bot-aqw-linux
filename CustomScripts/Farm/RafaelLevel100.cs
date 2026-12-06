/*
name: Rafael Level 100
description: Level Rafael to 100 using CoreFarms experience progression.
tags: experience, level
*/
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
using Skua.Core.Interfaces;
using Skua.Core.Models.Items;
using System;
using System.Linq;

public class RafaelLevel100
{
    public bool DontPreconfigure = true;

    public void ScriptMain(IScriptInterface bot)
    {
        CoreBots core = CoreBots.Instance;
        core.SetOptions();
        core.Logger($"Starting level farm at level {bot.Player.Level}, class {bot.Player.CurrentClass}.");
        if (bot.Player.Level >= 100)
        {
            core.SetOptions(false);
            return;
        }
        bot.Boosts.UseExperienceBoost = false;
        bot.Bank.Load();
        foreach (var item in bot.Bank.Items.Where(IsXPBoost).ToArray())
            bot.Bank.EnsureToInventory(item.ID, false);
        foreach (var item in bot.Inventory.Items.Where(IsXPBoost))
            core.Logger($"XP boost stock: {item.Name}, ID {item.ID}, quantity {item.Quantity}.");
        if (!bot.Inventory.Items.Any(IsXPBoost) && !bot.Boosts.IsBoostActive(BoostType.Experience))
        {
            core.Logger("No XP boosts left. Collecting 12 free 10-minute boosts through Fishing before leveling.");
            new CoreFarms().GetBoost("XP", 12);
            core.Logger($"Fishing boost reserve: {bot.Inventory.GetQuantity("XP Boost! (10 min)")}.");
        }
        using var boostRefresh = new System.Threading.Timer(_ =>
        {
            if (bot.ShouldExit || !bot.Player.LoggedIn || bot.Boosts.IsBoostActive(BoostType.Experience))
                return;
            var boost = bot.Inventory.Items.FirstOrDefault(IsXPBoost);
            if (boost != null)
                bot.Boosts.ExperienceBoostID = boost.ID;
        }, null, 30000, 30000);
        const string xpCape = "Dark Star Cape";
        if (!core.CheckInventory(xpCape))
            core.BuyItem("battleon", 1159, xpCape);
        if (core.CheckInventory(xpCape))
        {
            CoreAdvanced advanced = new();
            advanced.EnhanceItem(xpCape, advanced.CurrentClassEnh());
            core.Equip(xpCape);
            bot.Wait.ForItemEquip(xpCape);
            core.Logger($"XP cape equipped: {bot.Inventory.IsEquipped(xpCape)}.");
        }
        if (bot.Player.Level >= 20 && bot.Player.Level < 100)
            core.Join("icestormarena");
        CoreFarms farms = new();
        while (!bot.ShouldExit && bot.Player.Level < 100)
        {
            if (!bot.Inventory.Items.Any(IsXPBoost) && !bot.Boosts.IsBoostActive(BoostType.Experience))
            {
                bot.Boosts.UseExperienceBoost = false;
                core.Logger("XP boost supply exhausted. Restocking 12 free Fishing boosts before the next level.");
                farms.GetBoost("XP", 12);
            }
            farms.Experience(Math.Min(bot.Player.Level + 1, 100));
        }
        core.Logger($"Level farm ended at level {bot.Player.Level}.");
        core.SetOptions(false);
    }

    private static bool IsXPBoost(InventoryItem item) => item.Quantity > 0
        && item.Category == ItemCategory.ServerUse
        && item.Name.IndexOf("XP", StringComparison.OrdinalIgnoreCase) >= 0
        && item.Name.IndexOf("Boost", StringComparison.OrdinalIgnoreCase) >= 0;
}
