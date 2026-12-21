using Skua.Core.Options;
public static class FakeRuntime { public static FakeBot Bot { get; } = new(); }
public class FakeBot : Skua.Core.Interfaces.IScriptInterface
{
    public bool ShouldExit => false;
    public FakePlayer Player { get; } = new();
    public FakeMap Map { get; }
    public FakeCombat Combat { get; } = new();
    public FakeConfig Config { get; } = new();
    public FakeEvents Events { get; } = new();
    public FakeOptions Options { get; } = new();
    public FakeHouse House { get; } = new();
    public FakeSend Send { get; } = new();
    public FakeQuests Quests { get; } = new();
    public FakeWait Wait { get; } = new();
    public FakeBot() { Map = new FakeMap(Player); }
}
public class FakePlayer
{
    public string Username="test-helper",Cell="Prison",Pad="Right";
    public bool Alive=true,InCombat=false,HasTarget=false;
    public FakeClass CurrentClass = new();
    public FakeTarget Target = new();
    public void Goto(string name) { }
}
public class FakeClass { public string Name="Legion Revenant"; }
public class FakeTarget { public int HP=100; }
public class FakeMap(FakePlayer player)
{
    public string Name="towerofdoom";
    public int RoomID=178717,JumpCalls,JoinCalls;
    public bool Loading=false,BlockJumps,TowerGateRequired;
    public void Jump(string cell,string pad) { JumpCalls++; if (!BlockJumps && (!TowerGateRequired || FakeRuntime.Bot.Quests.Progress >= 9)) { player.Cell=cell;player.Pad=pad; } }
    public void JoinPacket(string map,string cell,string pad) { JoinCalls++;Name=map.Split('-')[0];RoomID=99;player.Cell=cell;player.Pad=pad; }
}
public class FakeQuests { public int Progress,Slot; public void UpdateQuest(int value,int slot) { Progress=value;Slot=slot; } }
public class FakeCombat { public void Attack(string target) { } public void CancelTarget() { } }
public class FakeConfig { public T Get<T>(string name) => default!; }
public class FakeEvents { public event Action<dynamic>? ExtensionPacketReceived; }
public class FakeOptions { public bool AttackWithoutTarget,AggroAllMonsters,AggroMonsters; }
public class FakeHouse { public List<FakeHouseItem> Items = new(); }
public class FakeHouseItem { public bool Equipped; }
public class FakeSend { public void Packet(string value) { } }
public class FakeWait { public bool ForMapLoad(string map)=>true;public bool ForTrue(Func<bool> test,int timeout)=>test(); }
public class CoreBots
{
    public static CoreBots Instance { get; } = new();
    public IOption SkipOptions = new Option<bool>("skip","skip","skip",true);
    public bool IsMember => true;
    public void SetOptions(bool value=true,bool disableClassSwap=false) { }
    public bool CheckInventory(string name)=>true;
    public void Logger(string value,bool messageBox=false,bool stopBot=false) { }
    public void Sleep(int value) => Thread.Sleep(1);
    public void Join(string map) { }
    public void Jump(string cell,string pad) => throw new Exception("Unbounded Core.Jump must not be used in follower movement");
}
public class CoreAdvanced { public void SmartEnhance(string cls) { } }
namespace Skua.Core.Options { public interface IOption { } public class Option<T>:IOption { public Option(string key,string title,string description,T value) { } } }
namespace Skua.Core.Interfaces
{
    public interface IScriptInterface
    {
        public static IScriptInterface Instance => FakeRuntime.Bot;
        bool ShouldExit {get;} FakePlayer Player {get;} FakeMap Map {get;} FakeCombat Combat {get;} FakeConfig Config {get;}
        FakeQuests Quests {get;} FakeEvents Events {get;} FakeOptions Options {get;} FakeHouse House {get;} FakeSend Send {get;} FakeWait Wait {get;}
    }
}
