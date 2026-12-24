using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Continuum;

internal enum Ill { Burn, Poison, Stun, Doze, Bleed, Chill }
internal interface ITarget
{
    Vector3 Where { get; }
    float Girth { get; }
    bool Alive { get; }
    void Hurt(float damage,Vector3 from,Hero? by);
    void Afflict(Ill kind,float seconds) { }
}

// Corps affiché d’un être vivant ou d’un vaisseau. L’animation se fait dans le shader.
internal sealed class Figure
{
    sealed record Cast(ArrayMesh Near,ArrayMesh Far,float Stand);
    static readonly Dictionary<Design,Cast> cache=new();
    public readonly Node3D Root=new();
    public readonly MeshInstance3D Shape=new();
    // Silhouette allégée : elle remplace le corps au loin et porte toujours son ombre.
    readonly MeshInstance3D distant=new(){CastShadow=GeometryInstance3D.ShadowCastingSetting.Off},shade=new(){CastShadow=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly};
    public readonly ShaderMaterial Skin=Terrain.Material("creature");
    public Design Plan=null!;
    public float Stand,Phase,Flash,Jaw,Reach,Sleep,Wound,Hide,Frost,Sweat,Burn,Squash,Youth,Old,Bloom=2;
    // Regard voulu : x lacet, y tangage. Nibble abaisse la tête pour manger ou récolter.
    public Vector2 Look; public float Nibble; public bool Star;
    float gait,swim,asleep,lids,wink=2,reachOut; Vector2 gaze; int style;

