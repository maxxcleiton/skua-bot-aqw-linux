/*
name: Rafael Level 100
description: Level Rafael to 100 with Shadowbattleon medal quests and standard progression as fallback.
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
        // Fishing produced no boosts across hundreds of turn-ins. Keep leveling
        // directly and consume only boosts already available in inventory/bank.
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
        CoreFarms farms = new();
        core.PrivateRooms = true;
        core.PrivateRoomNumber = 1314;
        // Reach the map's level requirement first, then switch to medal quests.
        while (!bot.ShouldExit && bot.Player.Level < 75)
            farms.Experience(Math.Min(bot.Player.Level + 1, 75));
        if (!bot.ShouldExit && bot.Player.Level >= 75 && FarmShadowBattleon(bot, core, farms))
            core.Logger($"Shadowbattleon level farm ended at level {bot.Player.Level}.");
        else
        {
            while (!bot.ShouldExit && bot.Player.Level < 100)
                farms.Experience(Math.Min(bot.Player.Level + 1, 100));
        }
        core.Logger($"Level farm ended at level {bot.Player.Level}.");
        core.SetOptions(false);
    }

    private static bool FarmShadowBattleon(IScriptInterface bot, CoreBots core, CoreFarms farms)
    {
        core.PrivateRoomNumber = 1314;
        core.Join("shadowbattleon");
        var target = core.FindMonster("shadowbattleon", "Ouro Spawn");
        if (target == null)
        {
            core.Logger("Shadowbattleon target unavailable; falling back to standard experience progression.");
            return false;
        }
        core.EquipClass(ClassType.Farm);
        core.RegisterQuests(9421, 9422);
        core.Jump(target.Cell, "Left");
        farms.ToggleBoost(BoostType.Experience);
        core.ToggleAggro(true);
        core.Logger($"Shadowbattleon XP farm: Ouro Spawn in {target.Cell}, quests 9421/9422, starting level {bot.Player.Level}.");
        try
        {
            while (!bot.ShouldExit && bot.Player.Level < 100)
            {
                if (!bot.Player.Alive)
                {
                    core.Sleep(1000);
                    continue;
                }
                if (bot.Map.Name != "shadowbattleon")
                    core.Join("shadowbattleon");
                if (bot.Player.Cell != target.Cell)
                    core.Jump(target.Cell, "Left");
                bot.Combat.Attack("Ouro Spawn");
                core.Sleep(200);
            }
        }
        finally
        {
            core.CancelRegisteredQuests();
            farms.ToggleBoost(BoostType.Experience, false);
            core.ToggleAggro(false);
        }
        return true;
    }

    private static bool IsXPBoost(InventoryItem item) => item.Quantity > 0
        && item.Category == ItemCategory.ServerUse
        && item.Name.IndexOf("XP", StringComparison.OrdinalIgnoreCase) >= 0
        && item.Name.IndexOf("Boost", StringComparison.OrdinalIgnoreCase) >= 0;
}
