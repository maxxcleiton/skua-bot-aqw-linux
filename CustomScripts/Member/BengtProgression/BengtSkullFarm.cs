/*
name: Bengt Pristine Skulls
description: Collect the MoreSkulls prerequisite without loading the entire Lich include graph.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/MoreSkullsBoss.cs
using Skua.Core.Interfaces;
using System;
using System.IO;
public class BengtSkullFarm
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        core.BankingBlackList.Add("Pristine Skull");
        core.SetOptions();
        core.SoloClass = "Verus DoomKnight";
        try
        {
            string token = Environment.GetEnvironmentVariable("SKUA_BENGT_SUPPORT_TOKEN") ?? "";
            string gate = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "member_state", "support-ready.txt");
            while (!bot.ShouldExit && token.Length > 0 && (!File.Exists(gate) || File.ReadAllText(gate) != token))
                bot.Sleep(1000);
            if (!bot.ShouldExit) new MoreSkullsWorldBoss().Setup(66);
        }
        finally { core.SetOptions(false); }
    }
}
