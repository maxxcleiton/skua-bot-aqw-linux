//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/CoreDailies.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/Story/Doomwood/CoreDoomwood.cs
//cs_include Scripts/Evil/SDKA/CoreSDKA.cs
//cs_include Scripts/Evil/VordredsArmor.cs
using System;
using System.IO;
using Newtonsoft.Json;
using Skua.Core.Interfaces;

public class BengtVordred
{
    public IScriptInterface Bot => IScriptInterface.Instance;
    public CoreBots Core => CoreBots.Instance;

    private static readonly string StatePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".config", "Skua", "member_state", "bengt-vordred.json"
    );

    public void ScriptMain(IScriptInterface bot)
    {
        Core.SetOptions();
        Core.PrivateRooms = true;
        Core.PrivateRoomNumber = 1315;
        SaveState("running", "");
        try
        {
            var va = new VordredArmor();
            va.GetVordredsArmor();
            bool owned = Core.CheckInventory("Empowered Vordred's Armor");
            SaveState(owned ? "finished" : "incomplete", owned ? "" : "Empowered Vordred's Armor not confirmed in inventory.");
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
                phase = "vordred_armor",
                status,
                error
            };
            File.WriteAllText(StatePath, JsonConvert.SerializeObject(payload, Formatting.Indented) + "\n");
        }
        catch { }
    }
}
