/*
name: Rafael Level 100
description: Level Rafael to 100 using CoreFarms experience progression.
tags: experience, level
*/
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
using Skua.Core.Interfaces;

public class RafaelLevel100
{
    public bool DontPreconfigure = true;

    public void ScriptMain(IScriptInterface bot)
    {
        CoreBots core = CoreBots.Instance;
        core.SetOptions();
        core.Logger($"Starting level farm at level {bot.Player.Level}, class {bot.Player.CurrentClass}.");
        if (bot.Player.Level >= 20 && bot.Player.Level < 100)
            core.Join("icestormarena");
        new CoreFarms().Experience(100);
        core.Logger($"Level farm ended at level {bot.Player.Level}.");
        core.SetOptions(false);
    }
}
