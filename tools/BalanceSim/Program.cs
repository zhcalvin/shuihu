// CPU-vs-CPU balance sweep: 40 matches, alternating sides. Run: cd tools/BalanceSim && dotnet run -c Release
// CPU results reflect the AI playbooks as much as the characters — use as a smoke signal, not a verdict.
using System; using System.Collections.Generic;
using Shuihu.Core.AI; using Shuihu.Core.Data; using Shuihu.Core.Sim;
var wins = new Dictionary<string,int>{{"wusong",0},{"luzhishen",0},{"draw",0}};
var dmgBy = new Dictionary<string,long>{{"wusong",0},{"luzhishen",0}};
var hitsBy = new Dictionary<string,int>{{"wusong",0},{"luzhishen",0}};
var moveDmg = new Dictionary<string,long>();
int p1SideWins=0;
for (int m=0;m<40;m++){
  bool swap = m%2==1; string a = swap?"luzhishen":"wusong", b = swap?"wusong":"luzhishen";
  var s = MatchFactory.Create(a,b,MatchConfig.Default);
  var b1 = CpuBrain.Create(CpuMode.Fighter,3,(uint)(100+m)); var b2 = CpuBrain.Create(CpuMode.Fighter,3,(uint)(900+m));
  for (int i=0;i<30000 && s.Phase!=MatchPhase.MatchOver;i++){
    var d1=CpuController.Think(b1,s,0); var d2=CpuController.Think(b2,s,1); b1=d1.Brain; b2=d2.Brain;
    s=FightSimulator.Step(s,d1.Input,d2.Input);
    foreach(var e in s.Events) if(e.Type==FightEventType.Hit||e.Type==FightEventType.Throw){ var who=s.Fighter(e.Player).CharacterId; dmgBy[who]+=e.Damage; hitsBy[who]++; moveDmg[e.MoveId]=(moveDmg.TryGetValue(e.MoveId,out var v)?v:0)+e.Damage; }
  }
  string w = s.Winner==MatchState.DrawResult?"draw": s.Fighter(s.Winner).CharacterId; wins[w]++; if(s.Winner==0)p1SideWins++;
}
Console.WriteLine($"wins: wusong={wins["wusong"]} luzhishen={wins["luzhishen"]} draw={wins["draw"]}  p1-side wins={p1SideWins}/40");
foreach(var k in dmgBy.Keys) Console.WriteLine($"{k}: hits={hitsBy[k]} dmg={dmgBy[k]} avg/hit={(hitsBy[k]>0?dmgBy[k]/hitsBy[k]:0)}");
var list=new List<KeyValuePair<string,long>>(moveDmg); list.Sort((x,y)=>y.Value.CompareTo(x.Value));
foreach(var kv in list.GetRange(0,Math.Min(8,list.Count))) Console.WriteLine($"  {kv.Key,-18} total dmg {kv.Value}");
