//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/BlacksmithingPreparation.cs
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/Good/GearOfAwe/CoreAwe.cs
//cs_include Scripts/Story/LordsofChaos/Core13LoC.cs
//cs_include Scripts/Story/SepulchureSaga/CoreSepulchure.cs
//cs_include Scripts/Story/Yokai.cs
//cs_include Scripts/Legion/YamiNoRonin/CoreYnR.cs
//cs_include Scripts/Other/Armor/FireChampionsArmor.cs
//cs_include Scripts/Chaos/EternalDrakathSet.cs
//cs_include Scripts/Evil/SepulchuresOriginalHelm.cs
//cs_include Scripts/Other/Classes/DragonOfTime.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/ArchPaladin.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/vendor/LordOfOrder.cs
using System;
using System.Collections.Generic;
using Skua.Core.Interfaces;

// Scoped Forge route adapted from UnlockForgeEnhancements, without its unrelated farms/options.
public class AltForgePreparation
{
    public static readonly Dictionary<string, int> QuestIds = new() {
        {"Forge Weapon",8738}, {"Lacerate",8739}, {"Smite",8740}, {"Praxis",9171},
        {"Forge Helm",8828}, {"Vim",8824}, {"Examen",8825}, {"Anima",8826},
        {"Pneuma",8827}, {"Forge Cape",8758}, {"Absolution",8743}, {"Vainglory",8744}, {"Valiance",8741}
    };
    private CoreBots Core => CoreBots.Instance;
    private IScriptInterface Bot => IScriptInterface.Instance;
    private CoreFarms Farm = new();
    private CoreAdvanced Adv = new();
    private CoreStory Story = new();
    public void Unlock(string name)
    {
        if (!QuestIds.TryGetValue(name, out int quest)) throw new ArgumentException(name);
        if (Core.isCompletedBefore(quest, log: false)) return;
        Core.Logger("FORGE_STAGE: " + name);
        if (name == "Valiance")
        {
            UnlockValiance();
            return;
        }
        if (name == "Forge Weapon" || name == "Lacerate" || name == "Smite" || name == "Praxis")
        {
            UnlockBasicWeapon(name, quest);
            if (!Bot.ShouldExit && !Core.isCompletedBefore(quest, log: false))
                throw new InvalidOperationException("Forge quest returned without completion: " + name);
            return;
        }
        Farm.Experience((name == "Absolution" || name == "Vainglory") ? 90 : name == "Forge Helm" || name == "Forge Cape" ? 30 : 70);
        new BlacksmithingPreparation().ReachRank((name == "Absolution" || name == "Vainglory") ? 9 : name == "Forge Helm" || name == "Forge Cape" ? 4 : 7);
        if (name == "Forge Helm")
        {
            Core.EquipClass(ClassType.Solo);
            Core.EnsureAccept(quest);
            Core.KillEscherion("1st Lord Of Chaos Staff");
            Core.KillVath("Chaos Dragonlord Axe");
            Core.KillKitsune("Hanzamune Dragon Koi Blade");
            Core.HuntMonster("wolfwing", "Wolfwing", "Wrath of the Werepyre", isTemp: false);
            Core.EnsureComplete(quest);
        }
        else if (name == "Forge Cape")
        {
            new Core13LoC().Kitsune();
            Core.EquipClass(ClassType.Solo);
            Core.EnsureAccept(quest);
            Core.HuntMonster("lostruinswar", "Diabolical Warlord", "Prismatic Celestial Wings", isTemp: false);
            Core.HuntMonster("lostruins", "Infernal Warlord", "Broken Wings", isTemp: false);
            Core.HuntMonster("infernalspire", "Azkorath", "Shadow's Wings", isTemp: false);
            Core.HuntMonster("infernalspire", "Malxas", "Wings Of Destruction", isTemp: false);
            Core.EnsureComplete(quest);
        }
        else if (name == "Absolution")
        {
            Farm.GoodREP(10);
            int sigils = 150 - (Core.CheckInventory(39091) ? 100 : 0) - (Core.CheckInventory(39094) ? 50 : 0);
            Core.EquipClass(ClassType.Farm);
            Bot.Quests.UpdateQuest(5807);
            if (sigils > 0) Core.KillMonster("charredpath", "r5", "Left", "Plague Spreader", "Slimed Sigil", sigils, isTemp: false);
            Adv.BuyItem("therift", 1399, "Ascended Paladin");
            Adv.BuyItem("therift", 1399, "Ascended Paladin Sword");
            Core.ChainComplete(quest);
        }
        else if (name == "Vainglory")
        {
            Unlock("Absolution");
            Core.EnsureAccept(quest);
            var awe = new CoreAwe();
            // CoreAwe selects the member/free quest and reuses existing relics/fragments.
            awe.GetAweRelic("Pauldron", 4160, 15, 15, "gravestrike", "Ultra Akriloth");
            awe.GetAweRelic("Breastplate", 4163, 10, 10, "aqlesson", "Carnax");
            awe.GetAweRelic("Vambrace", 4166, 15, 15, "bloodtitan", "Ultra Blood Titan");
            awe.GetAweRelic("Gauntlet", 4169, 25, 5, "alteonbattle", "ULTRA Alteon");
            awe.GetAweRelic("Greaves", 4172, 10, 15, "bosschallenge", "Mutated Void Dragon");
            Core.EnsureComplete(quest);
        }
        else
        {
            string cls = name == "Vim" ? "Rogue" : name == "Examen" ? "Healer" : name == "Anima" ? "Warrior" : "Mage";
            int shop = name == "Vim" ? 172 : name == "Examen" ? 176 : name == "Anima" ? 170 : 174;
            Adv.GearStore(EnhAfter: true);
            try
            {
                Core.EnsureAccept(quest);
                Core.BuyItem("classhalla", shop, cls);
                Adv.RankUpClass(cls);
            }
            finally { Adv.GearStore(true, EnhAfter: true); }
            if (Bot.ShouldExit) return;
            Core.EquipClass(ClassType.Farm);
            Core.KillMonster("towerofdoom10", "r8", "Left", "*", "Ethereal Essence", name == "Vim" || name == "Examen" ? 250 : 650, isTemp: false);
            Core.EnsureComplete(quest);
            // Keep basic classes; never sell rare variants or existing equipment.
        }
        if (!Bot.ShouldExit && !Core.isCompletedBefore(quest, log: false))
            throw new InvalidOperationException("Forge quest returned without completion: " + name);
    }
    private void UnlockBasicWeapon(string name, int quest)
    {
        if (name == "Forge Weapon")
        {
            Farm.Experience(30);
            new Core13LoC().Escherion();
            new BlacksmithingPreparation().ReachRank(4);
            Core.EquipClass(ClassType.Solo);
            Core.EnsureAccept(quest);
            Core.KillEscherion("1st Lord Of Chaos Helm");
            Core.KillVath("Chaos Dragonlord Helm");
            Core.KillKitsune("Chaos Shogun Helmet");
            Core.HuntMonster("wolfwing", "Wolfwing", "Wolfwing Mask", isTemp: false);
            Core.EnsureComplete(quest);
        }
        else if (name == "Lacerate")
        {
            if (!Bot.Quests.IsUnlocked(quest))
            {
                Core.EquipClass(ClassType.Solo);
                if (!Bot.Quests.IsUnlocked(92))
                {
                    if (!Bot.Quests.IsUnlocked(91))
                    {
                        Core.EnsureAccept(90);
                        Core.HuntMonster("pirates", "Shark Bait", "Pirate Medallion", 12);
                        Core.EnsureComplete(90);
                    }
                    Core.EnsureAccept(91);
                    Core.KillMonster("greenguardwest", "West1", "Left", "Kittarian", "Kittarian's Wallet", 2);
                    Core.KillMonster("greenguardwest", "West9", "Left", "River Fishman", "River Fishman's Wallet", 2);
                    Core.KillMonster("greenguardwest", "West10", "Left", "Slime", "Slime-Soaked Wallet", 2);
                    Core.KillMonster("greenguardwest", "West3", "Left", "Frogzard", "Frogzard's Lint Hoard", 2);
                    Core.KillMonster("greenguardwest", "West12", "Up", "Big Bad Boar", "Big Bad Boar's Wallet");
                    Core.EnsureComplete(91);
                }
                if (!Story.QuestProgression(92))
                {
                    Core.EnsureAccept(92);
                    Core.HuntMonster("greenguardwest", "Breken the Vile", "Breken the Vile's Sword", 1);
                    Core.HuntMonster("greenguardwest", "Ogug Stoneaxe", "Ogug Stoneaxe's Helmet", 1);
                    Core.EnsureComplete(92);
                }
            }
            Farm.Experience(40);
            new BlacksmithingPreparation().ReachRank(5);
            Core.EnsureAccept(quest);
            Core.EquipClass(ClassType.Solo);
            Core.HuntMonster("graveyard", "Big Jack Sprat", "Undead Plague Spear", isTemp: false);
            Core.HuntMonster("river", "Kuro", "Kuro's Wrath", isTemp: false);
            if (!Core.CheckInventory("Massive Horc Cleaver"))
            {
                Core.AddDrop("Massive Horc Cleaver");
                Core.EnsureAccept(279);
                Core.HuntMonster("warhorc", "Horc Master", "Boss Prize");
                Core.EnsureComplete(279);
            }
            if (!Core.CheckInventory("Sword in the Stone"))
            {
                Core.AddDrop("Sword in the Stone");
                Core.EnsureAccept(316);
                Core.GetMapItem(54, 7, "greenguardeast");
                Core.HuntMonster("greenguardeast", "Spider", "Tiny Sword");
                Core.EnsureComplete(316);
            }
            if (!Core.CheckInventory("Forest Axe"))
            {
                Core.AddDrop("Forest Axe");
                Core.EnsureAccept(301);
                Core.GetMapItem(55, 4, "farm");
                Core.HuntMonster("farm", "Mosquito", "Mosquito Juice");
                Core.EnsureComplete(301);
            }
            Farm.BlackKnightOrb();
            Core.EnsureComplete(quest);
        }
        else if (name == "Smite")
        {
            Farm.Experience(60);
            new BlacksmithingPreparation().ReachRank(6);
            new CoreSepulchure().ShadowfallRise();
            Core.EnsureAccept(quest);
            Core.EquipClass(ClassType.Solo);
            Core.HuntMonster("shadowattack", "Death", "Death's Power", 3, isTemp: false);
            Core.KillEscherion("Chaotic Power", 7);
            Core.HuntMonster("shadowrealmpast", "Pure Shadowscythe", "Empowered Essence", 50, isTemp: false);
            Core.HuntMonster("undergroundlabb", "Ultra Battle Gem", "Gem Power", 25, false);
            Adv.BuyItem("alchemyacademy", 2116, "Power Tonic", 10);
            Core.EnsureComplete(quest);
        }
        else if (name == "Praxis")
        {
            Core.EnsureAccept(quest);
            new BlacksmithingPreparation().ReachRank(6);
            Adv.BuyItem("thespan", 439, "Thief of Hours Armor");
            Adv.BuyItem("yulgar", 69, "Hashashin Armor");
            Adv.BuyItem("dragonkoiz", 95, "Imperial Chunin Clone");
            Core.EquipClass(ClassType.Solo);
            Core.HuntMonster("ectocave", "Ektorax", "Dragon Rogue", isTemp: false);
            new CoreYnR().Yami(3);
            Core.EquipClass(ClassType.Farm);
            new YokaiQuests().Quests();
            Core.AddDrop("Dragon Shinobi Token");
            Core.RegisterQuests(7924);
            while (!Bot.ShouldExit && !Core.CheckInventory("Dragon Shinobi Token", 100))
                Core.HuntMonster("shadowfortress", "1st Head of Orochi", "Perfect Orochi Scales", 10, isTemp: false);
            Core.CancelRegisteredQuests();
            Adv.BuyItem("shadowfortress", 1968, 59465, shopItemID: 6869);
            Core.EnsureComplete(quest);
        }
    }
    private void UnlockValiance()
    {
        // Scoped adaptation of the installed HerosValiance method. Reuse the
        // native Blacksmithing route and existing class/story dependencies.
        Farm.Experience(100);
        new BlacksmithingPreparation().ReachRank(10);
        new FireChampionsArmor().GetFireChampsArmor();
        new DragonOfTime().GetDoT(doExtra: false);
        new EternalDrakath().getSet(true, "Drakath the Eternal");
        if (Bot.ShouldExit) return;
        if (!Core.CheckInventory("Drakath the Eternal"))
        {
            if (!Core.CheckInventory("Drakath Armor") && !Core.CheckInventory(60796)
                && !Core.CheckInventory("Dage's Scroll Fragment", 13))
                throw new ForgeDailyPendingException("Valiance awaits Dage's Scroll Fragments for Drakath Armor (13 required).");
            throw new InvalidOperationException("Valiance prerequisite Drakath the Eternal was not obtained.");
        }
        new LordOfOrder().GetLoO();
        if (Bot.ShouldExit) return;
        if (!Core.isCompletedBefore(7165, log: false))
            throw new ForgeDailyPendingException("Valiance awaits the final Lord of Order daily.");
        if (!Core.CheckInventory(23689))
        {
            Core.EquipClass(ClassType.Solo);
            Core.AddDrop("Eternity Blade");
            Core.EnsureAccept(3485);
            Core.HuntMonster("towerofdoom10", "Slugbutter", "Eternity Blade");
            Core.EnsureComplete(3485);
            Bot.Wait.ForPickup(23689);
        }
        Core.EnsureAccept(8741);
        new SepulchuresOriginalHelm().GravelynsDoomFireToken();
        new ArchPaladin().GetAP(false, true);
        Adv.BuyItem("darkthronehub", 1303, "ArchPaladin Armor");
        Core.EnsureComplete(8741);
        if (!Bot.ShouldExit && !Core.isCompletedBefore(8741, log: false))
            throw new InvalidOperationException("Valiance returned without quest completion.");
    }

}


public class ForgeDailyPendingException : Exception
{
    public ForgeDailyPendingException() { }
    public ForgeDailyPendingException(string message) : base(message) { }
}
