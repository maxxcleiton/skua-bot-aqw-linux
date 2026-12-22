/*
name: MoreSkullsWorldBoss
description: null
tags: null
*/
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/MoreSkullsRules.cs
using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Linq.Expressions;
using System.Runtime.InteropServices;
using Newtonsoft.Json.Linq;
using Skua.Core.Interfaces;
using Skua.Core.Models.Items;
using Skua.Core.Models.Monsters;
using Skua.Core.Models.Quests;
using Skua.Core.Options;

public class MoreSkullsWorldBoss
{
    private IScriptInterface Bot => IScriptInterface.Instance;
    private CoreBots Core => CoreBots.Instance;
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
    private static CoreStory Story
    {
        get => _Story ??= new CoreStory();
        set => _Story = value;
    }
    private static CoreStory _Story;

    private int GetMaxPristineSkull()
    {
        Quest? quest = Bot.Quests.EnsureLoad(10288);
        if (quest == null)
        {
            return 1; // Default max stack if quest is not found
        }
        ItemBase? reward = quest.Rewards.FirstOrDefault(r => r.Name == "Pristine Skull");
        return reward?.MaxStack ?? 1;
    }

    public void ScriptMain(IScriptInterface bot)
    {
        Core.BankingBlackList.Add("Pristine Skull");
        Core.SetOptions(disableClassSwap: true);

        Core.OneTimeMessage(
            "WARNING",
            "During the script, when it Does the zone bit, there will be a momentary Freeze (blame flash), dw about it itll continue",
            true,
            true
        );
        Setup(GetMaxPristineSkull());

        Core.SetOptions(false);
    }

    private volatile string currentZone = "";
    private int deaths, turnins;

    public void Setup(int? quant = null)
    {
        LichWar();
        if (!Bot.Player.IsMember && !Core.isSeasonalMapActive("moreskulls")) return;
        int target = quant ?? GetMaxPristineSkull();
        if (Core.CheckInventory("Pristine Skull", target)) return;
        Core.EquipClass(ClassType.Solo);
        Core.AddDrop("Pristine Skull");
        Core.BankingBlackList.Add("Pristine Skull");
        bool oldAttackWithoutTarget = Bot.Options.AttackWithoutTarget;
        Bot.Options.AttackWithoutTarget = true;
        Bot.Events.ExtensionPacketReceived += OnBossEvent;
        bool introDone = Core.isCompletedBefore(10287, log: false);
        bool pausedForDecay = false, wasAlive = true;
        int accepted = 0, previousSkulls = -1, previousPristine = -1;
        DateTime lastProgress = DateTime.UtcNow, lastQuestCheck = DateTime.MinValue, lastReport = DateTime.MinValue;
        Core.Logger($"MORESKULLS_START: pristine={Bot.Inventory.GetQuantity("Pristine Skull")}/{target}; intro_done={introDone}");
        try
        {
            while (!Bot.ShouldExit && !Core.CheckInventory("Pristine Skull", target))
            {
                int quest = MoreSkullsRules.Quest(introDone, Core.IsMember);
                if ((DateTime.UtcNow - lastProgress).TotalMinutes >= 10)
                { WriteProgress("stalled", quest, target, lastProgress); throw new InvalidOperationException("MoreSkulls: no material or quest progress for 10 minutes; inspect moreskulls.json instead of leaving a death loop."); }
                if (!Bot.Player.Alive)
                {
                    if (wasAlive) { deaths++; WriteProgress("running", quest, target, lastProgress); }
                    wasAlive = false;
                    Bot.Sleep(200);
                    continue;
                }
                wasAlive = true;
                if (!string.Equals(Bot.Map.Name, "moreskulls", StringComparison.OrdinalIgnoreCase))
                {
                    currentZone = "";
                    Core.Join("moreskulls", "r2", "Left");
                }
                if (Bot.Player.Cell != "r2") Bot.Map.Jump("r2", "Left");
                // zoneSet identifies the dangerous glowing rectangle. Never walk into it.
                var point = MoreSkullsRules.SafePoint(currentZone);
                if (point.HasValue && MoreSkullsRules.InDanger(currentZone, Bot.Player.Position.X, Bot.Player.Position.Y))
                    Bot.Player.WalkTo(point.Value.X, point.Value.Y);
                bool decay = Bot.Self.HasActiveAura("Noxious Decay");
                if (decay && !pausedForDecay) { Bot.Skills.Stop(); pausedForDecay = true; }
                if (!decay && pausedForDecay) { Bot.Skills.Start(); pausedForDecay = false; }
                if (accepted != quest) { Core.EnsureAccept(quest); accepted = quest; }
                if (!Bot.Player.HasTarget) Bot.Combat.Attack("*");
                if ((DateTime.UtcNow - lastQuestCheck).TotalSeconds >= 2)
                {
                    lastQuestCheck = DateTime.UtcNow;
                    if (Bot.Quests.CanCompleteFullCheck(quest))
                    {
                        Core.EnsureComplete(quest);
                        turnins++;
                        if (quest == 10287) introDone = Core.isCompletedBefore(10287, log: false);
                        accepted = 0;
                        lastProgress = DateTime.UtcNow;
                        Core.Logger($"MORESKULLS_TURNIN: quest={quest}; intro_done={introDone}; pristine={Bot.Inventory.GetQuantity("Pristine Skull")}/{target}");
                    }
                }
                int skulls = Bot.TempInv.GetQuantity("Colossal Vordred's Skull");
                int pristine = Bot.Inventory.GetQuantity("Pristine Skull");
                if (skulls != previousSkulls || pristine != previousPristine)
                { previousSkulls = skulls; previousPristine = pristine; lastProgress = DateTime.UtcNow; }
                if ((DateTime.UtcNow - lastReport).TotalSeconds >= 5)
                { WriteProgress("running", quest, target, lastProgress); lastReport = DateTime.UtcNow; }
                Bot.Sleep(100);
            }
            WriteProgress(Bot.ShouldExit ? "interrupted" : "finished", MoreSkullsRules.Quest(introDone, Core.IsMember), target, lastProgress);
        }
        finally
        {
            Bot.Events.ExtensionPacketReceived -= OnBossEvent;
            Bot.Options.AttackWithoutTarget = oldAttackWithoutTarget;
            if (pausedForDecay && !Bot.ShouldExit) Bot.Skills.Start();
        }
    }

