using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class Drop { public Stack S=null!; public Vector3 P,V; public float Life=600,Wait; public MeshInstance3D Node=null!; public bool Still; }
internal sealed class Site
{
    public string Id=""; public Vector3 P; public float Turn,Hp=1,Fuel,Timer; public Kit? Store;
    public Node3D Node=null!; public Node3D? Flame;
}
internal sealed class Egg { public Vector3 P; public Genes Gene=null!; public Design Plan=null!; public float Time,Full,Hp=1; public Node3D Node=null!; }

// Ce que le joueur pose, fabrique et transmet : camp, objets, œufs, mutations, succession.
public partial class Game
{
    internal readonly List<Drop> Drops=new();
    internal readonly List<Site> Sites=new();
    internal readonly List<Egg> Eggs=new();
    internal readonly HashSet<string> Seen=new();      // objets déjà ramassés
    internal readonly HashSet<string> Recipes=new();   // recettes connues dans cette partie
    internal readonly HashSet<int> Affine=new(){1};    // familles d’espèces compatibles
    internal Codex Codex=Codex.Load();
    internal Species Kin=null!;
    internal int GeneId=1,Clutch=3;
    internal Vector3? CampAt=>Home?.P ?? Sites.Where(s=>s.Id is "feu" or "abri" or "coffre" or "nid").Select(s=>(Vector3?)s.P).FirstOrDefault();

