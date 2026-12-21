/*
name: Frostvale Account Preparation
description: Audit winter classes, collect required dailies and obtain missing seasonal classes before permanent ice classes.
*/
//cs_include /home/max/Skua-Linux/CustomScripts/Farm/RafaelClasses/NorthlandsMonk.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Farm/RafaelClasses/FrostvalBarbarian.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Farm/RafaelClasses/GlacialBerserker.cs
//cs_include /home/max/Skua-Linux/CustomScripts/Preparation/RafaelPreparation.cs
using Skua.Core.Interfaces;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;

public class FrostvaleAccounts
{
    private static object equipmentAudit;
    public bool DontPreconfigure = true;
    private static readonly string[] Targets = { "Northlands Monk", "Frostval Barbarian", "Glacial Berserker" };
    public void ScriptMain(IScriptInterface bot)
    {
        var core = CoreBots.Instance;
        string phase = Environment.GetEnvironmentVariable("SKUA_FROSTVALE_PHASE") ?? "audit";
        string status = "running";
        string error = "";
        try
        {
            core.SetOptions();
            bot.Bank.Load();
            core.PrivateRooms = true;
            core.PrivateRoomNumber = 1315;
            core.FarmClass = Choose(bot, "ArchMage", "Legion Revenant", "ArchFiend", "Blaze Binder", "Eternal Inversionist", "Daimon", "Chaos Slayer Berserker", "Shaman");
            core.SoloClass = Choose(bot, "Verus DoomKnight", "Void Highlord", "Dragon of Time", "Legion Revenant", "Glacial Berserker", "ArchPaladin", "Blaze Binder", "Eternal Inversionist");
            if (Environment.GetEnvironmentVariable("SKUA_EQUIPMENT_AUDIT") == "1")
            {
                var forge = new System.Collections.Generic.Dictionary<string, int> {
                    {"Forge Weapon",8738},{"Lacerate",8739},{"Smite",8740},{"Praxis",9171},
                    {"Valiance",8741},{"Elysium",8821},{"Forge Cape",8758},{"Absolution",8743},
                    {"Vainglory",8744},{"Penitence",8822},{"Forge Helm",8828},{"Vim",8824},
                    {"Examen",8825},{"Anima",8826},{"Pneuma",8827}
                };
                equipmentAudit = new {
                    observed_at = DateTimeOffset.UtcNow.ToString("O"),
                    gear = new[] {"Archfiend DeathLord", "Hollowborn Reaper's Scythe", "Cape of Awe", "Dark Star Cape", "Necrotic Sword of Doom"}
                        .ToDictionary(n => n, n => RafaelPreparation.Owns(bot,n)),
                    forge = forge.ToDictionary(kv => kv.Key, kv => core.isCompletedBefore(kv.Value))
                };
            }
            Save(bot, phase, status, error);
            core.Logger($"FROSTVALE {bot.Player.Username}: phase={phase}, farm={core.FarmClass}, solo={core.SoloClass}");
            bool preparation = Environment.GetEnvironmentVariable("SKUA_FROSTVALE_PREPARATION") == "1";
            if (phase == "audit")
            {
                if (!Owns(bot, "Frostval Barbarian") && !core.CheckInventory("Infernal Ice Heart") && !core.CheckInventory("Crypto Token", 5))
                    new CoreDailies().CryptoToken();
                // Start the non-seasonal Cryomancer daily only where its story is already unlocked.
                if (!Owns(bot, "Cryomancer") && core.isCompletedBefore(3937))
                    new CoreDailies().Cryomancer();
                if (preparation && !bot.ShouldExit) new RafaelPreparation().Dailies(bot);
            }
            else if (phase == "seasonal")
            {
                if (!Owns(bot, "Northlands Monk"))
                    new NorthlandsMonk().GetNlMonk(false);
                Save(bot, phase, status, error);
                if (!bot.ShouldExit && !Owns(bot, "Frostval Barbarian"))
                {
                    if (core.CheckInventory("Infernal Ice Heart") || core.CheckInventory("Crypto Token", 5))
                        new FrostvalBarbarian().GetFB(false);
                    else core.Logger("FROSTVALE PENDING: Frostval Barbarian awaits Crypto Token daily (5 needed).");
                }
            }
            else if (phase == "glacial")
            {
                if (!Owns(bot, "Glacial Berserker"))
                    new GlacialBerserker().GetGB(false);
                Save(bot, phase, status, error);
                if (!bot.ShouldExit && !Owns(bot, "Cryomancer"))
                {
                    new GlaceraStory().FrozenTower();
                    new CoreDailies().Cryomancer();
                }
            }
            else if (phase == "preparation")
            {
                if (!preparation) throw new InvalidOperationException("Account is not in the preparation roster.");
                new RafaelPreparation().NextItem(bot);
            }
            else throw new InvalidOperationException("Unknown Frostvale phase: " + phase);
            status = bot.ShouldExit ? "interrupted" : "finished";
        }
        catch (ForgeDailyPendingException ex) { status = "waiting_daily"; error = ex.Message; core.Logger("PREPARATION_WAIT: " + error); }
        catch (Exception ex) { status = "failed"; error = ex.Message; throw; }
        finally
        {
            Save(bot, phase, status, error);
            core.SetOptions(false);
        }
    }
    private static bool Owns(IScriptInterface bot, string name) => bot.Inventory.Items.Concat(bot.Bank.Items)
        .Any(i => i.Category.ToString() == "Class" && string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
    private static string Choose(IScriptInterface bot, params string[] names) => names.FirstOrDefault(n => Owns(bot, n)) ?? bot.Player.CurrentClass?.Name ?? "Generic";
    private static void Save(IScriptInterface bot, string phase, string status, string error)
    {
        string account = bot.Player.Username ?? "";
        if (string.IsNullOrWhiteSpace(account)) return;
        var items = bot.Inventory.Items.Concat(bot.Bank.Items).ToArray();
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "frostvale_state");
        Directory.CreateDirectory(dir);
        string slug = new string(account.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        string path = Path.Combine(dir, slug + ".json");
        var result = new {
            equipment_audit = equipmentAudit,
            account, phase, status, error, observed_at = DateTimeOffset.UtcNow.ToString("O"), level = bot.Player.Level,
            member = CoreBots.Instance.IsMember,
            classes = items.Where(i => i.Category.ToString() == "Class").Select(i => i.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToArray(),
            targets = Targets.ToDictionary(n => n, n => Owns(bot, n)),
            preparation_targets = Environment.GetEnvironmentVariable("SKUA_FROSTVALE_PREPARATION") == "1"
                ? RafaelPreparation.GetTargets().ToDictionary(n => n, n => RafaelPreparation.Owns(bot, n))
                : null,
            resources = new[] { "Crypto Token", "Glacera Ice Token", "Infernal Ice Heart", "Frost Sigil" }.ToDictionary(n => n, n => items.Where(i => i.Name == n).Sum(i => i.Quantity))
        };
        File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(result, Formatting.Indented));
        File.Move(path + ".tmp", path, true);
        Console.WriteLine($"FROSTVALE_REPORT {account}: {phase} {status}");
    }
}
