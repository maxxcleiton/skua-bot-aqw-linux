/*
name: Infernal Arena
description: This script will complete the quests in /infernalarena.
tags: na'al, naal, infernal, arena, story, dungeon
*/
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/Story/QueenofMonsters/Extra/CelestialArena.cs
using Skua.Core.Interfaces;
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

public class InfernalArena
{
    private IScriptInterface Bot => IScriptInterface.Instance;
    private CoreBots Core => CoreBots.Instance;
    private static CoreStory Story
    {
        get => _Story ??= new CoreStory();
        set => _Story = value;
    }
    private static CoreStory _Story;
    private static CelestialArenaQuests CAQuests
    {
        get => _CAQuests ??= new CelestialArenaQuests();
        set => _CAQuests = value;
    }
    private static CelestialArenaQuests _CAQuests;
    private static CoreAdvanced Adv
    {
        get => _Adv ??= new CoreAdvanced();
        set => _Adv = value;
    }
    private static CoreAdvanced _Adv;
    public void ScriptMain(IScriptInterface Bot)
    {
        Core.SetOptions();

        DoStory();

        Core.SetOptions(false);
    }

    public void DoStory(bool ReturnEarly = false)
    {
        Core.OneTimeMessage(
            "BENGT SOLO ARENA",
            "Solo-only arena. Per-boss owned classes and enhancements are configured below. "
                + "Final prerequisite fights stop after ten minutes if they cannot finish.",
            messageBox: false
        );

        if (Core.isCompletedBefore(ReturnEarly ? 9376 : 9377))
            return;

        CAQuests.DoAll();

        Story.PreLoad(this);

        if (Core.CheckInventory("ArchPaladin"))
            Core.Equip("ArchPaladin");
        else
            Core.EquipClass(ClassType.Solo);

        // Maligned Magus 9356
        Story.KillQuest(9356, "infernalarena", "Infernal Mage");

        // Reverent Revenger 9357
        Story.KillQuest(9357, "infernalarena", "Infernal Revenger");

        // Infernal Harbinger 9358
        Story.KillQuest(9358, "infernalarena", "Infernal Harbinger");

        // First of the Fallen 9359
        Story.KillQuest(9359, "infernalarena", "First Fallen");

        // Infernal Warlord 9360
        Story.KillQuest(9360, "infernalarena", "Fallen Warlord");

        // Abhorrent Aperitif 9361
        Story.KillQuest(9361, "infernalarena", "Malicious Maw");

        // Touch of Death 9362
        Story.KillQuest(9362, "infernalarena", "Wicked Rotfinger");

        // Dire Dreams 9363
        Story.KillQuest(9363, "infernalarena", "Dark Devourax");

        // Festering Forest 9364
        Story.KillQuest(9364, "infernalarena", "Corrupt Terror");

        // Abominable Butchery 9365
        Story.KillQuest(9365, "infernalarena", "Infernal Abominator");

        // Infernal Screech 9366
        Story.KillQuest(9366, "infernalarena", "Twisted Harpy");

        // Frosty Burns 9367
        Story.KillQuest(9367, "infernalarena", "Infernal Izotz");

        // Kramping Your Style 9368
        Story.KillQuest(9368, "infernalarena", "Infernal Krampus");

        // Defiled Destiny 9369
        Story.KillQuest(9369, "infernalarena", "Destructive Defiler");

        // Searing Snake Oil 9370
        Story.KillQuest(9370, "infernalarena", "Infernal Naga");

        // Ambivalent Affection 9371
        Story.KillQuest(9371, "infernalarena", "Accursed Agape");

        // From the Crux of Shadows 9372
        Story.KillQuest(9372, "infernalarena", "Accursed Apephyrx");

        #region Fuck these guys


        // Reviled Returner 9373
        Core.Logger("Boss: [Deadly Duo]");
        Story.KillQuest(9373, "infernalarena", "Deadly Duo");

        // Reign of the Deer 9374
        Core.Logger("Boss: [Cervus Malus]");
        Fight(9374, "Cervus Malus", "Verus DoomKnight", "r21");

        // Ars Infernum 9375
        Core.Logger("Boss: [Key of Sholemoh]");
        Fight(9375, "Key of Sholemoh", "Void Highlord", "r22");

        // Unrepentant Culler 9376
        Core.Logger("Boss: [Azalith's Scythe]");
        Bot.Options.AttackWithoutTarget = true;
        Fight(9376, "Azalith's Scythe", "Lord of Order", "r23", WeaponSpecial.Health_Vamp);
        Bot.Options.AttackWithoutTarget = false;

        if (!ReturnEarly)
        {
            // Lord of the Scarred Barrens  9377
            Core.Logger("Boss: [Na'al]");
            Core.Logger(
                "this may take an hr or 2... or u may first try\n"
                    + "it so good luck(a kill has been gotten with vhl\n"
                    + "so its confirmd able to be done...)"
            );
            Core.EnsureAccept(9377);
            Story.KillQuest(9377, "infernalarena", "Na'al");
            Core.EnsureComplete(9377);
        }
        #endregion Fuck these guysa
    }
    public void FarmNaal(string item, int quantity) => Fight(9377, "Na'al", "Void Highlord", "r24", WeaponSpecial.Health_Vamp, item, quantity);

