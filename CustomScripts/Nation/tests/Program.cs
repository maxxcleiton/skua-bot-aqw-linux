using Newtonsoft.Json.Linq;
using Skua.Core.Interfaces;
string temporary = Path.Combine(Path.GetTempPath(), "skua-daily-state-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temporary);
Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", temporary);
if (Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) != temporary) throw new Exception("Test configuration isolation failed");
string directory = Path.Combine(temporary, "Skua", "nation_state");
string completed = Path.Combine(directory, "bengt-dailies-completed.json");
void Assert(bool value, string message) { if (!value) throw new Exception(message); }
try
{
    var bot = new FakeBot();
    FarmAllDailies.Execute = () => throw new Exception("simulated daily failure");
    try { new BengtDailiesThenNulgath().ScriptMain(bot); } catch (Exception e) when (e.Message == "simulated daily failure") { }
    Assert(!File.Exists(completed), "failed dailies must never publish completion");
    FarmAllDailies.Execute = () => bot.ShouldExit = true;
    new BengtDailiesThenNulgath().ScriptMain(bot);
    Assert(!File.Exists(completed), "interrupted dailies must never publish completion");
    bot.ShouldExit = false;
    FarmAllDailies.Execute = () => { };
    new BengtDailiesThenNulgath().ScriptMain(bot);
    Assert(JObject.Parse(File.ReadAllText(completed))["status"]!.ToString() == "finished", "completed dailies must persist proof");
    Assert(JObject.Parse(File.ReadAllText(Path.Combine(directory,"bengt-routine.json")))["status"]!.ToString() == "interrupted", "test must simulate interrupted stockpile after completed dailies");
    Assert(JObject.Parse(File.ReadAllText(completed))["phase"]!.ToString() == "all_dailies", "stockpile interruption must preserve daily proof");
    Console.WriteLine("PASS actual daily wrapper: failures/interruption never mark completion; completed daily proof survives interrupted stockpile");
}
finally { Directory.Delete(temporary, true); }
public class FakeBot : IScriptInterface { public bool ShouldExit { get; set; } }
public class CoreBots
{
    public static CoreBots Instance { get; } = new();
    public string FarmClass, SoloClass;
    public List<string> BankingBlackList = new();
    public void SetOptions(bool value = true) { }
    public void Logger(string value) { }
}
public class FarmAllDailies
{
    public enum DailySet { All }
    public static Action Execute = () => { };
    public void DoAllDailies(DailySet set) => Execute();
}
public class BengtNulgathStockpile { public void ScriptMain(IScriptInterface bot) => ((FakeBot)bot).ShouldExit = true; }
namespace Skua.Core.Interfaces { public interface IScriptInterface { bool ShouldExit { get; } } }
