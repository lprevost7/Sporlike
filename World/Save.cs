using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Continuum;

internal sealed record TownSave(int Slot,bool Mine,Design Plan,float X,float Z,int Level,int Focus,int[] Stock,float Mood,bool Rallied,bool Conquered,int People,List<float[]> Houses,List<Design> Guests);
internal sealed record WorldSave(float Air,float Sea,float Life,bool Allied,bool Seen,bool Settled);
internal sealed record KindSave(Design D,bool Known,int Bond,float X,float Y,float Z,float Base);
internal sealed class Snapshot
{
    public int Version { get; set; }=1;
    public int Phase { get; set; }
    public int Dna { get; set; }
    public int Children { get; set; }
    public float Growth { get; set; }
    public float Clock { get; set; }
    public float[] Legacy { get; set; }=new float[3];
    public float[] Nest { get; set; }=new float[3];
    public float[] Place { get; set; }=new float[3];
    public List<string> Known { get; set; }=new();
    public List<Design> Heroes { get; set; }=new();
    public Design ShipPlan { get; set; }=Design.Skiff();
    public bool ShipDrawn { get; set; }
    public bool Won { get; set; }
    public List<KindSave> Kinds { get; set; }=new();
    public List<TownSave> Towns { get; set; }=new();
    public List<WorldSave> Worlds { get; set; }=new();
    public List<int> Pack { get; set; }=new();   // identifiant d’espèce, −1 pour les petits de la lignée
}

public partial class Game
{
    internal static bool HasSave=>File.Exists(SavePath);
    static float[] A(Vector3 v)=>new[]{v.X,v.Y,v.Z};
    static Vector3 V(float[] a)=>new(a[0],a[1],a[2]);
    internal Snapshot Capture()=>new() {
        Phase=Phase,Dna=Dna,Children=Children,Growth=Growth,Clock=clock,Legacy=Legacy.ToArray(),Nest=A(Nest),
        Place=A(Heroes[0].Craft!=null?Home!.Pad+Vector3.Back*7:Heroes[0].P),Known=Known.ToList(),Heroes=Heroes.Select(h=>h.Plan).ToList(),
        ShipPlan=ShipPlan,ShipDrawn=ShipDrawn,Won=Space.Won,
        Kinds=Kinds.Select(k=>new KindSave(k.D,k.Known,k.Bond,k.Nest.X,k.Nest.Y,k.Nest.Z,k.Base)).ToList(),
        Towns=Towns.Select((t,i)=>new TownSave(i,t.Mine,t.Plan,t.P.X,t.P.Z,t.Level,t.Focus,t.Stock.ToArray(),t.Mood,t.Rallied,t.Conquered,t.People.Count(f=>Guest(f)==null),
            t.Houses.Where(h=>h.Kind!=7).Select(h=>new[]{h.Kind,h.P.X,h.P.Z,h.Turn,h.Done}).ToList(),t.People.Select(Guest).Where(d=>d!=null).ToList()!)).ToList(),
        Worlds=Space.Worlds.Select(w=>new WorldSave(w.Air,w.Sea,w.Life,w.Allied,w.Seen,w.Settled)).ToList(),
        Pack=Pack.Select(b=>b.Own?-1:b.Kind.Id).ToList() };
    Design? Guest(Folk f)=>Kinds.Find(k=>k.D==f.Fig.Plan)?.D;