    private void OnBossEvent(dynamic packet)
    {
        if ((string?)packet["params"]?.type != "json") return;
        dynamic? data = packet["params"]?.dataObj;
        if ((string?)data?.cmd != "event") return;
        string? zone = data?.args?.zoneSet?.ToString();
        if (zone != null) currentZone = zone.Trim();
    }

    private void WriteProgress(string status, int quest, int target, DateTime lastProgress)
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "member_state");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "moreskulls.json");
        File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(new {
            observed_at = DateTimeOffset.UtcNow.ToString("O"), status, quest, target,
            pristine = Bot.Inventory.GetQuantity("Pristine Skull"), skulls = Bot.TempInv.GetQuantity("Colossal Vordred's Skull"),
            deaths, turnins, progress_age_s = (DateTime.UtcNow-lastProgress).TotalSeconds,
            hp = Bot.Player.Health, boss_hp = Bot.Player.Target?.HP ?? 0, zone = currentZone,
            decay = Bot.Self.HasActiveAura("Noxious Decay")
        }, Formatting.Indented));
        File.Move(path + ".tmp", path, true);
    }

    public void LichWar()
    {
        Story.PreLoad(this);

        if (Core.isCompletedBefore(10287))
            return;

        Adv.GearStore(EnhAfter: true);
        Core.EquipClass(ClassType.Farm);

        // Grimskull War Medal
        // Mega Grimskull War Medal
        if (
            !Story.QuestProgression(
                10284 /* Undead Giants */
            )
        )
        {
            Core.EnsureAcceptmultiple(10282, 10283);

            Core.KillMonster("lichwar", "r6", "Left", "*", "Grimskull War Medal", 5);
            Core.EnsureComplete(10282);
        }

        // Undead Giants
        if (!Core.isCompletedBefore(10284, log: false))
        {
            Core.EnsureAccept(10284);
            Core.HuntMonster("lichwar", "Noxus Giant", "Noxus Giant Slain", 5);
            Core.EnsureComplete(10284);
        }

        // It Takes Two to Tango
        if (!Core.isCompletedBefore(10281, log: false))
        {
            Core.EnsureAccept(10281);
            Core.EquipClass(ClassType.Solo);
            Core.HuntMonster("lichwar", "Rax-goreless", "Rax-goreless Defeated");
            Core.HuntMonster("lichwar", "Armadeddon", "Armadeddon Defeated");
            Core.EnsureComplete(10281);
        }
        Adv.GearStore(true, EnhAfter: true);
    }

    private int GetMonsterHP(string monMapID)
    {
        try
        {
            var jsonData = Bot.Flash.Call("availableMonsters");
            if (string.IsNullOrEmpty(jsonData))
                return 0;

            foreach (var mon in JArray.Parse(jsonData))
            {
                if (mon?["MonMapID"]?.ToString() == monMapID)
                    return mon["intHP"]?.ToObject<int>() ?? 0;
            }
        }
        catch
        {
            Core.Logger($"Failed to get HP for monster with MapID {monMapID}. Returning 0.");
            return 0;
        }

        return 0;
    }
}
