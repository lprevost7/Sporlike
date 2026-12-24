using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal enum Job { Libre, Cueilleur, Bucheron, Mineur, Batisseur, Eclaireur, Gardien, Conteur, Forgeron }

// Un habitant. Il coupe de vrais arbres, vide de vrais buissons, rapporte ce qu’il porte, et part découvrir l’île.
internal sealed class Folk : ITarget
{
    public static readonly string[] Jobs={"Libre","Cueilleur","Bûcheron","Mineur","Bâtisseur","Éclaireur","Gardien","Conteur","Forgeron"};
    public static readonly string[] Duties={"Va où le besoin est le plus grand","Vide les buissons, tient le potager","Abat les arbres de l’île","Casse rochers et filons","Monte les chantiers","Découvre la carte, signale gisements et dangers","Patrouille et défend le foyer","Récolte le savoir au cercle des récits","Fond la pierre à la forge"};
    public readonly Town Home; public readonly Figure Fig;
    public Vector3 P; public float Heading,Hp=1,Size;
    readonly Game G;
    public enum Task { Idle, Go, Work, Back, Build, Follow, Raid, Trade, Scout, Patrol }
    public Task Now; public Job Job; public int Good=-1,Load; public Hero? Lead; public string Name="",Why="";
    Prop? prop; House? house; Vector3 goal; float time,bite,stroke,glance; int legs; readonly List<string> finds=new(); bool helping;
    readonly MeshInstance3D pack,tool; static readonly string[] loads={"baie","bois","pierre","cuivre","corde"};
    public bool Alive=>Hp>0; public Vector3 Where=>P; public float Girth=>Size;
    Job Role=>Job!=Job.Libre?Job:Now switch { Task.Build=>Job.Batisseur,Task.Scout=>Job.Eclaireur,Task.Patrol=>Job.Gardien,_=>Good switch { 0=>Job.Cueilleur,1=>Job.Bucheron,2=>Job.Mineur,3=>house!=null?Job.Forgeron:Job.Mineur,4=>Job.Conteur,_=>Job.Libre } };
    public string Craft=>Jobs[(int)Role];
    public string Doing=>Now switch { Task.Build=>"monte un chantier",Task.Follow=>helping?"travaille avec toi":"te suit",Task.Raid=>"se bat",Task.Trade=>"commerce",Task.Scout=>legs<0?"rentre raconter":"explore",Task.Patrol=>"patrouille",Task.Idle=>Why!=""?Why:"souffle un peu",Task.Back=>$"rapporte {Load} {Town.GoodNames[Math.Max(0,Good)]}",Task.Work when prop!=null=>Good switch { 1=>"abat un arbre",0=>"cueille",_=>"casse la roche" },Task.Work=>"travaille",_=>"part au travail" };

