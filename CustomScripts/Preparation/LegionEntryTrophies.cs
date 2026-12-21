/*
name: Legion Entry - 200 Combat Trophies
description: Prepare only Combat Trophies for Legion initiation; never purchases entry or spends ACs.
*/
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
using System;
using System.IO;
using Newtonsoft.Json;
using Skua.Core.Interfaces;

public class LegionEntryTrophies
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        string status = "running", error = "";
        try
        {
            core.SetOptions();
            bot.Bank.Load();
            core.CheckInventory("Combat Trophy", 200);
            Save(bot, status, error);
            if (bot.Inventory.GetQuantity("Combat Trophy") < 200)
            {
                core.SoloClass = "Dragon of Time";
                core.EquipClass(ClassType.Solo);
                new CoreAdvanced().SmartEnhance("Dragon of Time");
                new CoreFarms().BludrutBrawlBoss("Combat Trophy", 200);
            }
            status = bot.ShouldExit ? "interrupted" : "finished";
            if (!bot.ShouldExit && bot.Inventory.GetQuantity("Combat Trophy") < 200)
                throw new InvalidOperationException("Combat Trophy farm returned below 200.");
        }
        catch (Exception ex) { status = "failed"; error = ex.Message; throw; }
        finally { Save(bot, status, error); core.SetOptions(false); }
    }
    private void Save(IScriptInterface bot, string status, string error)
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config/Skua/legion_entry_state");
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "rafaelxbr999.json");
        File.WriteAllText(file + ".tmp", JsonConvert.SerializeObject(new {
            account = bot.Player.Username, observed_at = DateTimeOffset.UtcNow.ToString("O"),
            status, error, target = 200, quantity = bot.Inventory.GetQuantity("Combat Trophy")
        }, Formatting.Indented));
        File.Move(file + ".tmp", file, true);
    }
}