    internal bool Save()
    {
        try
        {
            File.WriteAllText(SavePath+".tmp",JsonSerializer.Serialize(Capture()));
            File.Move(SavePath+".tmp",SavePath,true);
            return true;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { GD.PushWarning(e.Message); return false; }
    }
    internal bool Load()
    {
        try
        {
            var s=JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(SavePath));
            if(s==null || s.Version!=1 || (uint)s.Phase>5 || s.Heroes.Count is <1 or >2 || !s.Heroes.All(d=>d.Valid()) || !s.ShipPlan.Valid() || s.Kinds.Count!=18 || !s.Kinds.All(k=>k.D.Valid())
                || s.Worlds.Count!=6 || s.Legacy.Length!=3 || s.Nest.Length!=3 || s.Place.Length!=3 || s.Towns.Count<2 || s.Towns.Any(t=>t.Stock.Length!=Town.Goods || !t.Plan.Valid() || t.Level is <1 or >5)
                || s.Phase>=3 && !s.Towns.Any(t=>t.Mine)) throw new JsonException("Partie illisible");
            Restore(s);
            return true;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or NullReferenceException) { GD.PushWarning(e.Message); return false; }
    }
    internal void Restore(Snapshot s)
    {
        Clear();
        R=new(Random.Shared.Next());
        Phase=s.Phase; Dna=s.Dna; Children=s.Children; Growth=s.Growth; clock=s.Clock; Passage=0; Grace=8;
        Size=Mathf.Lerp(Stages[Phase].From,Stages[Phase].To,Math.Min(1,Growth));
        s.Legacy.CopyTo(Legacy,0); Nest=V(s.Nest); ShipPlan=s.ShipPlan; ShipDrawn=s.ShipDrawn; Plane=Terrain.Sea(0,0)-4.6f;
        foreach(var id in s.Known) Known.Add(id);
        for(int i=0;i<18;i++)
        {
            var k=s.Kinds[i];
            Kinds.Add(new(){Id=i,D=k.D,Known=k.Known,Bond=k.Bond,Nest=new(k.X,k.Y,k.Z),Base=k.Base,Land=i>=10,Hunter=i<10?i%5==2||i==5||i==8:i is 11 or 15 or 17,Giant=i==17});
        }
        foreach(var t in s.Towns)
        {
            var town=new Town(this,t.Plan,Land.On(t.X,t.Z),t.Mine,t.Plan.Name){Mood=t.Mood,Rallied=t.Rallied,Conquered=t.Conquered,Focus=t.Focus};
            Towns.Add(town); if(t.Mine) Home=town;
            t.Stock.CopyTo(town.Stock,0);
            town.Level=t.Level;
            foreach(var h in t.Houses) if(h.Length==5 && h[0] is >=0 and <7) town.Place((int)h[0],new(h[1],0,h[2]),h[3],Math.Max(.01f,h[4]));
            town.SetLevel(t.Level);
            for(int i=0;i<t.People;i++) town.Join(town.P+new Vector3(F(-6,6),0,F(3,7)));
            foreach(var g in t.Guests) { var own=Kinds.Find(k=>JsonSerializer.Serialize(k.D)==JsonSerializer.Serialize(g))?.D; town.Join(town.P+new Vector3(F(-6,6),0,F(3,7)),own??g); }
        }
        for(int i=0;i<6;i++) { var w=Space.Worlds[i]; var x=s.Worlds[i]; w.Air=x.Air; w.Sea=x.Sea; w.Life=x.Life; w.Allied=x.Allied; w.Seen=x.Seen; w.Settled=x.Settled; }
        Space.Won=s.Won; Space.Restore();
        foreach(var d in s.Heroes) Enlist(d);
        for(int i=0;i<Heroes.Count;i++) { Heroes[i].P=V(s.Place)+new Vector3(i*Size*2,0,0); Heroes[i].Swimming=Phase<2; Heroes[i].P.Y=Math.Max(Heroes[i].P.Y,Land.Ground(Heroes[i].P)+Heroes[i].Fig.Stand*Size); if(Phase>=3) Heroes[i].Zoom=2; }
        foreach(int id in s.Pack.Take(8))
        {
            var kind=Kinds[id<0?10:Math.Clamp(id,10,17)];
            Beasts.Add(new(this,kind,id<0?Size*.72f:kind.Base,Heroes[0].P+new Vector3(F(-2,2),0,F(1,3)),id<0?Heroes[0].Plan.Copy():null){Friend=Heroes[0],Own=id<0});
        }
        ScatterShards();
        if(Phase==0) { if(!Known.Contains("machoire")) Drop("machoire",new(Terrain.Birth.X+3.4f,Plane,Terrain.Birth.Y-3),true); if(!Known.Contains("nageoire")) Drop("nageoire",new(Terrain.Birth.X-5.5f,Plane,Terrain.Birth.Y-2.4f),true); }
        Card=(Stages[Phase].Name,"La lignée reprend là où tu l’avais laissée.",4,4);
    }
}
