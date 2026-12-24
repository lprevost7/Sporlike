using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class Bolt { public Vector3 P,V; public string Kind=""; public object? Owner; public float Damage,Life=3; public Node3D Node=null!; }
internal sealed class Alarm { public Vector3 P; public float R,Time,Full,Damage; public Beast? Owner; public MeshInstance3D Node=null!; public string Kind=""; }

// Le monde vit seul : climat, saisons, catastrophes, populations.
public partial class Game
{
    internal const float DayLength=420;
    internal static readonly string[] SeasonNames={"Printemps","Été","Automne","Hiver"};
    internal int Season=>(int)(clock/(DayLength*2))%4;
    internal int Day=>(int)(clock/DayLength)+1;
    internal float YearTurn=>clock/(DayLength*8)%1; internal float YearLeft=>DayLength*2-clock%(DayLength*2);
    internal float DayTurn=>clock%DayLength/DayLength;
    internal bool IsDay=>Daylight>.35f;
    internal string Weather=""; float weatherTime=60;
    internal string Event=""; float eventTime,nextEvent=210;
    internal bool RedMoon=>Event=="lune";
    internal float Overcast,Pulse,Hardship=1;
    internal readonly List<Bolt> Bolts=new();
    internal readonly List<Alarm> Alarms=new();
    internal readonly List<(Vector3 P,string Text,float Life)> Tips=new();
    float ecology=6,winter,autumn,quake;
    readonly Color[] haze={new("a9cfdd"),new("a9cfdd")}; readonly float[] thick={.0014f,.0014f};

    static readonly float[] SeasonHeat={0,7,-2,-12};
    // La température ressentie, cause par cause : l’interface affiche exactement ce que le corps subit.
    internal float Ambient(Vector3 p,Hero? h,List<(string Cause,float Degrees)>? why=null)
    {
        var b=Land.Where(p); float t=Biomes.Of(b).Temp; void Add(string cause,float d) { if(d==0) return; t+=d; why?.Add((cause,d)); }
        if(Terrain.Below(p)) return t;
        Add(SeasonNames[Season],SeasonHeat[Season]*(b is Biome.Jungle or Biome.Desert or Biome.Volcano?.5f:1));
        Add("Nuit",-(1-Daylight)*(b==Biome.Desert?33:b==Biome.Volcano?6:9));
        float up=p.Y-Terrain.Sea(p); if(up>16 && b!=Biome.Volcano) Add("Altitude",-(up-16)*.2f);
        if(b==Biome.Volcano) Add("Cratère",14*Mathf.SmoothStep(60,18,Land.Crater.DistanceTo(new(p.X,p.Z))));
        Add(Skies.GetValueOrDefault(Weather,""),Weather switch { "blizzard"=>b==Biome.Snow||Season==3?-16:-5,"canicule"=>11,"pluie"=>-4,"orage"=>-6,"sable"=>b==Biome.Desert?6:0,_=>0 });
        if(h!=null && h.Swimming) Add("Eau",Math.Min(t,b==Biome.Lagoon?18:12)-3-t);
        else if(Sheltered(p)) Add("Abri",(19-t)*.62f);
        return t;
    }
    internal static readonly Dictionary<string,string> Skies=new(){["pluie"]="Pluie",["orage"]="Orage",["blizzard"]="Blizzard",["canicule"]="Canicule",["sable"]="Tempête de sable",["brume"]="Brume toxique"};
    internal float Discomfort(Vector3 p,Mods m) { float t=Ambient(p,null); if(FireNear(p,9)) t=Math.Max(t,14); return Math.Max(0,Math.Max(4-m.Cold-t,t-34-m.Heat)); }
    internal bool FireNear(Vector3 p,float r)=>Sites.Any(s=>s.Id=="feu" && s.Fuel>0 && s.P.DistanceTo(p)<r) || Home!=null && Home.P.DistanceTo(p)<r+3 || Heroes.Any(h=>!h.Gone && h.Gene.Has("braise") && h.P.DistanceTo(p)<r*.7f);
    internal bool Sheltered(Vector3 p)=>Sites.Any(s=>s.Id=="abri" && s.P.DistanceTo(p)<3.6f) || Home!=null && Home.Houses.Any(h=>h.Kind==0 && h.Ready && h.P.DistanceTo(p)<5);
    internal Color Dust(Vector3 p)=>new Color(Biomes.Of(Land.Where(p)).Ground).Lightened(.2f);
    internal Color Haze(Vector3 p,out float density)
    {
        int i=Nearest(p).Index; var b=Land.Where(p);
        var (c,t)=b switch { Biome.Swamp=>(new Color("8fa07a"),.011f),Biome.Volcano=>(new("8a6a5c"),.006f),Biome.Desert=>(new("ecd4a4"),.0022f),Biome.Snow=>(new("dfeaf4"),.0034f),Biome.Jungle=>(new("8fc0a0"),.0042f),Biome.Crystal=>(new("b9aee6"),.0028f),_=>(new("a9cfdd"),.0014f) };
        if(Weather=="blizzard" && b==Biome.Snow) t=.028f; if(Weather=="sable" && b==Biome.Desert) { t=.03f; c=new("d9a860"); } if(Weather=="brume") t=b==Biome.Swamp?.03f:.006f; if(Event=="eruption") { t+=.004f; c=c.Lerp(new("6a5550"),.5f); }
        haze[i]=haze[i].Lerp(c,.02f); thick[i]=Mathf.Lerp(thick[i],t,.02f); density=thick[i];
        return haze[i];
    }
    internal Beast? Threat(Hero h)
    {
        Beast? best=null; float gap=h.Size*13+9;
        foreach(var b in Beasts) if(b.Friend==null && !b.Backdrop && (b.Prey==h || b.Kind.Titan&&b.Roused)) { float d=b.P.DistanceTo(h.P); if(d<gap) { gap=d; best=b; } }
        return best;
    }
    internal void Shudder(Vector3 p,float k) { foreach(var h in Heroes) if(h.P.DistanceTo(p)<26) h.Shake=Math.Max(h.Shake,k); }

