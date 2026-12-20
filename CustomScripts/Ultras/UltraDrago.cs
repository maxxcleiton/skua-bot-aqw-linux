//cs_include Scripts/Ultrasv3/DependenciesUltras/CoreEnginev3.cs
//cs_include Scripts/Ultrasv3/DependenciesUltras/CoreUltrav3.cs
//cs_include Scripts/Ultrasv3/DependenciesUltras/UltraEnhancements.cs
//cs_include Scripts/Ultrasv3/DependenciesUltras/UltraPotions.cs
//cs_include Scripts/Ultrasv3/DependenciesUltras/UltraGeneral.cs
//cs_include Scripts/Ultrasv3/DependenciesUltras/GetScrolls.cs
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
using System;
using System.IO;
using System.Linq;
using Skua.Core.Interfaces;
using Skua.Core.Models.Monsters;
using Skua.Core.Models.Skills;

public class UltraDrago
{
    public IScriptInterface Bot => IScriptInterface.Instance;
    public CoreBots C => CoreBots.Instance;
    private static CoreEnginev3 Engine => CoreEnginev3.Instance;
    private static UltraEnhancements Enh => _Enh ??= new UltraEnhancements();
    private static UltraEnhancements? _Enh;
    private static UltraPotions Pots => _Pots ??= new UltraPotions();
    private static UltraPotions? _Pots;
    private static GetScrolls Scrolls => _Scrolls ??= new GetScrolls();
    private static GetScrolls? _Scrolls;

    private const int QuestId = 8397;
    private const string MapName = "ultradrago";
    private const int RoomNumber = 9999;
    private const string TargetCell = "Boss";
    private const string TargetPad = "Left";

    private static readonly string[] ExpectedAccounts =
    {
        "bengt of worlds",
        "little_mett",
        "mrpresident br",
        "leesdragon prime"
    };

