using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Continuum;

internal sealed record Stage(string Name,string Scale,string Line,float From,float To);

// Un seul monde, une seule caméra par joueur, six échelles. Aucune phase ne se joue dans un menu.
public partial class Game : Node3D
{
    internal static readonly Stage[] Stages={
        new("La goutte","1 millimètre","Mange le plancton vert et évite plus gros que toi.",.12f,.3f),
        new("Le lagon","20 centimètres","Les géants d’hier deviennent tes voisins. Tu nages maintenant en 3D.",.46f,1.1f),
        new("Le rivage","2 mètres","Tu es seul, faible et affamé. Ce que tu vis décidera de ce que tu deviens.",1.25f,2),
        new("La tribu","100 mètres","Le totem est dressé. Ta meute devient un peuple.",2,2),
        new("La cité","1 kilomètre","Ton village a grandi autour de toi. Vise le ciel.",2,2),
        new("Les étoiles","20 000 kilomètres","Décolle, éveille les mondes voisins et relie-les.",2,2)};
    internal enum State { Title, Origin, Play, Edit, Pause, Fork, Panel, Over }
    internal State Now=State.Title;
    internal Terrain Land=null!;
    internal Fx Fx=null!;
    internal Sound Sound=null!;
    internal SpaceField Space=null!;
    internal CanvasLayer Screens=null!;
    internal Hud Hud=null!;
    internal Editor? Edit;
    DirectionalLight3D sun=null!;
    MultiMesh green=null!,red=null!,motes=null!;
    readonly Vector3[] dust=new Vector3[340];

    internal readonly List<Hero> Heroes=new();
    internal readonly List<Beast> Beasts=new();
    internal readonly List<Morsel> Food=new();
    internal readonly List<Shard> Shards=new();
    internal readonly List<Town> Towns=new();
    internal readonly List<Species> Kinds=new();
    internal Town? Home;
    internal Random R=new(1);
    internal float F(float a,float b)=>a+(b-a)*R.NextSingle();
    internal IEnumerable<Folk> AllFolk=>Towns.SelectMany(t=>t.People);
    internal List<Folk> Raiders=new();

    // Progression
    internal int Phase,Dna=30,Children;
    internal float Growth,Size=.12f,Passage,Time,Grace=6,Plane=-5;
    internal readonly HashSet<string> Known=new();
    internal readonly float[] Legacy=new float[3]; // Force, Lien, Savoir
    internal Vector3 Nest;
    internal Design ShipPlan=Design.Skiff();
    internal bool ShipDrawn;
    internal string Goal=""; internal Vector3? Mark;
    internal (string Title,string Line,float Time,float Full) Card;
    internal readonly List<(Vector3 P,string Text,Color Tint,float Life)> Floats=new();
    internal bool Safe; internal float Danger=>Safe?0:Phase<2?.5f:(Gentle?.62f:1)*Math.Min(.86f,.52f+.045f*Day); internal bool Gentle; internal int Origin;
    float clock=70,autosave=60,forage,census,shake;
    Vector2 mouse;
    internal bool Lab,Blind; // tests automatiques, avec ou sans rendu

    internal float Daylight,Dusk; internal Vector3 SunDir=Vector3.Up;
    internal void Pass() => clock+=DayLength;
    internal void Skip(float turn) { clock=MathF.Floor(clock/DayLength)*DayLength+turn*DayLength; }
    internal static string SavePath=>ProjectSettings.GlobalizePath("user://lignee3.json");

