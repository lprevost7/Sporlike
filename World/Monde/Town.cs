using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class House
{
    public int Kind;
    public Vector3 P;
    public float Turn,Done,Hp=1;
    public MeshInstance3D Node=null!;
    public ShaderMaterial Skin=null!;
    public bool Ready=>Done>=1;
}
internal sealed record Craft(string Name,string Use,int Wood,int Stone,int Metal,int Level,float Radius);

internal sealed class Folk : ITarget
{
    public readonly Town Home;
    public readonly Figure Fig;
    public Vector3 P;
    public float Heading,Hp=1,Size;
    readonly Game G;
    public enum Task { Idle, Go, Work, Back, Build, Follow, Raid, Trade }
    public Task Now;
    public int Good=-1,Load;
    public Hero? Lead; public string Name="";
    public string Craft=>Now switch { Task.Build=>"Bâtisseur",Task.Follow or Task.Raid=>"Guerrier",Task.Trade=>"Marchand",Task.Idle=>"Oisif",_=>Good switch { 0=>"Cueilleur",1=>"Bûcheron",2=>"Carrier",3=>"Forgeron",_=>"Conteur" } };
    Prop? prop; House? house;
    Vector3 goal; float time,bite;
    readonly MeshInstance3D crate;
    public bool Alive=>Hp>0;
    public Vector3 Where=>P;
    public float Girth=>Size;
    public string Doing=>Now switch { Task.Build=>"Bâtit",Task.Follow=>"Te suit",Task.Raid=>"Attaque",Task.Trade=>"Commerce",Task.Idle=>"Disponible",_=>Town.GoodNames[Math.Max(0,Good)] };

