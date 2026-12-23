using System;
using System.Linq;
using Godot;
using Phase = BasinSimulation.Phase;

static void Check(bool success, string name)
{
    if (!success) throw new Exception(name);
    Console.WriteLine("OK  " + name);
}

var parent = new Genome();
var child = parent.Evolve(0).Evolve(1).Evolve(0).Evolve(1);
Check(parent.Rank == 0 && parent.Damage == 12 && child.Hunt == 4 &&
      child.Damage == 38 && child.Family == 1, "Genome et specialisation");

static BasinSimulation Run(int fps, bool effects)
{
    var world = new BasinSimulation(12345);
    var visualRandom = new Random(7);
    int bursts = 0;
    if (effects) world.EffectProduced += (_, _) => { bursts++; visualRandom.Next(); };
    world.Dash(Vector2.Right);
    for (int i = 0; i < fps * 3; i++)
        world.Advance(1.0 / fps, i < fps ? Vector2.Right : Vector2.Down);
    if (effects && bursts == 0) throw new Exception("No effects");
    return world;
}

var baseline = Run(60, false);
foreach (int fps in new[] { 30, 144 })
{
    var other = Run(fps, true);
    Check(baseline.Tick == 180 && other.Tick == baseline.Tick &&
          baseline.pos == other.pos && baseline.hp == other.hp &&
          baseline.xp == other.xp && baseline.food.SequenceEqual(other.food) &&
          baseline.animals.Select(a => (a.P,a.V,a.Hp,a.Kind)).SequenceEqual(
              other.animals.Select(a => (a.P,a.V,a.Hp,a.Kind))), $"Simulation a {fps} ips");
}
var game = new BasinSimulation(77, 2);
Check(game.hp == 98 && game.food.Count == 36 && game.animals.Count == 7 &&
      !game.food.SequenceEqual(new BasinSimulation(78).food), "Initialisation et graine");
game.phase = Phase.Pause;
game.Dash(Vector2.Up);
game.Advance(.2, Vector2.Up);
Check(game.Tick == 0 && game.reload == 0, "Pause");
game.phase = Phase.Play;
game.food.Add(game.pos);
game.Advance(BasinSimulation.Step, Vector2.Zero);
Check(game.xp > 0, "Plancton");
int finished = 0;
game.Finished += () => finished++;
for (int i = 0; i < Genome.Final; i++)
{
    game.xp = game.Need;
    game.Advance(BasinSimulation.Step, Vector2.Zero);
    if (game.phase != Phase.Choice || game.guardian != null) throw new Exception("Progression");
    game.Choose(0);
}
Check(game.guardian != null && game.g.Rank == 8, "Gardien");
game.guardian!.Hp = 0;
game.Advance(.1, Vector2.Zero);
game.Advance(.1, Vector2.Zero);
Check(game.phase == Phase.Won && game.memory == 5 && game.best == 8 && finished == 1, "Victoire et heritage");
var lost = new BasinSimulation(77);
lost.hp = 0;
lost.Advance(.1, Vector2.Zero);
Check(lost.phase == Phase.Lost, "Defaite");

var pool=Origins.Create(42);
pool.Player!.Energy=90;
pool.Divide();
Check(pool.Cells[^1].Parent==1 && pool.Cells[^1].Generation==2 && pool.Player.Energy==45,"Division");
pool.Switch();
Check(pool.Controlled==18,"Changement de corps");
pool.Switch();
pool.Player!.Health=0;
pool.Advance(.02,Vector2.Zero);
Check(pool.Controlled==18,"Succession");
pool.Player!.Genes=new Genome().Evolve(4);
var copy=Origins.Load(pool.Save());
for(int i=0;i<240;i++)
{
    pool.Advance(.02,Vector2.Left);
    copy.Advance(.02,Vector2.Left);
}
Check(pool.Save()==copy.Save(),"Reprise exacte apres sauvegarde");

