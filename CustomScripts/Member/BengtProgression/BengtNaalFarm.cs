/*
name: Bengt Champion Seal
description: Obtain the Na'al prerequisite with defensive VHL and configured consumables.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/InfernalArena.cs
using Skua.Core.Interfaces;
public class BengtNaalFarm
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        core.BankingBlackList.Add("Champion's Seal");
        core.SetOptions();
        try { new InfernalArena().FarmNaal("Champion's Seal", 1); }
        finally { core.SetOptions(false); }
    }
}