    public Folk(Game g,Town home,Vector3 p,float size,Design? other=null)
    {
        G=g; Home=home; P=p; Size=size;
        Fig=new(g,other??home.Plan,true);
        crate=new(){Mesh=new BoxMesh{Size=Vector3.One*.34f},Visible=false,Position=new(0,.45f,.1f)};
        Fig.Root.AddChild(crate);
    }
    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        if(!Alive) return;
        Hp-=damage/(26*MathF.Pow(Size,1.2f)*(1+Fig.Plan.Totals.Guard*.1f+Home.Level*.12f)*(Home.Techs.Contains("medecine")?1.5f:1));
        Fig.Flash=1; P+=(P-from).Normalized()*.3f;
        G.Fx.Burst(P,new("ff7a66"),6,Size*.06f,Size*2);
        if(by!=null && !Home.Mine && Now!=Task.Raid) { Home.Mood=Math.Max(-60,Home.Mood-8); Now=Task.Raid; goal=by.P; }
        if(!Alive) { G.Fx.Burst(P,new("ffe0b0"),14,Size*.1f,Size*2.5f); if(by!=null) { G.Legacy[0]+=1.5f; G.Gain(by,3,P); } }
    }
    public void Raid(Vector3 target) { Now=Task.Raid; goal=target; Drop(); }
    public void Trade(Vector3 target,int good) { Now=Task.Trade; goal=target; Good=good; Load=4; Show(); }
    void Drop() { Load=0; Good=-1; crate.Visible=false; prop=null; house=null; }
    void Show() { crate.Visible=Load>0; if(Load>0) crate.MaterialOverride=Fx.Light(Town.GoodColors[Good],.25f); }
    public void Order(Hero? h) { Drop(); Lead=h; Now=h==null ? Task.Idle : Task.Follow; }

    public void Choose()
    {
        Drop();
        var site=Home.Houses.Find(x=>!x.Ready);
        if(site!=null && Home.People.Count(f=>f.Now==Task.Build)<3+Home.Level) { Now=Task.Build; house=site; goal=Around(site.P,2.4f); return; }
        Good=Home.Wanted(this);
        var place=Home.Houses.Where(x=>x.Ready && Town.Yields[x.Kind]==Good).OrderBy(x=>G.R.Next()).FirstOrDefault();
        if(place!=null) { house=place; goal=Around(place.P,2.6f); }
        else
        {
            if(Good>2) { Now=Task.Idle; time=2; Good=-1; return; }
            prop=G.Land.Near(Home.P,125).Where(p=>Town.Gives(p.Kind)==Good && !Terrain.Below(p.P)).OrderBy(p=>p.P.DistanceSquaredTo(Home.P)*(1+.7f*G.R.NextSingle())).FirstOrDefault();
            if(prop==null) { Now=Task.Idle; time=3; Good=-1; return; }
            goal=Around(prop.P,1.4f);
        }
        Now=Task.Go;
    }
    Vector3 Around(Vector3 p,float d) { float a=G.F(0,Mathf.Tau); return p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*d; }

    public void Step(float dt)
    {
        bite-=dt; time-=dt; if(Hp<1) Hp=Math.Min(1,Hp+dt*(Home.Techs.Contains("medecine")?.03f:.008f));
        float pace=0;
        bool Walk(Vector3 to,float close,float quick=1)
        {
            var d=to-P; d.Y=0;
            if(d.Length()<close) return true;
            Heading=Mathf.LerpAngle(Heading,Mathf.Atan2(-d.X,-d.Z),Math.Min(1,dt*7));
            float speed=(3.1f+Home.Level*.35f)*quick*(Home.Starving?.6f:1);
            P+=d.Normalized()*speed*dt; pace=speed/Size;
            return false;
        }
        // Un ennemi proche passe avant le travail.
        if(Home.Mine && Now!=Task.Raid)
        {
            var foe=G.Raiders.Find(r=>r.Alive && r.P.DistanceTo(P)<11);
            if(foe!=null) { if(Walk(foe.P,Size*1.1f,1.3f)) Bite(foe); goto pose; }
        }
        switch(Now)
        {
            case Task.Idle:
                if(!Home.Mine) { if(time<=0) { time=G.F(2,7); goal=Around(Home.P,G.F(5,19)); } Walk(goal,.6f,.55f); break; }
                if(time<=0) Choose();
                break;
            case Task.Go:
                if(prop is {Gone:true}) { Choose(); break; }
                if(Walk(goal,.5f)) { Now=Task.Work; time=house!=null?3.2f:4.2f; }
                break;
            case Task.Work:
                Fig.Reach=Math.Max(Fig.Reach,Mathf.PosMod(time,.8f)>.75f?1:0);
                if(time>0) break;
                if(Good==3) { if(Home.Stock[2]<2) { Choose(); break; } Home.Stock[2]-=2; }
                Load=(house!=null?3:2)+Home.Level/2+Home.Bonus(Good)-(Good==0&&G.Season==3?1:0);
                if(prop!=null && ++prop.Hits>=5) G.Land.Fell(prop,90);
                Show(); Now=Task.Back;
                break;
            case Task.Back:
                if(Walk(Home.P,Home.Radius*.5f+1.2f)) { Home.Stock[Good]+=Load; Drop(); time=.3f; Now=Task.Idle; }
                break;
            case Task.Build:
                if(house==null || house.Ready || !Home.Houses.Contains(house)) { Choose(); break; }
                if(Walk(goal,.6f)) { Home.Raise(house,dt*.07f); Fig.Reach=Math.Max(Fig.Reach,Mathf.PosMod(time,.7f)>.65f?1:0); Heading=Mathf.Atan2(-(house.P.X-P.X),-(house.P.Z-P.Z)); }
                break;
            case Task.Follow:
                if(Lead==null || Lead.Craft!=null) { Order(null); break; }
                if(Lead.Target is {Alive:true} t && t.Where.DistanceTo(Lead.P)<16 && t is not Beast{Friend:not null}) { if(Walk(t.Where,Size*.8f+t.Girth*.55f,1.35f)) Bite(t); }
                else { int slot=Home.People.IndexOf(this); float a=Lead.Heading+Mathf.Pi+(slot%5-2)*.42f; Walk(Lead.P+new Vector3(-Mathf.Sin(a),0,-Mathf.Cos(a))*(2.6f+slot/5*1.6f),1,1+Mathf.Clamp(P.DistanceTo(Lead.P)*.09f,0,2)); }
                break;
            case Task.Raid:
            {
                ITarget? foe=G.Heroes.Where(h=>h.Craft==null && h.P.DistanceTo(P)<9).Cast<ITarget>().Concat(G.Home?.People.Where(f=>f.Alive && f.P.DistanceTo(P)<9)??Enumerable.Empty<ITarget>()).OrderBy(x=>x.Where.DistanceTo(P)).FirstOrDefault();
                if(foe!=null) { if(Walk(foe.Where,Size*.8f+foe.Girth*.5f,1.1f)) Bite(foe); }
                else if(Walk(goal,3))
                {
                    if(G.Home!=null && G.Home.P.DistanceTo(P)<9) { if(bite<=0) { bite=1.4f; for(int i=0;i<3;i++) if(G.Home.Stock[i]>0) { G.Home.Stock[i]--; } G.Fx.Burst(P+Vector3.Up,new("ffb36b"),5,.12f,2); } }
                    else { Now=Task.Idle; time=1; }
                }
                break;
            }
            case Task.Trade:
                if(Walk(goal,4)) { if(Load>0) { G.Home!.Stock[Good]+=Load; G.Float(P+Vector3.Up*3,$"+{Load} {Town.GoodNames[Good]}",Town.GoodColors[Good]); Drop(); goal=Home.P; } else { Now=Task.Idle; time=1; } }
                break;
        }
        pose:
        foreach(var t in G.Towns) t.Block(ref P,Size*.5f);
        float floor=G.Land.Ground(P)+Fig.Stand*Size,top=Terrain.Sea(P)-Size*.1f;
        P.Y=Math.Max(floor,top);
        Fig.Extent(Size); Fig.Animate(dt,pace,top>floor);
        Fig.Root.Transform=new(new Basis(Vector3.Up,Heading).Scaled(Vector3.One*Size),P);
    }
    void Bite(ITarget t)
    {
        if(bite>0) return;
        bite=1; Fig.Jaw=Fig.Reach=1;
        t.Hurt((6+2*Fig.Plan.Totals.Attack+Home.Level*1.5f)*MathF.Pow(Size,1.2f),P,Home.Mine?G.Heroes[0]:null);
    }
}

