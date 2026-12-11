/*
name: Rafael Class Farm Helper
description: Equip Legion Revenant and follow Rafael using the custom Butler V4.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/ButlerV4/Butlerv4.cs
using Skua.Core.Interfaces;
using Skua.Core.Options;
using System.Collections.Generic;

public class RafaelClassesHelper
{
    public bool DontPreconfigure = true;
    public string OptionsStorage = "Butler1";
    public List<IOption> Options = new Butlerv4().Options;
    public void ScriptMain(IScriptInterface bot)
    {
        bot.Bank.Load();
        var core = CoreBots.Instance;
        if (core.CheckInventory("Legion Revenant"))
        {
            core.Equip("Legion Revenant");
            bot.Wait.ForItemEquip("Legion Revenant");
        }
        new Butlerv4().ScriptMain(bot);
    }
}
