/*
name: GlacialBerserker
description: null
tags: null
*/
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/Story/Glacera.cs

using Skua.Core.Interfaces;
using System;

public class GlacialBerserker
{
    public IScriptInterface Bot => IScriptInterface.Instance;
    public CoreBots Core => CoreBots.Instance;
    private static CoreFarms Farm
    {
        get => _Farm ??= new CoreFarms();
        set => _Farm = value;
    }
    private static CoreFarms _Farm;
    private static CoreAdvanced Adv
    {
        get => _Adv ??= new CoreAdvanced();
        set => _Adv = value;
    }
    private static CoreAdvanced _Adv;
    private static GlaceraStory Glacera
    {
        get => _Glacera ??= new GlaceraStory();
        set => _Glacera = value;
    }
    private static GlaceraStory _Glacera;

    public void ScriptMain(IScriptInterface bot)
    {
        Core.SetOptions();

        GetGB();

        Core.SetOptions(false);
    }

    // Use the game's completion function: raw bulk turn-ins were rejected with
    // "Missing Quest Progress" even when the required medals were present.
    private void FarmGlaceraWithNativeTurnIns()
    {
        if (Farm.FactionRank("Glacera") >= 10)
            return;
        Core.CancelRegisteredQuests();
        Core.EquipClass(ClassType.Farm);
        Core.Logger("GLACERA_NATIVE: farming reputation with native quest turn-ins");
        int[] quests = { 5597, 5598, 5599, 5600 };
        int previousRank = Farm.FactionRank("Glacera");
        int consecutiveFailures = 0;
        while (!Bot.ShouldExit && Farm.FactionRank("Glacera") < 10)
        {
            foreach (int id in quests)
            {
                if (Bot.ShouldExit) break;
                if (!Bot.Quests.IsInProgress(id)) Bot.Quests.EnsureAccept(id);
                if (Bot.Quests.CanComplete(id))
                {
                    bool completed = Bot.Quests.Complete(id);
                    Core.Logger($"GLACERA_NATIVE: quest={id}, acknowledged={completed}, rank={Farm.FactionRank("Glacera")}");
                    consecutiveFailures = completed ? 0 : consecutiveFailures + 1;
                    if (consecutiveFailures >= 3)
                        throw new InvalidOperationException("Glacera turn-ins rejected three times; stopping instead of farming without progress.");
                }
            }
            Core.KillMonster("icewindwar", "r5", "Left", "*", log: false);
            int rank = Farm.FactionRank("Glacera");
            if (rank != previousRank)
            {
                Core.Logger($"GLACERA_NATIVE: rank advanced {previousRank} -> {rank}");
                previousRank = rank;
            }
        }
    }

    public void GetGB(bool rankUpClass = true)
    {
        if (Core.CheckInventory("Glacial Berserker"))
        {
            if (rankUpClass)
                Adv.RankUpClass("Glacial Berserker");
            return;
        }

        Glacera.DoAll();
        if (!Core.isCompletedBefore(5601))
            throw new InvalidOperationException("Glacera story prerequisite 5601 is still incomplete; reputation farm was not started.");
        FarmGlaceraWithNativeTurnIns();
        // Adv.BestGear(GenericGearBoost.rep);
        if (!Core.CheckInventory(new[] { 38049, 38084 }, any: true))
            Adv.BuyItem("icewindpass", 1339, "Glacial Berserker", shopItemID: 22266);

        if (rankUpClass)
            Adv.RankUpClass("Glacial Berserker");
    }
}
