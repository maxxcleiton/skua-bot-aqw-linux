//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/CoreDailies.cs
//cs_include Scripts/Evil/SDKA/CoreSDKA.cs
//cs_include Scripts/Other/Classes/Members-CLasses/ChronoAssassin[Mem].cs
//cs_include Scripts/Other/Classes/Curio-Classes/LegendaryElementalWarrior[mem].cs
//cs_include Scripts/Story/SkyGuardSaga.cs
//cs_include Scripts/Nation/Various/DragonBlade[mem].cs
using Skua.Core.Interfaces;

public class BengtMemberBundle
{
    public IScriptInterface Bot => IScriptInterface.Instance;
    public CoreBots C => CoreBots.Instance;
    public CoreFarms Farm = new();
    public CoreAdvanced Adv = new();
    public CoreDailies Daily = new();
    public CoreSDKA SDKA = new();
    public ChronoAssassin CA = new();
    public LegendaryElementalWarrior LEW = new();
    public SkyGuardSaga SkyGuard = new();
    public DragonBladeofNulgath DBlade = new();

    public void ScriptMain(IScriptInterface bot)
    {
        C.SetOptions();

        // 1. Gold 100M com Gold Boost
        Bot.Boosts.SetGoldBoostID();
        Bot.Boosts.UseGoldBoost = true;
        Bot.Boosts.Start();
        Farm.Gold(100000000);

        // 2. BeastMaster REP Rank 10 (Member)
        Farm.BeastMasterREP(10);

        // 3. Chrono Assassin (Member farm, Non-Mem equip)
        CA.GetChronoAss(true);

        // 4. Legendary Elemental Warrior (Member farm, Non-Mem equip)
        LEW.GetLEW(true);

        // 5. SkyGuard Saga (Member storyline + badge)
        SkyGuard.DoAll();

        // 6. Sepulchure's DoomKnight Armor (SDKA - Member farm, Non-Mem item)
        SDKA.DoAll();

        // 7. DragonBlade of Nulgath (Member farm)
        DBlade.GetDragonBlade(false);

        C.Logger("BENGT_MEMBER_BUNDLE_DONE");
        C.SetOptions(false);
        Bot.StopSync();
    }
}
