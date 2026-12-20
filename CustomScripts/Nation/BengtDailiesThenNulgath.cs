/*
name: Bengt All Dailies then Nulgath
description: Complete the All Dailies set, then resume Nation stockpiling in the same session.
*/
//cs_include Scripts/Dailies/0AllDailies.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Nation/BengtNulgathStockpile.cs
using Skua.Core.Interfaces;
using Newtonsoft.Json;
using System;
using System.IO;

public class BengtDailiesThenNulgath
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        Save("all_dailies", "running");
        try
        {
            core.SetOptions();
            core.FarmClass = "ArchMage";
            core.SoloClass = "Verus DoomKnight";
            core.BankingBlackList.Add("Lord of Order");
            new FarmAllDailies().DoAllDailies(FarmAllDailies.DailySet.All);
            if (bot.ShouldExit) { Save("all_dailies", "interrupted"); return; }
            Save("all_dailies", "finished");
            core.SetOptions(false);
            Save("nulgath", "running");
            core.Logger("BENGT ROUTINE: All Dailies finished; resuming Nulgath stockpile.");
            new BengtNulgathStockpile().ScriptMain(bot);
            Save("nulgath", bot.ShouldExit ? "interrupted" : "finished");
        }
        catch (Exception ex)
        {
            Save("routine", "failed", ex.Message);
            throw;
        }
        finally { core.SetOptions(false); }
    }
    private static void Save(string phase, string status, string error = "")
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "nation_state");
        Directory.CreateDirectory(dir);
        string payload = JsonConvert.SerializeObject(new {
            account = "bengt of worlds", observed_at = DateTimeOffset.UtcNow.ToString("O"), phase, status, error
        }, Formatting.Indented);
        File.WriteAllText(Path.Combine(dir, "bengt-routine.json"), payload);
        if (phase == "all_dailies" && status == "finished")
        {
            string completed = Path.Combine(dir, "bengt-dailies-completed.json");
            File.WriteAllText(completed + ".tmp", payload);
            File.Move(completed + ".tmp", completed, true);
        }
        Console.WriteLine($"BENGT_ROUTINE {phase}: {status}");
    }
}