    private string SyncDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Skua", "Options"
    );

    public void ScriptMain(IScriptInterface bot)
    {
        C.SetOptions(true);
        Engine.Boot();

        try
        {
            string user = (Bot.Player?.Username ?? "").Trim();
            string lower = user.ToLowerInvariant();
            C.Logger($"[UltraDrago] Starting for '{user}'");

            if (!Bot.Quests.IsUnlocked(QuestId))
            {
                C.Logger($"[UltraDrago] ERROR: Quest {QuestId} is NOT unlocked on '{user}'!");
                return;
            }

            if (Bot.Quests.IsDailyComplete(QuestId))
            {
                C.Logger($"[UltraDrago] Quest {QuestId} already completed this week on '{user}'.");
                return;
            }

            string cls = GetClassForAccount(lower);
            C.Logger($"[UltraDrago] Equipping class '{cls}'...");
            C.Equip(cls);
            Bot.Sleep(1000);

            Enh.ApplyDarkon();
            Bot.Sleep(800);

            Pots.EnsureRecommendedPotions(desiredQuant: 1, skipThird: true, context: "");

            bool isTaunter = lower == "bengt of worlds" || lower == "little_mett";
            if (isTaunter)
                Scrolls.GetScrollOfEnrage();

            C.Join("Whitemap");
            WriteSyncFlag($"prep_{Sanitize(lower)}");
            WaitForAllSync("prep_", 600);

            Pots.UseRecommendedPotions(desiredQuant: 1, skipThird: true, context: "", ensureStock: false);
            if (isTaunter)
                Engine.EquipEnrage();

            Bot.Quests.EnsureAccept(QuestId);

            string privateMap = $"{MapName}-{RoomNumber}";
            C.Join(privateMap, TargetCell, TargetPad);
            Bot.Sleep(1500);

            WriteSyncFlag($"boss_{Sanitize(lower)}");
            WaitForAllSync("boss_", 120);

            if (Bot.Player.Cell != TargetCell)
                Bot.Map.Jump(TargetCell, TargetPad);
            Bot.Sleep(800);

            Bot.Skills.StartAdvanced(cls, true, ClassUseMode.Base);
            string[] killOrder = { "Bowman Algie", "Executioner Dene", "King Drago" };
            DateTime nextTauntUtc = DateTime.UtcNow.AddSeconds(lower == "bengt of worlds" ? 2 : 7);

            DateTime start = DateTime.UtcNow;
            while (!Bot.ShouldExit && !Bot.Quests.CanComplete(QuestId) && (DateTime.UtcNow - start).TotalMinutes < 10)
            {
                if (!Bot.Map.Name.Equals(MapName, StringComparison.OrdinalIgnoreCase))
                {
                    C.Join(privateMap, TargetCell, TargetPad);
                    Bot.Sleep(1000);
                    continue;
                }

                if (Bot.Player.Cell != TargetCell)
                {
                    Bot.Map.Jump(TargetCell, TargetPad);
                    Bot.Sleep(500);
                }

                if (!Bot.Player.Alive)
                {
                    Bot.Sleep(1000);
                    continue;
                }

                Monster? target = null;
                foreach (string name in killOrder)
                {
                    target = Bot.Monsters.CurrentAvailableMonsters
                        .FirstOrDefault(m => m != null && m.Alive && m.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                    if (target != null)
                        break;
                }

                if (target == null)
                    target = Bot.Monsters.CurrentAvailableMonsters.FirstOrDefault(m => m != null && m.Alive);

                if (target != null)
                {
                    if (!Bot.Player.HasTarget || Bot.Target.Name != target.Name)
                        Bot.Combat.Attack(target.MapID);

                    if (isTaunter && DateTime.UtcNow >= nextTauntUtc)
                    {
                        Bot.Skills.UseSkill(5);
                        nextTauntUtc = DateTime.UtcNow.AddSeconds(10);
                    }
                }

                Bot.Sleep(350);
            }

            if (Bot.Quests.CanComplete(QuestId))
            {
                Bot.Quests.EnsureComplete(QuestId);
                Bot.Sleep(1500);
                int qty = Bot.Inventory.GetQuantity("King Drago Insignia") + Bot.Bank.GetQuantity("King Drago Insignia");
                C.Logger($"[UltraDrago] SUCCESS! Quest {QuestId} completed on '{user}'. King Drago Insignia total: {qty}");
            }
            else
            {
                C.Logger($"[UltraDrago] Timed out or failed to complete Quest {QuestId} on '{user}'.");
            }

            WriteSyncFlag($"done_{Sanitize(lower)}");
            WaitForAllSync("done_", 45);
        }
        finally
        {
            Bot.Skills.Stop();
            Engine.DisableSkills();
            C.SetOptions(false);
            Bot.StopSync();
        }
    }

    private string GetClassForAccount(string lowerUser) => lowerUser switch
    {
        "bengt of worlds" => "Legion Revenant",
        "little_mett" => "ArchPaladin",
        "mrpresident br" => "Lord of Order",
        "leesdragon prime" => "StoneCrusher",
        _ => "Legion Revenant"
    };

    private string Sanitize(string s) => s.Replace(" ", "_");

    private void WriteSyncFlag(string name)
    {
        Directory.CreateDirectory(SyncDir);
        File.WriteAllText(Path.Combine(SyncDir, $"ultra_drago_{name}.sync"), DateTime.UtcNow.ToString("O"));
    }

    private void WaitForAllSync(string prefix, int timeoutSeconds)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (!Bot.ShouldExit && DateTime.UtcNow < deadline)
        {
            bool allReady = ExpectedAccounts.All(a =>
                File.Exists(Path.Combine(SyncDir, $"ultra_drago_{prefix}{Sanitize(a)}.sync")));
            if (allReady)
                return;
            Bot.Sleep(500);
        }
        C.Logger($"[UltraDrago] Sync wait '{prefix}' timed out after {timeoutSeconds}s; continuing.");
    }
}