    void Nature(float dt)
    {
        Pulse=Math.Max(0,Pulse-dt*.8f); Land.Echo(Pulse);
        Overcast=Mathf.Lerp(Overcast,Weather is "pluie" or "orage" or "blizzard"||Event=="eruption"?1:0,Math.Min(1,dt*.5f));
        winter=Mathf.Lerp(winter,Phase>=2&&Season==3?1:0,Math.Min(1,dt*.15f)); autumn=Mathf.MoveToward(autumn,Phase<2?0:Season==2?1:Season==3?.55f:0,dt*.02f); Land.Dress(winter,autumn);
        for(int i=Tips.Count-1;i>=0;i--) { var t=Tips[i]; t.Life-=dt; if(t.Life<=0) Tips.RemoveAt(i); else Tips[i]=t; }
        Fly(dt); Ring(dt);
        if(Phase<2) { Weather=""; Event=""; return; }
        weatherTime-=dt;
        if(weatherTime<=0)
        {
            if(Weather!="") { Weather=""; weatherTime=F(70,140); }
            else
            {
                var b=Land.Where(Heroes[0].P); var pool=new List<string>{"pluie","orage"};
                if(Season==3||b==Biome.Snow) pool.AddRange(new[]{"blizzard","blizzard"}); if(Season==1) pool.AddRange(new[]{"canicule","canicule"}); if(b==Biome.Desert) pool.AddRange(new[]{"sable","sable","canicule"}); if(b==Biome.Swamp) pool.AddRange(new[]{"brume","brume"});
                Weather=pool[R.Next(pool.Count)]; weatherTime=F(45,85);
                Whisper(Weather switch { "pluie"=>"La pluie arrive. Les feux brûleront moins longtemps.","orage"=>"Orage. Les grands arbres attirent la foudre.","blizzard"=>"Un blizzard se lève. Trouve un abri.","canicule"=>"Canicule. L’eau et l’ombre sauvent.","sable"=>"Tempête de sable. On n’y voit plus rien.",_=>"La brume du marais s’épaissit : elle empoisonne." });
            }
        }
        if(Weather=="orage" && R.NextSingle()<dt*.10f) Strike();
        eventTime-=dt; nextEvent-=dt;
        if(Event!="" && eventTime<=0) { if(Event=="secheresse") Whisper("La sécheresse prend fin."); Event=""; nextEvent=F(190,320); }
        if(Event=="" && nextEvent<=0 && Passage<=0) Begin();
        if(Event=="eruption")
        {
            quake-=dt; Shudder(new(Land.Crater.X,40,Land.Crater.Y),.12f);
            if(quake<=0) { quake=F(.5f,1.1f); foreach(var h in Heroes) if(!Terrain.Below(h.P) && h.Craft==null && Land.Crater.DistanceTo(new(h.P.X,h.P.Z))<270) Warn(Land.Lay(h.P+new Vector3(F(-9,9),0,F(-9,9))),1.9f,1.5f,13*MathF.Pow(Size,1.2f),null,"braise"); }
        }
        if(Event=="meteores") { quake-=dt; if(quake<=0) { quake=F(1.4f,2.6f); var h=Heroes[R.Next(Heroes.Count)]; if(!Terrain.Below(h.P)&&!h.Swimming) Warn(Land.Lay(h.P+new Vector3(F(-26,26),0,F(-26,26))),2.6f,2.1f,20*MathF.Pow(Size,1.2f),null,"meteore"); } }
        Ecology(dt); Remember(dt); Seasons(); Treks(dt);
    }
    // Le passage des saisons rythme la lignée : départ des troupeaux, premier hiver, dégel.
    int lastSeason=-1;
    void Seasons()
    {
        if(Season==lastSeason) return; int before=lastSeason; lastSeason=Season; if(before<0) return;
        if(before==3 && Offspring.Any() && !Wintered) { Wintered=true; Announce("Le dégel","Ta descendance a passé son premier hiver.",5); Log("L’hiver est passé, la lignée tient"); Sound.Play("found",.8f,3); foreach(var h in Heroes) h.Stir=1; }
        else if(Season==3) Announce("L’hiver","Les plantes ne donnent presque plus. Vis de tes réserves, ou suis les troupeaux vers leurs quartiers d’hiver.",6);
        else Announce(SeasonNames[Season],Season switch { 0=>"Les troupeaux reviennent, les plantes repoussent.",1=>"Chaleur et canicules. L’eau sauve.",_=>"Les feuilles tournent. Dans quelques jours, les troupeaux partiront." },3.6f);
    }
    void Begin()
    {
        bool night=Daylight<.5f; var pool=new List<string>{"migration","meteores","secheresse","mutant","meute"};
        if(night) pool.AddRange(new[]{"lune","lune"}); if(Heroes.Any(h=>Land.Crater.DistanceTo(new(h.P.X,h.P.Z))<270)) pool.AddRange(new[]{"eruption","eruption"}); if(Pack.Count>=3) pool.Add("epidemie");
        Start(pool[R.Next(pool.Count)]);
    }
    internal void Start(string what)
    {
        Event=what; eventTime=what switch { "lune"=>100,"secheresse"=>150,"eruption"=>42,"meteores"=>24,_=>3 };
        var h=Heroes[R.Next(Heroes.Count)];
        switch(what)
        {
            case "lune": Announce("Lune rouge","Les prédateurs chassent sans relâche jusqu’à l’aube."); Sound.Play("bad",.35f,5); break;
            case "secheresse": Announce("Sécheresse","Les plantes ne repoussent presque plus. Vis sur tes réserves."); break;
            case "eruption": Announce($"Le volcan gronde","Regarde le sol : les zones rouges vont être frappées."); Sound.Play("boom",.5f,6); break;
            case "meteores": Announce("Pluie d’étoiles","Dangereuse, mais le fer céleste ne tombe que du ciel."); break;
            case "migration":
            {
                var k=Kinds.Where(k=>k.Land&&!k.Hunter&&!k.Titan&&k.Home is not (Biome.Cave or Biome.Deep)&&k.Pop>2).OrderBy(_=>R.Next()).FirstOrDefault();
                if(k==null || Terrain.Below(h.P)) { Event=""; nextEvent=40; return; }
                float a=F(0,Mathf.Tau); for(int i=0;i<6;i++) { var p=h.P+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*F(30,42)+new Vector3(F(-7,7),0,F(-7,7)); p=Land.Lay(p); if(p.Y>Terrain.Sea(p)+.5f) Beasts.Add(new(this,k,k.Base*F(.85f,1.1f),p+Vector3.Up*k.Base)); }
                k.Nest=Land.Lay(h.P+new Vector3(-Mathf.Cos(a),0,-Mathf.Sin(a))*38); Announce("Migration",$"Un troupeau de {k.D.Name} traverse ton territoire."); break;
            }
            case "mutant":
            {
                var k=Kinds.Where(k=>k.Land&&!k.Titan&&!k.Hunter&&Terrain.Below(k.Nest)==Terrain.Below(h.P)).OrderBy(k=>k.Nest.DistanceTo(h.P)).FirstOrDefault(); if(k==null) { Event=""; nextEvent=40; return; }
                var g=k.Gene.Clone(); g.Id=++GeneId; var rare=Tree.All.Where(t=>t.Hidden||t.Recessive&&!t.Flaw).OrderBy(_=>R.Next()).First(); g.Copies[rare.Id]=3; foreach(var n in rare.Needs) g.Copies[n]=3;
                var d=k.D.Copy(); d.Skin="fff6e0"; d.Mark=new Color(k.D.Mark).Lightened(.3f).ToHtml(false); d.Pattern=4; d.Name=k.D.Name+" rare";
                float a=F(0,Mathf.Tau); var p=Land.Lay(h.P+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*24); Beasts.Add(new(this,k,k.Base*1.15f,p+Vector3.Up*k.Base,d,g){Name=d.Name});
                Tips.Add((p,"Créature rare",150)); Announce("Une créature rare rôde",$"Elle porte un gène peu commun : {rare.Name}."); break;
            }
            case "meute":
            {
                var k=Kinds.Where(k=>k.Land&&k.Hunter&&!k.Titan&&k.Pop>1&&Terrain.Below(k.Nest)==Terrain.Below(h.P)).OrderBy(k=>k.Nest.DistanceTo(h.P)).FirstOrDefault(); if(k==null || h.Swimming) { Event=""; nextEvent=40; return; }
                int n=Math.Min(2+Day/3,5); float a=F(0,Mathf.Tau);
                for(int i=0;i<n;i++) { var p=Land.Lay(h.P+new Vector3(Mathf.Cos(a+i*.25f),0,Mathf.Sin(a+i*.25f))*F(26,34)); if(p.Y<Terrain.Sea(p)+.4f || Terrain.Below(p)&&!Land.Open(p.X,p.Z)) continue; Beasts.Add(new(this,k,k.Base*F(.85f,1.05f),p+Vector3.Up*k.Base){Prey=h,Anger=22}); }
                Announce("On te traque",$"Une bande de {k.D.Name} a senti ta trace. Le feu les tient à distance."); break;
            }
            case "epidemie": foreach(var b in Pack) if(R.NextSingle()>b.M.Immune+.25f) { b.Hp=Math.Min(b.Hp,.55f); b.Afflict(Ill.Poison,14); } foreach(var x in Heroes) if(R.Next(2)==0) x.Fall("fievre",110); Announce("Épidémie","Ta meute tousse. L’immunité et les antidotes font la différence."); break;
        }
    }
    internal void Whisper(string text) { foreach(var h in Heroes) h.Say(text,4); }
    void Strike()
    {
        var h=Heroes[R.Next(Heroes.Count)]; if(Terrain.Below(h.P)||h.Craft!=null) return;
        var tree=Land.Near(h.P,45).Where(p=>p.Kind is PropKind.Tree or PropKind.Kapok or PropKind.Pine or PropKind.Palm).OrderBy(_=>R.Next()).FirstOrDefault(); if(tree==null) return;
        Space.Bolt(tree.P+new Vector3(5,140,3),tree.P+Vector3.Up*2,new("f4f7ff"),.5f); Sound.Play("boom",1.2f,6); Fx.Burst(tree.P+Vector3.Up*3,new("ffd9a0"),40,.25f,10,1.2f); Shudder(tree.P,.5f);
        Land.Fell(tree,320); Spill(new(){Id="charbon",N=2},tree.P+Vector3.Up); foreach(var x in Heroes) if(x.P.DistanceTo(tree.P)<3.4f) { x.Hurt(24*MathF.Pow(x.Size,1.2f),tree.P,null); x.Afflict(Ill.Stun,3); }
    }