    // ---- Objets au sol -------------------------------------------------------
    internal void Spill(Stack s,Vector3 p)=>Spill(s,p,new(F(-1.6f,1.6f),F(2,3.6f),F(-1.6f,1.6f)),.5f);
    internal void Spill(Stack s,Vector3 p,Vector3 v,float wait)
    {
        if(Drops.Count>170) { Drops[0].Node.QueueFree(); Drops.RemoveAt(0); }
        var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f);
        var node=new MeshInstance3D{Mesh=Models.Of(s.Id),MaterialOverride=m,Scale=Vector3.One*(Goods.Get(s.Id).Kind==ItemKind.Tool?.8f:1.05f)}; AddChild(node);
        Drops.Add(new(){S=s,P=p,V=v,Wait=wait,Node=node});
    }
    void Change(Drop d,string id) { d.S.Id=id; d.Node.Mesh=Models.Of(id); Fx.Burst(d.P,new("ffb36b"),6,.09f,1.5f); }
    void Litter(float dt)
    {
        for(int i=Drops.Count-1;i>=0;i--)
        {
            var d=Drops[i]; d.Life-=dt; d.Wait-=dt;
            if(!d.Still)
            {
                d.V.Y-=11*dt; d.P+=d.V*dt; float floor=Land.Ground(d.P),sea=Terrain.Sea(d.P);
                if(sea>floor && d.P.Y<sea) { d.V*=MathF.Exp(-4*dt); d.V.Y+=17*dt; d.P.Y=Math.Min(d.P.Y,sea); if(d.V.Length()<.3f) { d.P.Y=sea-.05f; d.Still=true; } }
                else if(d.P.Y<floor) { d.P.Y=floor; if(d.V.Length()<2.5f) d.Still=true; d.V=new(d.V.X*.4f,Math.Abs(d.V.Y)*.3f,d.V.Z*.4f); }
            }
            float bob=d.Still?.06f+.05f*Mathf.Sin(Time*2.4f+i):0; d.Node.Position=d.P+Vector3.Up*bob; d.Node.Rotation=new(0,Time*.8f+i,0);
            if(d.Life<=0 || Land.Lava(d.P)&&d.Still) { d.Node.QueueFree(); Drops.RemoveAt(i); continue; }
            if(d.Wait>0) continue;
            var h=Nearest(d.P); if(h.Craft!=null || h.Gone || h.Asleep || Phase<2) continue;
            float gap=h.P.DistanceTo(d.P); if(gap>h.Size*.9f+.7f) continue;
            int left=h.Bag.Put(d.S); if(left==d.S.N) { if(h.Hint=="") h.Say($"Sac plein. {Goods.Get(d.S.Id).Name} reste au sol.",1.6f); d.Wait=1.2f; continue; }
            Found(d.S.Id); Float(d.P+Vector3.Up*.6f,$"+{d.S.N-left} {Goods.Get(d.S.Id).Name.ToLowerInvariant()}",new Color(Goods.Get(d.S.Id).Color).Lightened(.25f)); Sound.Play("eat",1.7f,-9);
            if(left>0) { d.S.N=left; d.Wait=1; } else { d.Node.QueueFree(); Drops.RemoveAt(i); }
        }
    }
    internal void Found(string id)
    {
        if(!Seen.Add(id)) return;
        Codex.Items.Add(id); foreach(var h in Heroes) h.Fork=Math.Min(1,h.Fork+.012f);
        // Une recette se devine quand on a eu tous ses ingrédients en patte. Un cerveau développé en devine une d’avance.
        bool clever=Heroes.Any(h=>h.Gene.Has("cerveau")); int fresh=0;
        foreach(var r in Goods.Recipes) if(!Recipes.Contains(r.Out) && r.In.Count(x=>!Seen.Contains(x.Id))<=(clever?1:0) && r.In.Any(x=>Seen.Contains(x.Id))) { Recipes.Add(r.Out); Codex.Recipes.Add(r.Out); fresh++; }
        if(fresh>0) { Sound.Play("found",1.25f,-4); foreach(var h in Heroes) h.Say(fresh==1?$"Nouvelle idée : {Goods.Get(Recipes.Last()).Name}. ({h.Pad.Name(Act.Panel)})":$"{fresh} nouvelles recettes. ({h.Pad.Name(Act.Panel)})",3.5f); }
    }

    // ---- Récolte ---------------------------------------------------------------
    internal bool Harvest(Hero h,float range)
    {
        if(Home!=null)
            foreach(var x in Home.Houses)
                if(!x.Ready && x.P.DistanceTo(h.P)<range+Town.Plans[x.Kind].Radius)
                { Home.Raise(x,.09f+.012f*h.Body.Work); Sound.Play("chop",1.4f); Fx.Burst(x.P+Vector3.Up*F(.5f,2),new("e8c892"),6,.09f,3); return true; }
        if(Phase<1) return false;
        Prop? best=null; float gap=range+1.1f;
        foreach(var p in Land.Near(h.P,gap+1))
        {
            if(Harvests.Of(p.Kind)==null || Phase<2 && p.Kind!=PropKind.Bush) continue;
            var to=new Vector3(p.P.X-h.P.X,0,p.P.Z-h.P.Z); float d=to.Length();
            if(p.P.Y>h.P.Y+3 || p.P.Y<h.P.Y-3-(p.Kind==PropKind.Kelp?5:0)) continue;
            if(d<gap && (d<1.2f || h.Front.Dot(to/d)>.1f)) { gap=d; best=p; }
        }
        if(best==null) return false;
        var y=Harvests.Of(best.Kind)!; bool pick=y.Pick>0; var (tool,tier)=y.Pick+y.Axe>0?h.Best(pick):(null,1);
        int need=pick?y.Pick:y.Axe;
        Land.Shake(best,F(-.09f,.09f)); var color=new Color(Goods.Get(y.Drops[0].Id).Color);
        if(tier<need)
        {
            Sound.Play("bad",1.5f,-8); if(h.Hint=="") h.Say(pick?need switch { 1=>"Trop dur à mains nues. Il faut une pioche, une mâchoire broyeuse ou des griffes fouisseuses.",2=>"Il faut une pioche de pierre, ou un corps fait pour broyer.",3=>"Il faut une pioche de cuivre.",_=>"Il faut une pioche d’acier." }:"Il faut une hache, une pince ou des griffes.",3);
            return true;
        }
        if(best.Kind is PropKind.Bush or PropKind.Shroom or PropKind.Amanita or PropKind.Nightshade or PropKind.Root or PropKind.FrostBush or PropKind.Pepper or PropKind.Reed or PropKind.Shells or PropKind.Glowcap) h.Fig.Nibble=1;
        Sound.Play("chop",pick?1.6f:1); Fx.Burst(best.P+Vector3.Up*Math.Min(1.4f,h.Size*.6f),color,7,.08f,3,.7f,-9);
        int power=1+Math.Max(0,tier-need)+(tool!=null?1:0)+(int)(h.Body.Work*.18f)+(pick?(int)(h.M.Dig*.7f+h.Body.Dig*.4f):0);
        if(tool!=null) h.Spend(tool,1); if(pick && h.Gene.Has("broyeur") && h.Gene.Practice("broyeur",.02f)) h.Master("broyeur");
        best.Hits+=power; h.Live(Drive.Craft,.12f);
        if(best.Hits<y.Hits) return true;
        foreach(var (id,a,b,chance) in y.Drops) if(R.NextSingle()<chance) { int n=R.Next(a,b+1); for(int i=0;i<n;i++) Spill(new(){Id=id},best.P+Vector3.Up*(.5f+i*.2f),new(F(-1.5f,1.5f),F(2.2f,3.4f),F(-1.5f,1.5f)),.35f); }
        if(best.Kind==PropKind.Kapok) h.Live(Drive.Climb,1); if(best.Kind==PropKind.Shard) h.Live(Drive.Crystal,2.5f);
        Fx.Burst(best.P+Vector3.Up,color,18,.14f,4,.9f,-9); Land.Fell(best,y.Regrow);
        return true;
    }
    // Sous terre, les parois se creusent comme dans un jeu de blocs.
    internal bool Mine(Hero h)
    {
        if(!Terrain.Below(h.P)) return false;
        var at=h.P+h.Front*(h.Size*.7f+1.6f); if(Land.Open(at.X,at.Z)) return false;
        var (tool,tier)=h.Best(true); float dig=tier*.8f+h.M.Dig+h.Body.Dig*.8f;
        if(dig<.8f) { h.Say("La roche tient bon. Il faut une pioche ou un corps fait pour creuser.",3); Sound.Play("bad",1.5f,-8); return true; }
        bore+=dig*.32f; Sound.Play("chop",1.8f); Fx.Burst(at with { Y=h.P.Y+h.Size*.3f },new("8a8290"),9,.1f,3,.7f,-9); if(tool!=null) h.Spend(tool,1); h.Live(Drive.Dig,1.1f); if(h.Gene.Practice("fouisseur",.02f)) h.Master("fouisseur");
        if(bore<1) return true; bore=0;
        int n=Land.Dig(at,2.5f+Math.Min(1.4f,dig*.2f)); Shudder(at,.18f);
        for(int i=0;i<Math.Min(2,n);i++) { float roll=R.NextSingle(); bool deep=Land.Deep(at.X,at.Z); Spill(new(){Id=roll<(deep?.10f:.04f)?"fer":roll<(deep?.16f:.12f)?"cuivre":roll<(deep?.2f:.13f)?"cristal":roll<.24f?"silex":"pierre"},h.P+h.Front*h.Size); }
        return true;
    }
    float bore;
    internal void Descend(Hero h,Gateway g)
    {
        bool down=!Terrain.Below(h.P); h.P=down?g.Down+Vector3.Up*(h.Fig.Stand*h.Size+.1f):Land.Lay(g.Top)+h.Front*3.4f; if(!down) h.P.Y=Land.Ground(h.P)+h.Fig.Stand*h.Size; h.V=Vector3.Zero; h.Snap(); Sound.Play("dash",.5f,3); Grace=Math.Max(Grace,3);
        foreach(var b in Pack) if(b.Friend==h && b.Order is Order.Follow or Order.Regroup) { b.P=h.P+new Vector3(F(-2,2),.5f,F(-2,2)); b.V=Vector3.Zero; }
    }

    // ---- Constructions du camp ----------------------------------------------------
    static readonly Dictionary<string,float> bulk=new(){["feu"]=1,["table"]=1.1f,["four"]=1.2f,["mortier"]=.8f,["abri"]=2.3f,["nid"]=1.3f,["coffre"]=.8f,["mur"]=1.5f,["piege"]=1,["semis"]=1.8f,["totem"]=1.8f};
    internal string Refuse(string id,Vector3 at)
    {
        if(Land.Ground(at)<Terrain.Sea(at)+.25f) return "Terrain inondé";
        if(Land.Lava(at)) return "Dans la lave, vraiment ?";
        if(Land.Normal(at).Y<.8f) return "Pente trop forte";
        if(Sites.Any(s=>s.P.DistanceTo(at)<(bulk[s.Id]+bulk[id])*.8f)) return "Emplacement occupé";
        if(id=="totem") { var no=TribeNeeds(at,Heroes[0]).Find(x=>!x.Ok); if(no.Text!=null) return no.Text; string flat=Hearth(at); if(flat!="") return flat; }
        return "";
    }
    internal Site Raise(string id,Vector3 at,float turn)
    {
        at=Land.Lay(at); var s=new Site{Id=id,P=at,Turn=turn,Node=new Node3D{Position=at,Rotation=new(0,turn,0)}}; AddChild(s.Node);
        var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); m.SetShaderParameter("tint",new Color(Heroes.Count>0?Heroes[0].Plan.Mark:"b0563a"));
        s.Node.AddChild(new MeshInstance3D{Mesh=Furniture(id),MaterialOverride=m});
        if(id=="feu") { s.Fuel=230; } if(id=="coffre") s.Store=Kit.Of(12); if(id=="semis") s.Timer=60;
        Sites.Add(s); Land.Clear(at,bulk[id]+.4f); return s;
    }
    internal static ArrayMesh Furniture(string id)
    {
        var g=new Draft(); static Vector3 V(float x,float y,float z)=>new(x,y,z); var tint=new Color(1,1,1,.25f);
        switch(id)
        {
            case "feu": for(int i=0;i<8;i++) { float a=Mathf.Tau*i/8; g.Tint=Draft.Flat(i%2==0?"8c857e":"a39b92"); g.Rock(V(Mathf.Cos(a)*.75f,.12f,Mathf.Sin(a)*.75f),V(.22f,.19f,.22f),i); } g.Tint=Draft.Flat("5d3f2a"); for(int i=0;i<4;i++) { float a=Mathf.Tau*i/4; g.Tube(new[]{V(Mathf.Cos(a)*.5f,.08f,Mathf.Sin(a)*.5f),V(0,.5f,0)},new[]{.09f,.07f},6); } break;
            case "table": g.Tint=Draft.Flat("a9793f"); g.Box(V(0,.85f,0),V(1.8f,.16f,1.1f)); g.Tint=Draft.Flat("7a5632"); foreach(float x in new[]{-.75f,.75f}) foreach(float z in new[]{-.4f,.4f}) g.Box(V(x,.4f,z),V(.14f,.8f,.14f)); g.Tint=Draft.Flat("9b958d"); g.Rock(V(-.5f,1.03f,.1f),V(.2f,.13f,.16f),4); g.Tint=Draft.Flat("d9dee4"); g.Box(V(.4f,.97f,0),V(.5f,.05f,.1f),new Basis(Vector3.Up,.5f)); break;
            case "four": g.Tint=Draft.Flat("8a8078"); g.Drum(V(0,-.2f,0),1.5f,1,.75f,9); g.Tint=Draft.Flat("6d655f"); g.Drum(V(0,1.2f,0),.8f,.38f,.3f,8); g.Tint=Draft.Glow("ff8a3d"); g.Ball(V(0,.45f,.78f),V(.34f,.3f,.16f),10); break;
            case "mortier": g.Tint=Draft.Flat("b9b2a8"); g.Drum(V(0,0,0),.55f,.3f,.45f,12); g.Tint=Draft.Flat("7ff0a8"); g.Ball(V(0,.53f,0),V(.38f,.06f,.38f),12); g.Tint=Draft.Flat("8f877c"); g.Tube(new[]{V(.1f,.5f,0),V(.42f,1.05f,.1f)},new[]{.1f,.06f},8); break;
            case "abri": g.Tint=Draft.Flat("7a5632"); foreach(float z in new[]{-1.5f,1.5f}) { g.Tube(new[]{V(-1.5f,0,z),V(0,2.6f,z)},new[]{.1f,.08f},6); g.Tube(new[]{V(1.5f,0,z),V(0,2.6f,z)},new[]{.1f,.08f},6); } g.Tube(new[]{V(0,2.55f,-1.7f),V(0,2.55f,1.7f)},new[]{.09f,.09f},6); for(int k=-1;k<=1;k+=2) for(int i=0;i<6;i++) { g.Tint=Draft.Flat(i%2==0?"8fa050":"7a8c44"); float t=i/6f,u=(i+1.25f)/6f; g.Sheet(new[]{V(k*1.6f*(1-t),2.62f*t,-1.6f),V(k*1.6f*(1-t),2.62f*t,0),V(k*1.6f*(1-t),2.62f*t,1.6f)},new[]{V(k*1.6f*(1-u)-k*.08f,Math.Min(2.66f,2.62f*u),-1.6f),V(k*1.6f*(1-u)-k*.08f,Math.Min(2.66f,2.62f*u),0),V(k*1.6f*(1-u)-k*.08f,Math.Min(2.66f,2.62f*u),1.6f)},0,0,1); } g.Tint=Draft.Flat("c9a86a"); g.Drum(V(0,-.1f,0),.16f,1.1f,1.05f,12); break;
            case "nid": for(int i=0;i<22;i++) { float a=i*2.4f; g.Tint=Draft.Flat(i%3==0?"c9a86a":i%3==1?"a8874c":"dcc28a"); g.Tube(new[]{V(Mathf.Cos(a)*1.05f,.1f+.14f*(i%3),Mathf.Sin(a)*1.05f),V(Mathf.Cos(a+.8f)*1,.18f+.13f*(i%3),Mathf.Sin(a+.8f)*1)},new[]{.07f,.04f},5); } g.Tint=Draft.Flat("e6d3a0"); g.Drum(V(0,-.05f,0),.14f,.95f,.85f,14); break;
            case "coffre": g.Tint=Draft.Flat("9a6b3f"); g.Box(V(0,.38f,0),V(1.2f,.7f,.8f)); g.Tint=Draft.Flat("7a5230"); g.Tube(new[]{V(-.6f,.74f,0),V(.6f,.74f,0)},new[]{.4f,.4f},12); g.Tint=Draft.Flat("e0b765"); g.Box(V(0,.62f,.42f),V(.2f,.24f,.08f)); foreach(float x in new[]{-.45f,.45f}) g.Box(V(x,.4f,0),V(.09f,.78f,.86f)); break;
            case "mur": for(int i=0;i<6;i++) { g.Tint=Draft.Flat(i%2==0?"8a6238":"775330"); float x=-1.25f+i*.5f; g.Tube(new[]{V(x,-.4f,0),V(x,1.7f+.12f*(i%3),0)},new[]{.24f,.2f},7); g.Drum(V(x,1.75f+.12f*(i%3),0),.45f,.2f,.01f,7); } break;
            case "piege": g.Tint=Draft.Flat("5d3f2a"); g.Drum(V(0,-.1f,0),.14f,.95f,.9f,12); g.Tint=Draft.Flat("efe6cf"); for(int i=0;i<12;i++) { float a=i*2.4f,d=.22f*Mathf.Sqrt(i); g.Tube(new[]{V(Mathf.Cos(a)*d,0,Mathf.Sin(a)*d),V(Mathf.Cos(a)*d*1.05f,.5f,Mathf.Sin(a)*d*1.05f)},new[]{.05f,.004f},5); } break;
            case "semis": g.Tint=Draft.Flat("6d4a30"); g.Box(V(0,.06f,0),V(2.8f,.24f,2.2f)); g.Tint=Draft.Flat("8a6238"); foreach(float z in new[]{-1.15f,1.15f}) g.Box(V(0,.14f,z),V(3,.32f,.12f)); foreach(float x in new[]{-1.45f,1.45f}) g.Box(V(x,.14f,0),V(.12f,.32f,2.3f)); for(int i=0;i<3;i++) for(int j=0;j<4;j++) { g.Tint=Draft.Flat((i+j)%2==0?"7fb544":"94c956"); g.Drum(V(-1+j*.68f,.16f,-.65f+i*.65f),.42f,.18f,.01f,5); } break;
            case "totem": Models.Totem(g,1); break;
        }
        return g.Mesh();
    }
    internal void Wall(ref Vector3 p,float girth,bool friend)
    {
        foreach(var s in Sites)
        {
            float r=s.Id switch { "mur"=>1.35f,"totem"=>.7f,"four"=>.9f,"table"=>.8f,_=>0 }; if(r==0 || s.P.DistanceTo(p)>r+girth) continue;
            float x=p.X-s.P.X,z=p.Z-s.P.Z,d=Mathf.Sqrt(x*x+z*z); r+=girth*.2f; if(d>=r || d<.01f) continue; p.X=s.P.X+x/d*r; p.Z=s.P.Z+z/d*r;
        }
    }
    void Hold(float dt)
    {
        for(int i=Sites.Count-1;i>=0;i--)
        {
            var s=Sites[i];
            if(s.Id is "feu" or "four")
            {
                bool dry=Sites.Any(x=>x.Id=="abri"&&x.P.DistanceTo(s.P)<6); if(s.Fuel>0) s.Fuel-=dt*(!Terrain.Below(s.P)&&!dry&&Weather is "pluie" or "orage" or "blizzard"?2.6f:1)*(s.Id=="four"?.5f:1);
                bool lit=s.Fuel>0; if(lit&&s.Flame==null) { s.Flame=Fx.Flame(s.Id=="feu"?.75f:.35f); s.Flame.Position=Vector3.Up*(s.Id=="feu"?.3f:.5f)+(s.Id=="four"?Vector3.Back*.8f:Vector3.Zero); s.Node.AddChild(s.Flame); } else if(!lit&&s.Flame!=null) { s.Flame.QueueFree(); s.Flame=null; }
            }
            if(s.Id=="semis" && s.Timer>0) s.Timer-=dt*(Season==3?.2f:1)/(DayLength/60);
            if(s.Id=="piege") foreach(var b in Beasts) if(b.Friend==null&&!b.Backdrop&&b.P.DistanceTo(s.P)<1.1f+b.Size*.3f) { b.Hurt(17*MathF.Pow(b.Size,.8f),s.P,Heroes[0]); b.Afflict(Ill.Bleed,8); s.Hp-=.12f; Sound.Play("hit",.7f); break; }
            if(s.Hp<=0) { Fx.Burst(s.P,new("8a6238"),14,.12f,3); s.Node.QueueFree(); Sites.RemoveAt(i); }
        }
    }

    // ---- Fabrication -------------------------------------------------------------
    internal bool Nearby(Hero h,Bench b)=>b switch {
        Bench.None=>true,
        Bench.Table=>Sites.Any(s=>s.Id=="table"&&s.P.DistanceTo(h.P)<6),
        Bench.Fire=>h.Gene.Has("feu")||h.Gene.Has("braise")||Sites.Any(s=>s.Id is "feu" or "four"&&s.Fuel>0&&s.P.DistanceTo(h.P)<6)||Home!=null&&Home.P.DistanceTo(h.P)<Home.Radius+4,
        Bench.Furnace=>h.Gene.Has("braise")||h.Gene.Has("feu")&&h.Gene.Has("lithophage")||Sites.Any(s=>s.Id=="four"&&s.P.DistanceTo(h.P)<6)||Home!=null&&Home.Houses.Any(x=>x.Kind==5&&x.Ready&&x.P.DistanceTo(h.P)<7),
        _=>Sites.Any(s=>s.Id=="mortier"&&s.P.DistanceTo(h.P)<6) };
    internal int Stocked(Hero h,string id)=>h.Bag.Count(id)+Sites.Where(s=>s.Store!=null&&s.P.DistanceTo(h.P)<10).Sum(s=>s.Store!.Count(id));
    internal string Blocked(Hero h,Recipe r)
    {
        if(h.Hands<r.Hands) return r.Hands switch { 1=>"Il faut des bras",2=>"Il faut une vraie main (Doigts opposables)",_=>"Il faut une main habile (Dextérité)" };
        if(!Nearby(h,r.At)) return $"À faire près : {Goods.Benches[(int)r.At].ToLowerInvariant()}";
        foreach(var (id,n) in r.In) if(Stocked(h,id)<n) return $"Il manque {n-Stocked(h,id)} {Goods.Get(id).Name.ToLowerInvariant()}";
        return "";
    }
    internal bool Craft(Hero h,Recipe r)
    {
        if(!Recipes.Contains(r.Out) || Blocked(h,r)!="") { Sound.Play("bad"); return false; }
        foreach(var (id,n) in r.In) { int left=h.Bag.Take(id,n); foreach(var s in Sites) if(left>0&&s.Store!=null&&s.P.DistanceTo(h.P)<10) left=s.Store.Take(id,left); }
        var it=Goods.Get(r.Out); int q=1;
        if(it.Wear>0 || it.Edible) { float skill=h.Hands*.36f+h.M.Craft*.38f+h.Body.Work*.05f+Math.Min(.7f,Legacy[2]*.012f)+R.NextSingle()*.95f-(h.Dozy?.4f:0); q=skill<1?1:skill<1.95f?2:skill<2.9f?3:4; }
        h.Give(r.Out,r.Count,q); h.Fig.Reach=1; h.Live(Drive.Craft,it.Stack==1||it.Kind==ItemKind.Build?5:2.2f); Legacy[2]+=.35f; h.Fork=Math.Min(1,h.Fork+.012f);
        if(h.Gene.Practice("doigts",.05f)) h.Master("doigts"); if(h.Gene.Practice("dexterite",.05f)) h.Master("dexterite"); if(h.Gene.Practice("cerveau",.03f)) h.Master("cerveau");
        Sound.Play("chop",1.2f); Sound.Play("found",1.5f,-7); Fx.Burst(h.P+h.Front*h.Size*.7f,new("ffe0a0"),12,.07f,2,.7f,-3); if(q==4) Announce("Chef-d’œuvre",$"{it.Name} exceptionnelle. Elle durera bien plus longtemps.",3);
        return true;
    }

    // ---- Pose d’un objet du sac ------------------------------------------------------
    MeshInstance3D? ghost; ShaderMaterial? ghostSkin; string ghostId=""; Hero? ghostOwner; float ghostTurn;
    internal void EndGhost(Hero h) { if(ghostOwner!=h) return; ghost?.QueueFree(); ghost=null; ghostId=""; ghostOwner=null; }
    bool Setting(Hero h,float dt)
    {
        if(h.Placing<0) return false;
        if((uint)h.Placing>=h.Bag.Slots.Count || h.Bag.Slots[h.Placing] is not {} s || Goods.Get(s.Id).Place=="" || ghostOwner!=null&&ghostOwner!=h) { h.Stow(); return true; }
        var pad=h.Pad; string id=Goods.Get(s.Id).Place; ghostOwner=h;
        if(ghost==null) { ghostSkin=Terrain.Material("solid"); ghostSkin.SetShaderParameter("ghost",1f); ghostSkin.SetShaderParameter("top",1000f); ghost=new(){MaterialOverride=ghostSkin}; AddChild(ghost); ghostTurn=0; }
        if(ghostId!=id) { ghostId=id; ghost.Mesh=Furniture(id); }
        if(pad.Held(Act.Use)) ghostTurn+=dt*2.2f;
        var at=Land.Lay(h.P+h.Front*(h.Size*.8f+bulk[id]+.4f)); ghost.Position=at; ghost.Rotation=new(0,h.Heading+ghostTurn,0);
        string no=Refuse(id,at); ghostSkin!.SetShaderParameter("bad",no==""?0f:1f);
        h.Prompt=no==""?$"{pad.Name(Act.Attack)}  Poser     {pad.Name(Act.Use)}  Tourner     {pad.Name(Act.Item)}  Ranger":$"{no}     {pad.Name(Act.Item)}  Ranger";
        if(pad.Hit(Act.Item) || pad.Hit(Act.Build)) { h.Stow(); pad.Swallow(); return true; }
        if(!pad.Hit(Act.Attack)) return true;
        if(no!="") { Sound.Play("bad"); return true; }
        float turn=h.Heading+ghostTurn; h.Bag.One(h.Placing); h.Stow(); pad.Swallow();
        if(id=="totem") { Found(at,h); return true; }
        Raise(id,at,turn); Sound.Play("chop",.8f,3); Fx.Burst(at+Vector3.Up*.4f,new("d8c094"),18,.13f,3.6f,.9f,-5); if(id is "nid" or "feu" or "abri") Nest=at+Vector3.Up*h.Size;
        return true;
    }

    // ---- Interactions du camp ----------------------------------------------------------
    internal Site? OpenChest;
    bool Hearthside(Hero h)
    {
        var pad=h.Pad; string use=pad.Name(Act.Use);
        foreach(var g in Land.Gates)
        {
            bool below=Terrain.Below(h.P); if((below?g.Down:g.Top).DistanceTo(h.P)>3.4f+h.Size) continue;
            h.Prompt=below?$"{use}  Remonter à la surface":$"{use}  Descendre dans les grottes"+(h.Light<=0&&h.M.Night<.3f?"  (noir complet)":""); if(pad.Hit(Act.Use)) Descend(h,g); return true;
        }
        var s=Sites.Where(s=>s.P.DistanceTo(h.P)<bulk[s.Id]+h.Size*.7f+.9f && s.Id is not ("mur" or "piege" or "mortier" or "table")).OrderBy(s=>s.P.DistanceTo(h.P)).FirstOrDefault();
        if(s==null) return false;
        switch(s.Id)
        {
            case "feu": case "four":
            {
                string fuel=h.Bag.Count("charbon")>0?"charbon":h.Bag.Count("bois")>0?"bois":""; if(s.Fuel>320 || fuel=="" && !h.Gene.Has("feu")) { if(s.Id=="feu") { h.Prompt=s.Fuel<=0?"Feu éteint : il faut du bois":$"Feu : {s.Fuel:0} s     {pad.Name(Act.Panel)}  Cuisiner"; return false; } return false; }
                h.Prompt=$"{use}  Alimenter ({s.Fuel:0} s)     {pad.Name(Act.Panel)}  {(s.Id=="feu"?"Cuisiner":"Fondre")}"; if(!pad.Hit(Act.Use)) return false;
                if(fuel!="") h.Bag.Take(fuel,1); s.Fuel=Math.Max(0,s.Fuel)+(fuel=="charbon"?150:fuel=="bois"?75:90); Sound.Play("grow",1.7f,-6); return true;
            }
            case "coffre": h.Prompt=$"{use}  Ouvrir le coffre"; if(pad.Hit(Act.Use)) { OpenChest=s; OpenPanel(h,0); } return true;
            case "semis": h.Prompt=s.Timer>0?$"Pousse : {(int)Math.Ceiling(s.Timer/60*100)} %".Replace("Pousse","Encore"):$"{use}  Récolter"; if(s.Timer<=0&&pad.Hit(Act.Use)) { s.Timer=60; Spill(new(){Id="baie",N=3},s.P+Vector3.Up); Spill(new(){Id="racine",N=2},s.P+Vector3.Up); Spill(new(){Id="graine"},s.P+Vector3.Up); } return true;
            case "abri": h.Prompt=$"{use}  Dormir (fatigue {h.Fatigue:0} %)"; if(pad.Hit(Act.Use)) h.Sleep(); return true;
            case "nid":
            {
                var mate=Mate(h,s); if(mate!=null) { string no=Barrier(h,mate); h.Prompt=no==""?$"{use}  S’accoupler avec {mate.Label}":$"{mate.Label} : {no}"; if(no==""&&pad.Hit(Act.Use)) Lay(h,mate,s); return true; }
                h.Prompt=$"{use}  Dormir au nid (fatigue {h.Fatigue:0} %)"; if(pad.Hit(Act.Use)) h.Sleep(); return true;
            }
        }
        return false;
    }

    // ---- Reproduction et génétique -------------------------------------------------------
    float brood;
    Beast? Mate(Hero h,Site nest)=>Beasts.Where(b=>b.Friend!=null&&!b.Child&&b.P.DistanceTo(nest.P)<8&&b.Hp>.3f).OrderByDescending(b=>b.Loyalty).FirstOrDefault();
    internal string Barrier(Hero h,Beast b)
    {
        if(h.Gene.Has("sterile")||b.Gene.Has("sterile")) return "stérile";
        if(!b.Own && !Affine.Contains(b.Kind.Clan)) return "espèce trop éloignée, il faut un croisement intermédiaire";
        if(b.Loyalty<60) return $"pas assez de confiance ({b.Loyalty:0}/60)";
        if(h.Grown<1) return "tu es trop jeune"; if(brood>0) return $"repos encore {brood:0} s"; if(h.Food<45) return "tu as trop faim"; if(b.Food<30) return "a trop faim";
        return "";
    }
    void Lay(Hero h,Beast b,Site nest)
    {
        h.Food-=26; b.Food-=20; brood=Season==0?75:120; h.Live(Drive.Social,8); int n=h.Gene.Has("fertile")||b.Gene.Has("fertile")?2:1; bool kin=Genes.Kin(h.Gene,b.Gene);
        for(int i=0;i<n;i++) { var g=Genes.Cross(h.Gene,b.Gene,R,++GeneId,h.Lived); Clutchling(nest.P+new Vector3(F(-.4f,.4f),.25f,F(-.4f,.4f)),g,Blend(h.Plan,b.Fig.Plan,g),n==2?60:75); }
        // Un premier hybride ouvre la voie à des familles plus lointaines.
        if(!b.Own) { int c=b.Kind.Clan; Affine.Add(c); Affine.Add(c%4+1); }
        Fx.Burst(nest.P+Vector3.Up,new("ffb0cf"),24,.12f,3,1.4f,1); Sound.Play("found",.9f,2); Legacy[1]+=2;
        h.Say(kin?"Un œuf… mais vos sangs sont trop proches, gare aux défauts.":"Un œuf ! Garde-le au chaud et protège-le.",4);
    }
    internal Egg Clutchling(Vector3 p,Genes g,Design d,float time)
    {
        var draft=new Draft{Tint=Draft.Flat(d.Skin)}; draft.Ball(Vector3.Up*.36f,new(.3f,.4f,.3f),14); draft.Tint=Draft.Flat(d.Mark); for(int i=0;i<7;i++) { float a=i*2.4f,y=.2f+.05f*i; draft.Ball(new(Mathf.Cos(a)*.26f,y,Mathf.Sin(a)*.26f),new(.07f,.07f,.07f),6); }
        var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); var e=new Egg{P=p,Gene=g,Plan=d,Time=time,Full=time,Node=new MeshInstance3D{Mesh=draft.Mesh(),MaterialOverride=m,Position=p}}; AddChild(e.Node); Eggs.Add(e); return e;
    }
    void Incubate(float dt)
    {
        brood-=dt;
        for(int i=Eggs.Count-1;i>=0;i--)
        {
            var e=Eggs[i]; float t=Ambient(e.P,null); bool warm=t is >8 and <38 || FireNear(e.P,7) || Heroes.Any(h=>!h.Gone&&h.P.DistanceTo(e.P)<3.5f) || Beasts.Any(b=>b.Friend!=null&&!b.Child&&b.P.DistanceTo(e.P)<3.5f);
            if(warm) e.Time-=dt; else { e.Hp-=dt*.007f; if(R.Next(300)==0) Whisper("Un œuf prend froid."); }
            e.Node.Rotation=new(0,0,e.Time<9?.12f*Mathf.Sin(Time*16):0);
            if(e.Hp<=0) { Whisper("Un œuf est perdu."); Fx.Burst(e.P,new("fff0d0"),12,.08f,2); e.Node.QueueFree(); Eggs.RemoveAt(i); continue; }
            if(e.Time>0) continue;
            e.Node.QueueFree(); Eggs.RemoveAt(i); Hatchling(e);
        }
    }
    Beast Hatchling(Egg e)
    {
        var b=new Beast(this,Kin,Stages[2].To*.8f*Math.Clamp(1+e.Gene.Effect().Size,.6f,1.6f),e.P+Vector3.Up*.4f,e.Plan,e.Gene){Friend=Heroes.Find(h=>!h.Gone)??Heroes[0],Own=true,Age=0,Loyalty=82,Food=70,Name=Christen(),Post=e.P};
        Beasts.Add(b); Children++; Codex.BestGeneration=Math.Max(Codex.BestGeneration,e.Gene.Generation); Fx.Burst(e.P+Vector3.Up*.4f,new("fff4d8"),26,.09f,2.6f,1.2f); Sound.Play("found",1.3f,2);
        var news=e.Gene.Expressed.Where(id=>!Tree.Get(id).Flaw&&!Heroes.Any(h=>h.Gene.Has(id))).Select(id=>Tree.Get(id).Name).ToList(); var bad=e.Gene.Expressed.Where(id=>Tree.Get(id).Flaw).Select(id=>Tree.Get(id).Name).ToList();
        Announce($"{b.Name} est né",news.Count>0?$"Il exprime {string.Join(", ",news)}, que tu n’as pas.":bad.Count>0?$"Un défaut est apparu : {string.Join(", ",bad)}.":$"Génération {e.Gene.Generation}. Il deviendra adulte s’il survit.",4); foreach(var id in e.Gene.Expressed) Codex.Traits.Add(id);
        return b;
    }
    string Christen() { string[] a={"Ari","Bo","Cen","Dru","Eska","Fen","Gru","Hal","Ivo","Jor","Kel","Lou","Mir","Nok","Osk","Pim","Rha","Sol","Tek","Uma","Vey","Yun","Zed"},b={"","a","in","o","ek","is","ou","ar"}; for(int i=0;i<20;i++) { string n=a[R.Next(a.Length)]+b[R.Next(b.Length)]; if(!Beasts.Any(x=>x.Name==n)) return n; } return "Petit"; }
    // Le corps de l’enfant mélange réellement ceux des parents.
    internal Design Blend(Design a,Design b,Genes g)
    {
        if(R.Next(2)==0) (a,b)=(b,a);
        var d=a.Copy(); d.Name=Heroes[0].Plan.Name; if(R.Next(2)==0) d.Skin=b.Skin; if(R.Next(2)==0) d.Mark=b.Mark; if(R.Next(2)==0) d.Belly=b.Belly; if(R.Next(2)==0) d.Pattern=b.Pattern; d.Emblem=Heroes[0].Plan.Emblem;
        if(b.Spine.Count==d.Spine.Count) for(int i=0;i<d.Spine.Count;i++) { float k=F(.1f,.6f); d.Spine[i].R=Mathf.Lerp(d.Spine[i].R,b.Spine[i].R,k); d.Spine[i].Y=Mathf.Lerp(d.Spine[i].Y,b.Spine[i].Y,k); d.Spine[i].Z=Mathf.Lerp(d.Spine[i].Z,b.Spine[i].Z,k); }
        foreach(var group in new[]{Group.Arm,Group.Guard,Group.Charm,Group.Eye})
        {
            var theirs=b.Parts.Where(p=>Design.Info(p.Id).Group==group).Select(p=>p.Copy()).ToList(); var ours=d.Parts.Where(p=>Design.Info(p.Id).Group==group).ToList();
            if(theirs.Count==0) continue;
            if(ours.Count==0) { if(R.Next(3)>0) d.Parts.AddRange(theirs.Take(Design.MaxParts-d.Parts.Count)); } else if(R.Next(5)<2) { foreach(var p in ours) d.Parts.Remove(p); d.Parts.AddRange(theirs); }
        }
        foreach(var id in g.Expressed) if(Tree.Get(id).Parts.Length>0 && !Tree.Get(id).Parts.Any(d.Has) && d.Parts.Count<Design.MaxParts) Graft(d,Tree.Get(id).Parts[0]);
        foreach(var p in d.Parts) p.Scale=Mathf.Clamp(p.Scale*F(.9f,1.1f),.5f,2);
        if(!d.HasLegs) Graft(d,"patte"); while(d.Parts.Count>Design.MaxParts) d.Parts.RemoveAt(d.Parts.Count-1);
        return d;
    }
    // Greffe une pièce à sa place naturelle quand une mutation la fait pousser.
    internal static void Graft(Design d,string id)
    {
        var g=Design.Info(id).Group; var (u,a,k)=id switch { "toison"=>(.4f,0,1.4f),"glande"=>(.3f,Mathf.Pi,1.1f),"dard" or "balancier" or "massue" or "caudale"=>(1f,0f,1f),"plaque"=>(.5f,0f,1.1f),"epine"=>(.45f,.5f,1.2f),"corne"=>(.17f,.5f,.9f),"prisme"=>(.45f,0f,1.2f),"oreille"=>(.18f,.55f,1f),"antenne"=>(.13f,.4f,1f),"lanterne"=>(.15f,0f,.9f),"ouies"=>(.33f,1.6f,1f),"nageoire"=>(.5f,1.9f,1f),"voile"=>(.5f,0f,1f),"aile" or "voilure"=>(.42f,.75f,1f),"plume"=>(.2f,0f,1f),"crete"=>(.36f,0f,.9f),"feuilles"=>(.55f,0f,1.2f),"patte"=>(.4f,2.1f,1f),_=>g==Group.Arm?(.36f,2f,.85f):g==Group.Leg?(.6f,2.1f,1f):(.4f,1.2f,1f) };
        if(g==Group.Mouth) { var m=d.Parts.Find(p=>Design.Info(p.Id).Group==g); if(m!=null) { m.Id=id; return; } u=0; a=0; }
        if(g==Group.Eye && id is "oeilnuit" or "felin") { var e=d.Parts.Find(p=>p.Id is "oeil" or "felin" or "pedoncule"); if(e!=null) { e.Id=id; return; } u=.24f; a=.95f; }
        if(g==Group.Leg) { var legs=d.Parts.Where(p=>Design.Info(p.Id).Group==g).ToList(); if(legs.Count>0) { foreach(var l in legs) l.Id=id; return; } }
        if(g==Group.Arm && id is not ("aile" or "voilure")) { var old=d.Parts.Find(p=>p.Id is "pince" or "main" or "griffe" or "pelle" or "mainhabile"); if(old!=null) { old.Id=id; return; } }
        if(id=="voilure") { var old=d.Parts.Find(p=>p.Id=="aile"); if(old!=null) { old.Id=id; return; } }
        if(u>=1) d.Parts.RemoveAll(p=>p.U>.96f);
        if(d.Parts.Count<Design.MaxParts) d.Parts.Add(new(){Id=id,U=u,Angle=a,Scale=k});
        if(id=="patte") d.Parts.Add(new(){Id=id,U=.7f,Angle=a,Scale=k});
    }

    // ---- Bifurcation : le choix qui oriente l’espèce ------------------------------------------
    internal Hero? Forker; internal List<Trait> Cards=new(); internal int OnlyOnce=-1; internal bool Special; internal float ForkTime;
    internal void OpenFork(Hero h,bool heart,string[]? forced=null)
    {
        Special=heart; List<Trait> list;
        if(forced!=null) list=forced.Select(Tree.Get).Where(t=>!h.Gene.Has(t.Id)&&h.Gene.Obstacle(t)=="").ToList();
        else if(heart) { var pool=Tree.All.Where(t=>!t.Flaw&&(t.Hidden||t.Recessive)&&!h.Gene.Has(t.Id)&&h.Gene.Bars(t)=="").OrderBy(_=>R.Next()).ToList(); list=pool.Take(3).ToList(); }
        else
        {
            list=h.Gene.Fork(h.Lived,R,h.Refused);
            // La voie vers la tribu ne dépend jamais de la seule chance.
            foreach(var (id,day) in new[]{("doigts",3),("cerveau",4)}) if(Day>=day && list.Count>2 && !h.Gene.Has(id) && h.Gene.Obstacle(Tree.Get(id))=="" && !list.Any(t=>t.Id is "doigts" or "cerveau")) { list[^1]=Tree.Get(id); break; }
        }
        if(list.Count==0) { h.Fork=.2f; return; }
        // Une carte sur trois peut être une occasion unique : la refuser la ferme pour toujours.
        OnlyOnce=!heart&&forced==null&&R.Next(2)==0?R.Next(list.Count):-1; if(OnlyOnce>=0&&list[OnlyOnce].Id is "doigts" or "cerveau" or "dexterite") OnlyOnce=-1;
        Forker=h; Cards=list; ForkTime=0; Now=State.Fork; Hud.Cursor=0; Sound.Play("grow",.7f,3);
    }
    internal void Choose(int i)
    {
        if(Forker is not {} h || (uint)i>=Cards.Count) return; var t=Cards[i];
        if(OnlyOnce>=0&&OnlyOnce!=i) h.Refused.Add(Cards[OnlyOnce].Id);
        if(Special) foreach(var n in t.Needs) if(!h.Gene.Has(n)) h.Gene.Acquire(n);
        h.Gene.Acquire(t.Id); h.Fork=0; foreach(var d in t.From) h.Lived[(int)d]*=.45f; Codex.Traits.Add(t.Id);
        foreach(var p in t.Parts) Known.Add(p);
        var plan=h.Plan.Copy(); if(t.Parts.Length>0&&!t.Parts.Any(plan.Has)) { int before=plan.Cost; Graft(plan,t.Parts[0]); Dna+=Math.Max(0,plan.Cost-before); }
        Dna+=8; float hp=h.Hp; h.Wear(plan); h.Hp=Math.Min(1,hp+.25f); if(Phase>=2&&Phase<3) Growth=Math.Min(1,Growth+.1f);
        var syn=h.Gene.Synergies.Where(s=>s.A==t.Id||s.B==t.Id).ToList(); foreach(var s in syn) Codex.Synergies.Add(s.Name);
        Forker=null; Now=State.Play; foreach(var x in Heroes) x.Pad.Swallow(); Fx.Burst(h.P,new("c9ffe9"),44,h.Size*.09f,h.Size*4,1.5f,1); Sound.Play("found",.8f,4);
        Announce(syn.Count>0?$"Synergie : {syn[0].Name}":t.Name,syn.Count>0?syn[0].Text+".":t.Plus+"."); if(t.Power!="") h.Say($"{h.Pad.Name(Act.Power)} : {Hero.PowerNames[t.Power]}.",5); Codex.Save();
        if(h.Index==0&&Home!=null) Home.Plan=h.Plan.Copy(); Kin.D=Heroes[0].Plan;
    }

    // ---- Mort et succession ----------------------------------------------------------------------
    internal void Perish(Hero h,string cause)
    {
        if(h.Gone || Now==State.Over) return;
        Fx.Burst(h.P,new("ffd9a0"),30,h.Size*.12f,h.Size*4,1.2f); Sound.Play("bad",.8f,3); Shudder(h.P,1); h.Death=cause; h.Deaths++; h.Song=null; h.Menu=null;
        if(Phase<2)
        {
            if(--Clutch<0) { Finish(h); return; }
            h.Hp=1; h.Hatch=0; h.LastHurt=99; Growth=Growth>=1?1:Math.Max(MathF.Floor(Growth*4)/4,Growth-.05f); Grace=7; h.P=Nest+new Vector3((h.Index*2-1)*h.Size,0,0); h.V=Vector3.Zero; h.Snap(); foreach(var b in Beasts) b.Forget(h);
            h.Say(Clutch>0?$"Ton frère d’œuf prend la suite. Il en reste {Clutch}.":"Dernier œuf de la couvée. Prudence.",5); return;
        }
        // Le sac reste sur place, il faudra aller le rechercher.
        foreach(var s in h.Bag.Slots.Append(h.cloth).Append(h.pouch).Append(h.light)) if(s!=null) { Spill(s,h.P+Vector3.Up*.5f); Drops[^1].Life=900; }
        Tips.Add((h.P,"Ta dépouille",420)); for(int i=0;i<h.Bag.Slots.Count;i++) h.Bag.Slots[i]=null;
        var heir=Beasts.Where(b=>b.Own&&b.Alive).OrderByDescending(b=>(b.Child?0:100)+b.Loyalty).FirstOrDefault();
        if(heir==null && Eggs.Count>0) { var e=Eggs.OrderBy(e=>e.Time).First(); Eggs.Remove(e); e.Node.QueueFree(); heir=Hatchling(e); }
        if(heir!=null) { Beasts.Remove(heir); float grown=heir.Child?Math.Clamp(heir.Size/Math.Max(.1f,heir.Adult),.45f,1):1; string name=heir.Name; var plan=heir.Fig.Plan.Copy(); plan.Emblem=h.Plan.Emblem; heir.Fig.Free(); h.Reborn(plan,heir.Gene,heir.P,grown); foreach(var b in Pack) { b.Friend=Heroes.Find(x=>!x.Gone)??h; b.Loyalty-=8; } Announce($"{name} prend la relève",$"{cause}. La lignée continue à la génération {heir.Gene.Generation}.",5); Grace=6; return; }
        if(Home is {} t && t.People.Count(f=>f.Alive)>1)
        {
            var f=t.People.First(f=>f.Alive); t.People.Remove(f); f.Fig.Free(); var g=Genes.Cross(h.Gene,Kinds.First(k=>k.Land).Gene,R,++GeneId,h.Lived); foreach(var id in h.Gene.Expressed.Where(id=>Tree.Get(id).Branch==Branch.Esprit)) g.Copies[id]=3;
            h.Reborn(t.Plan.Copy(),g,t.P+new Vector3(3,1,t.Radius+2),1); Announce("Un villageois prend ta place",$"{cause}. La tribu a perdu l’un des siens.",5); Grace=6; return;
        }
        if(Heroes.Any(x=>x!=h&&!x.Gone&&x.Hp>0)) { h.Gone=true; h.Hp=1; h.P=Heroes.First(x=>!x.Gone).P; Announce("Sans descendance","L’autre joueur doit faire naître un petit pour te ramener."); return; }
        Finish(h);
    }
    internal (string Cause,int Day,int Generation,string[] Traits,int Lore,string Name) Epitaph;
    void Finish(Hero h)
    {
        int before=Codex.Lore; Codex.Runs++; Codex.BestAge=Math.Max(Codex.BestAge,Phase<2?0:Day); Codex.BestGeneration=Math.Max(Codex.BestGeneration,h.Gene.Generation);
        Epitaph=(h.Death,Day,h.Gene.Generation,h.Gene.Expressed.Where(id=>!Tree.Get(id).Flaw).Select(id=>Tree.Get(id).Name).ToArray(),before,h.Plan.Name);
        Codex.Graves.Add($"{h.Plan.Name}, jour {Day}, génération {h.Gene.Generation} : {h.Death.ToLowerInvariant()}"); if(Codex.Graves.Count>12) Codex.Graves.RemoveAt(0); Codex.Save();
        if(!Lab) try { System.IO.File.Delete(SavePath); } catch(Exception e) when(e is System.IO.IOException or UnauthorizedAccessException) { GD.PushWarning(e.Message); }
        Now=State.Over; Hud.Cursor=0; h.Fig.Root.Visible=false; Sound.Play("boom",.45f,2);
    }
    void Orphan() { foreach(var h in Heroes) if(h.Gone) { var kid=Beasts.Find(b=>b.Own&&b.Alive&&b.Age>25); if(kid==null) continue; Beasts.Remove(kid); kid.Fig.Free(); h.Reborn(kid.Fig.Plan.Copy(),kid.Gene,kid.P,Math.Clamp(kid.Size/kid.Adult,.5f,1)); Announce($"{kid.Name} ramène le joueur {h.Index+1}","La lignée compte à nouveau deux héros."); } }

    // ---- Meute -----------------------------------------------------------------------------------
    internal List<Beast> Pack=>Beasts.Where(b=>b.Friend!=null).ToList();
    internal int PackLimit=>Math.Clamp(2+(int)(Heroes.Max(h=>h.Body.Charm*.35f+h.M.Social*.4f+h.M.Pack))+(Sites.Any(s=>s.Id=="abri")?1:0)+(Heroes.Any(h=>h.Gene.Has("cerveau"))?1:0)+(Children>0?1:0),1,12);
    internal void Fallen(Beast b) { Announce($"{b.Label} est mort",b.Own?"Un membre de ta lignée disparaît.":"Ta meute perd un compagnon.",3); foreach(var x in Pack) if(x!=b) x.Loyalty-=6; }
    internal void Desert(Beast b) { b.Friend=null; b.Order=Order.Follow; b.Fear=6; Announce($"{b.Label} t’abandonne","Faim, froid ou coups : la confiance est rompue.",3); }
    internal void Command(Hero h,Order o)
    {
        int n=0; foreach(var b in Pack) if(Heroes.Count==1||b.Friend==h) { b.Order=o; b.Post=b.P; n++; }
        if(o==Order.Follow||o==Order.Regroup) h.Target=null; h.Say(n==0?"Tu es seul.":$"{Beast.Orders[(int)o]}.",2); Sound.Play("note",1.6f+.1f*(int)o); Sound.Play("note",2+.1f*(int)o,-3); Fx.Burst(h.P+Vector3.Up*h.Size,new("fff2a8"),8,h.Size*.05f,h.Size*2,.6f,1);
    }
    internal void Scout(Beast b)
    {
        Reveal(b.P,3); if(R.Next(3)>0) return;
        var titan=Kinds.Find(k=>k.Titan&&k.Pop>=1&&k.Nest.DistanceTo(b.P)<120); var gate=Land.Gates.Find(g=>g.Top.DistanceTo(b.P)<90&&!Tips.Any(t=>t.P.DistanceTo(g.Top)<5));
        if(gate!=null) { Tips.Add((gate.Top,"Grotte",400)); Float(b.P+Vector3.Up*3,"Grotte repérée",new("fff2a8")); Whisper($"{b.Label} a repéré une grotte."); }
        else if(titan!=null&&!Tips.Any(t=>t.Text==titan.Title)) { Tips.Add((titan.Nest,titan.Title,400)); Whisper($"{b.Label} a vu quelque chose d’énorme."); }
        else { var y=Land.Near(b.P,14).Select(p=>Harvests.Of(p.Kind)).Where(y=>y!=null&&y.Pick<3).OrderBy(_=>R.Next()).FirstOrDefault(); if(y!=null) b.Bag.Put(y.Drops[0].Id,2); }
    }

    // ---- Naissance de la tribu --------------------------------------------------------------------
    internal List<(string Text,bool Ok)> TribeNeeds(Vector3 at,Hero h)
    {
        bool At(string id)=>Sites.Any(s=>s.Id==id&&s.P.DistanceTo(at)<24); float food=Sites.Where(s=>s.Store!=null&&s.P.DistanceTo(at)<24).Sum(s=>s.Store!.Slots.Where(x=>x!=null&&Goods.Get(x.Id).Edible&&Goods.Get(x.Id).Food>4&&Goods.Get(x.Id).Tox<15).Sum(x=>x!.N*Goods.Get(x.Id).Food));
        return new(){("Cortex développé",Heroes.Any(x=>x.Gene.Has("cerveau"))),("De vraies mains",Heroes.Any(x=>x.Hands>=2)),($"Meute de 4 ({Pack.Count}/4)",Pack.Count>=4),($"Vivres au coffre ({food:0}/120)",food>=120),
            ("Camp : feu, abri, nid et coffre",At("feu")&&At("abri")&&At("nid")&&At("coffre"))};
    }
}