if(args.Contains("--ecology"))
for(int seed=1;seed<=10;seed++)
{
    var o=Origins.Create(seed);
    o.Cells.RemoveAt(0); o.Controlled=0;
    for(int i=0;i<18000;i++) o.Step(Vector2.Zero);
    Check(o.History.Count==60 && o.History.Any(s=>s.Carriers!.Any(v=>v>0)) &&
          o.Cells.All(a=>a.Generation>1),"Renouvellement et suivi des porteurs");
    Check(o.Count(Origins.Species.Grazer)>0 && o.Count(Origins.Species.Hunter)>0 && o.Predation>0 && o.Mutations>0,"Ecologie sans joueur");
    Console.WriteLine($"{seed}: {o.Count(Origins.Species.Grazer)} grazers, {o.Count(Origins.Species.Hunter)} hunters, {o.Births} births, {o.Deaths} deaths, {o.Predation} kills");
}



static bool ReachThirdGeneration(int seed,bool hunt)
{
    var o=Origins.Create(seed);
    for(int frame=0;frame<60*90 && o.Player is {} a;frame++)
    {
        if(a.Generation>=3) return true;
        if(a.Energy>=80 && a.Recovery<=0)
        {
            o.Divide();
            o.Switch();
            continue;
        }
        var nearby=o.Cells.Where(c=>c.Kind==Origins.Species.Hunter).MinBy(c=>c.P.DistanceSquaredTo(a.P));
        Vector2? target=hunt
            ? o.Cells.Where(c=>c.Kind==Origins.Species.Grazer).MinBy(c=>c.P.DistanceSquaredTo(a.P))?.P
            : o.Food.Count==0 ? null : o.Food.MinBy(p=>p.DistanceSquaredTo(a.P));
        var dir=target.HasValue ? a.P.DirectionTo(target.Value) : Vector2.Zero;
        if(nearby!=null && nearby.P.DistanceTo(a.P)<95)
        {
            dir=nearby.P.DirectionTo(a.P);
            o.Rush(dir);
        }
        else if(hunt && target.HasValue && target.Value.DistanceTo(a.P)<34) dir=Vector2.Zero;
        o.Advance(BasinSimulation.Step,dir);
    }
    return false;
}
foreach(var hunt in new[]{ false,true })
{
    var successes=Enumerable.Range(1,10).Count(seed=>ReachThirdGeneration(seed,hunt));
    Check(successes>=5,$"Generation 3 ({(hunt ? "chasse" : "plancton")}) {successes}/10");
}
var starved=Origins.Create(9);
starved.Cells.RemoveAll(a=>a.Id!=starved.Controlled);
starved.Player!.Energy=0;
starved.Player.P=new Vector2(1250,640);
for(int i=0;i<80;i++)
{
    starved.Food.Clear();
    starved.Advance(.25,Vector2.Zero);
}
long end=starved.Tick;
starved.Advance(.25,Vector2.Up);
Check(starved.Extinct && starved.Deaths==1 && end==starved.Tick,"Penurie et extinction");
var low=Origins.Create(2);
low.Divide();
Check(low.Births==0 && low.Player!.Energy==55,"Reserve insuffisante");
var fast=Origins.Create(41);
var slow=Origins.Create(41);
for(int i=0;i<144;i++) fast.Advance(1.0/144,Vector2.Left);
for(int i=0;i<30;i++) slow.Advance(1.0/30,Vector2.Left);
fast.Remainder=slow.Remainder=0;
Check(fast.Tick==60 && fast.Save()==slow.Save(),"Origines a 30 et 144 ips");

