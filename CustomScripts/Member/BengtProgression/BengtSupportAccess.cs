/*
name: Bengt Support Access Check
description: Check existing access to MoreSkulls without any purchases.
*/
using System;
using System.IO;
using Newtonsoft.Json;
using Skua.Core.Interfaces;
public class BengtSupportAccess
{
    public bool DontPreconfigure = true;
    public void ScriptMain(IScriptInterface bot)
    {
        string name = bot.Player.Username;
        bot.Map.JoinPacket("moreskulls-1", "r2", "Left");
        bot.Wait.ForTrue(() => string.Equals(bot.Map.Name,"moreskulls",StringComparison.OrdinalIgnoreCase), 25);
        bot.Sleep(2000);
        bot.Map.Jump("r2", "Left");
        bool entered = bot.Wait.ForTrue(() => bot.Player.Cell=="r2", 15);
        string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Skua","member_state","support_access");
        Directory.CreateDirectory(folder);
        string slug=new string(name.ToLowerInvariant().Select(c=>char.IsLetterOrDigit(c)?c:'_').ToArray());
        File.WriteAllText(Path.Combine(folder,slug+".json"),JsonConvert.SerializeObject(new {
            account=name, observed_at=DateTimeOffset.UtcNow.ToString("O"), entered, member=bot.Player.IsMember,
            map=bot.Map.Name, cell=bot.Player.Cell
        },Formatting.Indented));
    }
}
