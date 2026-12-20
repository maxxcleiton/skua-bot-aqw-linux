//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/BlacksmithingPreparation.cs
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/Good/GearOfAwe/CoreAwe.cs
//cs_include Scripts/Story/LordsofChaos/Core13LoC.cs
using System;
using System.Collections.Generic;
using Skua.Core.Interfaces;

// Scoped Forge route adapted from UnlockForgeEnhancements, without its unrelated farms/options.
public class AltForgePreparation
{
    public static readonly Dictionary<string, int> QuestIds = new() {
        {"Forge Helm",8828}, {"Vim",8824}, {"Examen",8825}, {"Anima",8826},
        {"Pneuma",8827}, {"Forge Cape",8758}, {"Absolution",8743}, {"Vainglory",8744}
    };
    private CoreBots Core => CoreBots.Instance;
    private IScriptInterface Bot => IScriptInterface.Instance;
    private CoreFarms Farm = new();
    private CoreAdvanced Adv = new();
    public void Unlock(string name)
    {
        if (!QuestIds.TryGetValue(name, out int quest)) throw new ArgumentException(name);
        if (Core.isCompletedBefore(quest, log: false)) return;
        Core.Logger("FORGE_STAGE: " + name);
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
}