static Origins CampaignTest(int seed)
{
var run=Origins.Create(seed);
run.Advance(.25,Vector2.Left);
run.Advance(.25,Vector2.Left);
var civ=run.Society;
if(civ.Build(Campaign.Project.Village,1)) throw new Exception("Village accessible trop tôt");
for(int i=0;i<2000 && run.Player is {Energy:<80};i++)
{
    if(run.Extinct) throw new Exception("Extinction initiale");
    var food=run.Food.MinBy(p=>p.DistanceSquaredTo(run.Player.P));
    run.Advance(BasinSimulation.Step,run.Player.P.DirectionTo(food));
}
run.Divide();
run.Delegated=true;
civ.Pack=true;
foreach(var plan in Campaign.Plans)
{
    if(plan.Id==Campaign.Project.Federation)
    {
        civ.Selected=1;
        for(int j=0;j<600 && civ.Block(Campaign.Plans[(int)Campaign.Project.Colony],2)!="";j++)
            run.Advance(.25,Vector2.Zero);
        if(!civ.Build(Campaign.Project.Colony,run.Count(Origins.Species.Lineage))) throw new Exception(civ.Report);
    }
    for(int j=0;j<600 && !civ.Build(plan.Id,run.Count(Origins.Species.Lineage));j++)
    {
        run.Advance(.25,Vector2.Zero);
        if(run.Extinct) throw new Exception("Extinction "+plan.Name);
    }
    if(!civ.Has(plan.Id)) throw new Exception($"{plan.Name} {civ.Report} · cycle {civ.Cycle} population {civ.Village.People.Count}, stocks {civ.Food}/{civ.Ore}/{civ.Metal}/{civ.Tools}/{civ.Science}");
    if(plan.Id==Campaign.Project.Cargo)
    {
        for(int j=0;j<120 && civ.Worlds[0].Transit==0;j++) run.Advance(.25,Vector2.Zero);
        if(civ.Worlds[0].Transit==0) throw new Exception("Transit");
        var restored=Origins.Load(run.Save());
        if(restored.Save()!=run.Save()) throw new Exception("Cargo persistence");
    }
}
if(!civ.Complete || civ.Worlds.Any(w=>!w.Settled)) throw new Exception("Campagne incomplète");
return run;
}
var run=CampaignTest(51);
var civ=run.Society;
if(args.Contains("--fixture"))
    System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"sporlike_atlas_fixture.json"),run.Save());
Check(civ.Complete,"Campagne complete en "+civ.Cycle+" cycles");
if(args.Contains("--campaign"))
{
    int failures=0;
    for(int seed=1;seed<=10;seed++)
    {
        var result=CampaignTest(seed);
        Check(result.Society.Complete,"Campagne "+seed+" / "+result.Society.Cycle+" cycles");
        if(args.Contains("--long"))
        {
            for(int t=0;t<3600;t++) result.Advance(.25,Vector2.Zero);
            if(result.Extinct || result.Count(Origins.Species.Grazer)==0 || result.Count(Origins.Species.Hunter)==0) failures++;
            Console.WriteLine($"15 min   lignée {result.Count(Origins.Species.Lineage)}   brouteurs {result.Count(Origins.Species.Grazer)}   chasseurs {result.Count(Origins.Species.Hunter)}");
        }
    }
    if(args.Contains("--long")) Check(failures==0,$"Coexistence 15 min ({failures} échecs)");
}
civ.Grid=false;
int power=civ.Power,tools=civ.Tools;
civ.Produce(run);
Check(power==civ.Power && tools==civ.Tools,"Panne reseau");
var mill=new Campaign { Power=30,Ore=4 };
mill.Built.Add(Campaign.Project.Belt);
mill.Line.Turn(10);
for(int i=0;i<20;i++) mill.Line.Run(mill);
Check(mill.Line.Delivered==0 && mill.Ore==0 && mill.Line.Lots.Sum()==1,"Convoyeur coupe sans perte");
mill.Line.Restore();
for(int i=0;i<20;i++) mill.Line.Run(mill);
Check(mill.Tools==1 && mill.Power==27 && mill.Line.Lots.Sum()==0,"Reprise convoyeur et bilan matiere");
var old=System.Text.Json.Nodes.JsonNode.Parse(Origins.Create(33).Save())!;
old["Version"]=1;
old.AsObject().Remove("Society");
var upgraded=Origins.Load(old.ToJsonString());
Check(upgraded.Version==8 && upgraded.Player!.Id==1 && upgraded.Society.Biomes==2,"Migration v1");
var game2=Origins.Load(run.Save());
game2.Society.Grid=true;
game2.Society.Freight=false;
for(int j=0;j<20;j++) game2.Society.Produce(game2);
var balance=game2.Society.Crystal;
for(int j=0;j<20;j++) game2.Society.Produce(game2);
Check(game2.Society.Crystal==balance && game2.Society.Worlds.All(w=>w.Crystal>0),"Rupture du fret");
game2.Society.Freight=true;
for(int j=0;j<20;j++) game2.Society.Produce(game2);
Check(game2.Society.Crystal>balance,"Reprise du fret");