// Un village posé dans le monde. Il change d’aspect sur place quand il change d’âge.
internal sealed class Town : ITarget
{
    public const int Goods=5;
    public static readonly string[] GoodNames={"vivres","bois","pierre","métal","savoir"};
    public static readonly Color[] GoodColors={new("ff9a76"),new("d1a06a"),new("c3ccd6"),new("8fd3ff"),new("d9a4ff")};
    public static readonly string[] Ages={"","Campement","Village","Cité","Métropole","Port stellaire"};
    public static readonly Craft[] Plans={
        new("Hutte","+3 habitants",8,0,0,1,2.4f),
        new("Potager","Vivres",8,0,0,1,3),
        new("Scierie","Bois",10,4,0,1,2.6f),
        new("Carrière","Pierre",12,0,0,1,2.8f),
        new("Cercle des récits","Savoir",12,8,0,1,2.8f),
        new("Forge","2 pierres en métal",14,14,0,2,2.6f),
        new("Tour de garde","Tire sur les pillards",10,18,0,2,1.8f),
        new("Pas de tir","Le vaisseau",0,0,0,9,5)};
    public static readonly int[] Yields={-1,0,1,2,4,3,-1,-1};
    // Coût de passage à l’âge suivant : vivres, bois, pierre, métal, savoir, habitants, peuples ralliés.
    public static readonly int[][] Steps={new int[7],new[]{16,24,10,0,0,6,0},new[]{30,40,36,0,18,9,0},new[]{40,40,50,30,40,12,1},new[]{60,40,60,60,80,14,2}};

    public readonly Game G;
    public Design Plan;
    public readonly bool Mine;
    public string Name;
    public Vector3 P;
    public int Level=1,Focus=-1;
    public readonly int[] Stock=new int[Goods];
    public readonly List<House> Houses=new();
    public readonly List<Folk> People=new();
    public float Mood,Hearth=1;
    public bool Rallied,Conquered;
    float birth=6,hunger,raid=70,trade=8,grow=140,shot;
    public readonly Node3D Root=new();
    MeshInstance3D? center; Node3D? fire;
    public Figure? Rocket;
    public Vector3 Pad;
    public bool Starving=>Mine && Stock[0]<=0;
    public float Radius=>3+Level*.55f;
    public int Room=>4+Level+3*Houses.Count(h=>h.Kind==0 && h.Ready);
    public Vector3 Where=>P;
    public float Girth=>Radius*1.4f;
    public bool Alive=>!Rallied;

