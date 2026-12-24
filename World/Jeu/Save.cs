using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Continuum;

internal sealed record TownSave(bool Mine,Design Plan,float X,float Z,int Level,int Focus,int[] Stock,float Mood,bool Rallied,bool Conquered,int People,List<float[]> Houses,List<Design> Guests,List<string> Techs,List<string>? Folk=null);
internal sealed record WorldSave(float Air,float Sea,float Life,bool Allied,bool Seen,bool Settled);
internal sealed record KindSave(Design D,bool Known,int Bond,float[] Nest,float[] Winter,float Base,float Pop,float Cap,Genes Gene);
internal sealed record SiteSave(string Id,float[] P,float Turn,float Hp,float Fuel,float Timer,Kit? Store);
internal sealed record EggSave(float[] P,Genes Gene,Design Plan,float Time,float Full,float Hp);
internal sealed record DropSave(Stack S,float[] P,float Life);
internal sealed record PackSave(int Kind,string Name,Genes Gene,Design Plan,float Adult,float Hp,float Food,float Loyalty,float Age,float Xp,int Stars,int Order,float[] P,float[] Post,Kit Bag);
internal sealed class HeroSave
{
    public Design Plan { get; set; }=new();
    public Genes Gene { get; set; }=new();
    public Kit Bag { get; set; }=new();
    public Stack? Cloth { get; set; }
    public Stack? Pouch { get; set; }
    public Stack? Light { get; set; }
    public float[] Lived { get; set; }=new float[20];
    public float[] Body { get; set; }=new float[12];
    public string Sick { get; set; }="";
    public float[] P { get; set; }=new float[3];
    public List<string> Refused { get; set; }=new(); // 3.0 : cartes refusées, devenues des voies fermées
    public string Name { get; set; }="";
    public int Awake { get; set; }
    public bool Rare { get; set; }
    public int Fed { get; set; }
    public int HeirId { get; set; }
    public string Aim { get; set; }="";
    public Design? Project { get; set; }
    public List<string> Ripe { get; set; }=new();
    public Dictionary<string,string> Closed { get; set; }=new();
    public bool Gone { get; set; }
}
internal sealed class Snapshot
{
    public int Version { get; set; }=4;
    public int Seed { get; set; }
    public int Phase { get; set; }
    public int Dna { get; set; }
    public int Children { get; set; }
    public int Clutch { get; set; }
    public int GeneId { get; set; }
    public bool Gentle { get; set; }
    public bool Raised { get; set; }
    public bool Wintered { get; set; }
    public bool Passed { get; set; }
    public bool Tribal { get; set; }
    public float Brood { get; set; }
    public List<string> Chronicle { get; set; }=new();
    public float Growth { get; set; }
    public float Clock { get; set; }
    public float NextEvent { get; set; }
    public float[] Legacy { get; set; }=new float[3];
    public float[] Nest { get; set; }=new float[3];
    public List<string> Known { get; set; }=new();
    public List<string> Seen { get; set; }=new();
    public List<string> Recipes { get; set; }=new();
    public List<int> Affine { get; set; }=new();
    public List<int> Dug { get; set; }=new();
    public List<float[]> Gates { get; set; }=new();
    public List<int> Explored { get; set; }=new();
    public List<int> Visited { get; set; }=new();
    public List<HeroSave> Heroes { get; set; }=new();
    public Design ShipPlan { get; set; }=Design.Skiff();
    public bool ShipDrawn { get; set; }
    public bool Won { get; set; }
    public List<KindSave> Kinds { get; set; }=new();
    public List<TownSave> Towns { get; set; }=new();
    public List<WorldSave> Worlds { get; set; }=new();
    public List<PackSave> Pack { get; set; }=new();
    public List<SiteSave> Sites { get; set; }=new();
    public List<EggSave> Eggs { get; set; }=new();
    public List<DropSave> Drops { get; set; }=new();
}