// Comparaison à ration, position initiale et graine identiques.
static float EnergyAfterDrift(bool fins,bool channel)
{
    var model=Origins.Create(64);
    model.Cells.RemoveAll(a=>a.Id!=model.Controlled);
    model.Food.Clear();
    var subject=model.Player!;
    subject.P=new Vector2(channel?1000:230,360);
    if(fins) subject.Genes=subject.Genes.Evolve(4);
    for(int i=0;i<180;i++)
    {
        model.Food.Clear();
        model.Step(Vector2.Zero);
    }
    return subject.Energy;
}
Check(EnergyAfterDrift(true,true)>EnergyAfterDrift(false,true) &&
      EnergyAfterDrift(true,false)<EnergyAfterDrift(false,false),"Nageoires et compromis energetique");
var experiment=Origins.Create(64);
var lagoon=experiment.Sea.Zones[1];
experiment.Player!.Energy=90;
lagoon.Oxygen=25;
experiment.Divide();
Check(experiment.Births==0 && experiment.Player.Energy==90,"Oxygene et division");
experiment.Player.P=new Vector2(220,345);
experiment.Divide();
Check(experiment.Births==1,"Migration vers une eau oxygenee");
var isolated=Origins.Create(27);
isolated.Cells.Clear();
isolated.Food.Clear();
isolated.Sea.Zones[0].Nutrients=0;
isolated.Sea.Zones[0].Growth=.99f;
isolated.Sea.Update(isolated);
Check(isolated.Sea.Zones[0].Produced==0,"Pas de pousse sans nutriments");
isolated.Sea.Recycle(new Vector2(100,300),10);
float reserve=isolated.Sea.Zones[0].Nutrients;
isolated.Sea.Update(isolated);
Check(isolated.Sea.Zones[0].Nutrients>reserve+1.24f*.25f && isolated.Sea.Zones[0].Detritus<10,"Recyclage local");
Check(Ecology.Bloom(0,1)>Ecology.Bloom(0,-1) && Ecology.Bloom(2,1)<Ecology.Bloom(2,-1) &&
      Ecology.Flow(153,17)==Ecology.Flow(5553,17),"Alternance des marees");
var saved=Origins.Create(33);
for(int i=0;i<120;i++) saved.Step(Vector2.Zero);
var resumed=Origins.Load(saved.Save());
for(int i=0;i<480;i++)
{
    saved.Step(Vector2.Zero);
    resumed.Step(Vector2.Zero);
}
Check(saved.Save()==resumed.Save(),"Ecologie persistante sur deux releves");
var v2=System.Text.Json.Nodes.JsonNode.Parse(saved.Save())!;
v2.AsObject().Remove("Sea");
var previous=Origins.Load(v2.ToJsonString());
Check(previous.Tick==saved.Tick && previous.Sea.Zones.Length==3 && previous.Food.SequenceEqual(saved.Food),"Reprise 1.0 sans releves");

// Un ancien relevé a six colonnes par espèce, y compris si aucun individu n'a muté.
var legacy=System.Text.Json.Nodes.JsonNode.Parse(saved.Save())!;
legacy["Version"]=2;
foreach(var cell in legacy["Cells"]!.AsArray()) cell!["Genes"]!.AsArray().RemoveAt(6);
foreach(var sample in legacy["History"]!.AsArray())
{
    sample!["Copies"]!.AsArray().RemoveAt(6);
    foreach(int column in new[]{20,13,6}) sample["Carriers"]!.AsArray().RemoveAt(column);
}
legacy["History"]![0]!["Carriers"]![6]=1;
legacy["History"]![0]!["Carriers"]![12]=2;
var migrated=Origins.Load(legacy.ToJsonString());
var counts=migrated.History[0].Carriers!;
Check(migrated.Cells.All(a=>a.Genes.Traits[6]==0) && counts[6]==0 && counts[7]==1 &&
      counts[14]==2 && counts[20]==0 && migrated.Save()==Origins.Load(migrated.Save()).Save(),"Migration v2 des trois groupes");
