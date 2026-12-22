using System;
void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
Check(Activator.CreateInstance(typeof(MoreSkullsRules)) != null,"Skua instantiates include classes while discovering options");
Check(MoreSkullsRules.Quest(false,true)==10287,"First boss kill must use story quest");
Check(MoreSkullsRules.Quest(true,true)==10289,"A member who never completed free repeatable quest must receive the member reward quest");
Check(MoreSkullsRules.Quest(true,false)==10288,"A free account uses the free repeatable quest after the story");
foreach (string zone in new[]{"A","B","A"}) {
 var p=MoreSkullsRules.SafePoint(zone)!.Value;
 Check(!MoreSkullsRules.InDanger(zone,p.X,p.Y),"Movement must leave the glowing zone, including repeated A after clearing");
 Check(MoreSkullsRules.InDanger(zone,zone=="A" ? 780:770,zone=="A" ? 420:350),"Danger rectangle must be detected");
}
Check(MoreSkullsRules.SafePoint("")==null,"Cleared zone must not schedule stale movement");
Console.WriteLine("PASS story/member quest transition and movement away from alternating danger zones");
