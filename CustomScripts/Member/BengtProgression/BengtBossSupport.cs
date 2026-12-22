/*
name: Bengt Colossal Vordred Support
description: Temporary owned-class support; the group controller restores the original farms.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/MoreSkullsBoss.cs
using System;
using Skua.Core.Interfaces;
public class BengtBossSupport
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot) => new MoreSkullsWorldBoss().RunSupport(bot,
        Environment.GetEnvironmentVariable("SKUA_BENGT_HELPER_CLASS") ?? "Legion Revenant");
}