    public Town(Game g,Design plan,Vector3 p,bool mine,string name)
    {
        G=g; Plan=plan; P=p; Mine=mine; Name=name;
        g.AddChild(Root);
        g.Land.Clear(p,mine?9:20);
        Dress();
    }
    public readonly HashSet<string> Techs=new();
    public static readonly (string Id,string Name,string Text,int Cost,int Level)[] Arts={
        ("outillage","Outillage","Bois et pierre : +1 par trajet",12,1),("irrigation","Irrigation","Vivres : +2 par trajet",14,1),("elevage","Élevage","Naissances deux fois plus rapides",20,2),
        ("ecriture","Écriture","Savoir : +1 par trajet",18,2),("medecine","Médecine","Habitants plus solides, qui guérissent",22,2),("rempart","Rempart","Les tours frappent deux fois plus fort",24,2),("metallurgie","Métallurgie","Métal : +2 par fonte",32,3)};
    public int Bonus(int good)=>good switch { 0=>Techs.Contains("irrigation")?2:0,1 or 2=>Techs.Contains("outillage")?1:0,3=>Techs.Contains("metallurgie")?2:0,4=>Techs.Contains("ecriture")?1:0,_=>0 };
    public string Study(string id) { var a=Arts.First(a=>a.Id==id); if(Techs.Contains(id)) return "Acquis"; if(Level<a.Level) return $"Âge requis : {Ages[a.Level]}"; if(Stock[4]<a.Cost) return $"{Stock[4]}/{a.Cost} savoir"; return ""; }
    public void Learn(string id) { if(Study(id)!="") return; Stock[4]-=Arts.First(a=>a.Id==id).Cost; Techs.Add(id); G.Legacy[2]+=3; G.Sound.Play("found",1,2); }
    public static int Gives(PropKind k)=>k switch { PropKind.Bush or PropKind.Shroom or PropKind.Cactus or PropKind.FrostBush or PropKind.Root=>0,PropKind.Tree or PropKind.Palm or PropKind.Pine or PropKind.Kapok or PropKind.Mangrove or PropKind.DeadTree=>1,PropKind.Boulder=>2,PropKind.Ore=>3,_=>-1 };

    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        if(Mine || Rallied) return;
        Hearth-=damage/(420f+Level*160);
        Mood=Math.Max(-100,Mood-4);
        G.Fx.Burst(P+Vector3.Up*2,new("ffb066"),8,.16f,4);
        G.Sound.Play("chop",.7f);
        foreach(var f in People.Where(f=>f.Now==Folk.Task.Idle).Take(2)) f.Raid(from);
        if(Hearth<=0) { Conquered=true; Rally(by); }
    }
    public void Rally(Hero? by)
    {
        if(Rallied) return;
        Rallied=true; Mood=100; Hearth=1;
        foreach(var f in People) if(f.Now==Folk.Task.Raid) f.Order(null);
        if(Conquered) G.Legacy[0]+=15; else G.Legacy[1]+=15;
        G.Fx.Burst(P+Vector3.Up*3,new("ffe27a"),40,.25f,8,1.6f);
        G.Sound.Play("found",.8f,3);
        G.Announce(Conquered?$"{Name} se soumet":$"{Name} te rejoint",Conquered?"Ses caravanes te versent un tribut.":"Ses caravanes partagent leurs récoltes.");
        if(by!=null) G.Gain(by,60,P+Vector3.Up*4);
        G.Unlock(Plan);
    }

    public int Wanted(Folk who)
    {
        if(Focus>=0 && Can(Focus) && Stock[0]>4) return Focus;
        int best=0; float top=-1;
        for(int i=0;i<Goods;i++)
        {
            if(!Can(i)) continue;
            int goal=(Level<5?Steps[Level][i]:30)+(i==0?People.Count*2+6:i==1?14:i==2?10:0);
            if(i==2 && Can(3)) goal+=20;
            float need=Math.Max(0,goal-Stock[i])/(float)Math.Max(10,goal);
            if(i==0 && Stock[0]<10) need+=2;
            float value=need/(1+People.Count(f=>f.Good==i)*1.3f)+.01f*(5-i);
            if(value>top) { top=value; best=i; }
        }
        return best;
    }
    bool Can(int good)=>good<=2 || good==3 && Stock[2]>=2 && Houses.Any(h=>h.Kind==5&&h.Ready) || good==4 && Houses.Any(h=>h.Kind==4&&h.Ready);

    public string Block(int kind,Vector3 at)
    {
        var plan=Plans[kind];
        if(Level<plan.Level) return $"Demande l’âge {Ages[plan.Level]}";
        if(Stock[1]<plan.Wood || Stock[2]<plan.Stone || Stock[3]<plan.Metal) return "Réserves insuffisantes";
        float d=new Vector2(at.X-P.X,at.Z-P.Z).Length();
        if(d>42+Level*6) return "Trop loin du foyer";
        if(d<Radius+plan.Radius+.6f || Houses.Any(h=>new Vector2(h.P.X-at.X,h.P.Z-at.Z).Length()<Plans[h.Kind].Radius+plan.Radius+.2f)) return "Emplacement occupé";
        if(G.Land.Ground(at)<Terrain.Sea(at)+.25f) return "Terrain inondé";
        if(G.Land.Normal(at.X,at.Z).Y<.86f) return "Pente trop forte";
        return "";
    }
    public House Place(int kind,Vector3 at,float turn,float done=0)
    {
        var plan=Plans[kind];
        if(done==0) { Stock[1]-=plan.Wood; Stock[2]-=plan.Stone; Stock[3]-=plan.Metal; }
        at.Y=G.Land.Ground(at);
        var h=new House{Kind=kind,P=at,Turn=turn,Done=done,Skin=Terrain.Material("solid")};
        h.Node=new(){MaterialOverride=h.Skin,Position=at,Rotation=new(0,turn,0)};
        Root.AddChild(h.Node);
        Houses.Add(h);
        G.Land.Clear(at,plan.Radius+.8f);
        Dress(h);
        return h;
    }
    void Dress(House h)
    {
        h.Node.Mesh=Architect.House(h.Kind,Level,out float top);
        h.Skin.SetShaderParameter("top",top);
        h.Skin.SetShaderParameter("build",Math.Max(.08f,h.Done));
        h.Skin.SetShaderParameter("tint",new Color(Plan.Mark));
    }
    public void Raise(House h,float amount)
    {
        if(h.Ready) return;
        h.Done=Math.Min(1,h.Done+amount);
        h.Skin.SetShaderParameter("build",Math.Max(.08f,h.Done));
        if(h.Ready) { G.Fx.Burst(h.P+Vector3.Up*2,new("ffe9b0"),18,.14f,4); G.Sound.Play("found",1.2f,-4); G.Legacy[2]+=2; }
    }
    void Dress()
    {
        center?.QueueFree(); fire?.QueueFree(); fire=null;
        var skin=Terrain.Material("solid");
        skin.SetShaderParameter("tint",new Color(Plan.Mark)); skin.SetShaderParameter("top",1000f);
        P.Y=G.Land.Ground(P);
        center=new(){Mesh=Architect.Heart(Level,Radius),MaterialOverride=skin,Position=P};
        Root.AddChild(center);
        if(Level<4) { fire=Fx.Flame(.8f+Level*.2f); fire.Position=P+Vector3.Up*(Level==1?.5f:Level==2?1.1f:1.7f); Root.AddChild(fire); }
        foreach(var h in Houses) Dress(h);
    }
    public string Missing()
    {
        if(Level>=5) return "";
        var need=Steps[Level]; var list=new List<string>();
        for(int i=0;i<Goods;i++) if(Stock[i]<need[i]) list.Add($"{Stock[i]}/{need[i]} {GoodNames[i]}");
        if(People.Count<need[5]) list.Add($"{People.Count}/{need[5]} habitants");
        int allies=G.Towns.Count(t=>t.Rallied);
        if(allies<need[6]) list.Add($"{allies}/{need[6]} peuple{(need[6]>1?"s":"")} rallié{(need[6]>1?"s":"")}");
        return string.Join("  ·  ",list);
    }
    public bool Advance()
    {
        if(Level>=5 || Missing()!="") return false;
        for(int i=0;i<Goods;i++) Stock[i]-=Steps[Level][i];
        SetLevel(Level+1);
        G.Fx.Burst(P+Vector3.Up*3,new("ffd76b"),60,.3f,11,1.8f);
        G.Sound.Play("grow",.9f,3);
        return true;
    }
    public void SetLevel(int level)
    {
        Level=level;
        G.Land.Clear(P,Radius+3);
        Dress();
        if(Level>=5 && Mine && Rocket==null)
        {
            // Le pas de tir cherche un terrain dégagé autour du foyer.
            for(int ring=0;ring<6 && Rocket==null;ring++) for(int i=0;i<14 && Rocket==null;i++)
            {
                float a=Mathf.Tau*i/14; var at=P+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(16+ring*7);
                bool free=Block(0,at) is "" or "Réserves insuffisantes" or "Trop loin du foyer" && !Houses.Any(h=>h.P.DistanceTo(at)<9);
                if(!free && ring<5) continue;
                Pad=Place(7,at,0,1).P;
                Rocket=new(G,G.ShipPlan);
                Rocket.Root.Transform=new(Basis.Identity.Scaled(Vector3.One*Ship.Scale),Pad+Vector3.Up*(1.1f+Rocket.Stand*Ship.Scale));
            }
        }
    }
    public void Block(ref Vector3 p,float girth)
    {
        if(Math.Abs(p.X-P.X)>60 || Math.Abs(p.Z-P.Z)>60) return;
        Push(ref p,P,Radius*.42f+girth*.2f);
        foreach(var h in Houses) if(h.Kind is not (1 or 7)) Push(ref p,h.P,Plans[h.Kind].Radius*.62f+girth*.2f);
    }
    static void Push(ref Vector3 p,Vector3 c,float r)
    {
        float x=p.X-c.X,z=p.Z-c.Z,d=x*x+z*z;
        if(d>=r*r || Math.Abs(p.Y-c.Y)>9) return;
        d=Mathf.Sqrt(d); if(d<.01f) { x=1; d=1; }
        p.X=c.X+x/d*r; p.Z=c.Z+z/d*r;
    }
    public Folk Join(Vector3 p,Design? other=null)
    {
        var f=new Folk(G,this,p,other==null?1.45f:1.6f,other);
        People.Add(f);
        return f;
    }

    public void Step(float dt)
    {
        for(int i=People.Count-1;i>=0;i--)
        {
            People[i].Step(dt);
            if(!People[i].Alive) { People[i].Fig.Free(); People.RemoveAt(i); }
        }
        // Chacun garde un peu d’espace autour de soi.
        for(int i=0;i<People.Count;i++) for(int j=i+1;j<People.Count;j++)
        {
            var gap=People[j].P-People[i].P; gap.Y=0; float d=gap.Length(),r=People[i].Size*.75f;
            if(d>=r) continue;
            var push=(d<.01f?new Vector3(Mathf.Cos(i),0,Mathf.Sin(i)):gap/d)*(r-d)*Math.Min(.5f,dt*5);
            People[i].P-=push; People[j].P+=push;
        }
        if(Mine) Live(dt); else Rival(dt);
    }
    void Live(float dt)
    {
        hunger-=dt;
        if(hunger<=0) { hunger=9; Stock[0]=Math.Max(0,Stock[0]-(People.Count+3)/4); }
        birth-=dt;
        if(birth<=0 && People.Count<Room && Stock[0]>=6)
        {
            birth=Techs.Contains("elevage")?6:12; Stock[0]-=4;
            Join(P+new Vector3(G.F(-2,2),0,Radius));
            G.Fx.Burst(P+Vector3.Up*2,new("ffd1e0"),12,.12f,3);
            G.Float(P+Vector3.Up*4,"Naissance",new("ffd1e0"));
        }
        shot-=dt;
        if(shot<=0)
            foreach(var h in Houses)
            {
                if(h.Kind!=6 || !h.Ready) continue;
                var foe=G.Raiders.Find(r=>r.Alive && r.P.DistanceTo(h.P)<26);
                if(foe==null) continue;
                shot=1.3f; foe.Hurt(Techs.Contains("rempart")?44:20,h.P,null);
                G.Fx.Burst(foe.P+Vector3.Up,new("ffe27a"),8,.12f,3); G.Sound.Play("laser",.6f,-4);
            }
    }
    void Rival(float dt)
    {
        grow-=dt;
        if(grow<=0 && Level<3) { grow=230; SetLevel(Level+1); while(Houses.Count<4+Level*2) Expand(); }
        if(People.Count<4+Level*2) { birth-=dt; if(birth<=0) { birth=25; Join(P+Vector3.Back*Radius); } }
        if(G.Home==null) return;
        if(Rallied)
        {
            trade-=dt;
            if(trade<=0)
            {
                trade=Conquered?26:19;
                var f=People.Find(x=>x.Now==Folk.Task.Idle);
                f?.Trade(G.Home.P,G.R.Next(G.Home.Level>=3?5:3));
            }
            return;
        }
        Hearth=Math.Min(1,Hearth+dt*.004f);
        // Les raids restent rares et annoncés, un reproche fréquent fait à Spore.
        if(Mood<20 && G.Home.Level>=2) raid-=dt;
        if(raid<=0)
        {
            raid=200;
            int n=0;
            foreach(var f in People.Where(f=>f.Now==Folk.Task.Idle).Take(1+G.Home.Level)) { f.Raid(G.Home.P+new Vector3(G.F(-3,3),0,G.F(-3,3))); n++; }
            if(n>0) { G.Announce("Pillards en approche",$"{n} guerriers de {Name} marchent sur ton foyer."); G.Sound.Play("bad",.6f,4); }
        }
    }
    public void Expand()
    {
        for(int i=0;i<60;i++)
        {
            float a=G.F(0,Mathf.Tau),d=G.F(8,20); var at=P+new Vector3(Mathf.Cos(a)*d,0,Mathf.Sin(a)*d);
            int kind=Houses.Count%5==3?6:Houses.Count%4==2?1:Houses.Count%7==5?4:0;
            if(Houses.Any(h=>h.P.DistanceTo(at)<Plans[h.Kind].Radius+Plans[kind].Radius+.8f) || G.Land.Normal(at.X,at.Z).Y<.85f || at.DistanceTo(P)<Radius+3.4f) continue;
            Place(kind,at,Mathf.Atan2(P.X-at.X,P.Z-at.Z),1); return;
        }
    }
    public void Free() { foreach(var f in People) f.Fig.Free(); Rocket?.Free(); Root.QueueFree(); }
}