    public void PrepareCombat(string className, WeaponSpecial? weapon = null, bool trueDamage = false)
    {
        Bot.Skills.Stop();
        Core.Equip(className);
        Bot.Wait.ForItemEquip(className);
        Adv.SmartEnhance(className, true, trueDamage ? WeaponSpecial.Health_Vamp : weapon);
        if (trueDamage)
        {
            var helm = Bot.Inventory.Items.FirstOrDefault(i => i.Equipped && i.Category.ToString() == "Helm");
            var cape = Bot.Inventory.Items.FirstOrDefault(i => i.Equipped && i.Category.ToString() == "Cape");
            if (helm != null) Adv.EnhanceItem(helm.Name, EnhancementType.Healer, logging: true);
            if (cape != null && Core.isCompletedBefore(8743, log: false))
                Adv.EnhanceItem(cape.Name, EnhancementType.Lucky, cSpecial: CapeSpecial.Absolution, logging: true);
        }
        if (!trueDamage && className == "Void Highlord" && weapon == WeaponSpecial.Health_Vamp)
        {
            var cape = Bot.Inventory.Items.FirstOrDefault(i => i.Equipped && i.Category.ToString() == "Cape");
            if (cape != null && Core.isCompletedBefore(8822, log: false))
                Adv.EnhanceItem(cape.Name, EnhancementType.Lucky, cSpecial: CapeSpecial.Penitence, logging: true);
        }
        if (!Bot.Player.InCombat) Bot.Player.Rest(true);
        Bot.Skills.LoadAdvanced(className, false, className == "Void Highlord" || className == "Verus DoomKnight"
            ? Skua.Core.Models.Skills.ClassUseMode.Def : Skua.Core.Models.Skills.ClassUseMode.Base);
        // Never remove Shackle's defence via Unshackle during Na'al's lethal DoTs.
        if (!trueDamage && className == "Void Highlord" && weapon == WeaponSpecial.Health_Vamp)
            Bot.Skills.LoadAdvanced("1 | 2 | 4");
        Bot.Skills.Start();
    }

    private void Fight(int quest, string monster, string className, string cell, WeaponSpecial? weapon = null, string? item = null, int quantity = 1)
    {
        bool storyDone = Core.isCompletedBefore(quest);
        if (item == null && storyDone) return;
        if (item != null && Core.CheckInventory(item, quantity)) return;
        if (!Core.CheckInventory(className)) throw new InvalidOperationException("Missing class: " + className);
        PrepareCombat(className, weapon, quest == 9375);
        if (!storyDone) Core.EnsureAccept(quest);
        if (item != null) Core.AddDrop(item);
        if (quest == 9377)
        {
            const string elixir = "Potent Revitalize Elixir";
            Core.BankingBlackList.Add(elixir);
            if (!Core.CheckInventory(elixir, 10)) Adv.BuyItem("alchemyacademy", 2036, elixir, 10, shopItemID: 8642);
            if (Core.CheckInventory(elixir, 1))
            {
                Bot.Inventory.EquipItem(elixir);
                if (Bot.Inventory.IsEquipped(elixir)) Core.UsePotion();
                Core.Logger("BENGT_NAAL: Revitalize equipped/used; remaining=" + Bot.Inventory.GetQuantity(elixir));
            }
        }
        Core.Join("infernalarena", cell, "Left");
        DateTime started = DateTime.UtcNow, nextReport = DateTime.MinValue;
        int deaths = 0; bool alive = true;
        void Report(string status)
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "member_state");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "infernal-arena.json");
            File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(new {
                observed_at = DateTimeOffset.UtcNow.ToString("O"), quest, monster, status, class_name = Bot.Player.CurrentClass?.Name,
                hp = Bot.Player.Health, max_hp = Bot.Player.MaxHealth, boss_hp = Bot.Player.Target?.HP ?? 0, deaths,
                elapsed_s = (DateTime.UtcNow-started).TotalSeconds, map = Bot.Map.FullName, cell = Bot.Player.Cell,
                item, item_quantity = item == null ? 0 : Bot.Inventory.GetQuantity(item), target_quantity = quantity, skills_running = Bot.Skills.TimerRunning,
                contrarium = Bot.Self.HasActiveAura("Contrarium"),
                auras = quest == 9377 ? Bot.Self.Auras.Select(a => a.Name).ToArray() : Array.Empty<string>()
            }, Formatting.Indented));
            File.Move(path + ".tmp", path, true);
        }
        Core.Logger("BENGT_ARENA: " + monster + " / " + className);
        while (!Bot.ShouldExit)
        {
            if ((DateTime.UtcNow-started).TotalMinutes > 10)
            { Report("stalled"); throw new InvalidOperationException("Arena fight exceeded ten minutes: " + monster); }
            if (!Bot.Player.Alive)
            {
                if (alive) { deaths++; Report("running"); }
                alive = false; Bot.Sleep(300); continue;
            }
            alive = true;
            if (Bot.Map.Name != "infernalarena") Core.Join("infernalarena", cell, "Left");
            if (Bot.Player.Cell != cell) Bot.Map.Jump(cell, "Left");
            if (!Bot.Skills.TimerRunning) Bot.Skills.Start();
            if (!Bot.Player.HasTarget) Bot.Combat.Attack(monster);
            if (!storyDone && Bot.Quests.CanCompleteFullCheck(quest) && Core.EnsureComplete(quest)) storyDone = true;
            if ((item == null && storyDone) || (item != null && Bot.Inventory.GetQuantity(item) >= quantity))
            { Report("finished"); Core.Logger($"BENGT_ARENA_DONE: {monster}; seconds={(DateTime.UtcNow-started).TotalSeconds:F1}; deaths={deaths}"); return; }
            if (DateTime.UtcNow >= nextReport) { Report("running"); nextReport = DateTime.UtcNow.AddSeconds(5); }
            Bot.Sleep(300);
        }
        Report("interrupted");
    }

}
