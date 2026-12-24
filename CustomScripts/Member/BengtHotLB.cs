//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/Legion/CoreLegion.cs
//cs_include Scripts/Story/Legion/SevenCircles(War).cs
//cs_include Scripts/Legion/HeadOfTheLegionBeast.cs
using System;
using System.IO;
using Newtonsoft.Json;
using Skua.Core.Interfaces;

public class BengtHotLB
{
    public IScriptInterface Bot => IScriptInterface.Instance;
    public CoreBots Core => CoreBots.Instance;

    private static readonly string StatePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".config", "Skua", "member_state", "bengt-hotlb.json"
    );

    public void ScriptMain(IScriptInterface bot)
    {
        Core.SetOptions();
        Core.PrivateRooms = true;
        Core.PrivateRoomNumber = 1315;
        SaveState("running", "");
        try
        {
            var hotlb = new HeadoftheLegionBeast();
            hotlb.LegionBeastHead();
            Bot.Sleep(2000);
            bool owned = Core.CheckInventory("Head of the Legion Beast");
            SaveState(owned ? "finished" : "incomplete", owned ? "" : "Head of the Legion Beast not confirmed in inventory.");
        }
        catch (Exception ex)
        {
            SaveState("failed", ex.Message);
            throw;
        }
        finally
        {
            Core.SetOptions(false);
        }
    }

    private void SaveState(string status, string error)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatePath)!);
            var payload = new
            {
                account = "bengt of worlds",
                observed_at = DateTimeOffset.UtcNow.ToString("o"),
                phase = "head_of_the_legion_beast",
                status,
                error
            };
            File.WriteAllText(StatePath, JsonConvert.SerializeObject(payload, Formatting.Indented) + "\n");
        }
        catch { }
    }
}
