/*
name: Rafael Winter Classes and StoneCrusher
description: Obtain Northlands Monk, Glacial Berserker, StoneCrusher and Frostval Barbarian, deferring daily-gated requirements.
tags: classes, frostvale, preparation
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Farm/RafaelClasses/NorthlandsMonk.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Farm/RafaelClasses/GlacialBerserker.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Farm/RafaelClasses/StoneCrusher.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Farm/RafaelClasses/FrostvalBarbarian.cs
using Skua.Core.Interfaces;
using System;
using System.Linq;

public class RafaelClasses
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        core.SetOptions();
        try
        {
            bot.Bank.Load();
            core.PrivateRooms = true;
            core.PrivateRoomNumber = 1314;
            core.FarmClass = "Eternal Inversionist";
            core.SoloClass = "Eternal Inversionist";
            new CoreAdvanced().SmartEnhance("Eternal Inversionist");
            core.Logger("RAFAEL_CLASSES initial classes: " + string.Join(", ", bot.Inventory.Items.Concat(bot.Bank.Items).Where(i => i.Category.ToString() == "Class").Select(i => i.Name).Distinct()));
            core.Logger("RAFAEL_CLASSES Crypto Token daily");
            if (!core.CheckInventory("Frostval Barbarian") && !core.CheckInventory("Infernal Ice Heart") && !core.CheckInventory("Crypto Token", 5))
                new CoreDailies().CryptoToken();
            core.Logger("RAFAEL_CLASSES Northlands Monk");
            new NorthlandsMonk().GetNlMonk(false);
            if (bot.ShouldExit) return;
            core.Logger("RAFAEL_CLASSES Glacial Berserker");
            new GlacialBerserker().GetGB(false);
            if (bot.ShouldExit) return;
            core.Logger("RAFAEL_CLASSES StoneCrusher");
            new StoneCrusher().GetSC(false);
            if (bot.ShouldExit) return;
            if (core.CheckInventory("Frostval Barbarian") || core.CheckInventory("Infernal Ice Heart") || core.CheckInventory("Crypto Token", 5))
            {
                core.Logger("RAFAEL_CLASSES Frostval Barbarian");
                new FrostvalBarbarian().GetFB(false);
            }
            else core.Logger("RAFAEL_CLASSES PENDING Frostval Barbarian: requires 5 Crypto Tokens or Infernal Ice Heart. Daily collected when available; rerun on following days.");
            foreach (var name in new[] { "Northlands Monk", "Glacial Berserker", "StoneCrusher", "Frostval Barbarian" })
                core.Logger($"RAFAEL_CLASSES RESULT {name}: {core.CheckInventory(name)}");
        }
        finally { core.SetOptions(false); }
    }
}