public partial class Game
{
    internal static bool HasSave=>File.Exists(SavePath);
    static float[] A(Vector3 v)=>new[]{v.X,v.Y,v.Z};
    static Vector3 V(float[] a)=>new(a[0],a[1],a[2]);
    internal Snapshot Capture()=>new() {
        Seed=Land.Seed,Phase=Phase,Dna=Dna,Children=Children,Clutch=Clutch,GeneId=GeneId,Gentle=Gentle,Raised=Raised,Wintered=Wintered,Passed=Passed,Tribal=Tribal,Brood=brood,Chronicle=Chronicle.ToList(),Growth=Growth,Clock=clock,NextEvent=nextEvent,Legacy=Legacy.ToArray(),Nest=A(Nest),
        Known=Known.ToList(),Seen=Seen.ToList(),Recipes=Recipes.ToList(),Affine=Affine.ToList(),Dug=Land.Dug.ToList(),Gates=Land.Gates.Where(g=>g.Dug).Select(g=>A(g.Top)).ToList(),
        Explored=Enumerable.Range(0,Explored.Length).Where(i=>Explored[i]).ToList(),Visited=Visited.Select(b=>(int)b).ToList(),
        Heroes=Heroes.Select(h=>new HeroSave{Plan=h.Plan,Gene=h.Gene,Bag=h.Bag,Cloth=h.cloth,Pouch=h.pouch,Light=h.light,Lived=h.Lived.ToArray(),Sick=h.Sick,P=A(h.Craft!=null?Home!.Pad+Vector3.Back*7:h.P),Gone=h.Gone,Name=h.Name,Awake=h.Awake,Rare=h.Rare,Fed=h.Fed,HeirId=h.HeirId,Aim=h.Aim,Project=h.Project,Ripe=h.Ripe.ToList(),Closed=new(h.Closed),
            Body=new[]{h.Hp,h.Food,h.Warm,h.Tox,h.Fatigue,h.Breath,h.Bleed,h.Fracture,h.Age,h.Stir,h.Grown,h.SickTime}}).ToList(),
        ShipPlan=ShipPlan,ShipDrawn=ShipDrawn,Won=Space.Won,
        Kinds=Kinds.Select(k=>new KindSave(k.D,k.Known,k.Bond,A(k.Nest),A(k.Winter),k.Base,k.Pop,k.Cap,k.Gene)).ToList(),
        Towns=Towns.Select(t=>new TownSave(t.Mine,t.Plan,t.P.X,t.P.Z,t.Level,t.Focus,t.Stock.ToArray(),t.Mood,t.Rallied,t.Conquered,t.People.Count(f=>f.Fig.Plan==t.Plan),
            t.Houses.Where(h=>h.Kind!=7).Select(h=>new[]{h.Kind,h.P.X,h.P.Z,h.Turn,h.Done}).ToList(),t.People.Where(f=>f.Fig.Plan!=t.Plan).Select(f=>f.Fig.Plan).ToList(),t.Techs.ToList(),t.People.OrderBy(f=>f.Fig.Plan==t.Plan?0:1).Select(f=>f.Job+" "+f.Name).ToList())).ToList(),
        Worlds=Space.Worlds.Select(w=>new WorldSave(w.Air,w.Sea,w.Life,w.Allied,w.Seen,w.Settled)).ToList(),
        Pack=Pack.Select(b=>new PackSave(b.Own?-1:b.Kind.Id,b.Name,b.Gene,b.Fig.Plan,b.Adult,b.Hp,b.Food,b.Loyalty,b.Age,b.Xp,b.Stars,(int)b.Order,A(b.P),A(b.Post),b.Bag)).ToList(),
        Sites=Sites.Select(s=>new SiteSave(s.Id,A(s.P),s.Turn,s.Hp,s.Fuel,s.Timer,s.Store)).ToList(),
        Eggs=Eggs.Select(e=>new EggSave(A(e.P),e.Gene,e.Plan,e.Time,e.Full,e.Hp)).ToList(),
        Drops=Drops.Where(d=>d.Life>60).TakeLast(80).Select(d=>new DropSave(d.S,A(d.P),d.Life)).ToList() };