var plain=new Origins.Cell();
var armor=new Origins.Cell { Genes=new Genome().Evolve(2), P=Vector2.Right*30 };
var fins=new Origins.Cell { Genes=new Genome().Evolve(4) };
Check(armor.Body.Mass>plain.Body.Mass && armor.Speed<plain.Speed && armor.Body.Response<plain.Body.Response &&
      fins.Speed>plain.Speed && fins.Body.DashSpeed>plain.Body.DashSpeed,"Masse, inertie et propulsion");
float frontal=plain.Contact(armor);
plain.Facing=Vector2.Up;
Check(plain.Contact(armor)<frontal && plain.Contact(armor)==armor.Contact(plain),"Contact elliptique symetrique");
var wet=new Origins.Cell { Genes=new Genome().Evolve(6) };
var water=new Ecology();
float Rest(Origins.Cell a)=>a.Body.Cost(water,1,0,0).Total;
Check(Rest(wet)>Rest(plain),"Entretien des branchies en eau riche");
water.Zones[1].Oxygen=33;
Check(Rest(wet)<Rest(plain) && wet.Body.DivisionThreshold<33 && plain.Body.DivisionThreshold>33,"Avantage respiratoire en hypoxie");
var audit=Origins.Create(231);
audit.Cells.RemoveAll(a=>a.Id!=audit.Controlled);
audit.Food.Clear();
audit.Player!.Genes=new Genome().Evolve(2).Evolve(4).Evolve(6);
var startEnergy=audit.Player.Energy;
audit.Step(Vector2.Right);
var measured=audit.Player.Body.Cost(audit.Sea,1,audit.Tide,audit.Player.V.Length());
Check(Math.Abs((startEnergy-audit.Player.Energy)*60-measured.Total)<.0002,"Depense affichee conforme au pas simule");

// Deux bassins à la même graine reçoivent le même régime d'oxygène imposé.
// On suit la reproduction autonome de brouteurs sans prédateurs pendant 60 s.
static (int Living,int Generation,float Speed,float Reserve) Cohort(int seed,bool gills,float oxygen)
{
    var model=Origins.Create(seed);
    model.Cells.RemoveAll(c=>c.Kind!=Origins.Species.Grazer);
    model.Controlled=0;
    foreach(var c in model.Cells) if(gills) c.Genes=c.Genes.Evolve(6);
    for(int t=0;t<3600;t++)
    {
        foreach(var z in model.Sea.Zones) z.Oxygen=oxygen;
        model.Step(Vector2.Zero);
    }
    return (model.Cells.Count(c=>c.Generation>1),model.Cells.Max(c=>c.Generation),model.Cells.Average(c=>c.V.Length()),model.Cells.Average(c=>c.Energy));
}
foreach(float oxygen in new[]{33f,90f})
{
    var bare=Enumerable.Range(1,10).Select(seed=>Cohort(seed,false,oxygen)).ToArray();
    var gilled=Enumerable.Range(1,10).Select(seed=>Cohort(seed,true,oxygen)).ToArray();
    Console.WriteLine($"O2 {oxygen} % - descendants vivants sans/avec branchies {bare.Sum(t=>t.Living)}/{gilled.Sum(t=>t.Living)}");
    Console.WriteLine($"Vitesse finale moyenne {bare.Average(t=>t.Speed):F1}/{gilled.Average(t=>t.Speed):F1} px/s, reserves {bare.Average(t=>t.Reserve):F1}/{gilled.Average(t=>t.Reserve):F1}");
    Check(gilled.All(t=>t.Generation>=3) && (oxygen==33 ? bare.All(t=>t.Living==0) : bare.All(t=>t.Generation>=3)),
          "Cohortes appariees "+oxygen+" %");
}
BehaviorTests.Run(Check);
TribeTests.Run(Check);
IndustryTests.Run(Check);
DiplomacyTests.Run(Check);
SpaceTests.Run(Check);
