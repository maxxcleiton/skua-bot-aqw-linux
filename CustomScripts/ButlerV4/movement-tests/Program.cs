using System.Reflection;
var helper = new Butlerv4();
var type = typeof(Butlerv4);
void Set(string name, object value) => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(helper,value);
void Assert(bool value,string text) { if (!value) throw new Exception(text); }
async Task Move()
{
    Set("_lastGotoTime",DateTime.MinValue);
    type.GetMethod("TryGotoLeader",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(helper,null);
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    while ((bool)type.GetField("_gotoPending",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(helper)!) await Task.Delay(10,deadline.Token);
}
Set("_tcpMap","towerofdoom");Set("_tcpRoom","178717");Set("_tcpCell","r10");Set("_tcpPad","Left");Set("_tcpFullMap","towerofdoom-1315");
FakeRuntime.Bot.Map.BlockJumps=true;
await Move();
Assert(FakeRuntime.Bot.Map.JumpCalls==1,"Blocked cell must receive one Map.Jump, without Core.Jump retries");
Assert(FakeRuntime.Bot.Player.Cell=="Prison","Test must actually keep the cell inaccessible");
Console.WriteLine("PASS rejected cell jump releases movement instead of holding the follower indefinitely");
Set("_tcpMap","charredpath");Set("_tcpRoom","99");Set("_tcpCell","r5");Set("_tcpPad","Left");Set("_tcpFullMap","charredpath-1315");
FakeRuntime.Bot.Map.BlockJumps=false;
await Move();
Assert(FakeRuntime.Bot.Map.Name=="charredpath" && FakeRuntime.Bot.Map.RoomID==99 && FakeRuntime.Bot.Player.Cell=="r5","A new leader map must supersede the denied old cell");
Assert(FakeRuntime.Bot.Map.JoinCalls==1 && FakeRuntime.Bot.Map.JumpCalls==2,"Follower should transfer then jump once to the current cell");
Console.WriteLine("PASS actual Butler follows the next leader map after an inaccessible old cell");

FakeRuntime.Bot.Map.Name="towerofdoom9";FakeRuntime.Bot.Map.RoomID=123;
FakeRuntime.Bot.Map.TowerGateRequired=true;FakeRuntime.Bot.Player.Cell="Prison";
FakeRuntime.Bot.Quests.Progress=0;
Set("_tcpMap","towerofdoom9");Set("_tcpRoom","123");Set("_tcpCell","r10");Set("_tcpPad","Left");Set("_tcpFullMap","towerofdoom9-1315");
await Move();
Assert(FakeRuntime.Bot.Quests.Progress==9 && FakeRuntime.Bot.Quests.Slot==159,"Tower entry must prepare the same progress slot as the official DragonOfTime script");
Assert(FakeRuntime.Bot.Player.Cell=="r10","Follower must leave Prison and enter the leader boss cell");
Console.WriteLine("PASS Tower9 access preparation lets the actual Butler reach Dread Fang from Prison");
