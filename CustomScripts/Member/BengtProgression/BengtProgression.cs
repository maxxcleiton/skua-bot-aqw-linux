/*
name: Bengt member progression
description: Obtain missing BeastMaster, King's Echo and Lich with explicit dungeon equipment.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/InfernalArena.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/InfernalArenaMerge.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/Grimgaol.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/BeastMaster[Mem].cs
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/KingsEcho.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/vendor/Lich.cs
using Skua.Core.Interfaces;
using Skua.Core.Options;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public class BengtProgression
{
    public bool DontPreconfigure = true;
    public string OptionsStorage = "BengtMemberProgression";
    public List<IOption> Options = new Grimgaol().Options;
    private static readonly string[] Targets = { "BeastMaster", "King's Echo", "Lich" };
    private static bool Owns(IScriptInterface bot, string name) => bot.Inventory.Items.Concat(bot.Bank.Items)
        .Any(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        bot.Config!.Set("SkipOption", true);
        string phase = Environment.GetEnvironmentVariable("SKUA_BENGT_MEMBER_PHASE") ?? "beastmaster";
        string target = phase == "beastmaster" ? "BeastMaster" : phase == "kings_echo" ? "King's Echo" : phase == "lich" ? "Lich" : throw new InvalidOperationException("Unknown phase");
        string status = "running", error = "";
        try
        {
            core.SetOptions();
            bot.Bank.Load();
            core.FarmClass = "ArchMage";
            core.SoloClass = "Verus DoomKnight";
            core.DodgeClass = "Yami no Ronin";
            core.PrivateRooms = true;
            core.PrivateRoomNumber = 1317;
            core.BankingBlackList.AddRange(Targets);
            Save(bot, phase, status, error);
            core.Logger("BENGT MEMBER: " + phase);
            if (!Owns(bot, target))
            {
                switch (phase)
                {
                    case "beastmaster":
                        if (!bot.Player.IsMember) throw new InvalidOperationException("Active membership required to obtain BeastMaster.");
                        new CoreFarms().BeastMasterREP(10);
                        new BeastMaster().GetBM();
                        break;
                    case "kings_echo": new KingsEcho().GetKE(); break;
                    case "lich":
                        if (!Owns(bot, "King's Echo")) throw new InvalidOperationException("King's Echo must be obtained before the configured Grimgaol route.");
                        ConfigureDungeon(bot);
                        new Lich().LichClass();
                        break;
                }
            }
            if (bot.ShouldExit) status = "interrupted";
            else if (!Owns(bot, target)) throw new InvalidOperationException("Stage returned without requested class: " + target);
            else status = "finished";
        }
        catch (Exception ex) { status = "failed"; error = ex.Message; throw; }
        finally { Save(bot, phase, status, error); core.SetOptions(false); }
    }
    private static void ConfigureDungeon(IScriptInterface bot)
    {
        var items = bot.Inventory.Items.Concat(bot.Bank.Items).Where(i => !i.Upgrade)
            .GroupBy(i => i.Name).Select(g => g.First()).ToArray();
        var helms = items.Where(i => i.Category.ToString() == "Helm").OrderBy(i => i.Name).Take(3).ToArray();
        var capes = items.Where(i => i.Category.ToString() == "Cape").OrderByDescending(i => (i.Meta ?? "").Contains("rep:"))
            .ThenBy(i => i.Name).Take(2).ToArray();
        string weapon = new[] { "Dual Necrotic Swords of Doom", "Necrotic Sword of Doom" }.FirstOrDefault(n => Owns(bot, n));
        if (helms.Length < 3 || capes.Length < 2 || weapon == null)
            throw new InvalidOperationException("Grimgaol needs three separate helms, two capes and an Elysium weapon target.");
        bot.Config!.Set("SkipOption", true);
        bot.Config.Set("SkipEnhancements", false);
        bot.Config.Set("RoomTimers", true);
        bot.Config.Set("ForgeHelm", helms[0].Name);
        bot.Config.Set("WizHelm", helms[1].Name);
        bot.Config.Set("HealerHelm", helms[2].Name);
        bot.Config.Set("Elysium", weapon);
        bot.Config.Set("Absolution", capes[0].Name);
        bot.Config.Set("Penitence", capes[1].Name);
        CoreBots.Instance.Logger("BENGT GRIMGAOL GEAR: " + string.Join(", ", helms.Select(i => i.Name)) + "; " + string.Join(", ", capes.Select(i => i.Name)) + "; Elysium=" + weapon);
    }
    private static void Save(IScriptInterface bot, string phase, string status, string error)
    {
        if (string.IsNullOrWhiteSpace(bot.Player.Username)) return;
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "member_state");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "bengt.json");
        File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(new {
            account = bot.Player.Username, observed_at = DateTimeOffset.UtcNow.ToString("O"), phase, status, error,
            member = bot.Player.IsMember, targets = Targets.ToDictionary(n => n, n => Owns(bot, n))
        }, Formatting.Indented));
        File.Move(path + ".tmp", path, true);
        Console.WriteLine($"BENGT_MEMBER_REPORT {phase}: {status}");
    }
}