    // Proies et prédateurs s’équilibrent même hors de vue. Une espèce trop chassée se raréfie.
    void Ecology(float dt)
    {
        ecology-=dt; if(ecology>0) return; ecology=10;
        float fert=Season switch { 0=>1.5f,1=>1,2=>.8f,_=>.25f }*(Event=="secheresse"?.3f:1);
        foreach(var home in Kinds.Where(k=>k.Land&&!k.Titan).GroupBy(k=>k.Home))
        {
            float prey=home.Where(k=>!k.Hunter).Sum(k=>k.Pop),cap=Math.Max(1,home.Where(k=>!k.Hunter).Sum(k=>k.Cap)),hunters=home.Where(k=>k.Hunter).Sum(k=>k.Pop);
            foreach(var k in home)
            {
                if(k.Hunter) k.Pop+=k.Pop*.02f*(prey/cap*1.7f-.8f)*(1-k.Pop/(k.Cap*1.3f)+.3f);
                else k.Pop+=k.Pop*.045f*fert*(1-k.Pop/k.Cap)-hunters*k.Pop/Math.Max(1,prey)*.028f;
                if(k.Pop<1 && R.Next(18)==0) k.Pop=1.6f; // quelques individus reviennent par la mer
                k.Pop=Math.Clamp(k.Pop,0,k.Cap*1.4f);
            }
        }
    }
    // Les troupeaux marchent vraiment d’un territoire à l’autre : départ à la fin de l’automne, retour au printemps.
    internal Vector3 NestOf(Species k)=>k.Den;
    internal float Trek=>Season switch { 3=>1,2=>Mathf.SmoothStep(.55f,1,clock%(DayLength*2)/(DayLength*2)),0=>1-Mathf.SmoothStep(0,.4f,clock%(DayLength*2)/(DayLength*2)),_=>0 };
    int signal; float march;
    internal Vector3 Trail(Species k,float t)
    {
        var p=Land.Lay(k.Nest.Lerp(k.Winter,t)); if(Land.Depth(p)<=.1f) return p;
        for(int d=8;d<120;d+=8) for(int i=0;i<12;i++) { float a=Mathf.Tau*i/12; var q=Land.On(p.X+Mathf.Cos(a)*d,p.Z+Mathf.Sin(a)*d); if(Land.Depth(q)<-.6f) return q; } return p;
    }
    void Treks(float dt)
    {
        march-=dt; if(march>0) return; march=2; float t=Phase<2?0:Trek; foreach(var k in Kinds) if(k.Herd) k.Den=t<=0?k.Nest:t>=1?k.Winter:Trail(k,t);
        if(t>.02f && Season==2 && signal==0)
        {
            signal=1; var h=Heroes.Find(h=>!h.Gone)??Heroes[0]; var k=Kinds.Where(k=>k.Herd&&k.Pop>1&&k.Nest.DistanceTo(k.Winter)>60).OrderBy(k=>k.Nest.DistanceTo(h.P)).FirstOrDefault(); if(k==null) return;
            Announce("Les troupeaux s’en vont",$"Les {k.D.Name} partent vers {Biomes.Of(Land.Where(k.Winter)).Name.ToLowerInvariant()}. Le froid arrive derrière eux.",6); Tips.Add((k.Winter,"Quartiers d’hiver",DayLength*2.6f)); Sound.Play("note",.7f,3); Log("Les troupeaux partent vers leurs quartiers d’hiver");
        }
        if(Season is 0 or 1) signal=0;
    }