    public Figure(Node parent,Design d,bool shared=false)
    {
        Root.AddChild(Shape); Root.AddChild(distant); Root.AddChild(shade); parent.AddChild(Root);
        Shape.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        foreach(var m in new[]{Shape,distant,shade}) m.MaterialOverride=Skin;
        Wear(d,shared);
    }
    public void Wear(Design d,bool shared=false)
    {
        Plan=d; Cast cast;
        if(shared) { if(!cache.TryGetValue(d,out cast!)) cache[d]=cast=Mould(d); } else cast=Mould(d);
        Shape.Mesh=cast.Near; distant.Mesh=shade.Mesh=cast.Far; Stand=cast.Stand;
        int legs=d.Legs; style=d.Has("sauteuse")?3:d.Has("insecte")&&legs>=4?2:legs is 1 or 2?1:0;
        var spine=d.Spine.OrderBy(b=>b.Z).ToList();
        Skin.SetShaderParameter("style",(float)style); Skin.SetShaderParameter("neck",spine[1].Z+.06f); Skin.SetShaderParameter("nape",spine[1].Y);
        Skin.SetShaderParameter("coat",d.Has("toison")?2f:d.Has("insecte")?3f:d.Has("plaque")||d.Has("epine")||d.Has("prisme")||d.Has("massue")?1f:0f);
        Skin.SetShaderParameter("brow",d.Has("crocs")||d.Has("machoire")||d.Has("griffe")?1f:0f);
        Paint();
    }
    // Les corps à venir se préparent en tâche de fond : une espèce qui surgit ou un œuf qui éclot ne fige pas l’image.
    static readonly Dictionary<Design,Task<(Draft Near,Draft Far,float Stand)>> ahead=new();
    static (Draft,Draft,float) Sculpt(Design d)=>(Sculptor.Model(d,Sculptor.Fine),Sculptor.Model(d,Sculptor.Coarse),Sculptor.Stand(d));
    public static void Prepare(Design d) { if(!cache.ContainsKey(d) && !ahead.ContainsKey(d)) ahead[d]=Task.Run(()=>Sculpt(d)); }
    public static void Forget() { cache.Clear(); ahead.Clear(); }
    static Cast Mould(Design d) { var (near,far,stand)=ahead.Remove(d,out var task)?task.Result:Sculpt(d); return new(near.Mesh(),far.Mesh(),stand); }
    // Retouche en cours dans l’éditeur : une maille plus large suit la main, la peau fine revient ensuite.
    public void Sketch(Design d) { Plan=d; Shape.Mesh=Sculptor.Build(d,Sculptor.Quick); Stand=Sculptor.Stand(d); }
    // Distance à laquelle la silhouette allégée prend le relais.
    public void Extent(float size)
    {
        if(Math.Abs(size-reachOut)<reachOut*.06f) return; reachOut=size; float far=size*17;
        Shape.VisibilityRangeEnd=far; Shape.VisibilityRangeEndMargin=size; distant.VisibilityRangeBegin=far; distant.VisibilityRangeBeginMargin=size;
    }
    public void Paint()
    {
        Skin.SetShaderParameter("skin",new Color(Plan.Skin));
        Skin.SetShaderParameter("belly",new Color(Plan.Belly));
        Skin.SetShaderParameter("mark",new Color(Plan.Mark));
        Skin.SetShaderParameter("pattern",Plan.Pattern);
        Skin.SetShaderParameter("emblem",Star?new Color(new Color(Plan.Emblem),1):new Color(0,0,0,0));
    }
    // Seules les valeurs qui changent partent vers la carte graphique.
    readonly Dictionary<string,float> sent=new();
    void Send(string name,float v) { if(sent.TryGetValue(name,out float old) && Math.Abs(old-v)<.002f) return; sent[name]=v; Skin.SetShaderParameter(name,v); }
    // pace : vitesse rapportée à la taille du corps.
    public void Animate(float dt,float pace,bool water)
    {
        float k=Math.Min(1,dt*7);
        // Marche, trot puis course : l’amplitude monte avant la cadence.
        gait=Mathf.Lerp(gait,water ? 0 : Mathf.Clamp(pace*.46f,0,1.35f),k);
        swim=Mathf.Lerp(swim,water ? .35f+Mathf.Clamp(pace*.22f,0,1) : .05f,k);
        Phase+=dt*(water ? 3+pace*1.7f : asleep>.5f ? .4f : 1+pace*(style switch { 1=>3.2f,2=>4f,3=>2.4f,_=>3.8f }));
        if(Phase>62.831852f) Phase-=62.831852f;
        asleep=Mathf.Lerp(asleep,Sleep,Math.Min(1,dt*2.5f)); Squash=Math.Max(0,Squash-dt*5); Nibble=Math.Max(0,Nibble-dt*1.6f); Bloom=Math.Min(2,Bloom+dt*.8f);
        var want=Look; if(Nibble>0) want.Y=-.9f*Mathf.Sin(Math.Min(1,Nibble)*Mathf.Pi)-.15f; if(asleep>.3f) want=new(.35f,-.55f);
        gaze=gaze.Lerp(want,Math.Min(1,dt*7));
        Flash=Math.Max(0,Flash-dt*4); Jaw=Math.Max(0,Jaw-dt*3.2f); Reach=Math.Max(0,Reach-dt*3.5f);
        // Les paupières battent, deux fois de suite parfois, et se ferment au sommeil.
        wink-=dt; if(wink<-.16f) wink=(Phase*7.3f+Heading())%1<.2f?.12f:1.6f+(Phase*3.7f+Heading())%1*3.4f; lids=Mathf.MoveToward(lids,wink<0?1:Math.Max(Math.Max(asleep>.4f?1:0,Flash>.4f?.8f:0),Math.Clamp(Old*.3f,0,.3f)),dt*13);
        Send("phase",Phase); Send("gait",gait); Send("swim",swim); Send("sleep",asleep); Send("wound",Wound); Send("hide",Hide); Send("frost",Frost); Send("sweat",Sweat); Send("burn",Burn); Send("squash",Squash); Send("flash",Flash);
        Send("youth",Youth); Send("old",Old); Send("blink",lids); Send("bloom",Bloom);
        Send("jaw",Mathf.Sin(Mathf.Min(1,Jaw)*Mathf.Pi)+.06f); Send("reach",Mathf.Sin(Mathf.Min(1,Reach)*Mathf.Pi));
        if(gaze.DistanceSquaredTo(shown)>1e-6f) { shown=gaze; Skin.SetShaderParameter("look",new Vector3(gaze.X,gaze.Y,0)); }
    }
    Vector2 shown=new(9,9); float Heading()=>Math.Abs(Root.Rotation.Y)*3.1f;
    // Vêtement et sac se voient sur le corps.
    string garment="",load=""; MeshInstance3D? pack;
    public void Dress(string? cloth,string? pouch)
    {
        cloth??=""; pouch??="";
        if(cloth!=garment)
        {
            garment=cloth; var c=cloth==""?new Color(0,0,0,0):new Color(new Color(Goods.Get(cloth).Color),1);
            Skin.SetShaderParameter("garb",c); Skin.SetShaderParameter("weave",cloth switch { "manteau"=>1f,"armureos" or "cuirasse"=>2f,"masque"=>3f,_=>0f });
        }
        if(pouch!=load)
        {
            load=pouch; pack?.QueueFree(); pack=null; if(pouch=="") return;
            var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); var b=Plan.Spine.OrderBy(b=>Math.Abs(b.Z-.16f)).First();
            pack=new(){Mesh=Models.Of(pouch),MaterialOverride=m,Position=new(0,b.Y+b.R*.86f,b.Z),Scale=Vector3.One*(pouch=="sacoche"?.62f:pouch=="sac"?.85f:1.1f),Rotation=new(-.25f,0,0)}; Root.AddChild(pack);
        }
        if(pack!=null) pack.Visible=Hide<.3f;
    }
    // Le corps s’affaisse au sommeil.
    public float Slump=>asleep*.5f;
    public void Free() { if(GodotObject.IsInstanceValid(Root)) Root.QueueFree(); }
}