    internal bool Save()
    {
        if(Now is State.Over or State.Title or State.Origin) return false;
        try
        {
            File.WriteAllText(SavePath+".tmp",JsonSerializer.Serialize(Capture()));
            File.Move(SavePath+".tmp",SavePath,true); Codex.Save();
            return true;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { GD.PushWarning(e.Message); return false; }
    }
    static bool Sound3(float[]? a,int n=3)=>a!=null && a.Length==n && a.All(float.IsFinite);
    internal static bool Good(Snapshot? s)=>s!=null && s.Version is 3 or 4 && (uint)s.Phase<=5 && s.Seed>0 && s.Heroes.Count is 1 or 2 && s!.Heroes.All(h=>h.Plan.Valid()&&h.Gene.Valid()&&h.Bag.Valid()&&Sound3(h.Lived,20)&&Sound3(h.Body,12)&&Sound3(h.P)&&h.Refused.All(Tree.Is)&&h.Ripe.All(Tree.Is)&&h.Closed.Keys.All(Tree.Is)&&(h.Aim==""||Tree.Is(h.Aim))&&(h.Project==null||h.Project.Valid())&&h.Awake is >=0 and <=3&&new[]{h.Cloth,h.Pouch,h.Light}.All(x=>x==null||Goods.Is(x.Id)))
        && s.ShipPlan.Valid() && s.Kinds.Count>10 && s.Kinds.All(k=>k.D.Valid()&&k.Gene.Valid()&&Sound3(k.Nest)&&Sound3(k.Winter)) && s.Worlds.Count==6 && Sound3(s.Legacy) && Sound3(s.Nest) && s.Known.All(Design.IsPart)
        && s.Towns.All(t=>t.Stock.Length==Town.Goods&&t.Plan.Valid()&&t.Level is >=1 and <=5&&t.Guests.All(g=>g.Valid())) && (s.Phase<3 || s.Towns.Any(t=>t.Mine)) && s.Pack.All(p=>p.Gene.Valid()&&p.Plan.Valid()&&p.Bag.Valid()&&p.Kind<s.Kinds.Count&&(uint)p.Order<9&&Sound3(p.P)&&Sound3(p.Post))
        && s.Sites.All(x=>bulk.ContainsKey(x.Id)&&Sound3(x.P)&&x.Store?.Valid()!=false) && s.Eggs.All(e=>e.Gene.Valid()&&e.Plan.Valid()&&Sound3(e.P)) && s.Drops.All(d=>Goods.Is(d.S.Id)&&d.S.N>0&&Sound3(d.P)) && s.Gates.All(g=>Sound3(g));
    internal bool Load()
    {
        try
        {
            var s=JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(SavePath));
            if(!Good(s)) throw new JsonException("Partie illisible ou d’une version antérieure");
            Restore(s!);
            return true;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or NullReferenceException) { GD.PushWarning(e.Message); return false; }
    }
    internal void Restore(Snapshot s)
    {
        Clear(); Reland(s.Seed);
        R=new(Random.Shared.Next());
        Phase=s.Phase; Dna=s.Dna; Children=s.Children; Clutch=s.Clutch; GeneId=s.GeneId; Gentle=s.Gentle; Raised=s.Raised; Wintered=s.Wintered; Passed=s.Passed; Tribal=s.Tribal; brood=s.Brood; Chronicle.AddRange(s.Chronicle); Growth=s.Growth; clock=s.Clock; nextEvent=s.NextEvent; Passage=0; Grace=8;
        Size=Mathf.Lerp(Stages[Phase].From,Stages[Phase].To,Math.Min(1,Growth));
        s.Legacy.CopyTo(Legacy,0); Nest=V(s.Nest); ShipPlan=s.ShipPlan; ShipDrawn=s.ShipDrawn; Plane=Terrain.Sea(0,0)-4.6f;
        foreach(var id in s.Known) Known.Add(id); foreach(var id in s.Seen) Seen.Add(id); foreach(var id in s.Recipes) Recipes.Add(id); foreach(int a in s.Affine) Affine.Add(a);
        foreach(int i in s.Explored) if((uint)i<Explored.Length) Explored[i]=true; foreach(int b in s.Visited) Visited.Add((Biome)b);
        Land.Restore(s.Dug); foreach(var g in s.Gates) Land.Pierce(new(g[0],g[2]),true);
        // Les espèces sont retirées du même tirage, puis reprennent leur état sauvegardé.
        Bestiary.Fill(this,new Random(s.Seed));
        for(int i=0;i<Kinds.Count && i<s.Kinds.Count;i++) { var k=Kinds[i]; var x=s.Kinds[i]; k.D=x.D; k.Known=x.Known; k.Bond=x.Bond; k.Nest=V(x.Nest); k.Winter=V(x.Winter); k.Den=k.Nest; k.Base=x.Base; k.Pop=x.Pop; k.Cap=x.Cap; k.Gene=x.Gene; }
        foreach(var k in Kinds) Figure.Prepare(k.D); foreach(var h in s.Heroes) Enlist(h.Plan,h.Gene);
        Kin=new(){Id=900,Land=true,D=Heroes[0].Plan,Base=1.4f,Clan=1,Gene=Heroes[0].Gene};
        Loading=true; foreach(var t in s.Towns)
        {
            var town=new Town(this,t.Plan,Land.On(t.X,t.Z),t.Mine,t.Plan.Name){Mood=t.Mood,Rallied=t.Rallied,Conquered=t.Conquered,Focus=t.Focus};
            Towns.Add(town); if(t.Mine) Home=town;
            t.Stock.CopyTo(town.Stock,0); foreach(var x in t.Techs) town.Techs.Add(x);
            town.Level=t.Level;
            foreach(var h in t.Houses) if(h.Length==5 && h[0] is >=0 and <7 or Town.Depot) town.Place((int)h[0],new(h[1],0,h[2]),h[3],Math.Max(.01f,h[4]));
            town.SetLevel(t.Level); if(t.Rallied) Roads.Trade(town,true);
            for(int i=0;i<t.People;i++) town.Join(town.P+new Vector3(F(-6,6),0,F(3,7)));
            foreach(var g in t.Guests) town.Join(town.P+new Vector3(F(-6,6),0,F(3,7)),g);
            if(t.Folk!=null) for(int i=0;i<Math.Min(t.Folk.Count,town.People.Count);i++) { var x=t.Folk[i].Split(' ',2); if(Enum.TryParse<Job>(x[0],out var job)&&Enum.IsDefined(job)) town.People[i].Job=job; if(x.Length>1&&x[1]!="") town.People[i].Name=x[1]; }
        }
        Loading=false; for(int i=0;i<6;i++) { var w=Space.Worlds[i]; var x=s.Worlds[i]; w.Air=x.Air; w.Sea=x.Sea; w.Life=x.Life; w.Allied=x.Allied; w.Seen=x.Seen; w.Settled=x.Settled; }
        Space.Won=s.Won; Space.Restore();
        for(int i=0;i<Heroes.Count;i++)
        {
            var h=Heroes[i]; var x=s.Heroes[i]; var b=x.Body;
            (h.Hp,h.Food,h.Warm,h.Tox,h.Fatigue,h.Breath,h.Bleed,h.Fracture,h.Age,h.Stir,h.Grown,h.SickTime)=(Math.Clamp(b[0],.05f,1),b[1],b[2],b[3],b[4],b[5],b[6],b[7],b[8],b[9],Math.Clamp(b[10],.3f,1),b[11]);
            h.Sick=x.Sick; h.Bag=x.Bag; h.cloth=x.Cloth; h.pouch=x.Pouch; h.light=x.Light; x.Lived.CopyTo(h.Lived,0); foreach(var id in x.Refused) h.Closed[id]=""; foreach(var id in x.Ripe) h.Ripe.Add(id); foreach(var (id,why) in x.Closed) h.Closed[id]=why; h.Gone=x.Gone; if(x.Name!="") h.Name=x.Name; h.Awake=x.Awake; h.Rare=x.Rare; h.Fed=x.Fed; h.HeirId=x.HeirId; h.Aim=x.Aim; h.Project=x.Project; h.Refresh();
            h.P=V(x.P); h.Swimming=Phase<2; h.P.Y=Math.Max(h.P.Y,Land.Ground(h.P)+h.Fig.Stand*h.Size); h.Snap(); if(Phase>=3) h.Zoom=2;
        }
        foreach(var p in s.Pack)
        {
            var kind=p.Kind<0?Kin:Kinds[p.Kind];
            Beasts.Add(new(this,kind,p.Adult,V(p.P),p.Plan,p.Gene){Friend=Heroes.Find(h=>!h.Gone)??Heroes[0],Own=p.Kind<0,Name=p.Name,Hp=Math.Max(.05f,p.Hp),Food=p.Food,Loyalty=p.Loyalty,Age=p.Age,Xp=p.Xp,Stars=p.Stars,Order=(Order)p.Order,Post=V(p.Post),Bag=p.Bag});
        }
        foreach(var x in s.Sites) { var site=Raise(x.Id,V(x.P),x.Turn); site.Hp=x.Hp; site.Fuel=x.Fuel; site.Timer=x.Timer; if(x.Store!=null) site.Store=x.Store; }
        foreach(var e in s.Eggs) { var egg=Clutchling(V(e.P),e.Gene,e.Plan,e.Full); egg.Time=e.Time; egg.Hp=e.Hp; }
        foreach(var d in s.Drops) { Spill(d.S,V(d.P),Vector3.Zero,1); Drops[^1].Life=d.Life; }
        ScatterShards(); if(s.Version==3) Adopt();
        if(Phase==0) { if(!Known.Contains("machoire")) Drop("machoire",new(Terrain.Birth.X+3.4f,Plane,Terrain.Birth.Y-3),true); if(!Known.Contains("nageoire")) Drop("nageoire",new(Terrain.Birth.X-5.5f,Plane,Terrain.Birth.Y-2.4f),true); }
        Card=(Stages[Phase].Name,"La lignée reprend là où tu l’avais laissée.",4,4);
    }
    // Une lignée de la 3.0 n’avait ni héritier désigné, ni étapes. On déduit ce qu’elle a déjà prouvé.
    void Adopt()
    {
        Raised=Offspring.Any(b=>!b.Child)||Heroes.Any(h=>h.Gene.Generation>1); Wintered=Day>8; Passed=Heroes.Any(h=>h.Gene.Generation>1&&h.Deaths>0)||Phase>=3; Tribal=Phase==2&&Heroes.Any(h=>h.Gene.Has("cerveau")||h.Hands>=2); if(Phase>=3) Raised=Wintered=Tribal=true;
        foreach(var h in Heroes) { if(h.Stir>=1) { h.Stir=0; h.Awake=1; } foreach(var id in h.Gene.Expressed.Where(id=>!Tree.Get(id).Flaw)) foreach(var x in Tree.Shuts(id)) if(!h.Gene.Has(x)&&!h.Closed.ContainsKey(x)) h.Closed[x]=Tree.Get(id).Name; }
    }
}