internal static class Architect
{
    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    static readonly Color Tinted=new(1,1,1,.25f);
    public static ArrayMesh Heart(int level,float r)
    {
        var g=new Draft();
        g.Tint=Draft.Flat(level<3?"b39a6d":"d8d2c4"); g.Drum(V(0,-3,0),level<3?3.28f:3.42f,r+1.75f,r+1.4f,26);
        if(level==1)
        {
            for(int i=0;i<9;i++) { float a=Mathf.Tau*i/9; g.Tint=Draft.Flat(i%2==0?"8c857e":"a39b92"); g.Rock(V(Mathf.Cos(a)*1.1f,.2f,Mathf.Sin(a)*1.1f),V(.32f,.26f,.32f),i); }
            g.Tint=Draft.Flat("5d3f2a"); for(int i=0;i<5;i++) { float a=Mathf.Tau*i/5; g.Tube(new[]{V(Mathf.Cos(a)*.7f,.12f,Mathf.Sin(a)*.7f),V(0,.75f,0)},new[]{.12f,.09f},6); }
        }
        else
        {
            float h=level==2?.9f:level==3?1.5f:3.4f;
            g.Tint=Draft.Flat(level<4?"9d958b":"aab6c2"); g.Drum(V(0,.05f,0),h,1.7f,1.25f,level<4?8:6);
            g.Tint=Tinted; g.Drum(V(0,h*.55f,0),.22f,1.62f,1.6f,level<4?8:6);
            if(level>=3) for(int i=0;i<4;i++)
            {
                float a=Mathf.Tau*(i+.5f)/4; var p=V(Mathf.Cos(a)*(r+.6f),.1f,Mathf.Sin(a)*(r+.6f));
                g.Tint=Draft.Flat("c9c1b2"); g.Drum(p,2.6f,.34f,.26f,6); g.Tint=Draft.Glow("ffd98a"); g.Ball(p+V(0,2.85f,0),V(.26f,.26f,.26f),8);
            }
            else for(int i=0;i<3;i++)
            {
                float a=Mathf.Tau*i/3; var p=V(Mathf.Cos(a)*(r+.5f),.1f,Mathf.Sin(a)*(r+.5f));
                g.Tint=Draft.Flat("7a5638"); g.Drum(p,2.2f,.2f,.16f,7); g.Tint=Tinted; g.Drum(p+V(0,1.2f,0),.5f,.34f,.3f,7); g.Tint=Draft.Flat("ffe3a1"); g.Ball(p+V(0,2.35f,0),V(.22f,.26f,.22f),8);
            }
            if(level>=4)
            {
                float t=level==4?7:11;
                g.Tint=Draft.Flat("dfe7ee"); g.Drum(V(0,h,0),t,.95f,.4f,6);
                g.Tint=Draft.Glow("8fe9ff"); for(int i=0;i<(int)t-1;i++) g.Drum(V(0,h+.8f+i,0),.16f,.96f-i*.06f,.95f-i*.06f,6);
                g.Tint=Draft.Glow("ffe39a"); g.Ball(V(0,h+t+.4f,0),V(.6f,.6f,.6f),12);
            }
        }
        return g.Mesh();
    }

