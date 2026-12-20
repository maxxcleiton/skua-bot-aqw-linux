//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/Story/ElegyofMadness(Darkon)/CoreAstravia.cs
//cs_include Scripts/Darkon/CoreDarkon.cs
//cs_include Scripts/Darkon/Various/PrinceDarkonsPoleaxePreReqs.cs
using Skua.Core.Interfaces;

public class BengtArcanaPreReqs
{
    public IScriptInterface Bot => IScriptInterface.Instance;
    public CoreBots C => CoreBots.Instance;
    public PrinceDarkonsPoleaxePreReqs PreReqs = new();

    public void ScriptMain(IScriptInterface bot)
    {
        C.SetOptions();
        PreReqs.FarmPreReqs(false);
        C.Logger("BENGT_ARCANA_PREREQS_DONE");
        C.SetOptions(false);
        Bot.StopSync();
    }
}
