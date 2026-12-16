/*
name: Bengt Nulgath Stockpile
description: Stockpile the standard Nation materials using existing pets and CoreNation methods.
*/
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/Nation/CoreNation.cs
using Skua.Core.Interfaces;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;

public class BengtNulgathStockpile
{
    public bool DontPreconfigure = true;
    private static readonly string[] Names = {
        "Blood Gem of the Archfiend", "Dark Crystal Shard", "Diamond of Nulgath",
        "Totem of Nulgath", "Gem of Nulgath", "Tainted Gem", "Unidentified 10",
        "Unidentified 13", "Voucher of Nulgath", "Voucher of Nulgath (non-mem)"
    };
    private static readonly int[] Targets = { 100, 1000, 1000, 100, 1000, 1000, 1000, 13, 1, 1 };
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        var nation = new CoreNation();
        core.BankingBlackList.AddRange(Names);
        core.SetOptions();
        bool finished = false;
        try
        {
            bot.Bank.Load();
            core.FarmClass = "ArchMage";
            core.SoloClass = "Verus DoomKnight";
            core.PrivateRooms = true;
            core.PrivateRoomNumber = 1316;
            core.AddDrop(Names);
            Save(bot, "starting");
            Action[] tasks = {
                () => nation.FarmBloodGem(), () => nation.FarmDarkCrystalShard(),
                () => nation.FarmDiamondofNulgath(), () => nation.FarmTotemofNulgath(),
                () => nation.FarmGemofNulgath(), () => nation.FarmTaintedGem(),
                () => nation.FarmUni10(), () => nation.FarmUni13(),
                () => nation.FarmVoucher(true, KeepVoucher: true), () => nation.FarmVoucher(false, KeepVoucher: true)
            };
            // Later methods can consume earlier resources: refill until the whole stock is ready.
            while (!bot.ShouldExit)
            {
                for (int i = 0; i < Names.Length && !bot.ShouldExit; i++)
                {
                    Save(bot, Names[i]);
                    core.Logger($"NULGATH STOCKPILE: {Names[i]} target={Targets[i]}");
                    tasks[i]();
                    Save(bot, Names[i] + " checked");
                }
                if (Enumerable.Range(0, Names.Length).All(i => core.CheckInventory(Names[i], Targets[i])))
                { finished = true; return; }
                core.Sleep(1500);
            }
        }
        finally { Save(bot, finished ? "finished" : bot.ShouldExit ? "interrupted" : "stopped"); core.SetOptions(false); }
    }
    private static void Save(IScriptInterface bot, string phase)
    {
        if (string.IsNullOrWhiteSpace(bot.Player.Username)) return; // Preserve last stock snapshot on logout.
        var items = bot.Inventory.Items.Concat(bot.Bank.Items).ToArray();
        var report = new {
            account = bot.Player.Username, observed_at = DateTimeOffset.UtcNow.ToString("O"), phase,
            farm_class = CoreBots.Instance.FarmClass, solo_class = CoreBots.Instance.SoloClass,
            resources = Enumerable.Range(0, Names.Length).Select(i => new {
                name = Names[i], quantity = items.Where(x => x.Name == Names[i]).Sum(x => x.Quantity), target = Targets[i]
            }),
            pets = items.Where(x => new[] { "Crag & Bamboozle", "Drudgen the Assistant", "Nulgath's Birthday Gift", "Bounty Hunter's Drone Pet" }.Contains(x.Name)).Select(x => x.Name).Distinct()
        };
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "nation_state");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "bengt.json"), JsonConvert.SerializeObject(report, Formatting.Indented));
        Console.WriteLine("NULGATH_REPORT " + phase);
    }
}
