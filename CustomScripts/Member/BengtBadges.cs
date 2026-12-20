//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/Story/Doomwood/CoreDoomwood.cs
using Skua.Core.Interfaces;

public class BengtBadges
{
    public IScriptInterface Bot => IScriptInterface.Instance;
    public CoreBots C => CoreBots.Instance;
    public CoreDoomwood Doomwood = new();

    public void ScriptMain(IScriptInterface bot)
    {
        C.SetOptions();
        Doomwood.CompleteDoomwood();
        C.Logger("BENGT_BADGES_DONE");
        C.SetOptions(false);
        Bot.StopSync();
    }
}
