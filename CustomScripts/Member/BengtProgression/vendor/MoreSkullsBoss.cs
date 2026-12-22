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
using System.Threading;
using System.Threading.Tasks;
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
    private int deaths, turnins, movementVersion, actorId;
    private long decayUntilTicks;
    private bool protectParty;

    public void Setup(int? quant = null)
    {
        LichWar();
        if (!Bot.Player.IsMember && !Core.isSeasonalMapActive("moreskulls")) return;
        int target = quant ?? GetMaxPristineSkull();
        if (Core.CheckInventory("Pristine Skull", target)) return;
        bool assisted = Environment.GetEnvironmentVariable("SKUA_BENGT_SUPPORT_ROOM") == "1317";
        protectParty = assisted;
        Core.EquipClass(ClassType.Solo);
        Adv.SmartEnhance(Core.SoloClass);
        actorId = Bot.Player.ID;
        bool previousPrivate = Core.PrivateRooms;
        Core.PrivateRooms = assisted;
        if (assisted) Core.PrivateRoomNumber = 1317;
        Core.Join("whitemap");
        Core.Join("moreskulls", "r2", "Left", publicRoom: !assisted);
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
                bool decay = DateTime.UtcNow.Ticks < Interlocked.Read(ref decayUntilTicks);
                if (decay && !pausedForDecay) { Bot.Skills.Stop(); pausedForDecay = true; }
                if (!decay && pausedForDecay) { Bot.Skills.Start(); pausedForDecay = false; }
                if (accepted != quest) { Core.EnsureAccept(quest); accepted = quest; }
                if (!Bot.Player.HasTarget) Bot.Combat.Attack("*");
                if (decay && Bot.Skills.TimerRunning) Bot.Skills.Stop();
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
            Core.PrivateRooms = previousPrivate;
            Bot.Options.AttackWithoutTarget = oldAttackWithoutTarget;
            if (pausedForDecay && !Bot.ShouldExit) Bot.Skills.Start();
        }
    }

    public void RunSupport(IScriptInterface bot, string className)
    {
        protectParty = true;
        Core.SetOptions(disableClassSwap: true);
        Bot.Bank.Load();
        if (!Core.CheckInventory(className)) throw new InvalidOperationException("Missing support class: " + className);
        Core.Equip(className);
        Bot.Wait.ForItemEquip(className);
        Adv.SmartEnhance(className);
        Bot.Skills.LoadAdvanced(className, false);
        actorId = Bot.Player.ID;
        Core.PrivateRooms = true;
        Core.PrivateRoomNumber = 1317;
        Core.Join("moreskulls", "r2", "Left");
        if (Bot.Player.Cell != "r2") Bot.Map.Jump("r2", "Left");
        bool paused = false;
        DateTime nextReport = DateTime.MinValue;
        Bot.Events.ExtensionPacketReceived += OnBossEvent;
        Core.Logger("BENGT_SUPPORT_READY: " + className);
        try
        {
            while (!Bot.ShouldExit)
            {
                if (!Bot.Player.Alive) { Bot.Sleep(200); continue; }
                if (Bot.Map.Name != "moreskulls") Core.Join("moreskulls", "r2", "Left");
                if (Bot.Player.Cell != "r2") Bot.Map.Jump("r2", "Left");
                var point = MoreSkullsRules.SafePoint(currentZone);
                if (point.HasValue && MoreSkullsRules.InDanger(currentZone, Bot.Player.Position.X, Bot.Player.Position.Y))
                    Bot.Player.WalkTo(point.Value.X, point.Value.Y);
                bool decay = DateTime.UtcNow.Ticks < Interlocked.Read(ref decayUntilTicks);
                if (decay) { if (Bot.Skills.TimerRunning) Bot.Skills.Stop(); paused = true; }
                else if (paused || !Bot.Skills.TimerRunning) { Bot.Skills.Start(); paused = false; }
                if (!Bot.Player.HasTarget) Bot.Combat.Attack("*");
                if (DateTime.UtcNow >= nextReport)
                {
                    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "member_state", "support");
                    Directory.CreateDirectory(folder);
                    string slug = new string(Bot.Player.Username.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
                    File.WriteAllText(Path.Combine(folder, slug + ".json"), JsonConvert.SerializeObject(new {
                        observed_at = DateTimeOffset.UtcNow.ToString("O"), account = Bot.Player.Username,
                        map = Bot.Map.Name, full_map = Bot.Map.FullName, room_id = Bot.Map.RoomID, cell = Bot.Player.Cell, class_name = Bot.Player.CurrentClass?.Name,
                        hp = Bot.Player.Health, boss_hp = Bot.Player.Target?.HP ?? 0
                    }));
                    nextReport = DateTime.UtcNow.AddSeconds(5);
                }
                Bot.Sleep(150);
            }
        }
        finally
        {
            Bot.Events.ExtensionPacketReceived -= OnBossEvent;
            Bot.Skills.Stop();
            Core.SetOptions(false);
        }
    }

    private void OnBossEvent(dynamic packet)
    {
        if ((string?)packet["params"]?.type != "json") return;
        dynamic? data = packet["params"]?.dataObj;
        string? cmd = data?.cmd?.ToString();
        if (cmd == "ct" && data?.a != null)
        {
            foreach (dynamic effect in data.a)
            {
                string? affected = (string?)effect?.tInf;
                if (affected == null || !affected.StartsWith("p:") || (!protectParty && affected != "p:" + actorId) || effect?.auras == null) continue;
                foreach (dynamic aura in effect.auras)
                {
                    if ((string?)aura?.nam != "Noxious Decay") continue;
                    Interlocked.Exchange(ref decayUntilTicks, DateTime.UtcNow.AddSeconds(4.5).Ticks);
                    _ = Task.Run(() => { if (!Bot.ShouldExit) Bot.Skills.Stop(); });
                }
            }
        }
        if (cmd != "event") return;
        string? zone = data?.args?.zoneSet?.ToString();
        if (zone == null) return;
        currentZone = zone.Trim();
        int version = Interlocked.Increment(ref movementVersion);
        var point = MoreSkullsRules.SafePoint(currentZone);
        if (!point.HasValue) return;
        // Do not wait behind inventory/quest polling: the charge lasts only 4s.
        _ = Task.Run(() => {
            if (version != Volatile.Read(ref movementVersion) || Bot.ShouldExit) return;
            Bot.Player.WalkTo(point.Value.X, point.Value.Y);
        });
    }

    private void WriteProgress(string status, int quest, int target, DateTime lastProgress)
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "member_state");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "moreskulls.json");
        File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(new {
            observed_at = DateTimeOffset.UtcNow.ToString("O"), status, quest, target,
            pristine = Bot.Inventory.GetQuantity("Pristine Skull"), skulls = Bot.TempInv.GetQuantity("Colossal Vordred's Skull"),
            deaths, turnins, class_name = Bot.Player.CurrentClass?.Name, undead_minion = Bot.Self.HasActiveAura("Undead Minion"), progress_age_s = (DateTime.UtcNow-lastProgress).TotalSeconds,
            hp = Bot.Player.Health, boss_hp = Bot.Player.Target?.HP ?? 0, map = Bot.Map.FullName, room_id = Bot.Map.RoomID, zone = currentZone,
            decay = DateTime.UtcNow.Ticks < Interlocked.Read(ref decayUntilTicks)
        }, Formatting.Indented));
        File.Move(path + ".tmp", path, true);
    }

    public void LichWar()
    {
        Story.PreLoad(this);

        if (Core.isCompletedBefore(10287))
            return;

        if (Core.isCompletedBefore(10284, log: false) && Core.isCompletedBefore(10281, log: false)) return;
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