    // Même plan, même emplacement, quatre âges d’architecture.
    public static ArrayMesh House(int kind,int level,out float top)
    {
        var g=new Draft(); top=4;
        int age=level<=1?0:level==2?1:level==3?2:3;
        void Hut(float x,float z,float s)
        {
            g.Tint=Draft.Flat("c9a06a"); g.Drum(V(x,-.4f,z),1.5f*s+.4f,1.3f*s,1.2f*s,9);
            g.Tint=Tinted; g.Drum(V(x,1.25f*s,z),1.5f*s,1.75f*s,.08f,9,.3f);
            g.Tint=Draft.Flat("3a2a22"); g.Box(V(x,.55f*s,z+1.2f*s),V(.7f,1.1f,.25f)*s);
        }
        void Cabin(float x,float z,float w,float h,float d,string wall)
        {
            g.Tint=Draft.Flat("8f877f"); g.Box(V(x,-.1f,z),V(w+.3f,.8f,d+.3f));
            g.Tint=Draft.Flat(wall); g.Box(V(x,.3f+h/2,z),V(w,h,d));
            g.Tint=Tinted;
            for(int s=-1;s<=1;s+=2) g.Box(V(x+s*w*.27f,.3f+h+w*.24f,z),V(w*.72f,.14f,d+.5f),new Basis(Vector3.Back,-s*.72f));
            g.Tint=Draft.Flat("4b3527"); g.Box(V(x,.95f,z+d/2),V(.7f,1.3f,.12f));
            g.Tint=Draft.Glow("ffcf7d"); for(int s=-1;s<=1;s+=2) g.Box(V(x+s*w*.32f,1.3f,z+d/2),V(.38f,.42f,.12f));
        }
        void Tower(float x,float z,float w,float h,int floors)
        {
            g.Tint=Draft.Flat("cfd8e0"); g.Box(V(x,h/2-.3f,z),V(w,h+.6f,w));
            g.Tint=Draft.Glow("bfeaff"); for(int i=0;i<floors;i++) g.Box(V(x,.9f+i*(h-1)/floors,z),V(w+.05f,.3f,w*.7f)); 
            g.Tint=Draft.Glow("ffdb94"); for(int i=0;i<floors;i++) g.Box(V(x,.9f+i*(h-1)/floors,z),V(w*.62f,.3f,w+.05f));
            g.Tint=Tinted; g.Box(V(x,h+.1f,z),V(w+.25f,.3f,w+.25f));
        }
        switch(kind)
        {
            case 0:
                if(age==0) { Hut(0,0,1.15f); top=3.7f; }
                else if(age==1) { Cabin(0,0,2.7f,1.8f,2.9f,"e4cfa4"); top=4; }
                else if(age==2) { Cabin(-.5f,0,2.6f,3.2f,2.9f,"efe2c8"); g.Tint=Draft.Flat("b9aea0"); g.Box(V(1.5f,1.4f,.2f),V(1.4f,2.8f,2)); top=5.5f; }
                else { Tower(-.5f,-.3f,2.2f,8,6); Tower(1.2f,.9f,1.4f,5,4); top=9; }
                break;
            case 1:
                g.Tint=Draft.Flat("6d4a30"); g.Box(V(0,.02f,0),V(5.4f,.3f,4.6f));
                for(int i=-2;i<=2;i++) for(int j=-3;j<=3;j++)
                {
                    var p=V(j*.78f,.15f,i*.9f);
                    g.Tint=Draft.Flat((i+j)%2==0?"7fb544":"94c956"); g.Drum(p,.55f,.26f,.02f,5);
                    g.Tint=Draft.Flat(i%2==0?"ff9a4d":"ffd84d"); g.Ball(p+V(0,.35f,0),V(.17f,.17f,.17f),6);
                }
                if(age>=2) { g.Tint=Draft.Flat("d7dee4"); foreach(float x in new[]{-2.7f,2.7f}) foreach(float z in new[]{-2.3f,2.3f}) g.Box(V(x,1.2f,z),V(.14f,2.4f,.14f)); g.Tint=Draft.Glow("ffe9b0"); g.Box(V(0,2.4f,0),V(5.4f,.08f,.2f)); g.Box(V(0,2.4f,1.8f),V(5.4f,.08f,.2f)); g.Box(V(0,2.4f,-1.8f),V(5.4f,.08f,.2f)); }
                top=2.6f; break;
            case 2:
                g.Tint=Draft.Flat("7a5638"); for(int i=0;i<4;i++) g.Tube(new[]{V(-1.4f+i%3*.5f,.25f+i/3*.45f,-1.4f),V(-1.4f+i%3*.5f,.25f+i/3*.45f,1.4f)},new[]{.25f,.25f},7);
                g.Tint=Draft.Flat(age<2?"a9804f":"b7bfc7"); foreach(float x in new[]{.2f,2}) foreach(float z in new[]{-1.2f,1.2f}) g.Box(V(x,1.1f,z),V(.2f,2.4f,.2f));
                g.Tint=Tinted; g.Box(V(1.1f,2.35f,0),V(2.6f,.18f,3.2f),new Basis(Vector3.Back,.16f));
                g.Tint=Draft.Flat("d5dbe0"); g.Ball(V(1.1f,.95f,0),V(.75f,.75f,.06f),12);
                if(age>=2) { g.Tint=Draft.Flat("8d6a58"); g.Drum(V(-1.2f,0,-1.9f),4,.4f,.28f,8); }
                top=age>=2?4.2f:2.8f; break;
            case 3:
                g.Tint=Draft.Flat("8b857f"); g.Rock(V(-.9f,.5f,-.6f),V(1.5f,1.4f,1.3f),3); g.Rock(V(.9f,.3f,.9f),V(1,.7f,.9f),6);
                g.Tint=Draft.Flat("a5662f"); g.Tube(new[]{V(1.4f,0,-1.2f),V(1.4f,2.7f,-1.2f)},new[]{.13f,.11f},6); g.Tube(new[]{V(1.4f,2.6f,-1.2f),V(-.6f,3,.6f)},new[]{.1f,.08f},6);
                g.Tint=Tinted; g.Box(V(-.6f,2.2f,.6f),V(.55f,.4f,.55f));
                if(age>=2) { g.Tint=Draft.Flat("c7ced6"); g.Box(V(1.6f,1,1),V(1.2f,2,1.2f)); g.Tint=Draft.Glow("ffcf7d"); g.Box(V(1.6f,1.4f,1),V(.6f,.35f,1.25f)); }
                top=3.3f; break;
            case 4:
                if(age<3)
                {
                    for(int i=0;i<7;i++) { float a=Mathf.Tau*i/7; g.Tint=Draft.Flat(i%2==0?"9b93a8":"857d95"); g.Rock(V(Mathf.Cos(a)*2.1f,.8f,Mathf.Sin(a)*2.1f),V(.34f,1.1f+.2f*(i%3),.26f),i+20); }
                    g.Tint=Draft.Glow("d9a4ff"); g.Ball(V(0,1.5f+age*.5f,0),V(.42f,.42f,.42f),12); g.Tint=Tinted; g.Drum(V(0,-.1f,0),1+age*.5f,.7f,.35f,6);
                    top=3.4f;
                }
                else { g.Tint=Draft.Flat("dfe7ee"); g.Drum(V(0,-.2f,0),2.4f,2.1f,2,12); g.Tint=Tinted; g.Ball(V(0,2.2f,0),V(2,1.8f,2),16); g.Tint=Draft.Glow("e3b8ff"); g.Tube(new[]{V(0,3,.6f),V(0,4.6f,1.8f)},new[]{.3f,.34f},10); top=5.4f; }
                break;
            case 5:
                if(age<3) Cabin(0,0,2.6f,1.7f,2.2f,"8d8078"); else { g.Tint=Draft.Flat("a3adb8"); g.Box(V(0,1.3f,0),V(3.6f,2.8f,2.6f)); }
                g.Tint=Draft.Flat("6d5f5a"); g.Drum(V(1.1f,0,-1),age<2?3.6f:5.2f,.45f,.32f,8);
                g.Tint=Draft.Glow("ff8a3d"); g.Box(V(-.2f,.7f,1.35f),V(.9f,.7f,.25f)); g.Ball(V(1.1f,age<2?3.6f:5.2f,-1),V(.3f,.12f,.3f),8);
                top=age<2?4:5.5f; break;
            case 6:
                g.Tint=Draft.Flat(age<2?"9c8f7e":"c3cbd3"); g.Drum(V(0,-.3f,0),5,1.2f,.85f,8);
                g.Tint=Tinted; g.Drum(V(0,4.7f,0),.7f,1.35f,1.35f,8); g.Tint=Draft.Glow("ffd27a"); g.Ball(V(0,5.7f,0),V(.4f,.5f,.4f),8);
                top=6.4f; break;
            case 7:
                g.Tint=Draft.Flat("b9c2ca"); g.Drum(V(0,-1.4f,0),2.2f,5.2f,4.8f,20);
                g.Tint=Draft.Glow("8fe9ff"); g.Drum(V(0,.66f,0),.16f,4.3f,4.3f,20); g.Tint=Draft.Flat("8f99a3"); g.Drum(V(0,.7f,0),.16f,4,4,20);
                g.Tint=Draft.Flat("e06b4f"); foreach(int s in new[]{-1,1}) { g.Box(V(s*4.1f,3,0),V(.35f,5,.35f)); g.Box(V(s*3.4f,5.2f,0),V(1.6f,.3f,.3f)); }
                top=7; break;
        }
        return g.Mesh();
    }
}