    public Folk(Game g,Town home,Vector3 p,float size,Design? other=null)
    {
        G=g; Home=home; P=p; Size=size; Fig=new(g,other??home.Plan,true);
        pack=Gear(new(0,.42f,.12f),1.15f); tool=Gear(new(.3f,.1f,-.42f),.62f); tool.Rotation=new(-.5f,0,0);
    }
    MeshInstance3D Gear(Vector3 at,float scale) { var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); var n=new MeshInstance3D{MaterialOverride=m,Visible=false,Position=at,Scale=Vector3.One*scale}; Fig.Root.AddChild(n); return n; }
    void Carry() { pack.Visible=Load>0; if(Load>0) pack.Mesh=Models.Of(loads[Math.Clamp(Good,0,4)]); }
    void Wield(string id) { tool.Visible=id!=""; if(id!="") tool.Mesh=Models.Of(id); }
    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        if(!Alive) return;
        Hp-=damage/(26*MathF.Pow(Size,1.2f)*(1+Fig.Plan.Totals.Guard*.1f+Home.Level*.12f+(Job==Job.Gardien?.6f:0))*(Home.Techs.Contains("medecine")?1.5f:1));
        Fig.Flash=1; P+=(P-from).Normalized()*.3f; G.Fx.Burst(P,new("ff7a66"),6,Size*.06f,Size*2);
        if(by!=null && !Home.Mine && Now!=Task.Raid) { Home.Mood=Math.Max(-60,Home.Mood-8); Now=Task.Raid; goal=by.P; }
        if(!Alive) { G.Fx.Burst(P,new("ffe0b0"),14,Size*.1f,Size*2.5f); if(by!=null) { G.Legacy[0]+=1.5f; G.Gain(by,3,P); } }
    }
    public void Raid(Vector3 target) { Now=Task.Raid; goal=target; Drop(); }
    public void Trade(Vector3 target,int good) { Drop(); Now=Task.Trade; goal=target; Good=good; Load=G.Roads.Trading(Home)?7:4; Carry(); }
    void Drop() { Load=0; Good=-1; pack.Visible=false; Wield(""); prop=null; house=null; helping=false; }
    public void Order(Hero? h) { Drop(); Lead=h; Now=h==null?Task.Idle:Task.Follow; time=0; }
    public void Hire(Job job) { Job=job; Why=""; if(Load>0 && Now==Task.Back) return; Drop(); Lead=null; Now=Task.Idle; time=0; }

    // ---- Choisir une tâche --------------------------------------------------------------
    void Choose()
    {
        Drop(); Why=""; var site=Home.Houses.Find(x=>!x.Ready); int builders=Home.People.Count(f=>f.Now==Task.Build);
        switch(Job)
        {
            case Job.Batisseur: if(site!=null) { Erect(site); return; } Good=1; break;
            case Job.Eclaireur: Depart(); return;
            case Job.Gardien: Now=Task.Patrol; Wield("lance"); goal=Around(Home.P,G.F(9,22)); time=G.F(6,14); return;
            case Job.Cueilleur: Good=0; break; case Job.Bucheron: Good=1; break; case Job.Conteur: Good=4; break; case Job.Forgeron: Good=3; break;
            case Job.Mineur: Good=Home.Level>=2&&Home.Stock[3]<=Home.Stock[2]?3:2; if(Good==3&&!Seek(3)) Good=2; else if(Good==3) { Now=Task.Go; return; } break;
            default:
                if(site!=null && builders<3+Home.Level) { Erect(site); return; }
                // Dès que le peuple s’étoffe, un volontaire part voir plus loin.
                if(Home.People.Count>=6 && G.Time>Home.Wander && !Home.People.Any(f=>f.Now==Task.Scout)) { Home.Wander=G.Time+90; Depart(); return; }
                Good=Home.Wanted(this); break;
        }
        if(Good is >=0 and <=3 && Home.Full(Good)) { Why="réserves pleines, il manque un entrepôt"; Now=Task.Idle; time=G.F(3,6); goal=Around(Home.P,G.F(4,9)); int other=Enumerable.Range(0,3).Where(i=>!Home.Full(i)).OrderBy(i=>Home.Stock[i]).FirstOrDefault(-1); if(other>=0 && Seek(other)) { Good=other; Why=""; Now=Task.Go; } else Good=-1; return; }
        // Potager, cercle et forge se travaillent sur place. Le reste se prend dans la nature.
        var place=Home.Houses.Where(x=>x.Ready && (x.Kind,Good) is (1,0) or (4,4) or (5,3)).OrderBy(_=>G.R.Next()).FirstOrDefault(); if(Good==0 && place!=null && G.R.Next(5)<2) place=null; if(Good==3 && place!=null && Home.Stock[2]<2) place=null;
        if(place!=null) { house=place; goal=Around(place.P,2.6f); Now=Task.Go; return; }
        if(Good<=3 && Seek(Good)) { Now=Task.Go; return; }
        if(Good==0 && Home.Houses.Any(x=>x.Ready&&x.Kind==1)) { house=Home.Houses.First(x=>x.Ready&&x.Kind==1); goal=Around(house.P,2.6f); Now=Task.Go; return; }
        Why=Good switch { 4=>"attend un cercle des récits",3=>Home.Level<2?"attend l’âge du village":"cherche un filon ou une forge",0=>"ne trouve plus rien à cueillir",1=>"ne connaît plus d’arbre debout",_=>"ne connaît aucun rocher" }; Good=-1; Now=Task.Idle; time=G.F(3,6); goal=Around(Home.P,G.F(4,9));
        // Faute d’ouvrage dans son métier, il aide ailleurs plutôt que de rester planté là.
        int spare=Home.Stock[0]<Home.Stock[1]?0:1; if(Job is not (Job.Libre or Job.Eclaireur) && !Home.Full(spare) && Seek(spare)) { Good=Town.Gives(prop!.Kind); Now=Task.Go; }
    }
    void Erect(House site) { Now=Task.Build; house=site; goal=Around(site.P,2.4f); Wield("hache"); }
    // Seules les terres déjà découvertes se récoltent : l’éclaireur élargit le territoire de tous.
    bool Seek(int good)
    {
        // On cherche autour de chaque dépôt : un entrepôt avancé ouvre une nouvelle zone de récolte.
        float best=float.MaxValue; prop=null; foreach(var from in Depots(good)) foreach(var p in G.Land.Near(from,from==Home.P?150:90))
        {
            if(Town.Gives(p.Kind)!=good || Terrain.Below(p.P)) continue; float d=p.P.DistanceSquaredTo(from); if(d>=best || d>3600&&!Known(p.P) || Terrain.Sea(p.P)-p.P.Y>.5f) continue; d*=1+.5f*G.R.NextSingle(); if(d<best && !Home.People.Any(f=>f!=this&&f.prop==p)) { best=d; prop=p; }
        }
        if(prop==null) return false; goal=prop.P; Wield(good switch { 1=>"hache",2 or 3=>"pioche",_=>"" }); return true;
    }
    bool Known(Vector3 p) { int c=Game.MapCell(p); return c>=0 && G.Explored[c]; }
    // Foyer, atelier du métier ou entrepôt : on rapporte au plus proche.
    IEnumerable<Vector3> Depots(int good) { yield return Home.P; int kind=good switch { 1=>2,2=>3,3=>5,_=>-1 }; foreach(var h in Home.Houses) if(h.Ready && (h.Kind==kind||h.Kind==Town.Depot)) yield return h.P; }
    Vector3 Depot(int good)=>Depots(good).OrderBy(q=>q.DistanceSquaredTo(P)).First();
    Vector3 Around(Vector3 p,float d) { float a=G.F(0,Mathf.Tau); return p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*d; }

    // ---- Éclaireur ------------------------------------------------------------------------
    void Depart() { Now=Task.Scout; legs=3; finds.Clear(); Wield("torche"); if(!Horizon()) { Now=Task.Idle; Why="a déjà tout vu alentour"; time=20; Wield(""); if(Job==Job.Libre) Home.Wander=G.Time+600; } }
    bool Horizon()
    {
        Vector3 best=default; float score=float.MaxValue; for(int i=0;i<90;i++) { float a=G.F(0,Mathf.Tau),d=G.F(35,430); var q=Home.P+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*d; int c=Game.MapCell(q); if(c<0||G.Explored[c]) continue; q=G.Land.On(q.X,q.Z); if(Terrain.Sea(q)-q.Y>1 || G.Land.Lava(q)) continue; float s=q.DistanceTo(P)+q.DistanceTo(Home.P)*.4f+(Home.People.Any(f=>f!=this&&f.Now==Task.Scout&&f.goal.DistanceTo(q)<70)?200:0); if(s<score) { score=s; best=q; } }
        goal=best; time=score/3+30; return score<float.MaxValue;
    }
    void Look()
    {
        glance=.7f; G.Reveal(P,2); foreach(var f in G.Survey(P)) if(!finds.Contains(f)) finds.Add(f);
        // Un territoire de chasseurs se paie parfois d’une blessure : il rentre plus tôt, mais il rentre.
        if(G.Kinds.Any(k=>k.Land&&k.Hunter&&k.Pop>1&&!Terrain.Below(k.Den)&&k.Den.DistanceTo(P)<16) && G.R.Next(9)==0) { Hp-=.3f; Fig.Flash=1; if(Hp<.45f) { Hp=Math.Max(.1f,Hp); legs=-1; finds.Add("des chasseurs"); } }
    }
    void Report()
    {
        int lore=2+finds.Count*2; Home.Stock[4]+=lore; G.Float(P+Vector3.Up*3,$"+{lore} savoir",Town.GoodColors[4]); G.Notify($"{Name} revient d’éclairage",finds.Count>0?$"Repéré : {string.Join(", ",finds.Take(4))}.":"Du terrain nouveau, rien de remarquable.","torche",new("d9a4ff"));
        Now=Task.Idle; time=G.F(8,16); goal=Around(Home.P,G.F(4,8)); Wield(""); legs=0;
    }

    // Les longs trajets passent par les routes et contournent l’eau et les falaises.
    List<Vector3>? way; Vector3 wayTo; int mile; float lost;
    Vector3 Trail(Vector3 to)
    {
        if(way==null || wayTo.DistanceSquaredTo(to)>16 || G.Time>lost) { if(!G.Roads.Spare) return to; way=G.Roads.Find(P,to,false)??new(); wayTo=to; mile=0; lost=G.Time+45; }
        while(mile<way.Count && new Vector2(way[mile].X-P.X,way[mile].Z-P.Z).LengthSquared()<5) mile++; return mile<way.Count?way[mile]:to;
    }
    public void Step(float dt)
    {
        bite-=dt; time-=dt; stroke-=dt; if(Hp<1) Hp=Math.Min(1,Hp+dt*(Home.Techs.Contains("medecine")?.03f:.008f)); float pace=0;
        bool Walk(Vector3 to,float close,float quick=1)
        {
            var d=to-P; d.Y=0; if(d.Length()<close) return true; if(d.Length()>14) { d=Trail(to)-P; d.Y=0; }
            Heading=Mathf.LerpAngle(Heading,Mathf.Atan2(-d.X,-d.Z),Math.Min(1,dt*7)); float speed=(3.1f+Home.Level*.35f)*quick*(Home.Starving?.6f:1)*(Load>0?.88f:1)*(1+G.Roads.On(P)); P+=d.Normalized()*speed*dt; pace=speed/Size; return false;
        }
        if(Home.Mine && Now!=Task.Raid)
        {
            // Un ennemi proche passe avant le travail. Le gardien le voit venir de loin, et chasse aussi les bêtes.
            bool guard=Now==Task.Patrol; ITarget? foe=G.Raiders.Find(r=>r.Alive && r.P.DistanceTo(P)<(guard?34:11)); if(foe==null && guard) foe=G.Beasts.Find(b=>b.Kind.Hunter&&!b.Kind.Titan&&b.Friend==null&&b.Alive&&b.P.DistanceTo(Home.P)<34&&b.P.DistanceTo(P)<26);
            if(foe!=null) { if(Walk(foe.Where,Size*.8f+foe.Girth*.5f,1.3f)) Bite(foe); goto pose; }
        }
        switch(Now)
        {
            case Task.Idle:
                if(!Home.Mine) { if(time<=0) { time=G.F(2,7); goal=Around(Home.P,G.F(5,19)); } Walk(goal,.6f,.55f); break; }
                if(time<=0) Choose(); else Walk(goal,.8f,.5f); break;
            case Task.Go:
                if(prop is {Gone:true}) { Choose(); break; }
                if(Walk(goal,prop!=null?1.1f+Size*.35f:.6f)) { Now=Task.Work; time=house!=null?3.2f:0; stroke=.3f; } break;
            case Task.Work: if(prop!=null) Fell(); else Bench(dt); break;
            case Task.Back:
                if(Walk(goal,goal==Home.P?Home.Radius*.4f+1.4f:2.6f)) { int put=Home.Store(Good,Load); if(G.Nearest(P).P.DistanceTo(P)<45) G.Float(P+Vector3.Up*2,put>0?$"+{put} {Town.GoodNames[Good]}":"Plus de place",put>0?Town.GoodColors[Good]:new("ff9a7a")); Drop(); time=.3f; Now=Task.Idle; goal=P; } break;
            case Task.Build:
                if(house==null || house.Ready || !Home.Houses.Contains(house)) { Choose(); break; }
                if(Walk(goal,.6f)) { Home.Raise(house,dt*(Job==Job.Batisseur?.12f:.07f)); Heading=Mathf.Atan2(-(house.P.X-P.X),-(house.P.Z-P.Z)); if(stroke<=0) { stroke=.7f; Knock("chop",1.5f,new("e8c892"),house.P+Vector3.Up); } } break;
            case Task.Scout:
                glance-=dt; if(glance<=0) Look(); if(legs<0) { if(Walk(Home.P,Home.Radius+2,1.5f)) Report(); break; }
                if(Walk(goal,3,1.55f) || time<=0) { if(--legs<=0 || !Horizon()) legs=-1; } break;
            case Task.Patrol: if(Walk(goal,1.2f,.6f)) { goal=Around(Home.P,G.F(9,24)); } if(time<=0) { time=G.F(10,20); if(Job!=Job.Gardien) Choose(); } break;
            case Task.Follow: Escort(Walk); break;
            case Task.Raid:
            {
                ITarget? foe=G.Heroes.Where(h=>h.Craft==null && h.P.DistanceTo(P)<9).Cast<ITarget>().Concat(G.Home?.People.Where(f=>f.Alive && f.P.DistanceTo(P)<9)??Enumerable.Empty<ITarget>()).OrderBy(x=>x.Where.DistanceTo(P)).FirstOrDefault();
                if(foe!=null) { if(Walk(foe.Where,Size*.8f+foe.Girth*.5f,1.1f)) Bite(foe); }
                else if(Walk(goal,3))
                {
                    if(G.Home!=null && G.Home.P.DistanceTo(P)<9) { if(bite<=0) { bite=1.4f; for(int i=0;i<3;i++) if(G.Home.Stock[i]>0) G.Home.Stock[i]--; G.Fx.Burst(P+Vector3.Up,new("ffb36b"),5,.12f,2); } }
                    else { Now=Task.Idle; time=1; }
                }
                break;
            }
            case Task.Trade:
                if(Walk(goal,4)) { if(Load>0) { Load=G.Home!.Store(Good,Load); G.Float(P+Vector3.Up*3,$"+{Load} {Town.GoodNames[Good]}",Town.GoodColors[Good]); Drop(); Now=Task.Trade; goal=Home.P; } else { Now=Task.Idle; time=1; } } break;
        }
        pose:
        foreach(var t in G.Towns) t.Block(ref P,Size*.5f);
        float floor=G.Land.Ground(P)+Fig.Stand*Size,top=Terrain.Sea(P)-Size*.1f; P.Y=Math.Max(floor,top);
        Fig.Extent(Size); Fig.Animate(dt,pace,top>floor); Fig.Root.Transform=new(new Basis(Vector3.Up,Heading).Scaled(Vector3.One*Size),P);
    }
    void Knock(string sound,float pitch,Color c,Vector3 at) { Fig.Reach=1; if(G.Nearest(P).P.DistanceTo(P)>38) return; G.Fx.Burst(at,c,5,.08f,2.6f,.6f,-9); if(G.Nearest(P).P.DistanceTo(P)<20) G.Sound.Play(sound,pitch,-9); }
    // Coup après coup, jusqu’à ce que l’arbre tombe ou que le rocher cède.
    void Fell()
    {
        if(prop!.Gone) { Choose(); return; } Heading=Mathf.Atan2(-(prop.P.X-P.X),-(prop.P.Z-P.Z)); if(stroke>0) return; stroke=.72f; bool soft=Good==0; if(soft) Fig.Nibble=1;
        G.Land.Shake(prop,G.F(-.05f,.05f)); Knock("chop",soft?1.8f:Good==1?1.1f:1.7f,Good==1?new("d9b483"):Good==0?new("7fb858"):new("9b958d"),prop.P+Vector3.Up*(soft?.5f:1)); prop.Hits+=1+Home.Level/2+(Home.Techs.Contains("outillage")?1:0); if(prop.Hits<(soft?2:Harvests.Of(prop.Kind)!.Hits+3)) return;
        bool depot=Good is >=1 and <=3 && Depot(Good)!=Home.P; int load=(Good switch { 0=>3,1=>prop.Kind is PropKind.Kapok or PropKind.Pine?5:4,2=>4,_=>2 })+Home.Bonus(Good)+Home.Level/2+(depot?1:0)+(Home.Houses.Any(h=>h.Kind==Town.Depot&&h.Ready&&h.P==Depot(Good))?1:0)-(Good==0&&G.Season==3?2:0); G.Land.Fell(prop,Harvests.Of(prop.Kind)!.Regrow*(depot?.7f:1)); prop=null;
        if(helping) { Give(load); return; } Load=Math.Max(1,load); Carry(); Wield(""); goal=Depot(Good); Now=Task.Back;
    }
    void Bench(float dt)
    {
        if(house==null) { Choose(); return; } Heading=Mathf.Atan2(-(house.P.X-P.X),-(house.P.Z-P.Z)); if(stroke<=0) { stroke=.8f; if(Good==0) { Fig.Nibble=1; Knock("chop",2,new("7fb858"),P+Vector3.Up*.3f); } else if(Good==3) Knock("chop",.8f,new("ffb36b"),house.P+Vector3.Up*1.4f); else Fig.Look=new(G.F(-.5f,.5f),G.F(-.1f,.4f)); }
        if(time>0) return; if(Good==3) { if(Home.Stock[2]<2) { Choose(); return; } Home.Stock[2]-=2; } Load=3+Home.Level/2+Home.Bonus(Good)-(Good==0&&G.Season==3?1:0); Carry(); goal=Depot(Good); Now=Task.Back;
    }
    // Ceux qui t’accompagnent se battent avec toi, et t’imitent quand tu récoltes.
    void Escort(Func<Vector3,float,float,bool> walk)
    {
        if(Lead==null || Lead.Craft!=null) { Order(null); return; }
        if(Lead.Target is {Alive:true} t && t.Where.DistanceTo(Lead.P)<16 && t is not Beast{Friend:not null}) { prop=null; helping=false; if(walk(t.Where,Size*.8f+t.Girth*.55f,1.35f)) Bite(t); return; }
        if(prop==null && G.Time-Lead.Chopped<9 && Lead.Chop is {} model) { int want=Town.Gives(model); prop=want<0?null:G.Land.Near(Lead.P,16).Where(p=>Town.Gives(p.Kind)==want&&!Home.People.Any(f=>f!=this&&f.prop==p)).OrderBy(p=>p.P.DistanceSquaredTo(P)).FirstOrDefault(); if(prop!=null) { Good=want; helping=true; Wield(want switch { 1=>"hache",2 or 3=>"pioche",_=>"" }); } }
        if(prop!=null) { if(prop.Gone||prop.P.DistanceTo(Lead.P)>26) { prop=null; helping=false; Wield(""); } else if(walk(prop.P,1.1f+Size*.35f,1.2f)) Fell(); return; }
        int slot=Home.People.IndexOf(this); float a=Lead.Heading+Mathf.Pi+(slot%5-2)*.42f; walk(Lead.P+new Vector3(-Mathf.Sin(a),0,-Mathf.Cos(a))*(2.6f+slot/5*1.6f),1,1+Mathf.Clamp(P.DistanceTo(Lead.P)*.09f,0,2));
    }
    void Give(int n) { string id=Good switch { 0=>"baie",1=>"bois",2=>"pierre",_=>"cuivre" }; G.Spill(new(){Id=id,N=Math.Min(n,Goods.Get(id).Stack)},P+Vector3.Up); helping=false; Good=-1; Wield(""); }
    void Bite(ITarget t)
    {
        if(bite>0) return; bite=1; Fig.Jaw=Fig.Reach=1; t.Hurt((6+2*Fig.Plan.Totals.Attack+Home.Level*1.5f)*(Job==Job.Gardien?1.6f:1)*MathF.Pow(Size,1.2f),P,Home.Mine&&t is not Beast?G.Heroes[0]:null);
    }
}