    public override void _Ready()
    {
        var window=GetWindow();
        window.ContentScaleAspect=Window.ContentScaleAspectEnum.Expand;
        Lab=OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--probe"));
        GetTree().AutoAcceptQuit=false;
        Land=new(Lab?20:Random.Shared.Next(1,int.MaxValue)); AddChild(Land);
        Fx=new(this);
        Sound=new(); AddChild(Sound);
        sun=new(){LightEnergy=1.5f,ShadowEnabled=true,DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel2Splits,ShadowBlur=1.2f,ShadowNormalBias=1.4f};
        AddChild(sun);
        Screens=new(){Layer=-1}; AddChild(Screens);
        var front=new CanvasLayer{Layer=1}; AddChild(front);
        Hud=new(this); front.AddChild(Hud);
        green=Swarm(new("4fdc6e"),240,.35f,"algue"); red=Swarm(new("e8563c"),120,.3f,"viande"); motes=Swarm(new("d8f0f4"),dust.Length,.35f);
        GetViewport().Disable3D=true;
        Space=new(this);
        Fresh(1);
        Now=State.Title;
        if(OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--probe"))) { AddChild(new Probe(this)); }
    }
    MultiMesh Swarm(Color c,int count,float light,string shape="")
    {
        var m=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shape!=""?Models.Of(shape):new SphereMesh{Radius=1,Height=2,RadialSegments=6,Rings=3},InstanceCount=count,CustomAabb=new(Vector3.One*-9000,Vector3.One*18000)};
        for(int i=0;i<count;i++) m.SetInstanceTransform(i,new(Basis.Identity.Scaled(Vector3.One*.0001f),Vector3.Zero));
        var skin=Terrain.Material("solid"); skin.SetShaderParameter("top",10000f);
        AddChild(new MultiMeshInstance3D{Multimesh=m,MaterialOverride=shape!=""?skin:Fx.Light(c,light),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        return m;
    }

    // ---- Mise en place -------------------------------------------------
    internal void Clear()
    {
        EndPlan();
        foreach(var h in Heroes) { h.Craft?.Free(); h.Leave(); }
        foreach(var b in Beasts) b.Fig.Free();
        foreach(var s in Shards) s.Node.QueueFree();
        foreach(var t in Towns) t.Free();
        foreach(var d in Space.Drones) if(d.Alive) d.Node.QueueFree();
        Space.Drones.Clear();
        foreach(var w in Space.Worlds) { w.Seen=w.Allied=w.Settled=false; if(!w.Home) w.Air=w.Sea=w.Life=w.People!=null?.9f:0; w.Charge=0; foreach(var x in w.Wells) x.Node.QueueFree(); w.Wells.Clear(); }
        Space.Gate?.QueueFree(); Space.Gate=null; Space.Won=false; Space.Restore();
        foreach(var d in Drops) d.Node.QueueFree(); foreach(var x in Sites) x.Node.QueueFree(); foreach(var e in Eggs) e.Node.QueueFree(); foreach(var b in Bolts) b.Node.QueueFree(); foreach(var a in Alarms) a.Node.QueueFree();
        Drops.Clear(); Sites.Clear(); Eggs.Clear(); Bolts.Clear(); Alarms.Clear(); Tips.Clear(); Seen.Clear(); Recipes.Clear(); Affine.Clear(); Affine.Add(1); Array.Clear(Explored); Visited.Clear(); OpenChest=null; Weather=""; weatherTime=80; Event=""; nextEvent=230; brood=0; Clutch=3; GeneId=1; ghost?.QueueFree(); ghost=null; ghostOwner=null; ghostId="";
        Heroes.Clear(); Beasts.Clear(); Shards.Clear(); Towns.Clear(); Food.Clear(); Raiders.Clear(); Home=null; Floats.Clear(); Kinds.Clear(); Known.Clear();
    }
    internal void Fresh(int players,int seed=0)
    {
        Clear();
        if(seed==0) seed=Lab?(int.TryParse(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--seed="))?[7..],out int asked)?asked:20):Random.Shared.Next(1,int.MaxValue);
        Reland(seed); R=new(seed);
        Phase=0; Dna=30; Growth=0; Size=Stages[0].From; Passage=0; Children=0; Grace=8; clock=70;
        Array.Clear(Legacy); ShipPlan=Design.Skiff(); ShipDrawn=false;
        foreach(var id in new[]{"trompe","oeil","flagelle","epine"}) Known.Add(id);
        foreach(var p in Design.Catalog) if(p.Group is Group.Hull or Group.Drive or Group.Tool) Known.Add(p.Id);
        Plane=Terrain.Sea(0,0)-4.6f;
        Nest=new(Terrain.Birth.X,Plane,Terrain.Birth.Y);
        Populate(); Affine.Add(R.Next(2,5));
        var blood=Genes.Founder(R,++GeneId); var origin=Codex.Origins[Math.Clamp(Origin,0,Codex.Origins.Length-1)];
        foreach(var t in origin.Traits) blood.Acquire(t); if(Origin==5) blood.Copies["regen"]=1;
        Enlist(Design.Germ(),blood);
        if(players>1) { var twin=blood.Clone(); twin.Id=++GeneId; for(int i=0;i<14;i++) twin.Body[i]=F(-.6f,.6f); Enlist(Second(),twin); }
        foreach(var h in Heroes) foreach(var t in origin.Traits) foreach(var p in Tree.Get(t).Parts) Known.Add(p);
        Kin=new(){Id=900,Land=true,D=Heroes[0].Plan,Base=1.4f,Clan=1,Gene=blood};
        Drop("machoire",new(Terrain.Birth.X+3.4f,Plane,Terrain.Birth.Y-3),true);
        Drop("nageoire",new(Terrain.Birth.X-5.5f,Plane,Terrain.Birth.Y-2.4f),true);
        Drop("antenne",new(Terrain.Birth.X+2,Plane,Terrain.Birth.Y+7),true);
        Card=default;
    }
    // Un nouveau monde pour chaque lignée.
    void Reland(int seed)
    {
        if(Land.Seed==seed && Land.Dug.Count==0) return;
        Land.QueueFree(); Land=new(seed); AddChild(Land); MoveChild(Land,0);
    }
    static Design Second() { var d=Design.Germ(); d.Name="Germe bis"; d.Skin="d48bff"; d.Belly="fbe6ff"; d.Mark="6a35b0"; d.Pattern=1; return d; }
    internal Hero Enlist(Design d,Genes g)
    {
        var h=new Hero(this,Heroes.Count,d,g){P=Heroes.Count==0?Nest:Heroes[0].P+new Vector3(Size*2,.5f,Size)};
        h.Swimming=Phase<2; h.Zoom=1; h.Pitch=Phase==0?1.28f:.36f;
        if(Heroes.Count>0 && Phase>=2 && !Heroes[0].Swimming) { h.Swimming=false; }
        Heroes.Add(h);
        return h;
    }
    internal void Partner()
    {
        if(Heroes.Count>1) { var h=Heroes[1]; if(planner==h) EndPlan(); foreach(var b in Beasts) { b.Forget(h); if(b.Friend==h) b.Friend=Heroes[0]; } foreach(var f in AllFolk) if(f.Lead==h) f.Order(null); h.Craft?.Free(); foreach(var s in h.Bag.Slots) if(s!=null) Spill(s,h.P); EndGhost(h); h.Leave(); Heroes.RemoveAt(1); Heroes[0].Gone=false; }
        else
        {
            var d=Phase==0 ? Second() : Heroes[0].Plan.Copy();
            if(Phase>0) { (d.Skin,d.Mark)=(d.Mark,d.Skin); d.Name+=" bis"; }
            if(Heroes[0].Craft!=null) { Heroes[0].Say("Pose-toi pour accueillir le second joueur."); return; }
            var twin=Heroes[0].Gene.Clone(); twin.Id=++GeneId; for(int i=0;i<14;i++) twin.Body[i]=Math.Clamp(twin.Body[i]+F(-.5f,.5f),-1.5f,1.5f); Enlist(d,twin).Say("Bienvenue ! Vous partagez l’ADN et les découvertes.",5);
        }
    }

    void Populate()
    {
        var r=new Random(R.Next());
        Bestiary.Fill(this,r);
        var names=new List<string>{"Basalte","Roseaux","Ambre","Cendre","Écume","Racines","Silex","Brume"};
        for(int i=0;i<Land.Rivals.Count;i++)
        {
            var p=Land.Rivals[i];
            var plan=Design.Wild(r,true,r.Next(2)==0?1:4,false); int k=r.Next(names.Count); plan.Name=names[k]; names.RemoveAt(k);
            var t=new Town(this,plan,Land.On(p.X,p.Y),false,plan.Name){Mood=r.Next(-30,26)};
            Towns.Add(t);
            for(int j=0;j<5;j++) t.Expand();
            for(int j=0;j<5;j++) t.Join(t.P+new Vector3(F(-6,6),0,F(3,7)));
        }
    }
    internal void Drop(string id,Vector3 p,bool water)
    {
        var node=new Node3D{Position=p};
        float s=Phase==0?.10f:Phase==1?.28f:.8f;
        node.AddChild(new MeshInstance3D{Mesh=Sculptor.Sample(id),MaterialOverride=Fx.Light(new("ffe48a"),.8f),Scale=Vector3.One*s*2.6f});
        if(Phase>0) node.AddChild(Fx.Beacon(new("ffb01f"),s*18,s*.55f));
        else node.AddChild(new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=s*1.5f,OuterRadius=s*1.65f},MaterialOverride=Fx.Light(new("ffcf4d"),1.2f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        AddChild(node);
        Shards.Add(new(){Id=id,P=p,Node=node,Water=water});
    }
    void ScatterShards()
    {
        foreach(var s in Shards) s.Node.QueueFree();
        Shards.Clear();
        if(Phase==1)
        {
            string[] ids={"machoire","caudale","pedoncule","lanterne","voile","nageoire","antenne","pince","plaque"};
            int n=0; foreach(var id in ids.Where(i=>!Known.Contains(i)))
            { float a=n++*2.4f+.6f,d=14+n*4.6f; var p=Land.On(Mathf.Cos(a)*d,Mathf.Sin(a)*d); if(Terrain.Sea(p)-p.Y<1.5f) p=Land.On(p.X*.6f,p.Z*.6f); Drop(id,p+Vector3.Up*.9f,true); }
        }
        else if(Phase>=2)
        {
            // Chaque fragment repose dans la région où l’espèce qui le portait vivait.
            (string Id,Biome[] In)[] ids={("bec",new[]{Biome.Forest,Biome.Jungle}),("plume",new[]{Biome.Forest}),("corne",new[]{Biome.Forest,Biome.Desert}),("insecte",new[]{Biome.Jungle,Biome.Swamp}),("balancier",new[]{Biome.Snow,Biome.Desert}),("crete",new[]{Biome.Jungle}),("felin",new[]{Biome.Desert,Biome.Forest}),("massue",new[]{Biome.Volcano,Biome.Crystal}),("plaque",new[]{Biome.Desert,Biome.Volcano})};
            foreach(var (id,places) in ids.Where(x=>!Known.Contains(x.Id)))
                for(int t=0;t<400;t++)
                {
                    var site=Land.Sites.Find(s=>s.Kind==places[R.Next(places.Length)]).P; float a=F(0,Mathf.Tau),d=F(t<200?30:0,150); var p=Land.On(site.X+Mathf.Cos(a)*d,site.Y+Mathf.Sin(a)*d);
                    if(!places.Contains(Land.Where(p)) || p.Y-Terrain.Sea(p)<.8f || Land.Normal(p.X,p.Z).Y<.75f || Land.Lava(p) || Shards.Any(s=>s.P.DistanceTo(p)<25)) continue;
                    Drop(id,p+Vector3.Up*1.2f,false); break;
                }
        }
    }

    // ---- Boucle --------------------------------------------------------
    public override void _Process(double delta)
    {
        float dt=Math.Min((float)delta,.05f);
        Layout();
        var move=mouse; mouse=Vector2.Zero;
        foreach(var h in Heroes) { h.Pad.Mouse=Now==State.Play && Input.MouseMode==Input.MouseModeEnum.Captured; h.Pad.Read(Heroes.Count,Now==State.Play?move:Vector2.Zero,dt); }
        Pad.Click=false;
        if(Now is State.Play or State.Title) Advance(dt,Now==State.Title);
        if(Now==State.Edit) { Edit!.Step(dt); }
        if(Now==State.Fork) { ForkTime+=dt; Forker!.Fig.Animate(dt,0,Forker.Swimming); }
        foreach(var h in Heroes) if(!(Now==State.Edit && Edit!.Who==h)) h.Watch(dt,Now!=State.Play);
        if(Now==State.Title) Drift(dt);
        Fx.Tick(dt); Light(dt);
        for(int i=Floats.Count-1;i>=0;i--) { var f=Floats[i]; f.Life-=dt; f.P+=Vector3.Up*dt*Size*.6f; if(f.Life<=0) Floats.RemoveAt(i); else Floats[i]=f; }
        if(Card.Time>0) Card.Time-=dt;
        Sound.Mood=Heroes.Any(h=>h.Craft!=null||Terrain.Below(h.P))?5:RedMoon?4:Phase; Sound.Under=Heroes.Max(h=>h.Craft!=null?0:h.Under);
        if(!Lab)
        {
            var wanted=Now==State.Play && GetWindow().HasFocus() ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
            if(Input.MouseMode!=wanted) Input.MouseMode=wanted;
        }
        Hud.Pointing(dt); Hud.Dream(dt); Hud.QueueRedraw(); Pad.Taps.Clear();
    }
    void Drift(float dt)
    {
        var h=Heroes[0];
        h.Yaw=Time*.12f; h.Pitch=.35f+.1f*Mathf.Sin(Time*.2f);
        var look=h.P; h.Cam.Position=look+new Vector3(Mathf.Sin(h.Yaw),.32f,Mathf.Cos(h.Yaw))*Size*4.2f; h.Cam.LookAt(look+h.Cam.Basis.X*-Size*.9f); h.Atmosphere(dt);
    }
    void Layout()
    {
        var area=Hud.Size; var pixels=(Vector2)GetWindow().Size;
        int n=Now==State.Edit?1:Heroes.Count;
        float scale=Math.Min(1,1920/Math.Max(1,pixels.X));
        for(int i=0;i<Heroes.Count;i++)
        {
            var h=Heroes[i];
            bool shown=!Blind && (Now!=State.Edit || Edit!.Who==h);
            h.Screen.Visible=shown;
            h.View.RenderTargetUpdateMode=shown?SubViewport.UpdateMode.Always:SubViewport.UpdateMode.Disabled;
            float w=area.X/n; int k=n==1?0:i;
            h.Screen.Position=new(k*w,0); h.Screen.Size=new(w,area.Y);
            var want=new Vector2I(Math.Max(64,(int)(pixels.X/n*scale)),Math.Max(64,(int)(pixels.Y*scale)));
            if(h.View.Size!=want) h.View.Size=want;
        }
    }
    internal Rect2 Region(Hero h) => new(h.Screen.Position,h.Screen.Size);

    void Light(float dt)
    {
        // La nuit passe vite quand tout le monde dort.
        if(Now is State.Play or State.Title) clock+=dt*(Now==State.Play&&Heroes.All(h=>h.Asleep||h.Gone)?7:1);
        float a=clock/DayLength*Mathf.Tau;
        SunDir=new Vector3(Mathf.Cos(a)*.75f,Mathf.Sin(a)*.8f+.22f,.42f).Normalized();
        Daylight=Mathf.SmoothStep(-.12f,.22f,SunDir.Y)*(1-Overcast*.22f); Dusk=Mathf.SmoothStep(.42f,.05f,Math.Abs(SunDir.Y-.02f));
        bool space=Heroes.Any(h=>h.Craft!=null && h.Craft.P.DistanceTo(Terrain.Core)>Terrain.Planet+900);
        var dir=SunDir.Y>-.06f || space ? SunDir : new Vector3(-SunDir.X,-SunDir.Y+.3f,SunDir.Z).Normalized();
        sun.LookAtFromPosition(Vector3.Zero,-dir,Math.Abs(dir.Y)>.98f?Vector3.Right:Vector3.Up);
        sun.LightColor=new Color("fff1d6").Lerp(new("ff9a5c"),Dusk*.7f).Lerp(new("8fb4ff"),space?0:1-Daylight);
        sun.LightEnergy=space?1.35f:Heroes.All(h=>Terrain.Below(h.P))?0:Mathf.Lerp(Phase>=2?.2f:.3f,1.2f,Daylight)*(1-Overcast*.45f);
        if(RedMoon&&!space) sun.LightColor=new("ff5a50");
        // En écran partagé, un joueur peut être sous terre pendant que l’autre marche au soleil : le plafond arrête la lumière.
        sun.DirectionalShadowMaxDistance=Mathf.Clamp(Heroes.Max(h=>h.CamDist)*7,3,260);
        sun.ShadowEnabled=!space;
    }

    void Advance(float dt,bool demo)
    {
        Time+=dt; Grace-=dt; Passage=Math.Max(0,Passage-dt);
        float slow=Passage>0 ? .55f : 1; dt*=slow;
        float want=Mathf.Lerp(Stages[Phase].From,Stages[Phase].To,Math.Min(1,Growth));
        Size=Mathf.Lerp(Size,want,Math.Min(1,dt*(Passage>0?1.1f:2.5f)));
        Land.Tick(dt,Event=="secheresse"?.2f:Season switch { 0=>1.5f,3=>.3f,_=>1 });
        if(!demo) Nature(dt);
        if(!demo) foreach(var h in Heroes)
        {
            if(h.Craft!=null) { h.Prompt=""; if(h.Song!=null) { h.Song.Step(dt,h); h.Craft.Step(h,dt*.02f); } else h.Craft.Step(h,dt); }
            else { h.Step(dt); if(Now==State.Play && !h.Gone && !h.Asleep && h.Song==null && h.Hatch>.3f) Context(h,dt); }
            if(Now!=State.Play) return;
        }
        else foreach(var h in Heroes) { h.Fig.Animate(dt,1.4f,true); h.Fig.Root.Transform=new(new Basis(Vector3.Up,.6f*Mathf.Sin(Time*.3f)).Scaled(Vector3.One*Size),h.P+Vector3.Up*Mathf.Sin(Time)*.01f); }
        Raiders=AllFolk.Where(f=>!f.Home.Mine && f.Now==Folk.Task.Raid).ToList();
        for(int i=Beasts.Count-1;i>=0;i--)
        {
            var b=Beasts[i];
            b.Step(dt);
            float far=Heroes.Min(h=>h.P.DistanceTo(b.P));
            bool gone=!b.Alive || b.Friend==null && (b.Kind.Land ? far>(b.Kind.Titan?170:150) || Heroes.All(h=>Terrain.Below(h.P)!=Terrain.Below(b.P)) : far>Math.Max(Size,.1f)*(b.Backdrop?60:33)+b.Size*2);
            if(gone) { b.Fig.Free(); Beasts.RemoveAt(i); }
        }
        foreach(var t in Towns) t.Step(dt);
        Space.Step(dt);
        Census(dt); if(Phase<2) Meals(dt); else { Show(green,Food); Show(red,Food); } Snowfall();
        if(demo) return;
        if(Phase>=2) { Litter(dt); Hold(dt); Incubate(dt); Orphan(); }
        foreach(var h in Heroes) if(h.Fork>=1 && !h.Gone && h.LastHurt>4 && h.Song==null && !h.Asleep && h.Craft==null && h.Placing<0 && h.Building<0 && Threat(h)==null && Phase is >=2 and <5 && Now==State.Play) { OpenFork(h,false); break; }
        if(Now!=State.Play) return;
        Collect(); Story(dt);
        autosave-=dt; if(autosave<=0) { autosave=60; if(!Lab) Save(); }
    }

    internal Hero Nearest(Vector3 p) { Hero best=Heroes.Find(h=>!h.Gone)??Heroes[0]; foreach(var h in Heroes) if(!h.Gone && h.P.DistanceSquaredTo(p)<best.P.DistanceSquaredTo(p)) best=h; return best; }

    // Population relative à l’échelle du joueur : proies, égaux, dangers et géants de fond.
    void Census(float dt)
    {
        census-=dt; if(census>0) return; census=.25f;
        foreach(var h in Heroes)
        {
            if(h.Craft!=null) continue;
            if(h.Swimming)
            {
                int near=Beasts.Count(b=>!b.Kind.Land && !b.Backdrop && b.Friend==null && b.P.DistanceTo(h.P)<Size*33);
                int giants=Beasts.Count(b=>b.Backdrop);
                int wanted=Now==State.Title?9:15;
                for(int i=0;i<3 && near<wanted;i++,near++)
                {
                    float dice=R.NextSingle();
                    float ratio=dice<.46f?F(.35f,.75f):dice<.74f?F(.8f,1.2f):dice<.93f?F(1.35f,2.3f):F(2.6f,4);
                    var pool=Kinds.Where(k=>!k.Land && (ratio>1.3f || !k.Hunter || R.Next(4)==0)).ToList();
                    if(ratio>1.3f && R.Next(5)<2) pool=pool.Where(k=>k.Hunter).ToList();
                    var kind=pool[R.Next(pool.Count)];
                    float a=F(0,Mathf.Tau),d=Size*F(near<5?9:17,28); var p=h.P+new Vector3(Mathf.Cos(a)*d,F(-1,1)*Size*2,Mathf.Sin(a)*d);
                    float s=Size*ratio;
                    if(Terrain.Sea(p)-Land.Ground(p)<s*1.8f) continue;
                    p.Y=Mathf.Clamp(p.Y,Land.Ground(p)+s,Terrain.Sea(p)-s*.5f);
                    Beasts.Add(new(this,kind,s,p));
                }
                // Silhouettes immenses, à l’échelle de la phase suivante.
                if(Phase<=1 && giants<(Phase==0?4:2))
                {
                    float s=Phase==0?F(.8f,1.9f):F(3.5f,5.5f),a=F(0,Mathf.Tau),d=Size*F(16,30)+s*1.5f;
                    var p=h.P+new Vector3(Mathf.Cos(a)*d,0,Mathf.Sin(a)*d);
                    float floor=Land.Ground(p)+s*.45f; p.Y=Phase==0?Math.Max(floor,h.P.Y-F(1.5f,3)-s):floor+F(.2f,2);
                    if(Terrain.Sea(p)-Land.Ground(p)>s*1.5f) Beasts.Add(new(this,Kinds[R.Next(10)],s,p){Backdrop=true,Heading=a+Mathf.Pi*.5f+F(-.4f,.4f)});
                }
            }
            if(Phase>=1 && !h.Gone)
                foreach(var k in Kinds)
                {
                    var den=NestOf(k); if(!k.Land || Terrain.Below(den)!=Terrain.Below(h.P)) continue;
                    float away=den.DistanceTo(h.P); if(away>(k.Titan?140:125) || away<(h.Swimming?0:14)) continue;
                    int have=Beasts.Count(b=>b.Kind==k && b.Friend==null),full=k.Titan?(k.Pop>=1?1:0):Math.Min(k.Herd?5:3,(int)MathF.Ceiling(k.Pop/2.2f));
                    if(have>=full || Beasts.Count>46) continue;
                    var p=den; for(int i=0;i<8;i++) { p=den+new Vector3(F(-9,9),0,F(-9,9)); p=Land.Lay(p with { Y=den.Y }); if((Terrain.Below(p)?Land.Open(p.X,p.Z):p.Y>Terrain.Sea(p)+.3f) && !Land.Lava(p)) break; p=den; }
                    if(Heroes.Any(x=>x.P.DistanceTo(p)<11)) continue;
                    bool young=!k.Titan && R.Next(5)==0; var b=new Beast(this,k,k.Base*F(.85f,1.12f),p+Vector3.Up*k.Base); if(young) b.Age=F(0,60); Beasts.Add(b);
                }
        }
    }

    void Meals(float dt)
    {
        forage-=dt;
        foreach(var h in Heroes)
        {
            if(h.Craft!=null || forage>0) continue;
            if(h.Swimming)
            {
                int near=Food.Count(m=>m.Plant && m.P.DistanceTo(h.P)<Size*24);
                for(int i=0;i<4 && near<46;i++,near++)
                {
                    float a=F(0,Mathf.Tau),d=Size*(near<18?F(3,15):F(9,21)); var p=h.P+new Vector3(Mathf.Cos(a)*d,F(-1,1)*Size,Mathf.Sin(a)*d);
                    if(Terrain.Sea(p)-Land.Ground(p)<Size*.6f) continue;
                    p.Y=Mathf.Clamp(p.Y,Land.Ground(p)+Size*.3f,Terrain.Sea(p)-Size*.15f);
                    float s=Size*F(.07f,.15f); Food.Add(new(){P=p,Plant=true,Size=s,Value=s/Size/.11f,Life=F(30,60)});
                }
            }
            else if(Phase<3 && Food.Count(m=>m.Plant && m.P.DistanceTo(h.P)<34)<9)
            {
                var bush=Land.Props.Where(p=>p.Kind==PropKind.Bush && !p.Gone && p.P.DistanceTo(h.P)<34).OrderBy(_=>R.Next()).FirstOrDefault();
                if(bush!=null) { var p=bush.P+new Vector3(F(-2,2),0,F(-2,2)); p.Y=Land.Ground(p)+.15f; Food.Add(new(){P=p,Plant=true,Size=.15f,Value=1,Life=50}); }
            }
        }
        if(forage<=0) forage=.2f;
        for(int i=Food.Count-1;i>=0;i--)
        {
            var m=Food[i]; m.Life-=dt;
            var h=Nearest(m.P); float gap=h.P.DistanceTo(m.P);
            bool wet=m.P.Y<Terrain.Sea(m.P)-.05f;
            m.V*=MathF.Exp(-(wet?2.5f:.4f)*dt);
            if(!wet) m.V.Y-=9*dt;
            m.P+=m.V*dt;
            if(wet && h.Swimming && gap<Size*14) m.P.Y=Mathf.Lerp(m.P.Y,h.P.Y,Math.Min(1,dt*2.4f));
            float floor=Land.Ground(m.P)+m.Size; if(m.P.Y<floor) { m.P.Y=floor; m.V=Vector3.Zero; }
            bool eats=m.Plant?h.Body.Plant>0:h.Body.Meat>0;
            if(eats && h.Craft==null && h.Hatch>.5f && gap<Size*1.5f) { m.P=m.P.MoveToward(h.P,dt*Size*(5+h.Body.Sense)); }
            if(eats && h.Craft==null && gap<Size*.6f+m.Size) { Eat(h,m); Food.RemoveAt(i); continue; }
            if(!eats && gap<Size*.6f && h.Hint=="") h.Say(m.Plant?"Ta bouche ne prend que la viande.":"Il te faut des mâchoires pour manger de la viande.",2.5f);
            if(m.Life<=0 || gap>Math.Max(40,Size*40) || !m.Plant&&Food.Count>250) Food.RemoveAt(i);
        }
        Show(green,Food.Where(m=>m.Plant)); Show(red,Food.Where(m=>!m.Plant));
    }
    static void Show(MultiMesh field,IEnumerable<Morsel> list)
    {
        int n=0;
        foreach(var m in list) { if(n>=field.InstanceCount) break; field.SetInstanceTransform(n++,new(Basis.Identity.Scaled(Vector3.One*m.Size),m.P)); }
        field.VisibleInstanceCount=n;
    }
    // Poussières en suspension, recyclées autour de la première caméra.
    void Snow()
    {
        var c=Heroes[0].P; float box=Size*24+2;
        bool on=Heroes[0].Craft==null;
        for(int i=0;i<dust.Length;i++)
        {
            if(dust[i]==Vector3.Zero) dust[i]=new(R.NextSingle(),R.NextSingle(),R.NextSingle());
            var p=new Vector3(Mathf.PosMod(dust[i].X*97-c.X/box+Time*.004f,1),Mathf.PosMod(dust[i].Y*53-c.Y/box+Time*.006f,1),Mathf.PosMod(dust[i].Z*71-c.Z/box,1))-Vector3.One*.5f;
            p=c+p*box;
            float s=on && p.Y<Terrain.Sea(p)-.05f ? Size*(.008f+.016f*(i%5)/5f) : .00001f;
            motes.SetInstanceTransform(i,new(Basis.Identity.Scaled(Vector3.One*s),p));
        }
    }

    void Eat(Hero h,Morsel m)
    {
        h.Fig.Jaw=1; h.Hp=Math.Min(1,h.Hp+.05f*m.Value);
        Sound.Play("eat",1.5f-Math.Min(.8f,Size*.35f)+F(-.1f,.1f));
        Fx.Burst(m.P,m.Plant?new("a5ffb8"):new("ffab93"),4,Size*.03f,Size*1.2f,.5f,1);
        float gain=Phase switch { 0=>.03f,1=>m.Plant?.0135f:.026f,_=>0 }/(.65f+.35f*Heroes.Count);
        Growth=Math.Min(1,Growth+gain*m.Value);
        if(!m.Plant) Legacy[0]+=.15f; h.Live(m.Plant?Drive.Plant:Drive.Meat,.5f); h.Live(Drive.Water,.25f);
        Gain(h,m.Plant?1:2,m.P,Children++%4==0);
    }
    internal void Gain(Hero h,int dna,Vector3 at,bool show=true)
    {
        Dna+=dna;
        if(show) Float(at+Vector3.Up*Size*.4f,$"+{(dna<=2&&show?dna*4:dna)} ADN",new("9dffd0"));
    }
    internal void Float(Vector3 p,string text,Color c) { Floats.Add((p,text,c,1.5f)); if(Floats.Count>24) Floats.RemoveAt(0); }
    internal void Announce(string title,string line,float time=4.5f) { if(Card.Time>0 && Card.Full>5) { foreach(var h in Heroes) h.Say(title,4); return; } Card=(title,line,time,time); }
    internal void Alert(Hero h,Beast b) { Sound.Play("bad",.55f,-2); Float(b.P+Vector3.Up*b.Size,"!",new("ff6b5e")); }
    internal bool Learn(string id,string why)
    {
        if(!Known.Add(id)) return false;
        Announce($"Pièce découverte : {Design.Info(id).Name}",$"{why}  {Design.Info(id).Effect}.");
        Sound.Play("found",1,2);
        return true;
    }
    internal void Unlock(Design d)
    {
        // Observer une espèce apprend les pièces simples. Celles qui viennent d’une mutation doivent être vécues ou héritées.
        var p=d.Parts.FirstOrDefault(p=>!Known.Contains(p.Id) && !Tree.PartSource.ContainsKey(p.Id)); if(p!=null) Learn(p.Id,"Observée chez une autre espèce.");
    }
    internal void Slain(Beast b,Hero by)
    {
        Legacy[0]+=b.Kind.Titan?20:1.2f; by.Live(Drive.Fight,b.Kind.Titan?16:2);
        Gain(by,b.Kind.Titan?90:(int)Math.Clamp(3+5*b.Size/Size,3,16),b.P);
        if(b.Kind.Land) b.Kind.Bond=Math.Max(-100,b.Kind.Bond-25);
        if(Phase==2) Growth=Math.Min(1,Growth+(b.Kind.Titan?.4f:.03f));
        by.Fork=Math.Min(1,by.Fork+(b.Kind.Titan?.5f:.02f));
        if(b.Kind.Titan) { Codex.Titans.Add(b.Kind.Title); Codex.Save(); Announce($"{b.Kind.Title} est tombé","Son cœur bat encore. Mange-le pour réveiller un gène enfoui."); }
        b.Kind.Known=true; if(R.Next(b.Kind.Land?2:4)==0) Unlock(b.Kind.D);
    }

    internal IEnumerable<ITarget> Foes(Hero h)
    {
        foreach(var b in Beasts) if(b.Alive && b.Friend==null && !b.Backdrop) yield return b;
        foreach(var t in Towns)
        {
            if(t.Mine) continue;
            foreach(var f in t.People) if(f.Alive && (f.Now==Folk.Task.Raid || !t.Rallied && t.Mood<0)) yield return f;
            if(Phase>=3 && !t.Rallied) yield return t;
        }
    }
    void Collect()
    {
        foreach(var s in Shards) { s.Node.RotateY(.02f); }
        for(int i=Shards.Count-1;i>=0;i--)
        {
            var s=Shards[i];
            if(Phase==0) s.P.Y=Heroes[0].P.Y; s.Node.Position=s.P;
            var h=Nearest(s.P);
            if(h.Craft!=null || new Vector2(h.P.X-s.P.X,h.P.Z-s.P.Z).Length()>Size*.7f+(Phase==0?.12f:.7f) || Math.Abs(h.P.Y-s.P.Y)>Size*1.6f+1) continue;
            Fx.Burst(s.P,new("ffe48a"),24,Size*.08f,Size*3,1.2f);
            Learn(s.Id,"Fragment fossile."); Gain(h,8,s.P); h.Fork=Math.Min(1,h.Fork+.05f);
            s.Node.QueueFree(); Shards.RemoveAt(i);
        }
    }
    static (int Good,int Worth) Worth(string id)
    {
        var it=Goods.Get(id); if(it.Kind==ItemKind.Food) return it.Tox>=15||it.Food<4?(-1,0):(0,Math.Max(1,(int)MathF.Round(it.Food/7)));
        return id switch { "bois"=>(1,1),"pierre"=>(2,1),"silex"=>(2,1),"obsidienne"=>(2,2),"cuivre"=>(3,1),"fer"=>(3,2),"lingot"=>(3,3),"acier"=>(3,5),"cristal"=>(4,3),"ambre"=>(4,4),"ferceleste"=>(4,8),_=>(-1,0) };
    }
    internal bool HasGoods(Hero h)=>h.Bag.Slots.Any(s=>s!=null&&Worth(s.Id).Good>=0);
    void Deposit(Hero h)
    {
        var sum=new int[Town.Goods];
        for(int i=0;i<h.Bag.Slots.Count;i++) if(h.Bag.Slots[i] is {} s && Worth(s.Id) is var (g,w) && g>=0) { sum[g]+=w*s.N; h.Bag.Slots[i]=null; }
        for(int i=0;i<Town.Goods;i++) if(sum[i]>0) { Home!.Stock[i]+=sum[i]; Float(Home.P+Vector3.Up*(3+i*.7f),$"+{sum[i]} {Town.GoodNames[i]}",Town.GoodColors[i]); }
        Sound.Play("found",1.4f,-6);
    }

    // Actions proposées selon ce qui se trouve devant le joueur.
    void Context(Hero h,float dt)
    {
        var pad=h.Pad; string use=pad.Name(Act.Use);
        if(h.Menu!=null) { Orders(h); return; }
        if(Phase>=2 && Setting(h,dt)) return;
        if(pad.Hit(Act.Evolve) && h.Building<0)
        {
            if(h.LastHurt<2 || Phase>=2 && Threat(h)!=null) h.Say("Trop dangereux pour l’instant. Éloigne-toi.",2);
            else if(Phase>=2 && h.Food<30) h.Say("Muer demande des réserves : mange d’abord (30).",3);
            else if(h.Grown<1) h.Say("Ton corps grandit encore. Attends l’âge adulte.",2.5f);
            else { OpenEditor(h,false); return; }
        }
        if(pad.Hit(Act.Panel) && Phase>=1) { OpenPanel(h,Phase<2?1:0); return; }
        if(Phase>=2)
        {
            if(pad.Hit(Act.Whistle)) { if(Home!=null && Pack.Count==0) Whistle(h); else if(Pack.Count>0) { h.Menu="ordres"; h.Choice=0; h.V=Vector3.Zero; pad.Swallow(); return; } else h.Say("Tu es seul. Personne ne répond.",2); }
            if(pad.Hit(Act.Item)) { h.UseSlot(h.Slot); if(Now!=State.Play) return; }
            if(pad.Hit(Act.Focus) && !(Home!=null && h.P.DistanceTo(Home.P)<Home.Radius+4)) { h.Slot=(h.Slot+1)%h.Bag.Slots.Count; Sound.Play("click",1.2f,-6); }
        }
        if(Home!=null) { Build(h,dt); if(h.Building>=0) return; }
        else if(pad.Hit(Act.Build)) { int i=h.Bag.Slots.FindIndex(s=>s!=null&&Goods.Get(s.Id).Kind==ItemKind.Build); if(i>=0) { h.Placing=i; pad.Swallow(); } else h.Say($"Rien à poser. Fabrique d’abord ({pad.Name(Act.Panel)}).",2.5f); return; }
        // Creuser un passage depuis la surface
        if(Phase>=2 && !h.Swimming && !Terrain.Below(h.P) && h.Plan.Has("pelle") && pad.Held(Act.Down) && pad.Move.Length()<.2f)
        {
            tunnel+=dt*(.5f+h.M.Dig*.15f); h.Fig.Reach=1; h.Prompt=$"Creuse…  {(int)(tunnel*50)} %"; if(R.Next(5)==0) { Fx.Burst(h.P-Vector3.Up*h.Fig.Stand*h.Size*.8f,Dust(h.P),5,.12f,3,.7f,-9); Sound.Play("chop",1.5f,-7); }
            if(tunnel>2) { tunnel=0; if(Math.Abs(h.P.X)>200||Math.Abs(h.P.Z-Terrain.Core.Z)>200||Land.Gates.Any(g=>g.Top.DistanceTo(h.P)<14)) h.Say("La roche est trop épaisse ici.",2.5f); else { Land.Dig(new(h.P.X,0,h.P.Z),6); Descend(h,Land.Pierce(new(h.P.X,h.P.Z),true)); h.Live(Drive.Dig,6); } }
            return;
        }
        tunnel=0;
        // Au pied du foyer, verser et grandir passent avant le coffre ou le nid voisins.
        bool council=Home is {} hq && h.P.DistanceTo(hq.P)<hq.Radius+2.8f && (HasGoods(h)||hq.Level<5&&hq.Missing()=="");
        if(Phase>=2 && !council && Hearthside(h)) return;

        if(Home is {} home)
        {
            if(home.Level>=5 && home.Rocket!=null && h.P.DistanceTo(home.Pad)<9)
            {
                h.Prompt=ShipDrawn?$"{use}  Décoller     {pad.Name(Act.Evolve)}  Redessiner le vaisseau":$"{use}  Dessiner ton vaisseau";
                if(pad.Hit(Act.Use)) { if(!ShipDrawn) OpenEditor(h,true); else Launch(h); }
                return;
            }
            if(h.P.DistanceTo(home.P)<home.Radius+3.6f)
            {
                // Le grenier nourrit aussi le chef : quelques bouchées par seconde, prises sur le stock commun.
                if(h.Food<88 && home.Stock[0]>4) { h.Meal+=dt; if(h.Meal>.5f) { h.Meal=0; home.Stock[0]--; h.Food=Math.Min(100,h.Food+7); h.Fig.Nibble=1; h.Fig.Jaw=1; Sound.Play("eat",1,-6); } }
                if(HasGoods(h)) { h.Prompt=$"{use}  Verser au grenier     {pad.Name(Act.Panel)}  Tribu"; if(pad.Hit(Act.Use)) Deposit(h); }
                else if(home.Level<5)
                {
                    string missing=home.Missing();
                    h.Prompt=missing==""?$"{use}  Faire grandir le foyer : {Town.Ages[home.Level+1]}":$"{Town.Ages[home.Level+1]} :  {missing}";
                    if(missing=="" && pad.Hit(Act.Use)) { home.Advance(); if(home.Level==3) Cross(4); else Announce(Town.Ages[home.Level],home.Level==5?"Le pas de tir t’attend à côté du foyer.":"Les bâtiments se transforment, de nouveaux plans s’ouvrent."); }
                }
                if(pad.Hit(Act.Focus)) Priority();
                return;
            }
        }
        foreach(var t in Towns)
        {
            if(t.Mine || t.Rallied || h.P.DistanceTo(t.P)>t.Radius+7 || Phase<2) continue;
            if(Phase<3) { h.Prompt=$"{t.Name} t’observe. Fonde d’abord ta tribu."; return; }
            h.Prompt=$"{t.Name} ({(int)t.Mood})     {use}  Chanter     {pad.Name(Act.Focus)}  Offrir 10 vivres     {pad.Name(Act.Attack)}  Attaquer le foyer";
            if(pad.Hit(Act.Use))
                h.Song=new(this,t.Name,t.P,t.Level>=3?4:3,2,Voice(h),win=>{ t.Mood+=win?30:-6; if(win) { Legacy[1]+=3; h.Live(Drive.Social,4); Float(t.P+Vector3.Up*4,"+30 amitié",new("ffd1e0")); } if(t.Mood>=100) t.Rally(h); });
            if(pad.Hit(Act.Focus))
            {
                if(Home==null || Home.Stock[0]<10) h.Say("Il te faut 10 vivres au grenier.",2.5f);
                else { Home.Stock[0]-=10; t.Mood+=15; Legacy[1]+=1; Sound.Play("found"); Float(t.P+Vector3.Up*4,"+15 amitié",new("ffd1e0")); if(t.Mood>=100) t.Rally(h); }
            }
            return;
        }
        // Une créature : la nourrir ou chanter avec elle
        Beast? friend=null; float gap=Size*2.2f+1;
        foreach(var b in Beasts)
        {
            if(b.Backdrop || b.Anger>0 || !b.Kind.Land || b.Kind.Titan || b.Friend!=null&&b.Loyalty>92&&b.Food>70) continue;
            float d=b.P.DistanceTo(h.P)-b.Size*.6f+(b.Friend!=null?1.2f:0); if(d<gap) { gap=d; friend=b; }
        }
        if(friend!=null && Phase>=2 && !h.Swimming)
        {
            var b=friend; int food=h.Bag.Slots.FindIndex(s=>s!=null&&Likes(b,s.Id));
            if(b.Friend!=null)
            {
                if(food<0) return; h.Prompt=$"{use}  Nourrir {b.Label}  ({b.Role}, faim {100-b.Food:0} %)";
                if(pad.Hit(Act.Use)) { b.Food=Math.Min(100,b.Food+Goods.Get(h.Bag.Slots[food]!.Id).Food*1.8f); b.Loyalty=Math.Min(100,b.Loyalty+7); h.Bag.One(food); b.Fig.Nibble=1; Sound.Play("eat"); Fx.Burst(b.P+Vector3.Up*b.Size,new("ffb0cf"),7,.09f,1.5f,.9f,1); h.Live(Drive.Social,1.2f); }
                return;
            }
            bool full=Pack.Count>=PackLimit; int trust=b.Kind.Bond;
            h.Prompt=full?$"{b.Label} : ta meute est complète ({Pack.Count}/{PackLimit})":(food>=0?$"{use}  Offrir {Goods.Get(h.Bag.Slots[food]!.Id).Name.ToLowerInvariant()}":$"{use}  Chanter")+$"  ·  {b.Label}{(b.Kind.Hunter?" (farouche)":"")}  ·  confiance {Math.Max(0,trust)} %";
            if(full || !pad.Hit(Act.Use)) return;
            if(food>=0 && trust<60) { h.Bag.One(food); b.Kind.Bond=Math.Min(100,trust+(b.Kind.Hunter?14:22)); b.Fig.Nibble=1; b.Hunger=0; h.Live(Drive.Social,1.5f); Sound.Play("eat"); Fx.Burst(b.P+Vector3.Up*b.Size,new("ffb0cf"),7,.09f,1.5f,.9f,1); return; }
            float hard=b.Kind.Hunter?4:3;
            h.Song=new(this,b.Label,b.P,(int)hard,2,Voice(h)+trust*.03f-(b.Kind.Hunter?2:0),win=>{
                if(!win) { b.Kind.Bond-=8; if(b.Kind.Hunter) { b.Anger=8; b.Prey=h; } else b.Fear=3; h.Say("Raté. Offrir à manger d’abord aide beaucoup.",3); return; }
                b.Kind.Bond=Math.Min(100,Math.Max(0,b.Kind.Bond)+45); Legacy[1]+=4; h.Live(Drive.Social,7); if(h.Gene.Practice("chant",.12f)) h.Master("chant"); Gain(h,12,b.P); b.Kind.Known=true; Unlock(b.Kind.D);
                if(b.Kind.Bond<(b.Kind.Hunter?85:60)) { h.Say($"{b.Label} t’accepte un peu mieux ({b.Kind.Bond} %).",3); return; }
                Welcome(b,h);
            });
        }
    }
    float tunnel;
    float Voice(Hero h)=>h.Body.Charm+h.M.Social+Legacy[1]*.02f;
    static bool Likes(Beast b,string id) { var it=Goods.Get(id); if(!it.Edible||it.Food<4||it.Tox>14&&!b.Gene.Has("foie")) return false; return it.Diet==Diet.Meat?b.Fig.Plan.Totals.Meat>0:it.Diet is Diet.Plant or Diet.Fungus?b.Fig.Plan.Totals.Plant>0:it.Diet==Diet.Mineral&&b.Gene.Has("lithophage"); }
    internal void Welcome(Beast b,Hero h)
    {
        b.Friend=h; b.Asleep=false; b.Prey=null; b.Loyalty=58; b.Food=70; if(b.Name==""||b.Name==b.Kind.D.Name+" rare") b.Name=Christen(); b.Bless(b.Gene.Id>=1000?Individual(b.Gene):b.Gene); b.Kind.Pop=Math.Max(0,b.Kind.Pop-1);
        Announce($"{b.Name} rejoint ta meute",$"{b.Role}. {(b.Gene.Expressed.Any()?"Gènes : "+string.Join(", ",b.Gene.Expressed.Take(3).Select(id=>Tree.Get(id).Name))+".":"")}",4);
    }
    Genes Individual(Genes species) { var g=species.Clone(); g.Id=++GeneId; for(int i=0;i<14;i++) g.Body[i]=Math.Clamp(g.Body[i]+F(-.6f,.6f),-1.5f,1.5f); foreach(var id in g.Copies.Keys.ToArray()) if(g.Copies[id]==3&&R.Next(4)==0&&!Tree.Get(id).Recessive) g.Copies[id]=1; return g; }
    void Orders(Hero h)
    {
        var pad=h.Pad; h.Prompt=""; int n=Beast.Orders.Length;
        if(Math.Abs(pad.Move.X)>.6f) { if(!h.Stick) { h.Choice=(h.Choice+n+(pad.Move.X>0?1:-1))%n; h.Stick=true; Sound.Play("click",1.2f,-6); } } else h.Stick=false;
        if(h.Index==0&&!Lab) for(int i=0;i<n;i++) if(Pad.Phys(Key.Key1+i)) { h.Choice=i; h.Menu=null; Command(h,(Order)i); pad.Swallow(); return; }
        if(pad.Hit(Act.Whistle)||pad.Hit(Act.Use)||pad.Hit(Act.Attack)) { h.Menu=null; Command(h,(Order)h.Choice); pad.Swallow(); }
        else if(pad.Hit(Act.Dash)||pad.Hit(Act.Evolve)) { h.Menu=null; pad.Swallow(); }
    }
    void Whistle(Hero h)
    {
        Sound.Play("note",2); Sound.Play("note",2.5f);
        var mine=Home!.People.Where(f=>f.Lead==h).ToList();
        if(mine.Count>0) { foreach(var f in mine) f.Order(null); h.Say("Les habitants reprennent leur travail.",2.5f); return; }
        int n=0; foreach(var f in Home.People.Where(f=>f.Now!=Folk.Task.Follow && f.P.DistanceTo(h.P)<30).OrderBy(f=>f.P.DistanceTo(h.P)).Take(7)) { f.Order(h); n++; }
        h.Say(n>0?$"{n} habitants te suivent et se battent avec toi.":"Personne à portée.",2.5f);
    }
    // ---- Carnet -----------------------------------------------------------------
    internal Hero? Reader; internal int Page;
    internal void OpenPanel(Hero h,int page) { Reader=h; Page=page; Now=State.Panel; Sound.Play("click"); }
    internal void ClosePanel() { Now=State.Play; OpenChest=null; Reader=null; foreach(var h in Heroes) h.Pad.Swallow(); }
    void Priority()
    {
        Home!.Focus=Home.Focus>=4?-1:Home.Focus+1;
        foreach(var h in Heroes) h.Say("Priorité des habitants : "+(Home.Focus<0?"équilibrée":Town.GoodNames[Home.Focus]),2.5f);
        Sound.Play("click");
    }
    MeshInstance3D? plan; ShaderMaterial? planSkin; int planKind=-1; Hero? planner; float planTurn;
    void Build(Hero h,float dt)
    {
        var pad=h.Pad; int last=Town.Plans.Length-2;
        if(planner!=null && planner!=h) return;
        if(pad.Hit(Act.Build)) { h.Building=h.Building<0?0:-1; if(h.Building<0) EndPlan(); else planner=h; pad.Swallow(); Sound.Play("click"); return; }
        if(h.Building<0) return;
        if(pad.Hit(Act.Focus)) h.Building=(h.Building+1)%(last+1);
        if(pad.Hit(Act.Whistle)) h.Building=(h.Building+last)%(last+1);
        if(!Lab && h.Index==0) for(int i=0;i<=last;i++) if(Pad.Phys(Key.Key1+i)) h.Building=i;
        if(pad.Held(Act.Use)) planTurn+=dt*2;
        var at=h.P+h.Front*(Size*1.4f+Town.Plans[h.Building].Radius); at.Y=Land.Ground(at);
        if(plan==null) { planSkin=Terrain.Material("solid"); planSkin.SetShaderParameter("ghost",1f); planSkin.SetShaderParameter("top",1000f); plan=new(){MaterialOverride=planSkin}; AddChild(plan); }
        if(planKind!=h.Building) { planKind=h.Building; plan.Mesh=Architect.House(planKind,Home!.Level,out _); }
        plan.Position=at; plan.Rotation=new(0,h.Heading+planTurn,0);
        string no=Home!.Block(h.Building,at);
        planSkin!.SetShaderParameter("bad",no==""?0f:1f);
        h.Prompt=no==""?$"{pad.Name(Act.Attack)}  Poser     {pad.Name(Act.Focus)}  Suivant     {pad.Name(Act.Use)}  Tourner     {pad.Name(Act.Build)}  Ranger":$"{no}     {pad.Name(Act.Focus)}  Suivant     {pad.Name(Act.Build)}  Ranger";
        if(!pad.Hit(Act.Attack)) return;
        if(no!="") { Sound.Play("bad"); return; }
        Home.Place(h.Building,at,h.Heading+planTurn);
        Sound.Play("chop",.8f,3); Fx.Burst(at+Vector3.Up*.5f,new("d8c094"),20,.15f,4,.9f,-5);
        h.Say("Frappe le chantier pour le monter plus vite.",3);
        h.Building=-1; EndPlan();
    }
    internal void EndPlan() { plan?.QueueFree(); plan=null; planKind=-1; planner=null; }

    internal string Hearth(Vector3 p)
    {
        if(Land.Ground(p)-Terrain.Sea(p)<1) return "Trop près de l’eau";
        if(Land.Normal(p.X,p.Z).Y<.93f) return "Cherche un terrain plus plat";
        if(Towns.Any(t=>t.P.DistanceTo(p)<75)) return "Trop près d’un autre peuple";
        return "";
    }
    internal void Found(Vector3 p,Hero h)
    {
        p.Y=Land.Ground(p); Nest=p+Vector3.Up*Size;
        Home=new(this,Heroes[0].Plan.Copy(),p,true,Heroes[0].Plan.Name); Towns.Add(Home);
        Home.Stock[0]=16; Home.Stock[1]=8;
        // Les enfants restent à tes côtés. Le reste de la meute devient le premier peuple.
        foreach(var b in Pack.Where(b=>!b.Child||!b.Own)) { var f=Home.Join(b.P,b.Own?b.Fig.Plan:b.Kind.D); f.Name=b.Label; b.Fig.Free(); Beasts.Remove(b); }
        Codex.Tribes++; Codex.Save();
        Cross(3);
    }
    internal void Cross(int phase)
    {
        if(phase<=Phase) return;
        Phase=phase; if(phase!=3) Growth=0; else Growth=1; Passage=3.2f; Grace=8;
        var s=Stages[phase];
        Card=(s.Name,s.Line,6.5f,6.5f);
        Sound.Play("grow",1.1f-phase*.09f,4);
        foreach(var h in Heroes) { Fx.Burst(h.P,new("c9ffe9"),40,Size*.09f,Size*5,1.6f,1); h.Hp=1; if(phase==4) h.Zoom=Math.Max(h.Zoom,3); if(phase==1) { h.Pitch=.9f; } }
        if(phase is 1 or 2) ScatterShards();
        if(phase==1) foreach(var h in Heroes) h.Fork=0;
        if(phase==2)
        {
            Nest=Heroes[0].P; Learn("patte",""); Known.Add("pince"); Kin.D=Heroes[0].Plan; Food.Clear(); Clutch=0;
            foreach(var h in Heroes) { h.Food=85; h.Warm=h.Tox=0; h.Breath=1; h.Fork=.45f; h.Refresh(); }
            Card=(s.Name,s.Line,6.5f,6.5f);
        }
        // Chaque sortie de milieu force un choix de lignée.
        if(phase==1) OpenFork(Heroes[0],false,new[]{"hydro","camouflage","epineux","coureur","sangfroid","flair","immunite"}.Where(id=>!Heroes[0].Gene.Has(id)&&Heroes[0].Gene.Obstacle(Tree.Get(id))=="").OrderBy(_=>R.Next()).Take(3).ToArray());
        if(phase==2) OpenFork(Heroes[0],false,new[]{"branchies","poumons",R.Next(2)==0?"graisse":"sudation"});
        if(!Lab) CallDeferred(nameof(SaveLater));
    }
    void SaveLater()=>Save();

    void Story(float dt)
    {
        Mark=null;
        var h=Heroes[0]; string evolve=h.Pad.Name(Act.Evolve);
        switch(Phase)
        {
            case 0:
                Goal=Growth<.15f?$"{h.Pad.MoveName} pour nager. Mange le plancton vert.":Shards.Count>0&&Dna>20?"Ramasse les fragments dorés : ils débloquent des pièces.":$"Grandis. {evolve} ouvre l’éditeur quand tu as de l’ADN.";
                if(Shards.Count>0) Mark=Shards.OrderBy(s=>s.P.DistanceTo(h.P)).First().P;
                if(Growth>=1) Cross(1);
                break;
            case 1:
                if(Growth>.45f && !Known.Contains("patte")) Learn("patte","Ton corps est prêt pour la terre ferme.");
                bool legs=Heroes.All(x=>x.Plan.HasLegs);
                if(Growth>=1) { Goal=legs?"Nage vers la plage et sors de l’eau.":$"{evolve} : ajoute des pattes, puis rejoins la plage."; Mark=Shore(h.P); }
                else { Goal=!Known.Contains("patte")?"Chasse, grandis, ramasse les fragments dorés du fond.":"Continue de grandir avant de quitter l’eau."; if(Shards.Count>0) Mark=Shards.OrderBy(s=>s.P.DistanceTo(h.P)).First().P; }
                var out1=Heroes.Find(x=>x.Plan.HasLegs && x.Grounded && !x.Swimming && Land.Depth(x.P)<-.1f);
                if(Growth>=1 && out1!=null) Cross(2);
                break;
            case 2: Guide(h); break;
            case 3:
            case 4:
            {
                var t=Home!; bool ready=t.Missing()=="";
                int huts=t.Houses.Count(x=>x.Kind==0);
                if(Raiders.Count>0) { Goal=$"Défends le foyer. {h.Pad.Name(Act.Whistle)} rassemble les habitants."; Mark=Raiders[0].P+Vector3.Up*2; }
                else if(t.Houses.Count==0) Goal=t.Stock[1]<8?$"Coupe du bois et verse-le au foyer ({h.Pad.Name(Act.Use)}).":$"{h.Pad.Name(Act.Build)} : choisis une hutte et pose-la près du foyer.";
                else if(ready) { Goal=t.Level==5?"":"Tout est prêt. Va au foyer pour le faire grandir."; Mark=t.P+Vector3.Up*4; }
                else if(t.Level>=2 && !t.Houses.Any(x=>x.Kind==4)) Goal="Bâtis un cercle des récits pour produire du savoir.";
                else if(t.Level>=2 && !t.Houses.Any(x=>x.Kind==5) && t.Level>=3) Goal="Bâtis une forge pour produire du métal.";
                else if(t.Level is 3 or 4 && Towns.Count(x=>x.Rallied)<Town.Steps[t.Level][6]) { var o=Towns.Where(x=>!x.Mine&&!x.Rallied).OrderBy(x=>x.P.DistanceTo(h.P)).First(); Goal=$"Rallie {o.Name} : chante, offre des vivres ou prends son foyer."; Mark=o.P+Vector3.Up*6; }
                else Goal=$"{Town.Ages[t.Level+1]} :  {t.Missing()}";
                if(t.Level>=5) { Goal="Rejoins le pas de tir."; Mark=t.Pad+Vector3.Up*6; }
                break;
            }
            default:
            {
                if(h.Craft==null) { Goal="Reprends ton vaisseau quand tu veux."; Mark=Home!.Pad+Vector3.Up*6; break; }
                if(Space.Gate!=null && !Space.Won) { Goal="Traverse l’anneau d’or."; Mark=Space.GateAt; break; }
                var w=Space.Worlds.Where(x=>!x.Alive).OrderBy(x=>x.P.DistanceTo(h.P)).FirstOrDefault();
                if(w!=null) { Goal=w.People!=null?$"{w.Name} est habitée. Va la saluer.":$"Éveille {w.Name} : {w.Stage.ToLowerInvariant()}."; Mark=w.P; }
                else Goal="Explore librement.";
                break;
            }
        }
    }
    internal Vector3 Shore(Vector3 p)
    {
        Vector3 best=p; float score=float.MaxValue;
        for(int i=0;i<24;i++) for(int d=6;d<150;d+=6)
        {
            float a=Mathf.Tau*i/24; var q=Land.On(p.X+Mathf.Cos(a)*d,p.Z+Mathf.Sin(a)*d);
            if(q.Y-Terrain.Sea(q)<.7f) continue;
            float s=d+Math.Max(0,q.Z+40)*.25f; if(s<score) { score=s; best=q; }
            break;
        }
        return best+Vector3.Up;
    }
    // Conseils pour survivre, jamais obligatoires. Le premier qui manque s’affiche.
    void Guide(Hero h)
    {
        string bag=h.Pad.Name(Act.Panel),hit=h.Pad.Name(Act.Attack); bool Has(string id)=>Sites.Any(s=>s.Id==id); var needs=TribeNeeds(CampAt??h.P,h);
        var threat=Threat(h);
        if(threat!=null) { Goal=threat.Kind.Titan?"Regarde le sol : les zones rouges annoncent ses coups.":"On te chasse ! Cours, plonge, grimpe ou allume une torche."; return; }
        if(h.Food<30) { Goal="Trouve à manger : buissons, racines, champignons, proies."; Mark=Land.Near(h.P,70).Where(p=>p.Kind==PropKind.Bush).OrderBy(p=>p.P.DistanceTo(h.P)).FirstOrDefault()?.P+Vector3.Up; return; }
        if(h.Fatigue>80) { Goal=Has("nid")||Has("abri")?"Va dormir au camp.":"Fabrique un nid pour dormir (fibres et bois)."; if(CampAt is {} c) Mark=c+Vector3.Up*2; return; }
        if(h.Hands==0) { Goal=$"Sans bras, pas d’outils. {h.Pad.Name(Act.Evolve)} : ajoute une pince à ton corps ({Design.Info("pince").Cost} ADN)."; return; }
        if(!Seen.Contains("fibre")) { Goal=$"Frappe les roseaux ({hit}) pour des fibres, les arbres pour du bois."; Mark=Land.Near(h.P,90).Where(p=>p.Kind==PropKind.Reed).OrderBy(p=>p.P.DistanceTo(h.P)).FirstOrDefault()?.P+Vector3.Up; return; }
        if(!Seen.Contains("table")&&!Has("table")) { Goal=$"Fabrique un établi : 6 bois, 3 pierres ({bag})."; return; }
        if(!Has("feu")) { Goal=$"Pose un feu de camp avant la nuit : 4 bois, 1 silex ({bag})."; return; }
        if(Pack.Count==0) { Goal="Offre à manger à une espèce paisible, puis chante avec elle."; var nest=Kinds.Where(k=>k.Land&&!k.Hunter&&!Terrain.Below(k.Nest)).OrderBy(k=>k.Nest.DistanceTo(h.P)).FirstOrDefault(); if(nest!=null) Mark=nest.Nest+Vector3.Up*2; return; }
        if(!Has("nid")) { Goal="Fabrique un nid : ta lignée doit te survivre."; return; }
        if(Children==0) { Goal="Amène un compagnon de confiance au nid. Sans descendant, la mort est définitive."; Mark=Sites.Find(s=>s.Id=="nid")!.P+Vector3.Up*2; return; }
        if(needs.All(n=>n.Ok) && !Seen.Contains("ambre")) { Goal="Le totem demande une goutte d’ambre. Les kapoks de la jungle en cachent parfois."; Mark=Land.Near(h.P,260).Where(p=>p.Kind==PropKind.Kapok).OrderBy(p=>p.P.DistanceTo(h.P)).FirstOrDefault()?.P+Vector3.Up*4; return; }
        var next=needs.Find(n=>!n.Ok); Goal=next.Text!=null?$"Vers la tribu : {next.Text}.":Seen.Contains("totem")?"Pose le totem au cœur du camp.":$"Fabrique le totem tribal à l’établi ({bag}).";
    }

    internal void OpenEditor(Hero h,bool ship) { Edit=new(this,h,ship); Now=State.Edit; Sound.Play("grow",1.5f,-4); }
    internal void CloseEditor(bool keep)
    {
        var e=Edit!; Edit=null; Now=State.Play;
        e.Finish(keep);
        foreach(var h in Heroes) { h.Pad.Swallow(); h.Snap(); }
        if(e.ForShip) { if(keep) { ShipPlan=e.D; ShipDrawn=true; Home!.Rocket?.Wear(ShipPlan); } return; }
        if(!keep) return;
        float hp=e.Who.Hp; e.Who.Wear(e.D); e.Who.Hp=Phase>=2?Math.Max(.15f,hp):1; if(Phase>=2) { e.Who.Food-=18; e.Who.Fatigue=Math.Min(100,e.Who.Fatigue+8); } else Children++;
        if(!e.Who.Swimming) e.Who.P.Y=Land.Ground(e.Who.P)+e.Who.Fig.Stand*Size;
        if(Phase<2) Nest=e.Who.P; Grace=4;
        if(e.Who.Index==0) Kin.D=e.Who.Plan;
        if(Home!=null && e.Who.Index==0) { Home.Plan=e.D.Copy(); foreach(var f in Home.People.Where(f=>!Kinds.Any(k=>k.D==f.Fig.Plan))) f.Fig.Wear(Home.Plan,true); }
        Fx.Burst(e.Who.P,new("fff4d8"),30,Size*.08f,Size*3.5f,1.2f); Sound.Play("found",.9f);
        e.Who.Say(Phase>=2?"Mue terminée. Elle t’a coûté des forces.":$"{e.D.Name} éclot.",4);
    }
    internal void Launch(Hero h)
    {
        h.Craft=new(this,Home!.Pad+Vector3.Up*4){Yaw=h.Yaw}; h.Zoom=1; h.Fig.Root.Visible=false;
        foreach(var f in AllFolk) if(f.Lead==h) f.Order(null);
        Home.Rocket!.Root.Visible=false;
        Sound.Play("boom",.8f,4); Fx.Burst(Home.Pad+Vector3.Up,new("ffd9a0"),60,.5f,16,2);
        if(Phase<5) Cross(5);
    }
    internal void Dock(Hero h)
    {
        h.Craft?.Free(); h.Craft=null; h.Snap(); h.Zoom=2;
        h.P=Home!.Pad+new Vector3(h.Index*2-1,0,7); h.P.Y=Land.Ground(h.P)+h.Fig.Stand*Size; h.V=Vector3.Zero; h.Swimming=false; h.Fig.Root.Visible=true; h.Pad.Swallow();
        if(!Heroes.Any(x=>x.Craft!=null)) Home.Rocket!.Root.Visible=true;
        Sound.Play("dash",.6f);
    }

    // ---- Entrées de l’interface ----------------------------------------
    public override void _Input(InputEvent e)
    {
        if(e is InputEventMouseMotion m) { mouse+=m.Relative; }
        if(e is InputEventMouseButton {Pressed:true} w && Now==State.Play && Heroes.Count>0)
        {
            bool slot=w.ShiftPressed&&Phase>=2; if(w.ButtonIndex==MouseButton.WheelDown) { if(slot) Heroes[0].Slot=(Heroes[0].Slot+1)%Heroes[0].Bag.Slots.Count; else Heroes[0].Zoom*=1.09f; } else if(w.ButtonIndex==MouseButton.WheelUp) { if(slot) Heroes[0].Slot=(Heroes[0].Slot+Heroes[0].Bag.Slots.Count-1)%Heroes[0].Bag.Slots.Count; else Heroes[0].Zoom/=1.09f; }
        }
        if(e is InputEventKey {Pressed:true,Echo:false} tap) Pad.Taps.Add(tap.PhysicalKeycode);
        if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} && Now==State.Play) Pad.Click=true;
        if(e is InputEventPanGesture pan && Now==State.Play) Heroes[0].Zoom*=1+Mathf.Clamp(pan.Delta.Y,-3,3)*.03f;
        if(e is InputEventMagnifyGesture pinch && Now==State.Play) Heroes[0].Zoom/=Mathf.Clamp(pinch.Factor,.8f,1.25f);
        var key=e is InputEventKey {Pressed:true,Echo:false} k?k.Keycode:Key.None;
        bool start=e is InputEventJoypadButton {Pressed:true,ButtonIndex:JoyButton.Start};
        if(key==Key.F11) { Fullscreen(); return; }
        if(Now==State.Edit) { Edit!.Input(e,key); return; }
        if(Now is State.Fork or State.Panel or State.Over or State.Origin) { Hud.Feed(e,key); return; }
        // Les chiffres choisissent l’emplacement, un second appui l’utilise.
        if(Now==State.Play && Phase>=2 && Heroes[0].Building<0 && Heroes[0].Menu==null && Heroes[0].Craft==null && e is InputEventKey {Pressed:true,Echo:false} num && num.PhysicalKeycode is >=Key.Key1 and <=Key.Key9) { var h0=Heroes[0]; int i=(int)(num.PhysicalKeycode-Key.Key1); if(i<h0.Bag.Slots.Count&&!h0.Gone&&!h0.Asleep) { if(h0.Slot==i) h0.UseSlot(i); else { h0.Slot=i; Sound.Play("click",1.2f,-6); } } }
        if(key==Key.F5 && Now==State.Play) { Heroes[0].Say(Save()?"Partie sauvegardée.":"La sauvegarde a échoué.",2); return; }
        if(key==Key.F2 && Now==State.Play) { Partner(); return; }
        if(key==Key.Escape || start)
        {
            if(Now==State.Play) { if(Heroes[0].Placing>=0) Heroes[0].Stow(); else if(Heroes[0].Menu!=null) Heroes[0].Menu=null; else if(Heroes[0].Building>=0) { Heroes[0].Building=-1; EndPlan(); } else { Now=State.Pause; Hud.Cursor=0; } return; }
            if(Now==State.Pause) { Resume(); return; }
        }
        if(Now is State.Title or State.Pause) Hud.Menu(e,key);
    }
    internal void Fullscreen() { var win=GetWindow(); win.Mode=win.Mode==Window.ModeEnum.Fullscreen?Window.ModeEnum.Windowed:Window.ModeEnum.Fullscreen; }
    internal void Resume() { Now=State.Play; foreach(var h in Heroes) h.Pad.Swallow(); }
    internal void Begin(int players)
    {
        // La partie précédente reste récupérable à côté de la nouvelle.
        if(!Lab && HasSave) try { File.Copy(SavePath,SavePath+".precedente",true); } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { GD.PushWarning(e.Message); }
        Fresh(players); Now=State.Play; foreach(var h in Heroes) { h.Pad.Swallow(); h.Snap(); } Card=(Stages[0].Name,Stages[0].Line,6.5f,6.5f); Sound.Play("grow",1.2f);
    }
    internal void Archive() { if(Now==State.Pause) Save(); Input.MouseMode=Input.MouseModeEnum.Visible; GetWindow().ContentScaleAspect=Window.ContentScaleAspectEnum.Keep; GetViewport().Disable3D=false; GetTree().AutoAcceptQuit=true; GetTree().ChangeSceneToFile("res://Bassin.tscn"); }
    internal void Quit() { if(Now is State.Play or State.Pause && !Lab) Save(); GetTree().Quit(); }
    public override void _Notification(int what) { if(what==NotificationWMCloseRequest) Quit(); }
}
