//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Skua.Core.Interfaces;
using Skua.Core.Models.Items;

// Explicit per-cycle turn-ins for this Forge route. No background quest watcher.
public class BlacksmithingPreparation
{
    private CoreBots Core => CoreBots.Instance;
    private IScriptInterface Bot => IScriptInterface.Instance;
    private CoreFarms Farm = new();
    public void ReachRank(int target)
    {
        if (Farm.FactionRank("Blacksmithing") >= target) return;
        Core.CancelRegisteredQuests();
        Farm.ToggleBoost(BoostType.Reputation);
        int cycles = 0;
        try
        {
            while (!Bot.ShouldExit && Farm.FactionRank("Blacksmithing") < target)
            {
                int rank = Farm.FactionRank("Blacksmithing");
                int quest = rank < 4 ? 2777 : 8736;
                int before = Farm.TotalFactionRep("Blacksmithing");
                Save("collecting", quest, target, cycles, before, 0, 0);
                var gathering = Stopwatch.StartNew();
                if (!Core.EnsureAccept(quest)) throw new InvalidOperationException("Cannot accept Blacksmithing quest " + quest);
                Core.EquipClass(rank < 4 ? ClassType.Farm : ClassType.Solo);
                if (quest == 2777)
                {
                    Core.HuntMonster("greenguardeast", "Wolf", "Furry Lost Sock", 2, log: false);
                    Core.HuntMonster("greenguardwest", "Slime", "Slimy Lost Sock", 5, log: false);
                }
                else
                {
                    Core.HuntMonster("hydrachallenge", "Hydra Head 25", "Hydra Scale Piece", 75, isTemp: false, log: false);
                    Core.HuntMonster("maul", "Creature Creation", "Creature Shard", isTemp: false, log: false);
                    Core.HuntMonster("towerofdoom", "Dread Klunk", "Monster Trophy", 15, isTemp: false, log: false);
                }
                gathering.Stop();
                if (Bot.ShouldExit) break;
                Save("ready", quest, target, cycles, before, gathering.Elapsed.TotalSeconds, 0);
                bool acknowledged = false;
                void OnTurnIn(int id) { if (id == quest) acknowledged = true; }
                Bot.Events.QuestTurnedIn += OnTurnIn;
                var delivery = Stopwatch.StartNew();
                try
                {
                    for (int attempt = 0; attempt < 2 && !acknowledged && !Bot.ShouldExit; attempt++)
                    {
                        Bot.Quests.Complete(quest);
                        // Event + real reputation delta are acknowledgment evidence; a UI flag alone is not.
                        if (!acknowledged) Bot.Wait.ForTrue(() => acknowledged || Farm.TotalFactionRep("Blacksmithing") > before || Bot.ShouldExit, 3);
                        acknowledged |= Farm.TotalFactionRep("Blacksmithing") > before;
                    }
                }
                finally { Bot.Events.QuestTurnedIn -= OnTurnIn; }
                delivery.Stop();
                if (Bot.ShouldExit) break;
                if (!acknowledged)
                {
                    Save("failed_no_ack", quest, target, cycles, before, gathering.Elapsed.TotalSeconds, delivery.Elapsed.TotalSeconds);
                    throw new InvalidOperationException("Blacksmithing delivery was not acknowledged after two attempts; quest " + quest);
                }
                cycles++;
                int after = Farm.TotalFactionRep("Blacksmithing");
                Core.Logger($"BLACKSMITH_NATIVE: quest={quest} acknowledged=true gather_s={gathering.Elapsed.TotalSeconds:F1} delivery_s={delivery.Elapsed.TotalSeconds:F1} rep={before}->{after} rank={Farm.FactionRank("Blacksmithing")} target={target}");
                Save("acknowledged", quest, target, cycles, after, gathering.Elapsed.TotalSeconds, delivery.Elapsed.TotalSeconds);
            }
        }
        finally { Farm.ToggleBoost(BoostType.Reputation, false); }
        if (!Bot.ShouldExit) Save("finished", 0, target, cycles, Farm.TotalFactionRep("Blacksmithing"), 0, 0);
    }
    private void Save(string status, int quest, int target, int cycles, int rep, double gatherSeconds, double deliverySeconds)
    {
        string account = Bot.Player.Username;
        string slug = new string(account.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Skua", "blacksmith_state");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, slug + ".json");
        File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(new {account, observed_at = DateTimeOffset.UtcNow.ToString("O"), status, quest, target, cycles, rank = Farm.FactionRank("Blacksmithing"), rep, gather_seconds = gatherSeconds, delivery_seconds = deliverySeconds}, Formatting.Indented));
        File.Move(path + ".tmp", path, true);
    }
}