    // ---- Projectiles et zones annoncées --------------------------------------
    internal void Shoot(string kind,Vector3 p,Vector3 v,object owner,float damage)
    {
        string c=kind switch { "feu"=>"ff8a2a","venin"=>"a6f04a","glace"=>"a8e4ff",_=>"8f8478" }; var d=new Draft{Tint=kind=="roc"?Draft.Flat(c):Draft.Glow(c)}; if(kind is "roc" or "glace") d.Rock(Vector3.Zero,Vector3.One*.3f,4); else d.Ball(Vector3.Zero,Vector3.One*.2f,8);
        var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); var node=new MeshInstance3D{Mesh=d.Mesh(),MaterialOverride=m,Position=p}; AddChild(node);
        Bolts.Add(new(){P=p,V=v,Kind=kind,Owner=owner,Damage=damage,Node=node}); Sound.Play("swing",kind=="roc"?.6f:1.3f,-2);
    }
    void Fly(float dt)
    {
        for(int i=Bolts.Count-1;i>=0;i--)
        {
            var b=Bolts[i]; b.Life-=dt; b.V.Y-=7*dt; b.P+=b.V*dt; b.Node.Position=b.P; b.Node.RotateX(dt*9);
            if(R.Next(2)==0) Fx.Burst(b.P,new(b.Kind switch { "feu"=>"ff9b3d","venin"=>"a6f04a","glace"=>"d8f4ff",_=>"b8aa98" }),1,.09f,.4f,.4f,0);
            ITarget? hit=null; float near=.55f;
            IEnumerable<ITarget> list=b.Owner is Hero h?Foes(h):Heroes.Where(x=>!x.Gone&&x.Craft==null).Cast<ITarget>().Concat(Pack).Concat(Home?.People??Enumerable.Empty<Folk>());
            foreach(var t in list) { float d=t.Where.DistanceTo(b.P)-t.Girth*.5f; if(t.Alive && d<near) { near=d; hit=t; } }
            bool ground=b.P.Y<Land.Ground(b.P)||b.P.Y<Terrain.Sea(b.P);
            if(hit==null && !ground && b.Life>0) continue;
            if(hit!=null) { hit.Hurt(b.Damage,b.P-b.V*.1f,b.Owner as Hero); hit.Afflict(b.Kind switch { "feu"=>Ill.Burn,"venin"=>Ill.Poison,"glace"=>Ill.Chill,_=>Ill.Stun },b.Kind=="roc"?.6f:6); }
            Fx.Burst(b.P,new(b.Kind switch { "feu"=>"ff7a2a","venin"=>"a6f04a","glace"=>"d8f4ff",_=>"b8aa98" }),14,.12f,3,.7f,-3); b.Node.QueueFree(); Bolts.RemoveAt(i);
        }
    }
    internal void Warn(Vector3 p,float radius,float delay,float damage,Beast? owner,string kind="")
    {
        p=Land.Lay(p); var m=Terrain.Material("glow"); m.SetShaderParameter("tint",new Color("ff3b2a")); m.SetShaderParameter("power",.8f);
        var node=new MeshInstance3D{Mesh=new CylinderMesh{TopRadius=1,BottomRadius=1,Height=.5f,RadialSegments=28,CapTop=false,CapBottom=false},MaterialOverride=m,Position=p+Vector3.Up*.2f,Scale=new(radius,1,radius),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off}; AddChild(node);
        Alarms.Add(new(){P=p,R=radius,Time=delay,Full=delay,Damage=damage,Owner=owner,Node=node,Kind=kind});
    }
    void Ring(float dt)
    {
        for(int i=Alarms.Count-1;i>=0;i--)
        {
            var a=Alarms[i]; a.Time-=dt; ((ShaderMaterial)a.Node.MaterialOverride).SetShaderParameter("power",.5f+1.6f*(1-a.Time/a.Full));
            if(a.Kind!="" && a.Time<.5f && a.Time+dt>=.5f) Space.Bolt(a.P+new Vector3(16,75,9),a.P,new(a.Kind=="meteore"?"bff0ff":"ff9b4d"),.35f);
            if(a.Time>0 && a.Owner is null or {Alive:true}) continue;
            if(a.Time<=0 && a.Damage>0)
            {
                foreach(var h in Heroes) if(!h.Gone && h.Craft==null && h.P.DistanceTo(a.P)<a.R+h.Size*.35f && h.Aloft<1.2f) { h.Hurt(a.Damage,a.P,null); if(a.Kind=="braise") h.Afflict(Ill.Burn,3); }
                foreach(var b in Beasts) if(b!=a.Owner && !b.Kind.Titan && !b.Backdrop && b.P.DistanceTo(a.P)<a.R+b.Size*.3f && (b.Friend!=null || a.Owner==null)) b.Hurt(a.Damage*.8f,a.P,null);
                Fx.Burst(a.P+Vector3.Up*.3f,new(a.Kind=="braise"?"ff8a3d":a.Kind=="meteore"?"bff0ff":"cbb98a"),26,a.R*.11f,a.R*3,1,-5); Sound.Play("boom",1.3f-Math.Min(.6f,a.R*.1f),2); Shudder(a.P,.55f);
                if(a.Kind=="meteore") { Spill(new(){Id=R.Next(3)==0?"ferceleste":"cuivre",N=1+R.Next(2)},a.P+Vector3.Up); if(R.Next(2)==0) Spill(new(){Id="silex"},a.P+Vector3.Up); }
                if(a.Kind=="braise" && R.Next(3)==0) Spill(new(){Id=R.Next(2)==0?"soufre":"obsidienne"},a.P+Vector3.Up);
            }
            a.Node.QueueFree(); Alarms.RemoveAt(i);
        }
    }

    // ---- Pouvoirs du corps ------------------------------------------------------
    internal void Breath(Hero h,int level,bool gland)
    {
        float reach=(2.4f+level*.8f+(gland?1.6f:0))*h.Size; var mouth=h.P+h.Front*h.Size*.6f+Vector3.Up*h.Size*.15f;
        for(int i=0;i<7;i++) Fx.Burst(mouth+h.Front*reach*i/7f,new(i%2==0?"ff8a2a":"ffd05a"),7,h.Size*(.09f+.035f*i),h.Size*(1+i*.25f),.55f,1);
        Sound.Play("dash",.55f,4); Shudder(h.P,.2f);
        bool In(Vector3 p) { var d=p-h.P; d.Y=0; return d.Length()<reach && (d.Length()<h.Size || d.Normalized().Dot(h.Front)>.55f); }
        foreach(var t in Foes(h).ToList()) if(In(t.Where)) { t.Hurt(h.Force*.75f*level*MathF.Pow(h.Size,1.2f),h.P,h); t.Afflict(Ill.Burn,3+2*level); h.Target=t; }
        foreach(var d in Drops) if(In(d.P)) { if(d.S.Id=="viande") Change(d,"grillade"); else if(d.S.Id=="bois") Change(d,"charbon"); }
        foreach(var s in Sites) if(s.Id is "feu" or "four" && In(s.P)) { s.Fuel=Math.Min(420,s.Fuel+70*level); }
        foreach(var p in Land.Near(h.P,reach).ToList()) if(In(p.P) && p.Kind is PropKind.Bush or PropKind.Reed or PropKind.DeadTree or PropKind.FrostBush && R.Next(2)==0) { Land.Fell(p,260); if(p.Kind==PropKind.DeadTree) Spill(new(){Id="charbon",N=2},p.P+Vector3.Up); }
    }
    internal void Cloud(Hero h,float radius)
    {
        for(int i=0;i<16;i++) { float a=F(0,Mathf.Tau),d=F(0,radius); Fx.Burst(h.P+new Vector3(Mathf.Cos(a)*d,.4f,Mathf.Sin(a)*d),new("c9a8ff"),5,.16f,.7f,2.2f,.4f); }
        foreach(var b in Beasts) if(!b.Backdrop && b.P.DistanceTo(h.P)<radius) b.Afflict(Ill.Doze,b.Friend!=null?4:9); Sound.Play("dash",.4f,2);
    }
    internal void Jolt(Hero h,float radius)
    {
        for(int i=0;i<9;i++) { float a=F(0,Mathf.Tau); Space.Bolt(h.P,h.P+new Vector3(Mathf.Cos(a),F(-.1f,.5f),Mathf.Sin(a))*radius,new("bff6ff"),.05f); }
        foreach(var t in Foes(h).ToList()) if(t.Where.DistanceTo(h.P)<radius) { t.Hurt(h.Force*1.1f*MathF.Pow(h.Size,1.2f),h.P,h); t.Afflict(Ill.Stun,3); } Sound.Play("laser",.5f,4); Shudder(h.P,.35f);
    }
    internal void Ping(Hero h)
    {
        Pulse=1; Land.Source(h.P); Sound.Play("note",3.2f,3); Sound.Play("note",2.4f,-3);
        foreach(var b in Beasts) if(b.Kind.Hunter && b.P.DistanceTo(h.P)<34) b.Hunger+=30;
    }

    // Pluie, neige, cendres et sable partagent le même essaim que les poussières de l’eau.
    void Snowfall()
    {
        var h=Heroes[0]; var c=h.Cam.Position; bool under=h.Under>.5f||h.Swimming&&Phase<2,below=Terrain.Below(c); var b=Land.Where(h.P);
        if(under || Phase<2) { Snow(); return; }
        string kind=below?"spores":Weather=="blizzard"||b==Biome.Snow?"neige":Weather is "pluie" or "orage"?"pluie":Event=="eruption"||b==Biome.Volcano?"cendre":Weather=="sable"&&b==Biome.Desert?"sable":b is Biome.Swamp or Biome.Jungle&&Daylight<.4f?"lucioles":"";
        float box=kind is "pluie" or "sable"?17:24;
        for(int i=0;i<dust.Length;i++)
        {
            if(dust[i]==Vector3.Zero) dust[i]=new(R.NextSingle(),R.NextSingle(),R.NextSingle());
            if(kind=="") { motes.SetInstanceTransform(i,new(Basis.Identity.Scaled(Vector3.One*.00001f),c)); continue; }
            var (fall,wind,sx,sy)=kind switch { "pluie"=>(26f,3f,.012f,.34f),"neige"=>(Weather=="blizzard"?6f:2f,Weather=="blizzard"?15f:1.4f,.035f,.035f),"cendre"=>(1.6f,1.2f,.035f,.02f),"sable"=>(1f,26f,.02f,.02f),"spores"=>(-.15f,.2f,.02f,.02f),_=>(.1f*Mathf.Sin(i),.4f*Mathf.Sin(i*2+Time*.4f),.03f,.03f) };
            var p=new Vector3(Mathf.PosMod(dust[i].X*97-c.X/box+Time*wind/box,1),Mathf.PosMod(dust[i].Y*53-c.Y/box-Time*fall/box,1),Mathf.PosMod(dust[i].Z*71-c.Z/box+Time*wind*.35f/box,1))-Vector3.One*.5f; p=c+p*box;
            if(!below && p.Y<Terrain.Sea(p)) sx=.00001f;
            motes.SetInstanceTransform(i,new(new Basis(new(sx,0,0),new(wind*.004f*(kind=="pluie"?1:0),sy,0),new(0,0,sx)),p));
        }
    }

    // ---- Carte du monde découvert ------------------------------------------------
    internal readonly bool[] Explored=new bool[48*48]; internal const float MapSpan=1300;
    float scout; internal readonly HashSet<Biome> Visited=new();
    internal static int MapCell(Vector3 p) { int x=(int)((p.X/MapSpan+.5f)*48),z=(int)(((p.Z-Terrain.Core.Z)/MapSpan+.5f)*48); return x<0||z<0||x>47||z>47?-1:z*48+x; }
    internal void Reveal(Vector3 p,int r) { int c=MapCell(p); if(c<0) return; for(int j=-r;j<=r;j++) for(int i=-r;i<=r;i++) { int x=c%48+i,z=c/48+j; if(x>=0&&z>=0&&x<48&&z<48&&i*i+j*j<=r*r+1) Explored[z*48+x]=true; } }
    void Remember(float dt)
    {
        scout-=dt; if(scout>0) return; scout=.7f;
        foreach(var h in Heroes)
        {
            if(h.Craft!=null || h.Gone) continue;
            Reveal(h.P,2); var b=Land.Where(h.P);
            if(Visited.Add(b) && Phase>=2) { var info=Biomes.Of(b); Codex.Biomes.Add(info.Name); h.Stir=Math.Min(1,h.Stir+.08f); if(b is not (Biome.Shore or Biome.Lagoon or Biome.Forest)) Announce(info.Name,info.Hazard+".",3.6f); }
        }
    }
    // Carte : couleur des biomes, brouillard sur l’inconnu.
    internal ImageTexture Chart(ImageTexture? old)
    {
        const int n=192; var image=Image.CreateEmpty(n,n,false,Image.Format.Rgb8);
        for(int j=0;j<n;j++) for(int i=0;i<n;i++)
        {
            float x=((i+.5f)/n-.5f)*MapSpan,z=((j+.5f)/n-.5f)*MapSpan+Terrain.Core.Z; var p=new Vector3(x,0,z); float gx=(x/MapSpan+.5f)*48-.5f,gz=((z-Terrain.Core.Z)/MapSpan+.5f)*48-.5f; int cx=(int)MathF.Floor(gx),cz=(int)MathF.Floor(gz); float Seen(int a,int b)=>a<0||b<0||a>47||b>47||!Explored[b*48+a]?0:1; float fx=gx-cx,fz=gz-cz; float seen=(Seen(cx,cz)*(1-fx)+Seen(cx+1,cz)*fx)*(1-fz)+(Seen(cx,cz+1)*(1-fx)+Seen(cx+1,cz+1)*fx)*fz;
            if(seen<.42f) { image.SetPixel(i,j,new Color("0e2a36")); continue; }
            var b=Land.Where(p); float h=Land.Ground(x,z)-Terrain.Sea(x,z); var col=h<-.2f?new Color("1f6f86").Darkened(Math.Clamp(-h*.03f,0,.55f)):new Color(Biomes.Of(b).Ground); if(h>0) col=col.Lightened(Math.Clamp((h-6)*.012f,0,.4f)); if(Land.Lava(p with { Y=Land.Ground(x,z) })) col=new("ff7a2a"); image.SetPixel(i,j,col);
        }
        if(old==null) return ImageTexture.CreateFromImage(image); old.Update(image); return old;
    }
}