internal sealed class Fx
{
    readonly Node3D parent;
    readonly List<(Node Node,float Until)> live=new();
    readonly SphereMesh bead=new(){Radius=1,Height=2,RadialSegments=8,Rings=4};
    float clock;
    public Fx(Node3D owner)=>parent=owner;

    public static StandardMaterial3D Light(Color c,float power=1.5f)=>new(){AlbedoColor=c,EmissionEnabled=true,Emission=c,EmissionEnergyMultiplier=power};
    public void Burst(Vector3 at,Color color,int count,float size,float speed,float life=.7f,float gravity=-2)
    {
        var p=new CpuParticles3D{ Mesh=bead,MaterialOverride=Light(color),Amount=count,OneShot=true,Explosiveness=1,Lifetime=life,Position=at,
            Direction=Vector3.Up,Spread=180,InitialVelocityMin=speed*.4f,InitialVelocityMax=speed,Gravity=new(0,gravity*Math.Max(size*6,.05f),0),
            ScaleAmountMin=size*.5f,ScaleAmountMax=size,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
        var shrink=new Curve(); shrink.AddPoint(new(0,1)); shrink.AddPoint(new(1,0));
        p.ScaleAmountCurve=shrink;
        parent.AddChild(p); p.Emitting=true;
        live.Add((p,clock+life+.3f));
    }
    // Colonne de lumière pour repérer un objectif de loin.
    public static MeshInstance3D Beacon(Color c,float height,float width)
    {
        var m=Terrain.Material("glow"); m.SetShaderParameter("tint",c); m.SetShaderParameter("beam",1f); m.SetShaderParameter("power",.3f);
        var g=new Draft(); g.Tube(new[]{Vector3.Zero,Vector3.Up*height},new[]{width,width},14);
        return new(){Mesh=g.Mesh(),MaterialOverride=m,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
    }
    public static Node3D Flame(float size,bool light=true)
    {
        var root=new Node3D();
        var p=new CpuParticles3D{ Mesh=new SphereMesh{Radius=.5f,Height=1,RadialSegments=8,Rings=4},MaterialOverride=Light(new("ff9b3d"),2.4f),Amount=26,Lifetime=.8,
            Direction=Vector3.Up,Spread=16,InitialVelocityMin=1.6f*size,InitialVelocityMax=2.6f*size,Gravity=Vector3.Zero,EmissionShape=CpuParticles3D.EmissionShapeEnum.Sphere,EmissionSphereRadius=.28f*size,
            ScaleAmountMin=.35f*size,ScaleAmountMax=.75f*size,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
        var shrink=new Curve(); shrink.AddPoint(new(0,1)); shrink.AddPoint(new(1,0));
        p.ScaleAmountCurve=shrink; root.AddChild(p);
        if(light) root.AddChild(new OmniLight3D{LightColor=new("ffb066"),LightEnergy=2.2f,OmniRange=12*size,Position=Vector3.Up*size});
        return root;
    }
    public void Tick(float dt)
    {
        clock+=dt;
        for(int i=live.Count-1;i>=0;i--) if(live[i].Until<clock) { live[i].Node.QueueFree(); live.RemoveAt(i); }
    }
}

// Chaque ressource a sa silhouette : on doit la reconnaître au sol sans lire son nom.
internal static class Models
{
    static readonly Dictionary<string,ArrayMesh> cache=new();
    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    // Un meuble rangé dans le sac est son modèle réel, en miniature.
    // Symboles sans objet correspondant, pour l’arbre d’évolution.
    static ArrayMesh Sign(string id)
    {
        var g=new Draft();
        switch(id)
        {
            case "*poumons": g.Tint=Draft.Flat("ff9fae"); foreach(int k in new[]{-1,1}) { g.Ball(V(k*.15f,.2f,0),V(.12f,.22f,.1f),14); g.Ball(V(k*.18f,.1f,0),V(.13f,.13f,.11f),12); } g.Tint=Draft.Flat("e8d3d6"); g.Tube(new[]{V(0,.62f,0),V(0,.4f,0),V(.1f,.3f,0)},new[]{.045f,.045f,.03f},9); g.Tube(new[]{V(0,.4f,0),V(-.1f,.3f,0)},new[]{.045f,.03f},9); break;
            case "*cerveau": g.Tint=Draft.Flat("f2a3b8"); for(int i=0;i<11;i++) { float a=i*2.4f,r=.06f*Mathf.Sqrt(i); g.Ball(V(Mathf.Cos(a)*r*1.2f,.26f+.09f*Mathf.Sin(i*1.7f)-r*.3f,Mathf.Sin(a)*r),V(.115f,.1f,.1f),11); } g.Tint=Draft.Flat("d9859c"); g.Tube(new[]{V(0,.16f,.08f),V(0,-.02f,.12f)},new[]{.07f,.045f},9); break;
            case "*eclair": g.Tint=Draft.Glow("8be9ff"); g.Sheet(new[]{V(.1f,.7f,0),V(-.12f,.32f,0),V(.02f,.32f,0),V(-.08f,-.06f,0)},new[]{V(.22f,.7f,0),V(.03f,.42f,0),V(.2f,.42f,0),V(-.07f,-.06f,0)},0,0,1); break;
            case "*geant": g.Tint=Draft.Flat("d6a06a"); g.Ball(V(0,.16f,0),V(.24f,.16f,.3f),16); g.Tube(new[]{V(0,.2f,.1f),V(0,.62f,.12f)},new[]{.17f,.14f},12); g.Tint=Draft.Flat("40353f"); for(int i=-1;i<=1;i++) g.Ball(V(i*.13f,.09f,-.27f),V(.055f,.05f,.075f),9); break;
            default: g.Tint=Draft.Flat("f4f0e6"); g.Tube(new[]{V(0,.02f,0),V(0,.2f,0),V(0,.42f,0)},new[]{.1f,.17f,.1f},12); for(int i=0;i<4;i++) { var p=new Vector3[13]; var w=new float[13]; for(int k=0;k<13;k++) { float a=Mathf.Tau*k/12; float r=.13f+.045f*Mathf.Sin((i+.5f)/4*Mathf.Pi); p[k]=V(Mathf.Cos(a)*r,.08f+.08f*i,Mathf.Sin(a)*r); w[k]=.02f; } g.Tube(p,w,6); } break;
        }
        return g.Mesh();
    }
    static ArrayMesh Small(ArrayMesh big,float size)
    {
        var box=big.GetAabb(); float k=size/Math.Max(box.Size.X,Math.Max(box.Size.Y,box.Size.Z)); var foot=new Vector3(box.GetCenter().X,box.Position.Y,box.GetCenter().Z); var mesh=new ArrayMesh();
        for(int s=0;s<big.GetSurfaceCount();s++) { var a=big.SurfaceGetArrays(s); var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); for(int i=0;i<v.Length;i++) v[i]=(v[i]-foot)*k; a[(int)Mesh.ArrayType.Vertex]=v; mesh.AddSurfaceFromArrays(big.SurfaceGetPrimitiveType(s),a); }
        return mesh;
    }
    public static ArrayMesh Of(string id)
    {
        if(cache.TryGetValue(id,out var m)) return m;
        if(id[0]=='*') return cache[id]=Sign(id); var g=new Draft(); var item=Goods.Get(id); if(item.Kind==ItemKind.Build && id!="totem") return cache[id]=Small(Game.Furniture(id),.42f); var c=Draft.Flat(item.Color); g.Tint=c;
        void Berries(string leaf) { for(int i=0;i<5;i++) { float a=i*1.26f; g.Ball(V(Mathf.Cos(a)*.13f,.12f+.05f*(i%2),Mathf.Sin(a)*.13f),V(.11f,.11f,.11f),8); } g.Ball(V(0,.24f,0),V(.11f,.11f,.11f),8); g.Tint=Draft.Flat(leaf); g.Sheet(new[]{V(0,.3f,0),V(.1f,.38f,.05f),V(.24f,.4f,0)},new[]{V(0,.31f,.02f),V(.08f,.4f,-.08f),V(.25f,.4f,0)},0,0,1); }
        void Cap(string stem) { g.Tint=Draft.Flat(stem); g.Tube(new[]{V(0,0,0),V(0,.26f,0)},new[]{.09f,.07f},8); g.Tint=id=="lumichampi"?Draft.Glow(item.Color):c; g.Ball(V(0,.29f,0),V(.24f,.15f,.24f),12); if(id=="amanite") { g.Tint=Draft.Flat("ffffff"); for(int i=0;i<5;i++) { float a=i*1.26f; g.Ball(V(Mathf.Cos(a)*.13f,.4f,Mathf.Sin(a)*.13f),V(.035f,.025f,.035f),5); } } }
        void Lumps(int n,float s,bool glow=false) { for(int i=0;i<n;i++) { float a=i*2.1f; g.Tint=glow&&i%2==0?Draft.Glow(item.Color):i%2==0?c:new Color(c.Darkened(.25f),0); g.Rock(V(Mathf.Cos(a)*.13f*(i>0?1:0),.12f+.08f*(i%2),Mathf.Sin(a)*.13f*(i>0?1:0)),V(s,s*.85f,s),i+id.Length*3); } }
        void Spikes(bool glow) { for(int i=0;i<4;i++) { float a=i*1.7f; g.Tint=glow&&i%2==0?Draft.Glow(item.Color):c; g.Tube(new[]{V(Mathf.Cos(a)*.06f,0,Mathf.Sin(a)*.06f),V(Mathf.Cos(a)*.2f,.42f-.07f*i,Mathf.Sin(a)*.2f)},new[]{.1f,.01f},5); } }
        void Handle(float l) { g.Tint=Draft.Flat("8a6238"); g.Tube(new[]{V(0,-l*.45f,0),V(0,l*.55f,0)},new[]{.035f,.03f},6); g.Tint=c; }
        void Pelt() { g.Sheet(new[]{V(-.3f,.05f,-.26f),V(-.1f,.1f,-.3f),V(.1f,.1f,-.3f),V(.3f,.05f,-.26f)},new[]{V(-.34f,.05f,.28f),V(-.1f,.12f,.2f),V(.1f,.12f,.2f),V(.34f,.05f,.28f)},0,0,3); if(id=="fourrure") for(int i=0;i<16;i++) { float a=i*2.4f,d=.06f*Mathf.Sqrt(i); g.Tube(new[]{V(Mathf.Cos(a)*d,.1f,Mathf.Sin(a)*d),V(Mathf.Cos(a)*d*1.2f,.2f,Mathf.Sin(a)*d*1.2f)},new[]{.03f,.004f},4); } }
        switch(id)
        {
            case "baie": case "belladone": case "givre": Berries("4f8a3a"); break;
            case "graine": case "ration": for(int i=0;i<7;i++) { float a=i*2.4f,d=.05f*i*.5f; g.Ball(V(Mathf.Cos(a)*d,.06f+.03f*(i%3),Mathf.Sin(a)*d),V(.06f,.045f,.085f),6); } break;
            case "algue": for(int i=0;i<4;i++) { float a=i*1.57f; var d=V(Mathf.Cos(a),0,Mathf.Sin(a)); g.Tint=Draft.Flat(i%2==0?"4fbf6b":"79d67f"); g.Sheet(new[]{V(0,0,0),d*.16f+V(-.05f,.2f,0),d*.3f+V(0,.34f,0)},new[]{V(0,.02f,0),d*.16f+V(.06f,.2f,.03f),d*.31f+V(0,.34f,0)},0,1,1); } g.Ball(V(0,.05f,0),V(.09f,.08f,.09f),7); break;
            case "racine": g.Tube(new[]{V(0,.32f,0),V(.03f,.14f,0),V(.1f,-.05f,.04f)},new[]{.13f,.1f,.015f},8); g.Tint=Draft.Flat("7fae48"); for(int i=0;i<4;i++) { float a=i*1.57f; g.Tube(new[]{V(0,.4f,0),V(Mathf.Cos(a)*.14f,.58f,Mathf.Sin(a)*.14f)},new[]{.025f,.008f},4); } break;
            case "noix": g.Ball(V(0,.17f,0),V(.18f,.2f,.18f),10); g.Tint=Draft.Flat("5e3d22"); for(int i=0;i<3;i++) { float a=i*2.1f; g.Ball(V(Mathf.Cos(a)*.06f,.35f,Mathf.Sin(a)*.06f),V(.025f,.015f,.025f),5); } break;
            case "cactus": g.Ball(V(0,.18f,0),V(.13f,.19f,.13f),9); g.Tint=Draft.Flat("7fb858"); for(int i=0;i<5;i++) { float a=i*1.26f; g.Tube(new[]{V(Mathf.Cos(a)*.05f,.34f,Mathf.Sin(a)*.05f),V(Mathf.Cos(a)*.1f,.44f,Mathf.Sin(a)*.1f)},new[]{.025f,.005f},4); } break;
            case "piment": for(int i=0;i<3;i++) { float a=i*2.1f; g.Tint=Draft.Glow(item.Color); g.Tube(new[]{V(0,.36f,0),V(Mathf.Cos(a)*.12f,.22f,Mathf.Sin(a)*.12f),V(Mathf.Cos(a)*.16f,.02f,Mathf.Sin(a)*.16f)},new[]{.06f,.055f,.006f},7); } g.Tint=Draft.Flat("4f8a3a"); g.Ball(V(0,.38f,0),V(.06f,.05f,.06f),6); break;
            case "viande": case "grillade": g.Ball(V(0,.18f,0),V(.2f,.17f,.24f),10); g.Tint=Draft.Flat("f2e6cc"); g.Tube(new[]{V(0,.2f,.15f),V(0,.26f,.42f)},new[]{.05f,.04f},7); g.Ball(V(.04f,.28f,.44f),V(.055f,.055f,.055f),6); g.Ball(V(-.04f,.28f,.44f),V(.055f,.055f,.055f),6); if(id=="viande") { g.Tint=Draft.Flat("ff9a8c"); g.Ball(V(0,.2f,-.16f),V(.13f,.11f,.1f),8); } break;
            case "oeuf": g.Ball(V(0,.2f,0),V(.16f,.21f,.16f),14); break;
            case "champignon": case "amanite": case "lumichampi": Cap("f2e8d8"); break;
            case "bois": for(int i=0;i<3;i++) { float x=(i-.5f)*.17f*(i<2?1:0),y=i<2?.09f:.23f; g.Tint=c; g.Tube(new[]{V(x,y,-.3f),V(x,y,.3f)},new[]{.085f,.08f},8); g.Tint=Draft.Flat("d9b483"); g.Ball(V(x,y,.36f),V(.065f,.065f,.012f),8); } break;
            case "fibre": case "corde": for(int i=0;i<(id=="corde"?3:7);i++) { if(id=="corde") { var p=new Vector3[13]; var w=new float[13]; for(int k=0;k<13;k++) { float a=Mathf.Tau*k/12; p[k]=V(Mathf.Cos(a)*(.2f-.02f*i),.06f+.07f*i,Mathf.Sin(a)*(.2f-.02f*i)); w[k]=.036f; } g.Tube(p,w,6); } else { float a=i*.9f; g.Tube(new[]{V(-.02f*i+.06f,.05f,0),V(Mathf.Cos(a)*.12f,.45f,Mathf.Sin(a)*.1f)},new[]{.022f,.008f},4); } } break;
            case "os": g.Tube(new[]{V(0,.1f,-.24f),V(0,.1f,.24f)},new[]{.05f,.05f},7); foreach(float z in new[]{-.27f,.27f}) foreach(float x in new[]{-.05f,.05f}) g.Ball(V(x,.1f,z),V(.07f,.065f,.065f),7); break;
            case "coquillage": for(int i=0;i<6;i++) { float a=Mathf.Lerp(-1.1f,1.1f,i/5f); g.Tube(new[]{V(0,.05f,.12f),V(Mathf.Sin(a)*.2f,.1f,.12f-Mathf.Cos(a)*.26f)},new[]{.03f,.055f},6); } break;
            case "pierre": case "cuivre": case "fer": case "charbon": case "soufre": Lumps(3,id=="pierre"?.2f:.16f); if(id is "cuivre" or "fer") { g.Tint=Draft.Flat("847d78"); g.Rock(V(0,.1f,0),V(.19f,.14f,.19f),3); } break;
            case "ferceleste": Lumps(3,.17f,true); break;
            case "silex": case "obsidienne": Spikes(false); break;
            case "cristal": Spikes(true); break;
            case "ambre": g.Tint=Draft.Glow("ff9a1f"); g.Ball(V(0,.17f,0),V(.17f,.15f,.14f),10); g.Tint=Draft.Flat("5a2e10"); g.Ball(V(0,.18f,0),V(.04f,.03f,.06f),6); break;
            case "cuir": case "cuirtanne": case "fourrure": Pelt(); break;
            case "venin": case "antidote": case "tonique": case "onguent": g.Tint=id=="venin"?Draft.Glow(item.Color):c; g.Ball(V(0,.17f,0),V(.15f,.15f,.15f),12); g.Tint=Draft.Flat("7a5638"); g.Tube(new[]{V(0,.28f,0),V(0,.4f,0)},new[]{.06f,.05f},7); break;
            case "ragout": case "brochette": g.Tint=Draft.Flat("6b5442"); g.Drum(V(0,0,0),.2f,.15f,.25f,12); g.Tint=c; g.Ball(V(0,.2f,0),V(.22f,.05f,.22f),12); break;
            case "lingot": case "acier": g.Box(V(0,.09f,0),V(.2f,.14f,.4f)); g.Box(V(.05f,.22f,0),V(.18f,.12f,.36f),new Basis(Vector3.Up,.5f)); break;
            case "hache": case "haches": Handle(.9f); g.Sheet(new[]{V(0,.25f,-.02f),V(0,.34f,-.02f),V(0,.44f,-.02f)},new[]{V(0,.12f,-.28f),V(0,.34f,-.33f),V(0,.56f,-.26f)},0,0,2); g.Ball(V(0,.34f,-.04f),V(.05f,.12f,.1f),6); break;
            case "pioche": case "piochec": case "piochef": Handle(.9f); g.Tube(new[]{V(0,.28f,-.36f),V(0,.44f,0),V(0,.28f,.36f)},new[]{.012f,.06f,.012f},6); break;
            case "lance": case "lancec": case "lancev": Handle(1.7f); g.Tube(new[]{V(0,.9f,0),V(0,1.05f,0),V(0,1.35f,0)},new[]{.03f,.08f,.004f},5); break;
            case "torche": Handle(.8f); g.Tint=Draft.Glow("ff9b3d"); g.Ball(V(0,.52f,0),V(.1f,.16f,.1f),9); break;
            case "lampe": Handle(.6f); g.Tint=Draft.Glow("b79bff"); g.Tube(new[]{V(0,.35f,0),V(0,.7f,0)},new[]{.12f,.02f},5); break;
            case "sacoche": case "sac": case "hotte": g.Ball(V(0,.22f,0),V(.24f,.24f,.17f),12); g.Tint=new Color(c.Darkened(.35f),0); g.Box(V(0,.32f,-.13f),V(.32f,.16f,.1f)); break;
            case "coeur": g.Tint=Draft.Glow("ff3f6e"); g.Ball(V(-.08f,.26f,0),V(.13f,.14f,.11f),12); g.Ball(V(.08f,.26f,0),V(.13f,.14f,.11f),12); g.Tube(new[]{V(0,.24f,0),V(0,.02f,0)},new[]{.17f,.01f},10); break;
            case "totem": Totem(g,.32f); break;
            default:
                if(item.Kind==ItemKind.Wear) { g.Tube(new[]{V(0,0,0),V(0,.3f,0),V(0,.44f,0)},new[]{.24f,.19f,.1f},10); g.Tint=new Color(c.Darkened(.3f),0); g.Box(V(0,.2f,-.2f),V(.1f,.34f,.04f)); }
                else { g.Box(V(0,.16f,0),V(.34f,.3f,.34f)); g.Tint=Draft.Flat("c9b070"); g.Box(V(0,.16f,0),V(.36f,.05f,.36f)); g.Box(V(0,.17f,0),V(.05f,.32f,.36f)); }
                break;
        }
        return cache[id]=g.Mesh();
    }
    public static void Totem(Draft g,float s)
    {
        string[] t={"7a5638","b0563a","e0b765","4fbf9b"};
        for(int i=0;i<4;i++)
        {
            g.Tint=Draft.Flat(t[i]); g.Drum(V(0,i*.95f,0)*s,.95f*s,(.52f-.05f*i)*s,(.46f-.05f*i)*s,9);
            for(int k=-1;k<=1;k+=2) { g.Tint=Draft.Glow("ffe9a8"); g.Ball(V(k*.17f,i*.95f+.6f,-.44f+.05f*i)*s,V(.09f,.09f,.05f)*s,8); }
            g.Tint=Draft.Flat("2b2433"); g.Box(V(0,i*.95f+.32f,-.46f+.05f*i)*s,V(.36f,.1f,.08f)*s);
        }
        g.Tint=Draft.Flat("e0b765"); for(int k=-1;k<=1;k+=2) g.Sheet(new[]{V(k*.2f,2.9f,0)*s,V(k*.2f,3.2f,0)*s,V(k*.2f,3.5f,0)*s},new[]{V(k*1.5f,3.3f,0)*s,V(k*1.7f,3.7f,0)*s,V(k*1.4f,4,0)*s},0,0,2);
        g.Tint=Draft.Glow("ffb02a"); g.Ball(V(0,4.05f,0)*s,V(.24f,.28f,.24f)*s,12);
    }
}
