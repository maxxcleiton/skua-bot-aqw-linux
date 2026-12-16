/*
name: Frostvale Helper
description: Follow one active Frostvale beneficiary with an owned support or damage class.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/ButlerV4/Butlerv4.cs
using Skua.Core.Interfaces;
using Skua.Core.Options;
using System;
using System.Collections.Generic;

public class FrostvaleHelper
{
    public bool DontPreconfigure = true;
    public string OptionsStorage = "FrostvaleHelper_" + (Environment.GetEnvironmentVariable("SKUA_FROSTVALE_HELPER_ACCOUNT") ?? "helper").Replace(' ', '_');
    public List<IOption> Options = new Butlerv4().Options;
    public void ScriptMain(IScriptInterface bot)
    {
        string leader = Environment.GetEnvironmentVariable("SKUA_FROSTVALE_LEADER") ?? "";
        string className = Environment.GetEnvironmentVariable("SKUA_FROSTVALE_HELPER_CLASS") ?? "Legion Revenant";
        if (string.IsNullOrWhiteSpace(leader)) throw new InvalidOperationException("A Frostvale leader is required.");
        bot.Config!.Set("Leader1Name", leader);
        bot.Config.Set("Leader1Butlers", bot.Player.Username);
        bot.Config.Set("SkipOption", true);
        bot.Config.Set("AutoEnhance", true);
        // Follow the live full-map/instance snapshot directly; /goto can remain trapped
        // in shadowattack's Enter/After transitions after the leader leaves.
        bot.Config.Set("UseGoto", false);
        bot.Bank.Load();
        var core = CoreBots.Instance;
        if (!core.CheckInventory(className)) throw new InvalidOperationException("Helper does not own " + className);
        core.Equip(className);
        bot.Wait.ForItemEquip(className);
        core.Logger($"FROSTVALE_HELPER {bot.Player.Username}: following {leader} as {className}");
        new Butlerv4().ScriptMain(bot);
    }
}
