/*
name: Bengt Pristine Skulls
description: Collect the MoreSkulls prerequisite without loading the entire Lich include graph.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/MoreSkullsBoss.cs
using Skua.Core.Interfaces;
public class BengtSkullFarm
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        core.BankingBlackList.Add("Pristine Skull");
        core.SetOptions();
        core.SoloClass = "Verus DoomKnight";
        try { new MoreSkullsWorldBoss().Setup(66); }
        finally { core.SetOptions(false); }
    }
}
