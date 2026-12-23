using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Continuum;

// Pilote automatique. --probe=vues capture des scènes, --probe=partie joue toute la campagne avec les mêmes entrées qu’un joueur.
public partial class Probe : Node
{
    readonly Game G=null!;
    string mode="",folder="/tmp/shots"; int failures;
    public Probe() { }
    internal Probe(Game g)=>G=g;
    public override void _Ready()
    {
        foreach(var a in OS.GetCmdlineUserArgs()) { if(a.StartsWith("--probe=")) mode=a[8..]; if(a.StartsWith("--out=")) folder=a[6..]; }
        DirAccess.MakeDirRecursiveAbsolute(folder);
        Run();
    }
    async void Run()
    {
        try { await Wait(3); if(mode=="vues") await Views(); else { await Campaign(); if(failures==0) await Duo(); } }
        catch(Exception e) { GD.PrintErr("ÉCHEC "+e); failures++; }
        GD.Print(failures==0?"PROBE OK":$"PROBE ÉCHECS {failures}");
        GetTree().Quit(failures==0?0:1);
    }
    async Task Wait(int frames) { for(int i=0;i<frames;i++) await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame); }
    async Task Shot(string name) { G.Blind=false; await Wait(3); await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw); GetTree().Root.GetTexture().GetImage().SavePng($"{folder}/{name}.png"); GD.Print("vue "+name); G.Blind=true; }
    void Check(bool ok,string what) { GD.Print((ok?"ok    ":"ÉCHEC ")+what); if(!ok) failures++; }
    Hero Me=>G.Heroes[0];

    async Task Views()
    {
        string only=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--only="))?[7..]??"";
        bool On(string n)=>only=="" || only.Split(',').Contains(n);
        if(On("perf"))
        {
            G.Begin(1); G.Cross(1); G.Cross(2); G.Danger=0; Me.P=G.Shore(new(0,0,-20))+Vector3.Up*2; Me.Snap(); await Wait(30);
            async Task Time(string name) { G.Blind=false; await Wait(2); var t=Godot.Time.GetTicksMsec(); await Wait(6); GD.Print($"{name} {(Godot.Time.GetTicksMsec()-t)/6} ms"); }
            await Time("tout");
            var meshes=G.Land.GetChildren().OfType<GeometryInstance3D>().ToList();
            meshes[1].Visible=false; await Time("sans eau"); meshes[0].Visible=false; await Time("sans sol"); foreach(var m in meshes) m.Visible=false; await Time("sans decor");
            Me.Env.BackgroundMode=Godot.Environment.BGMode.Color; await Time("sans ciel"); Me.Env.GlowEnabled=false; await Time("sans halo"); G.GetChildren().OfType<DirectionalLight3D>().First().Visible=false; await Time("sans soleil");
            foreach(var b in G.Beasts) b.Fig.Root.Visible=false; await Time("sans betes"); return;
        }
        G.Blind=true;
        if(On("titre")) { await Wait(30); await Shot("titre"); }
        G.Begin(1); Me.Pad.BotMove=new(.4f,-1); G.Danger=0;
        if(On("goutte")) { await Wait(60); await Shot("goutte"); }
        if(On("editeur")) { G.Dna=200; foreach(var p in Design.Catalog) if(G.R.Next(4)>0) G.Known.Add(p.Id); G.OpenEditor(Me,false); await Wait(20); await Shot("editeur"); G.Edit!.Tab=3; G.Edit.D=Design.Wild(new(4),true,0,false); G.Edit.TestPlace("patte",G.Edit.TestCenter); await Wait(10); await Shot("editeur2"); G.CloseEditor(false); }
        if(On("lagon")) { G.Cross(1); Me.Wear(Design.Wild(new(12),false,0,false)); await Wait(150); await Shot("lagon"); G.Growth=.9f; await Wait(120); await Shot("lagon2"); }
        var quad=Design.Wild(new(4),true,0,false); quad.Name="Mboru";
        async Task Land()
        {
            if(G.Phase<1) G.Cross(1); if(G.Phase<2) G.Cross(2); Me.Wear(quad); G.Growth=.5f;
            var p=G.Shore(new(0,0,-20)); Me.P=p+new Vector3(0,2,0); Me.Yaw=Me.Heading=0; Me.Snap(); await Wait(1);
        }
        if(On("rivage")) { await Land(); await Wait(120); await Shot("rivage"); var k=G.Kinds.First(k=>k.Land&&!k.Hunter); Me.P=k.Nest+new Vector3(0,3,9); Me.Yaw=Me.Heading=0; Me.Snap(); Me.Pad.BotMove=Vector2.Zero; await Wait(100); await Shot("nid");
            Me.Song=new(G,"Zolou",k.Nest,4,2,0,_=>{}); await Wait(70); await Shot("chant"); Me.Song=null; Me.Zoom=2.2f; Me.Yaw=2.4f; await Wait(90); await Shot("terre"); }
        async Task Camp(int level)
        {
            await Land(); Vector3 at=default;
            for(int i=0;i<4000;i++) { var q=G.Land.On(G.F(-110,110),G.F(-160,-70)); if(G.Hearth(q)=="" && G.Land.Normal(q.X+9,q.Z).Y>.9f && G.Land.Normal(q.X-9,q.Z).Y>.9f && G.Land.Normal(q.X,q.Z+9).Y>.9f) { at=q; break; } }
            G.Found(at,Me); var t=G.Home!; for(int i=0;i<5;i++) t.Stock[i]=400;
            for(int n=0,i=0;i<400 && n<6+level*2;i++) { var q=at+new Vector3(G.F(-30,30),0,G.F(-30,30)); int kind=n<7?new[]{0,1,2,3,4,0,0}[n]:n%4==0?5:n%5==0?6:0; if(level<2&&kind>4) kind=0; t.Level=Math.Max(2,level); if(t.Block(kind,q)=="") { t.Place(kind,q,Mathf.Atan2(at.X-q.X,at.Z-q.Z),1); n++; } }
            t.SetLevel(level); for(int i=0;i<4+level*2;i++) t.Join(at+new Vector3(G.F(-8,8),0,5));
            if(level>=3) G.Cross(4);
            Me.P=at+new Vector3(4,2,9); Me.Zoom=2.2f; Me.Yaw=Me.Heading=.3f; Me.Snap(); Me.Pad.BotMove=Vector2.Zero;
        }
        if(On("tribu")) { await Camp(1); await Wait(260); await Shot("tribu"); Me.Building=0; await Wait(5); await Shot("batir"); Me.Building=-1; Me.Zoom=8; await Wait(120); await Shot("tribu_haut"); }
        if(On("cite")) { if(G.Home==null) await Camp(3); else { G.Home.SetLevel(3); G.Cross(4); } Me.Zoom=3; await Wait(320); await Shot("cite"); }
        if(On("metropole")) { if(G.Home==null) await Camp(5); else G.Home.SetLevel(5); Me.Zoom=5; await Wait(320); await Shot("metropole"); }
        if(On("vaisseau")) { if(G.Home==null) await Camp(5); G.OpenEditor(Me,true); await Wait(20); await Shot("vaisseau"); G.CloseEditor(true); }
        if(On("vol"))
        {
            if(G.Home==null) await Camp(5); else if(G.Home.Level<5) G.Home.SetLevel(5);
            G.Launch(Me); await Wait(110); await Shot("decollage"); Me.Craft!.Pitch=.9f; Me.Pad.BotMove=new(0,-1); await Wait(420); Me.Craft.Pitch=-.5f; await Wait(60); await Shot("orbite");
            Me.Craft.P=Terrain.Core+new Vector3(0,1,.3f).Normalized()*(Terrain.Planet+5200); Me.Craft.Pitch=-.9f; Me.Craft.Yaw=0; Me.Pad.BotMove=Vector2.Zero; Me.Craft.Speed=0; await Wait(30); await Shot("planete");
            var w=G.Space.Worlds[1]; Me.Craft.P=w.P+new Vector3(0,.3f,1).Normalized()*w.R*2.2f; Me.Craft.Yaw=0; Me.Craft.Pitch=-.25f; Me.Craft.Speed=0; await Wait(60); await Shot("monde1");
            w.Air=w.Sea=1; w.Life=.7f; w.ShowAir=w.ShowSea=1; w.ShowLife=.7f; await Wait(40); await Shot("monde2");
        }
        if(On("duo")) { G.Begin(2); G.Cross(1); G.Cross(2); foreach(var h in G.Heroes) { h.Wear(h.Index==0?quad:Design.Wild(new(9),true,1,false)); h.P=G.Land.On(h.Index*3,-100)+Vector3.Up*2; h.Snap(); h.Pad.BotMove=new(0,-.3f); } await Wait(120); await Shot("duo"); G.Now=Game.State.Pause; await Wait(3); await Shot("pause"); }
    }

    // ---- Partie complète jouée par les entrées -------------------------
    Hero Bot=null!; readonly Dictionary<string,int> log=new();
    void Go(Vector3 to,float close=0)
    {
        var d=to-Bot.P; d.Y=0;
        if(d.Length()<=close) { Bot.Pad.BotMove=Vector2.Zero; return; }
        d=d.Normalized();
        Vector3 right=new(Mathf.Cos(Bot.Yaw),0,-Mathf.Sin(Bot.Yaw)),ahead=new(-Mathf.Sin(Bot.Yaw),0,-Mathf.Cos(Bot.Yaw));
        Bot.Pad.BotMove=new(d.Dot(right),-d.Dot(ahead));
    }
    async Task Tap(Act a) { Bot.Pad.Bot.Clear(); await Wait(1); Bot.Pad.Bot.Add(a); await Wait(1); Bot.Pad.Bot.Remove(a); await Wait(1); }
    float Flat(Vector3 a)=>new Vector2(a.X-Bot.P.X,a.Z-Bot.P.Z).Length();
    async Task<bool> Reach(Vector3 to,float close,float limit=90)
    {
        float t=G.Time; int side=1; var last=Bot.P; float check=G.Time+2;
        while(Flat(to)>close && G.Time-t<limit)
        {
            if(G.Time>check) { if(Bot.P.DistanceTo(last)<Bot.Size*.6f) { side=-side; var d=(to-Bot.P).Normalized(); Go(Bot.P+new Vector3(-d.Z,0,d.X)*side*20); await Tap(Act.Jump); await Wait(45); } last=Bot.P; check=G.Time+2; }
            Go(to); await Wait(1);
        }
        Bot.Pad.BotMove=Vector2.Zero;
        return Flat(to)<=close+1;
    }
    async Task Sing()
    {
        int guard=0;
        while(Bot.Song is {} s && guard++<6000)
        {
            if(s.Listening || s.At>=s.Notes.Count) { Bot.Pad.BotMove=Vector2.Zero; await Wait(1); continue; }
            Bot.Pad.BotMove=new[]{new Vector2(0,-1),new(1,0),new(0,1),new(-1,0)}[s.Notes[s.At]]; await Wait(2); Bot.Pad.BotMove=Vector2.Zero; await Wait(6);
        }
    }
    async Task Feed(Func<bool> until,float limit)
    {
        float t=G.Time;
        while(!until() && G.Time-t<limit)
        {
            var danger=G.Beasts.FirstOrDefault(b=>b.Kind.Hunter && b.Friend==null && b.Size>Bot.Size && !b.Backdrop && b.P.DistanceTo(Bot.P)<b.Size*3.2f);
            Bot.Pad.Bot.Remove(Act.Dash);
            if(danger!=null) { Go(Bot.P+(Bot.P-danger.P)*4); if(Bot.Stamina>.5f) Bot.Pad.Bot.Add(Act.Dash); await Wait(8); continue; }
            var shard=G.Shards.Where(s=>s.Water && (G.Phase==0 || s.P.DistanceTo(Bot.P)<25)).OrderBy(s=>s.P.DistanceTo(Bot.P)).FirstOrDefault();
            if(shard!=null)
            {
                Go(shard.P); Bot.Pad.Bot.Remove(Act.Down); Bot.Pad.Bot.Remove(Act.Jump); if(G.Phase==1) { if(shard.P.Y<Bot.P.Y-.3f) Bot.Pad.Bot.Add(Act.Down); else if(shard.P.Y>Bot.P.Y+.3f) Bot.Pad.Bot.Add(Act.Jump); }
                if(Bot.P.DistanceTo(shard.P)<Bot.Size*2.6f+2) { await Wait(1); continue; }
            }
            else
            {
                Bot.Pad.Bot.Remove(Act.Down); Bot.Pad.Bot.Remove(Act.Jump);
                var m=G.Food.Where(m=>m.Plant?Bot.Body.Plant>0:Bot.Body.Meat>0).OrderBy(m=>m.P.DistanceTo(Bot.P)).FirstOrDefault(); if(m!=null) Go(m.P);
            }
            await Wait(1);
        }
        Bot.Pad.Bot.Clear(); Bot.Pad.BotMove=Vector2.Zero;
    }
    void Clock(string what) { GD.Print($"--- {G.Time,6:0} s  {what}   ADN {G.Dna}  taille {G.Size:0.00}  morts {Me.Deaths}  pièces {G.Known.Count(k=>!(Design.Info(k).Group is Group.Hull or Group.Drive or Group.Tool))}"); }

    async Task Campaign()
    {
        G.Blind=true; G.Begin(1); Bot=Me; Bot.Pad.BotMove=Vector2.Zero;
        await Wait(60);
        await Feed(()=>G.Phase>=1,600); Check(G.Phase==1,"la goutte mène au lagon"); Clock("lagon");
        await Feed(()=>G.Growth>=1 && G.Dna>70,900); Check(G.Growth>=1,"croissance complète dans le lagon"); Clock("adulte aquatique");
        // Sans pattes, la plage doit rester hors d’atteinte.
        await Reach(G.Shore(Bot.P),1,40); Check(G.Phase==1,"impossible de coloniser la terre sans pattes");
        await Reach(new(0,0,0),30,60);
        for(int i=0;i<60 && G.Now==Game.State.Play;i++) { await Feed(()=>Bot.LastHurt>2.2f,20); await Tap(Act.Evolve); } Check(G.Now==Game.State.Edit,"l’éditeur s’ouvre");
        if(G.Edit is {} e)
        {
            await Wait(3); e.TestView(1.45f,-.1f,3); await Wait(2);
            var c=e.TestCenter; int before=e.D.Cost;
            bool a=e.TestPlace("patte",c+new Vector2(-34,26)),b=e.TestPlace("patte",c+new Vector2(40,22)); await Wait(3);
            Check(a&&b&&e.D.HasLegs,"deux paires de pattes posées à la souris"); Check(e.D.Cost>before && e.Left>=0,$"coût en ADN débité ({e.D.Cost} sur {G.Dna})");
            e.Input(new InputEventKey{Keycode=Key.Z,CtrlPressed=true,Pressed=true},Key.Z); int undone=e.D.Parts.Count(p=>p.Id=="patte"); e.Input(new InputEventKey{Keycode=Key.Z,CtrlPressed=true,ShiftPressed=true,Pressed=true},Key.Z);
            Check(undone==1 && e.D.Parts.Count(p=>p.Id=="patte")==2,"annuler puis rétablir");
            e.Input(new InputEventKey{Keycode=Key.Enter,Pressed=true},Key.Enter); Check(G.Now==Game.State.Play && Bot.Plan.HasLegs,"la nouvelle forme éclot");
        }
        for(int i=0;i<5 && G.Phase<2;i++) { var q=G.Shore(Bot.P); await Reach(q,1,40); GD.Print($"      rive {q} moi {Bot.P} fond {G.Land.Ground(Bot.P):0.0} mer {Terrain.Sea(Bot.P):0.0} nage {Bot.Swimming} sol {Bot.Grounded} stature {Bot.Fig.Stand*Bot.Size:0.00} v {Bot.V} croissance {G.Growth}"); }
        await Wait(30); Check(G.Phase==2 && !Bot.Swimming,"sortie de l’eau à pied"); Clock("rivage");
        var beach=Bot.P; float t0=G.Time; while(!Bot.Swimming && G.Time-t0<60) { Go(new(0,0,0)); await Wait(1); } await Wait(60); Check(Bot.Swimming,"retour dans l’eau"); await Reach(beach,1,60); await Wait(20); Check(!Bot.Swimming && G.Phase==2,"nouvelle sortie sur la plage"); if(failures>0) return;
        // Alliances
        foreach(var k in G.Kinds.Where(k=>k.Land&&!k.Hunter&&!k.Giant).OrderBy(k=>k.Nest.DistanceTo(Bot.P)).Take(5))
        {
            if(G.Growth>=1 && G.Pack.Any(b=>!b.Own)) break;
            for(int tries=0;tries<5 && k.Bond<100;tries++)
            {
                var b=G.Beasts.Where(b=>b.Kind==k&&b.Friend==null).OrderBy(b=>b.P.DistanceTo(Bot.P)).FirstOrDefault();
                await Reach(b?.P??k.Nest,b==null?8:Bot.Size*2,120); if(b!=null && Bot.Prompt.Contains("Chanter")) { await Tap(Act.Use); await Sing(); await Wait(10); }
            }
            GD.Print($"      {k.D.Name} lien {k.Bond} esprit {G.Growth:0.00}");
        }
        Check(G.Pack.Any(b=>!b.Own),"une autre espèce rejoint la meute"); Clock("alliances");
        t0=G.Time; while(G.Ember==null && G.Time-t0<400) { var s=G.Shards.OrderBy(s=>s.P.DistanceTo(Bot.P)).FirstOrDefault(); var m=G.Food.Where(m=>Bot.Body.Plant>0&&m.Plant&&m.P.DistanceTo(Bot.P)<25).OrderBy(m=>m.P.DistanceTo(Bot.P)).FirstOrDefault(); if(m!=null) Go(m.P); else if(s!=null) await Reach(s.P,1,60); await Wait(1); }
        Check(G.Ember!=null,"la foudre tombe"); if(G.Ember==null) return;
        await Reach(G.Ember.Value,3,90); await Tap(Act.Use); Check(Bot.Torch,"braise en main");
        t0=G.Time; Vector3 home=default; for(int i=0;i<6000;i++) { var q=G.Land.On(Bot.P.X+G.F(-70,70),Bot.P.Z+G.F(-70,70)); if(G.Hearth(q)=="" && G.Land.Normal(q.X+10,q.Z).Y>.9f && G.Land.Normal(q.X-10,q.Z).Y>.9f && G.Land.Normal(q.X,q.Z-10).Y>.9f) { home=q; break; } }
        await Reach(home,3,120); for(int i=0;i<200 && G.Home==null;i++) { if(Bot.Prompt.Contains("Allumer")) await Tap(Act.Use); else { Go(home+new Vector3(G.F(-9,9),0,G.F(-9,9))); await Wait(15); } }
        Check(G.Home!=null && G.Phase==3,"le foyer fonde la tribu"); if(G.Home==null) return; Clock("tribu");
        await Settle();
        Check(G.Phase==4,"la cité"); Check(G.Home.Level==5,"port stellaire atteint"); if(G.Home.Level<5) return; Clock("port stellaire");
        // Reprise de partie : état comparé avant et après
        var snap=System.Text.Json.JsonSerializer.Serialize(G.Capture()); G.Restore(System.Text.Json.JsonSerializer.Deserialize<Snapshot>(snap)!); Bot=Me; Bot.Pad.BotMove=Vector2.Zero; await Wait(5);
        Check(G.Home!.Level==5 && G.Home.Rocket!=null && G.Known.Count>10 && G.Towns.Count(t=>t.Rallied)==2,"sauvegarde et reprise");
        await Reach(G.Home.Pad,6,90); await Tap(Act.Use); Check(G.Edit is {ForShip:true},"éditeur de vaisseau"); G.CloseEditor(true); await Wait(5);
        await Reach(G.Home.Pad,6,30); await Tap(Act.Use); Check(Bot.Craft!=null && G.Phase==5,"décollage"); if(Bot.Craft==null) return;
        await Stars();
    }
    async Task Duo()
    {
        G.Begin(2); Check(G.Heroes.Count==2 && G.Heroes[0].Plan.Skin!=G.Heroes[1].Plan.Skin,"deux créatures distinctes");
        float t=G.Time;
        while(G.Phase==0 && G.Time-t<400) foreach(var h in G.Heroes) { Bot=h; await Feed(()=>false,.4f); }
        Check(G.Phase==1,"croissance commune à deux"); G.Growth=1; G.Dna=300; G.Known.Add("patte");
        foreach(var h in G.Heroes.ToList())
        {
            Bot=h; h.LastHurt=9; G.OpenEditor(h,false); await Wait(3); G.Edit!.D.Parts.Add(new(){Id="patte",U=.4f,Angle=2}); G.Edit.D.Parts.Add(new(){Id="patte",U=.7f,Angle=2}); G.CloseEditor(true); await Wait(5);
        }
        foreach(var h in G.Heroes) { h.P=G.Shore(h.P)+Vector3.Up; h.Snap(); } await Wait(60);
        Check(G.Phase==2 && G.Heroes.All(h=>!h.Swimming),"les deux joueurs marchent");
        Bot=G.Heroes[1]; await Reach(new(0,0,0),70,30); t=G.Time; while(!Bot.Swimming && G.Time-t<40) { Go(Vector3.Zero); await Wait(1); }
        Check(Bot.Swimming && !G.Heroes[0].Swimming,"un joueur dans l’eau, l’autre à terre"); await Wait(120);
        Clock("duo");
    }
    async Task Settle()
    {
        var t=G.Home!; float start=G.Time; int level=t.Level;
        while(t.Level<5 && G.Time-start<3600)
        {
            if(t.Level!=level) { level=t.Level; Clock("âge "+Town.Ages[level]+$"  habitants {t.People.Count}"); }
            if(t.Missing()=="") { await Reach(t.P,t.Radius+1.5f,40); await Tap(Act.Use); continue; }
            var raider=G.Raiders.FirstOrDefault(r=>r.P.DistanceTo(t.P)<45);
            if(raider!=null) { Go(raider.P); if(Flat(raider.P)<4) Bot.Pad.Bot.Add(Act.Attack); await Wait(4); Bot.Pad.Bot.Clear(); continue; }
            var site=t.Houses.Find(h=>!h.Ready);
            if(site!=null) { await Reach(site.P,Town.Plans[site.Kind].Radius+.6f,25); for(int i=0;i<20 && !site.Ready;i++) { Go(site.P); await Wait(1); Bot.Pad.BotMove=Vector2.Zero; Bot.Pad.Bot.Add(Act.Attack); await Wait(26); Bot.Pad.Bot.Clear(); } continue; }
            int want=-1; int Count(int k)=>t.Houses.Count(h=>h.Kind==k);
            if(Count(0)<1) want=0; else if(Count(1)<1) want=1; else if(Count(4)<1) want=4; else if(Count(2)<1) want=2; else if(Count(3)<1) want=3; else if(t.Level>=2&&Count(5)<1) want=5; else if(t.Level>=2&&Count(6)<1) want=6; else if(t.People.Count>=t.Room-1) want=0; else if(Count(1)<2) want=1; else if(Count(4)<2) want=4;
            if(want>=0 && t.Stock[1]>=Town.Plans[want].Wood && t.Stock[2]>=Town.Plans[want].Stone && t.Stock[3]>=Town.Plans[want].Metal && t.Level>=Town.Plans[want].Level)
            {
                Vector3 at=default; for(int i=0;i<900;i++) { float a=G.F(0,Mathf.Tau),d=G.F(8,38); var q=G.Land.On(t.P.X+Mathf.Cos(a)*d,t.P.Z+Mathf.Sin(a)*d); if(t.Block(want,q)=="") { at=q; break; } }
                if(at!=default)
                {
                    await Reach(at,3,40); await Tap(Act.Build); for(int i=0;i<9 && Bot.Building>=0 && Bot.Building!=want;i++) await Tap(Act.Focus);
                    int had=t.Houses.Count;
                    for(int i=0;i<60 && Bot.Building>=0;i++) { if(Bot.Prompt.Contains("Poser")) await Tap(Act.Attack); else { Go(at+new Vector3(G.F(-6,6),0,G.F(-6,6))); await Wait(10); } }
                    Bot.Pad.BotMove=Vector2.Zero; if(Bot.Building>=0) await Tap(Act.Build); if(t.Houses.Count==had) GD.Print("      pose manquée "+want); continue;
                }
            }
            int allies=G.Towns.Count(x=>x.Rallied);
            if(t.Level>=3 && allies<Town.Steps[t.Level][6])
            {
                var o=G.Towns.Where(x=>!x.Mine&&!x.Rallied).OrderBy(x=>x.P.DistanceTo(Bot.P)).First();
                await Reach(o.P,o.Radius+4,150); for(int i=0;i<12 && !o.Rallied;i++) { GD.Print($"      {o.Name} humeur {o.Mood} distance {Flat(o.P):0} vie {Bot.Hp:0.0} invite {Bot.Prompt}"); if(Flat(o.P)>o.Radius+6) await Reach(o.P,o.Radius+4,60); await Tap(Act.Use); await Sing(); await Wait(8); }
                Check(o.Rallied,$"{o.Name} rallié par le chant"); if(!o.Rallied) return; continue;
            }
            // Récolte personnelle
            if(Bot.BagCount>=Bot.BagLimit) { await Reach(t.P,t.Radius+3,60); await Wait(3); continue; }
            int good=t.Stock[1]<40?1:t.Stock[2]<40?2:0;
            var p=G.Land.Props.Where(p=>!p.Gone&&Town.Gives(p.Kind)==good&&p.Kind!=PropKind.Pine).OrderBy(p=>p.P.DistanceTo(Bot.P)).First();
            await Reach(p.P,2.3f,40); for(int i=0;i<7 && !p.Gone && Bot.BagCount<Bot.BagLimit;i++) { Go(p.P); await Wait(1); Bot.Pad.BotMove=Vector2.Zero; Bot.Pad.Bot.Add(Act.Attack); await Wait(26); Bot.Pad.Bot.Clear(); }
        }
    }
    async Task<bool> Fly(Vector3 to,float close,float limit=120)
    {
        float t=G.Time; var c=Bot.Craft!;
        while(Bot.Craft==c && c.P.DistanceTo(to)>close && G.Time-t<limit)
        {
            var d=(to-c.P).Normalized();
            // Contourne le monde le plus proche plutôt que de le traverser.
            if(c.Near is {} w && c.Altitude<w.R*.5f) { var o=(c.P-w.P).Normalized(); if(d.Dot(o)<.05f && c.P.DistanceTo(to)>w.R*.3f) d=(d-o*d.Dot(o)+o*(c.Altitude<w.R*.2f?.5f:.05f)).Normalized(); }
            float yaw=Mathf.Atan2(-d.X,-d.Z),pitch=Mathf.Asin(Mathf.Clamp(d.Y,-1,1));
            c.Yaw=Mathf.LerpAngle(c.Yaw,yaw,.12f); c.Pitch=Mathf.Lerp(c.Pitch,pitch,.12f);
            Bot.Pad.BotMove=new(0,c.P.DistanceTo(to)<c.Speed*.9f?1:-1); await Wait(1);
        }
        Bot.Pad.BotMove=new(0,1);
        return Bot.Craft==c && c.P.DistanceTo(to)<=close*1.2f;
    }
    async Task Stars()
    {
        await Wait(200);
        foreach(var w in G.Space.Worlds.Where(w=>!w.Home).OrderBy(w=>w.P.Length()).ToList())
        {
            bool there=await Fly(w.P,w.R*2.1f,150); Check(there,$"trajet vers {w.Name}"); if(!there) continue; await Wait(20);
            if(w.People!=null) { await Fly(w.P,w.R*1.9f,30); for(int i=0;i<4&&!w.Allied;i++) { await Tap(Act.Use); await Sing(); await Wait(5); } Check(w.Allied,$"{w.Name} alliée"); continue; }
            float t=G.Time;
            while(!w.Alive && G.Time-t<500)
            {
                var foe=G.Space.Drones.FirstOrDefault(d=>d.Alive&&d.P.DistanceTo(Bot.P)<1500);
                if(foe!=null) { var d=(foe.P-Bot.Craft!.P).Normalized(); Bot.Craft.Yaw=Mathf.LerpAngle(Bot.Craft.Yaw,Mathf.Atan2(-d.X,-d.Z),.15f); Bot.Craft.Pitch=Mathf.Lerp(Bot.Craft.Pitch,Mathf.Asin(d.Y),.15f); Bot.Pad.BotMove=new(0,foe.P.DistanceTo(Bot.P)>500?-1:1); Bot.Pad.Bot.Add(Act.Attack); await Wait(1); Bot.Pad.Bot.Remove(Act.Attack); if(Bot.Craft==null) { Check(false,"vaisseau perdu"); return; } continue; }
                if(w.Wells.Count==0) { await Wait(5); continue; }
                var well=w.Wells.OrderBy(x=>(w.P+x.Dir*w.R).DistanceTo(Bot.P)).First(); var at=w.P+well.Dir*w.R*1.35f;
                await Fly(at,w.R*.45f,60); int n=w.Wells.Count; Bot.Pad.Bot.Add(Act.Attack); for(int i=0;i<500&&w.Wells.Count==n&&!w.Alive;i++) await Wait(1); Bot.Pad.Bot.Clear();
            }
            Check(w.Alive,$"{w.Name} éveillée"); Clock($"{G.Space.Living} mondes vivants");
        }
        await Wait(10); Check(G.Space.Gate!=null,"la porte s’ouvre"); if(G.Space.Gate==null) return;
        await Fly(G.Space.GateAt,200,200); await Wait(5); Check(G.Space.Won,"fin de l’odyssée");
        await Fly(Terrain.Core+Vector3.Up*(Terrain.Planet+2600),500,200); { float t=G.Time; while(Bot.Craft is {} c && c.P.DistanceTo(G.Home!.Pad)>60 && G.Time-t<120) { var d=(G.Home.Pad+Vector3.Up*12-c.P).Normalized(); c.Yaw=Mathf.LerpAngle(c.Yaw,Mathf.Atan2(-d.X,-d.Z),.2f); c.Pitch=Mathf.Lerp(c.Pitch,Mathf.Asin(d.Y),.2f); Bot.Pad.BotMove=new(0,-1); await Wait(1); } } await Tap(Act.Use); await Wait(5); Check(Bot.Craft==null,"retour à la cité"); Clock("fin");
        await Tap(Act.Evolve); Check(G.Now==Game.State.Edit,"la créature reste modifiable à la fin"); G.CloseEditor(false);
        G.Partner(); await Wait(30); Check(G.Heroes.Count==2,"un second joueur rejoint la partie"); G.Partner(); await Wait(5); Check(G.Heroes.Count==1,"et la quitte");
    }
}
