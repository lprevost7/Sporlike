using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class Species
{
    public int Id;
    public Design D=null!;
    public bool Land,Hunter,Known,Giant,Titan,Night,Herd;
    public Biome Home=Biome.Lagoon;
    public float Base=1;
    public int Bond,Clan;
    public Vector3 Nest,Winter,Den; // territoire, quartiers d’hiver, et centre du troupeau en ce moment
    public Genes Gene=new();
    // Effectif réel de l’espèce sur l’île : il varie avec les naissances, la faim et la chasse.
    public float Pop=8,Cap=8;
    public string Title="";
}
internal sealed class Morsel
{
    public Vector3 P,V;
    public bool Plant;
    public float Value=1,Size,Life=60;
}
internal sealed class Shard
{
    public string Id="";
    public Vector3 P;
    public Node3D Node=null!;
    public bool Water;
}
internal enum Order { Follow, Wait, Regroup, Harvest, Forage, Explore, Defend, Flee, Home }

internal sealed class Beast : ITarget
{
    public static readonly string[] Orders={"Suivre","Attendre","Se regrouper","Récolter","Chercher à manger","Explorer","Défendre","Fuir","Rentrer au camp"};
    readonly Game G;
    public readonly Species Kind;
    public readonly Figure Fig;
    public Vector3 P,V;
    public float Size,Hp=1,Heading,Anger,Fear,Hunger;
    public Hero? Friend;
    public bool Own,Backdrop;
    public ITarget? Prey;
    float think,bite,chase,tire,work,move,cry;
    Vector3 goal;
    readonly float[] ills=new float[6];
    public bool Asleep;
    // Vie de meute
    public string Name="";
    public Genes Gene;
    public Mods M;
    public float Loyalty=55,Food=80,Age=300,Xp;
    public int Stars;
    public Order Order;
    public Vector3 Post;
    public Kit Bag=Kit.Of(2);
    Prop? site;
    // Titans
    int pattern; float wind; Vector3 aim; public bool Roused;

    public Vector3 Where=>P;
    public float Girth=>Size;
    public bool Alive=>Hp>0;
    public Vector3 Front=>new(-Mathf.Sin(Heading),0,-Mathf.Cos(Heading));
    public const float Youth=150; // secondes entre l’éclosion et l’âge adulte
    public bool Child=>Age<Youth;
    public bool Fading=>Own && Age-Youth>Gene.Span(M);
    public float Adult; // taille adulte
    public string Label=>Name!=""?Name:Kind.Title!=""?Kind.Title:Kind.D.Name;
    public string Role
    {
        get
        {
            if(Child) return "Petit";
            var s=Fig.Plan.Totals;
            return s.Attack+M.Damage*4>=4?"Chasseur":Fig.Plan.Hands>=1||s.Work>=1?"Artisan":s.Guard+M.Armor*.5f>=4?"Gardien":s.Sense+M.Sense>=3?"Éclaireur":"Cueilleur";
        }
    }

    public Beast(Game g,Species kind,float size,Vector3 p,Design? skin=null,Genes? gene=null)
    {
        G=g; Kind=kind; Adult=Size=size; P=p; goal=p; Post=p; Gene=gene??kind.Gene; M=Gene.Effect();
        Fig=new(g,skin??kind.D,true);
        Heading=g.F(0,Mathf.Tau); Fig.Phase=g.F(0,6); Hunger=g.F(0,60);
    }
    public void Forget(Hero h) { if(Prey==h) Prey=null; Anger=0; chase=0; }
    public float Life=>22*MathF.Pow(Size,1.2f)*(1+Fig.Plan.Totals.Guard*.1f+M.Armor*.12f)*(1+M.Life)*(Kind.Titan?9:Kind.Giant?3:1)*(1+Stars*.12f);
    public void Afflict(Ill kind,float s)
    {
        if(kind==Ill.Burn && Gene.Has("ignifuge") || kind==Ill.Poison && (Gene.Has("venin")||Gene.Has("foie"))) s*=.2f;
        if(Kind.Titan && kind is Ill.Stun or Ill.Doze) s*=.25f;
        ills[(int)kind]=Math.Max(ills[(int)kind],s);
    }
    public bool Ailing(Ill k)=>ills[(int)k]>0;

    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        if(!Alive) return;
        bool surprise=Asleep || by!=null && Prey!=by && Anger<=0 && !Roused;
        if(by!=null && surprise) { damage*=1.5f+by.M.Stealth; G.Float(P+Vector3.Up*Size*1.2f,"Surprise",new("ffe27a")); }
        Asleep=false; ills[(int)Ill.Doze]=0;
        Hp-=damage/Life;
        Fig.Flash=1; Fig.Squash=.6f; V+=(P-from).Normalized()*Size*(Kind.Titan?.3f:2.5f);
        G.Fx.Burst(P,new("ff7a66"),7,Size*.06f,Size*2.4f);
        G.Sound.Play("hit",1.3f-Math.Min(.7f,Size*.2f),-2);
        if(Friend!=null && by!=null && !Kind.Titan) Loyalty-=25;
        if(by!=null)
        {
            if(Kind.Titan && !Roused) { Roused=true; G.Announce(Label,"Un titan s’éveille."); }
            bool brave=Kind.Hunter || Kind.Titan || Size>by.Size*1.25f || Fig.Plan.Totals.Attack>=2;
            if(brave) { Anger=14; Prey=by; } else Fear=6;
            // Un chasseur n’est pas un fanatique : blessé, il lâche prise et panse ses plaies.
            if(Kind.Hunter && !Kind.Titan && Hp is >0 and <.42f && Friend==null && !G.RedMoon) { Prey=null; Anger=chase=0; Fear=8; tire=30; }
            if(Kind.Land && !Kind.Titan) foreach(var b in G.Beasts) if(b!=this && b.Kind==Kind && b.Friend==null && b.P.DistanceTo(P)<Size*11) { b.Asleep=false; if(b.Fig.Plan.Totals.Attack>=2) { b.Anger=9; b.Prey=by; } else b.Fear=5; }
        }
        if(Hp>0) return;
        G.Fx.Burst(P,new("ffb08a"),18,Size*.1f,Size*3,.9f);
        if(G.Phase<2)
        {
            int bits=Math.Clamp((int)(2+Size/Math.Max(.1f,G.Size)*2),2,8);
            for(int i=0;i<bits;i++) G.Food.Add(new(){P=P,V=new(G.F(-1,1)*Size*1.6f,G.F(-.3f,.5f)*Size,G.F(-1,1)*Size*1.6f),Size=Math.Max(G.Size*.1f,Size*.12f),Value=1.3f,Life=45});
        }
        else
        {
            void Out(string id,int n) { for(int i=0;i<n;i++) G.Spill(new Stack{Id=id},P+Vector3.Up*Size*.3f); }
            Out("viande",Math.Clamp((int)(Size*(Gene.Has("venin")?.8f:1.3f)+.6f),1,7));
            if(G.R.NextSingle()<.6f || Kind.Titan) Out("os",Math.Clamp((int)Size,1,4));
            if(Kind.Land && G.R.NextSingle()<.65f) Out(Gene.Has("fourrure")?"fourrure":"cuir",Math.Clamp((int)(Size*.8f+.4f),1,4));
            if(!Kind.Land && G.R.Next(2)==0) Out("coquillage",1);
            if(Gene.Has("venin") && G.R.Next(3)>0) Out("venin",1);
            if(Kind.Titan) { Out("coeur",1); Out(Kind.Home switch { Biome.Volcano=>"obsidienne",Biome.Snow=>"fourrure",Biome.Crystal=>"cristal",Biome.Deep=>"fer",Biome.Jungle=>"ambre",Biome.Swamp=>"venin",_=>"cuivre" },4); }
        }
        foreach(var s in Bag.Slots) if(s!=null) G.Spill(s.Copy(),P);
        if(!Backdrop) Kind.Pop=Math.Max(0,Kind.Pop-1);
        if(Friend!=null) G.Fallen(this);
        if(by!=null) G.Slain(this,by);
        else if(Prey is Beast hunter) hunter.Hunger=0;
    }

    public void Step(float dt)
    {
        Hero near=G.Nearest(P);
        float gap=near.P.DistanceTo(P);
        Anger-=dt; Fear-=dt; bite-=dt; windup-=dt; think-=dt; tire-=dt; cry-=dt; Hunger+=dt*(Kind.Hunter?.55f:.4f);
        for(int i=0;i<6;i++) ills[i]=Math.Max(0,ills[i]-dt);
        if(ills[0]>0) { Hp-=dt*3.6f*MathF.Pow(Size,.6f)/Life*3; if(G.R.Next(6)==0) G.Fx.Burst(P+Vector3.Up*Size*.4f,new("ff9b3d"),2,Size*.12f,Size,.5f,2); }
        if(ills[1]>0) { Hp-=dt*2.6f/Life*MathF.Pow(Size,1.1f)*1.4f; if(G.R.Next(9)==0) G.Fx.Burst(P+Vector3.Up*Size*.4f,new("a6f04a"),2,Size*.08f,Size*.7f,.6f,1); }
        if(ills[4]>0) Hp-=dt*1.8f/Life*MathF.Pow(Size,1.1f);
        if(Hp<=0) { Hp=.0001f; Hurt(1,P,G.Nearest(P)); return; }
        Fig.Burn=ills[0]>0?1:0;
        if(Child) { Age+=dt; Size=Adult*Mathf.Lerp(.42f,1,Math.Min(1,Age/Youth)); if(Age>=Youth) { Size=Adult; Fig.Bloom=0; if(Friend!=null) G.Grew(this); } } else Age+=dt;
        float sea=Terrain.Sea(P),ground=G.Land.Ground(P),depth=sea-ground;
        bool wet=!Kind.Land || Friend!=null && depth>Fig.Stand*Size;
        float speed=(Kind.Land||!wet?MathF.Pow(Size,.6f)*2.3f:MathF.Pow(Size,.8f)*(Kind.Hunter?2.9f:2.1f))*(1+M.Speed)*(ills[5]>0?.55f:1);
        Vector3 wish=Vector3.Zero; float pace=.45f;
        Fig.Look=Vector2.Zero;
        if(ills[2]>0 || ills[3]>0) { Fig.Sleep=ills[3]>0?1:0; Settle(dt,Vector3.Zero,speed,0,wet,near); return; }
        if(Backdrop) { wish=Front; pace=.35f; }
        else if(Kind.Titan) wish=TitanMind(dt,near,gap,ref pace);
        else if(Friend!=null) wish=Loyal(dt,ref pace);
        else if(Fear>0) { Asleep=false; wish=P-near.P; pace=1.25f; }
        else if(Prey is {Alive:true} && (Anger>0 || chase>0))
        {
            chase-=dt; Asleep=false;
            var to=Prey.Where-P; wish=to; pace=1.18f;
            if(Prey is Hero target)
            {
                pace=Math.Min(pace,(target.Swimming?target.SwimSpeed:target.WalkSpeed)*(chase>0?1.12f:.98f)/speed);
                target.Live(Drive.Hunted,dt*.9f);
                if(G.FireNear(P,7+Size)) { Prey=null; Anger=chase=0; Fear=3; }
            }
            if(Prey!=null) Bite(Prey,to.Length());
            if(Prey==null || to.Length()>Size*16+4 || Prey is Hero h && (h.Hatch<1 || !Within(h) || h.Gone)) { Prey=null; Anger=chase=0; }
            if(chase<=0 && Anger<=0) { tire=8; Prey=null; }
        }
        else wish=Roam(dt,near,gap,ref pace);
        Settle(dt,wish,speed,pace,wet,near);
    }

    // Quotidien d’un animal sauvage : dormir, brouter, chasser, garder le territoire, suivre le troupeau.
    Vector3 Roam(float dt,Hero near,float gap,ref float pace)
    {
        bool rest=Kind.Land && !Terrain.Below(P) && (Kind.Night?G.Daylight>.6f:G.Daylight<.18f) && Hunger<75;
        if(Asleep) { Fig.Sleep=1; if(!rest || gap<Size*2.2f+near.Size && near.Noise>.45f) { Asleep=false; Fig.Sleep=0; } return Vector3.Zero; }
        Fig.Sleep=0;
        if(gap<Size*7+3) { var d=near.P-P; Fig.Look=new(Mathf.Clamp(Mathf.Wrap(Mathf.Atan2(-d.X,-d.Z)-Heading,-Mathf.Pi,Mathf.Pi),-.9f,.9f),Mathf.Clamp(d.Y/Math.Max(1,gap),-.4f,.5f)); }
        if(think<=0)
        {
            think=G.F(1.2f,3.2f);
            if(rest && P.DistanceTo(Kind.Den)<18+Size*3 && G.R.Next(3)==0) { Asleep=true; return Vector3.Zero; }
            float seen=(Kind.Land?8:7)*Size*near.Visible+1.5f*near.Size;
            bool guard=Kind.Hunter||Fig.Plan.Totals.Attack>=2&&!Kind.Herd;
            // Territoire : les espèces armées chassent l’intrus de leur nid.
            if(Kind.Land && guard && near.Hatch>=1 && !near.Gone && Within(near) && gap<Size*5*near.Visible && near.P.DistanceTo(Kind.Den)<13+Size*2 && Kind.Bond<60 && G.Grace<=0) { Prey=near; Anger=6; G.Alert(near,this); return Vector3.Zero; }
            bool eats=Kind.Hunter && tire<=0 && (Hunger>28 || G.RedMoon);
            if(eats && near.Hatch>=1 && !near.Gone && near.LastHurt>2.5f && Within(near) && gap<seen*(G.RedMoon?1.5f:1) && Size>near.Size*.7f && (Kind.Bond<100) && G.Grace<=0 && !near.Torchlit && G.Beasts.Count(b=>b.Prey==near)<(G.Phase<2?2:G.Day<3?1:G.IsDay?2:3))
            { Prey=near; chase=G.F(5,9); G.Alert(near,this); return Vector3.Zero; }
            if(eats)
            {
                ITarget? other=G.Beasts.Where(b=>b!=this && b.Kind!=Kind && b.Kind.Land==Kind.Land && !b.Backdrop && !b.Kind.Titan && b.Size<Size*1.15f && b.P.DistanceTo(P)<Size*9+8 && !G.FireNear(b.P,8)).OrderBy(b=>b.P.DistanceTo(P)*(b.Child?.5f:1)).FirstOrDefault();
                if(other!=null && G.R.Next(2)==0) { Prey=other; chase=7; if(other is Beast o && o.Friend==null) o.Fear=4; return Vector3.Zero; }
                var meat=G.Drops.Find(d=>d.S.Id=="viande" && d.P.DistanceTo(P)<16); if(meat!=null) { goal=meat.P; think=4; return goal-P; }
            }
            // Un voleur d’œufs s’intéresse aux nids mal gardés.
            if(Kind.Hunter && Hunger>20 && G.Eggs.Find(e=>e.P.DistanceTo(P)<26 && !G.FireNear(e.P,8)) is {} egg) { goal=egg.P; think=5; return goal-P; }
            if(Kind.Land && !Kind.Hunter && Hunger>35)
            {
                site=G.Land.Near(P,15).Where(p=>p.Kind is PropKind.Bush or PropKind.Reed or PropKind.Shroom or PropKind.FrostBush or PropKind.Cactus or PropKind.Glowcap or PropKind.Pepper or PropKind.Nightshade).OrderBy(p=>p.P.DistanceTo(P)).FirstOrDefault();
                if(site!=null) { goal=site.P; work=2.6f; think=9; }
                else { goal=P+new Vector3(G.F(-1,1),0,G.F(-1,1))*8; Fig.Nibble=1; Hunger-=9; }
            }
            else
            {
                site=null;
                var hub=Kind.Land?Kind.Den:near.P; float range=Kind.Land?14+Size*4:near.Size*17;
                if(Kind.Herd && G.R.Next(3)>0) { var mate=G.Beasts.Find(b=>b!=this&&b.Kind==Kind&&b.Friend==null); if(mate!=null) { hub=mate.P; range=5+Size*2; } }
                goal=hub+new Vector3(G.F(-1,1),0,G.F(-1,1))*range; if(!Kind.Land) goal.Y=P.Y+G.F(-1,1)*Size*1.5f;
            }
        }
        if(site is {Gone:false} && site.P.DistanceTo(P)<Size+1.6f)
        {
            Fig.Nibble=Math.Max(Fig.Nibble,.55f); work-=dt;
            if(work<=0) { G.Land.Fell(site,190); site=null; Hunger=Math.Max(0,Hunger-55); think=1; }
            return Vector3.Zero;
        }
        foreach(var d in G.Drops) if(d.P.DistanceSquaredTo(P)<(Size+.6f)*(Size+.6f) && (d.S.Id=="viande"&&Kind.Hunter || d.S.Id=="baie"&&!Kind.Hunter) && d.Life<550) { d.Life=0; Fig.Nibble=1; Fig.Jaw=1; Hunger=Math.Max(0,Hunger-35); break; }
        if(Kind.Hunter && G.Eggs.Find(e=>e.P.DistanceTo(P)<Size+1) is {} nest && !G.FireNear(P,7)) { nest.Hp-=dt*.25f; Fig.Jaw=1; }
        if(!Kind.Land && near.Size>Size*1.1f && gap<Size*2.2f+near.Size*1.7f) { pace=1.05f; return P-near.P; }
        if(Kind.Land && !Kind.Hunter && Kind.Bond<40 && gap<Size*2.4f*near.Noise+near.Size && near.Noise>.8f) { pace=1; return P-near.P; }
        var wish=goal-P; if(Kind.Land) wish.Y=0;
        return wish.Length()<Size?Vector3.Zero:wish;
    }

    // ---- Meute --------------------------------------------------------
    Vector3 Loyal(float dt,ref float pace)
    {
        var h=Friend!; float need=(1+M.Hunger)*(.15f+.045f*Size)*(Child?.7f:1);
        Food=Math.Max(0,Food-need*dt);
        float climate=G.Discomfort(P,M); if(climate>8) { Hp-=dt*(climate-8)*.0011f; Loyalty-=dt*.05f; Fig.Frost=1; } else Fig.Frost=0;
        if(Food<=0) { Hp-=dt*.012f; Loyalty-=dt*.35f; } else if(Food>45) { Hp=Math.Min(1,Hp+dt*(.008f+M.Regen*.012f)); Loyalty=Math.Min(100,Loyalty+dt*(h.P.DistanceTo(P)<14?.045f:.01f)*(1+Math.Max(-.8f,h.M.Social*.2f))); }
        if(Fading && (Hp=Math.Min(Hp,1-(Age-Youth-Gene.Span(M))/(Gene.Span(M)*.3f)))<=.02f) { G.Faded(this); return Vector3.Zero; }
        if(Hp<=0) { Hp=.001f; Hurt(5,P,null); return Vector3.Zero; }
        if(Loyalty<=2 && !Child) { G.Desert(this); return Vector3.Zero; }
        if(Food<40) Snack();
        bool night=G.Daylight<.15f && !Terrain.Below(P);
        ITarget? foe=null;
        if(Order!=Order.Flee) 
        {
            if(h.Target is {Alive:true} t && t!=this && t is not Beast{Friend:not null} && t.Where.DistanceTo(h.P)<h.Size*10 && Order is Order.Follow or Order.Defend or Order.Regroup) foe=t;
            foe??=G.Beasts.Find(b=>b.Friend==null && b.Anger+b.chase>0 && b.Prey is Beast{Friend:not null} or Hero && b.P.DistanceTo(P)<(Order==Order.Defend?24:11));
            if(Child || Hp<.25f) { if(foe!=null && foe.Where.DistanceTo(P)<8) { pace=1.3f; return P-foe.Where; } foe=null; }
        }
        Asleep=Order is Order.Home or Order.Wait && night && foe==null; Fig.Sleep=Asleep?1:0;
        if(foe!=null) { pace=1.25f; var to=foe.Where-P; Bite(foe,to.Length()); return to; }
        Vector3 Toward(Vector3 p,float close,ref float pc,float quick) { var d=p-P; d.Y=0; if(d.Length()<close) return Vector3.Zero; pc=quick; return d; }
        var camp=G.CampAt??Post;
        switch(Order)
        {
            case Order.Wait: return Toward(Post,1.4f,ref pace,.8f);
            case Order.Regroup: { var d=h.P-P; if(d.Length()<h.Size*3) Order=Order.Follow; pace=2.4f; return d; }
            case Order.Home: return Toward(camp+new Vector3(Mathf.Sin(Gene.Id*2.4f),0,Mathf.Cos(Gene.Id*2.4f))*4.5f,1.2f,ref pace,1.1f);
            case Order.Flee: { var threat=G.Beasts.Where(b=>b.Friend==null&&(b.Kind.Hunter||b.Kind.Titan)).OrderBy(b=>b.P.DistanceTo(P)).FirstOrDefault(); if(threat!=null && threat.P.DistanceTo(P)<26) { pace=1.45f; return P-threat.P; } return Toward(camp,5,ref pace,1.3f); }
            case Order.Defend:
                if(think<=0) { think=G.F(3,6); float a=G.F(0,Mathf.Tau); goal=camp+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*9; }
                return Toward(goal,1.5f,ref pace,.7f);
            case Order.Explore:
                if(think<=0) { think=G.F(9,15); float a=G.F(0,Mathf.Tau); goal=G.Land.Lay(camp+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*G.F(35,110)); if(Xp>0) G.Scout(this); Gain(4); }
                return Toward(goal,3,ref pace,1.25f);
            case Order.Harvest:
            case Order.Forage:
                return Labour(dt,h,camp,ref pace);
        }
        int slot=G.Pack.IndexOf(this); float ang=h.Heading+Mathf.Pi+(slot%2==0?-1:1)*(.5f+.35f*(slot/2));
        var spot=h.P+new Vector3(-Mathf.Sin(ang),0,-Mathf.Cos(ang))*(h.Size*(1.9f+slot*.35f)+Size*.7f)-P; spot.Y=0;
        float far=spot.Length();
        if(far>h.Size*45) { P=h.P-h.Front*h.Size*4; P.Y=G.Land.Ground(P)+Size; }
        if(far<Size*.8f) { Heading=Mathf.LerpAngle(Heading,h.Heading,dt*1.5f); if(cry<=0) { cry=G.F(5,14); Fig.Nibble=G.R.Next(3)==0?1:0; } return Vector3.Zero; }
        pace=far>h.Size*9?3.2f:far>h.Size*3?1.9f:.9f;
        return spot;
    }
    void Snack()
    {
        bool Good(string id) { var it=Goods.Get(id); if(!it.Edible || it.Food<4 || it.Tox>10&&!Gene.Has("foie")) return false; var b=Fig.Plan.Totals; return it.Diet==Diet.Meat?b.Meat>0:it.Diet is Diet.Plant or Diet.Fungus?b.Plant>0:it.Diet==Diet.Mineral&&Gene.Has("lithophage"); }
        bool From(Kit k) { for(int i=0;i<k.Slots.Count;i++) if(k.Slots[i] is {} s && Good(s.Id)) { Food=Math.Min(100,Food+Goods.Get(s.Id).Food*1.7f); k.One(i); Fig.Nibble=1; Loyalty=Math.Min(100,Loyalty+1.5f); return true; } return false; }
        if(From(Bag)) return;
        foreach(var c in G.Sites) if(c.Store!=null && c.P.DistanceTo(P)<45 && From(c.Store)) return;
        foreach(var d in G.Drops) if(Good(d.S.Id) && d.P.DistanceTo(P)<Size+5) { d.Life=0; Food=Math.Min(100,Food+Goods.Get(d.S.Id).Food*1.7f); Fig.Nibble=1; return; }
        // Un végétarien sait aussi brouter ce qu’il croise.
        if(Fig.Plan.Totals.Plant>0 && G.Land.Near(P,Size+8).FirstOrDefault(p=>p.Kind is PropKind.Bush or PropKind.Root or PropKind.Shroom) is {} bush) { G.Land.Fell(bush,Harvests.Of(bush.Kind)!.Regrow); Food=Math.Min(100,Food+30); Fig.Nibble=1; return; }
        if(Food<25 && Friend!.P.DistanceTo(P)<9 && From(Friend.Bag)) G.Float(P+Vector3.Up*Size,"a mangé dans ton sac",new("ffd9a0"));
    }
    Vector3 Labour(float dt,Hero h,Vector3 camp,ref float pace)
    {
        pace=1.15f;
        bool full=Bag.Slots.All(s=>s!=null);
        if(full)
        {
            var chest=G.Sites.Where(c=>c.Store!=null && c.P.DistanceTo(P)<140).OrderBy(c=>c.P.DistanceTo(P)).FirstOrDefault();
            var to=(chest?.P??h.P)-P; to.Y=0;
            if(to.Length()<2.6f+Size*.6f)
            {
                var into=chest?.Store??h.Bag;
                for(int i=0;i<Bag.Slots.Count;i++) if(Bag.Slots[i] is {} s) { int left=into.Put(s); if(left>0) { s.N=left; if(chest==null) { G.Spill(s.Copy(),P); Bag.Slots[i]=null; } else { Order=Order.Wait; Post=P; } } else Bag.Slots[i]=null; }
                Gain(3); Fig.Nibble=1;
            }
            return to;
        }
        if(site==null || site.Gone)
        {
            if(think>0) return Vector3.Zero;
            think=1.5f; bool hands=Fig.Plan.Hands>0||Gene.Has("broyeur");
            bool Fits(Prop p) { var y=Harvests.Of(p.Kind); if(y==null || y.Pick>1) return false; bool eat=y.Drops.Any(d=>Goods.Get(d.Id).Edible && Goods.Get(d.Id).Food>=8 && Goods.Get(d.Id).Tox<12); return Order==Order.Forage?eat:!eat&&(hands||y.Axe+y.Pick==0); }
            var around=G.CampAt is {} c && c.DistanceTo(P)<150?c:h.P;
            site=G.Land.Near(around,48).Where(Fits).OrderBy(p=>p.P.DistanceTo(P)+(p.Slot*Gene.Id%7)).FirstOrDefault(); work=0;
            if(site==null) { pace=.8f; var back=around-P; back.Y=0; return back.Length()>5?back:Vector3.Zero; }
        }
        var way=site.P-P; way.Y=0;
        if(way.Length()>Size*.7f+1.3f) return way;
        work+=dt*(Fig.Plan.Hands>0?1.3f:1)*(1+Stars*.15f); Fig.Reach=Mathf.PosMod(work,.8f)>.7f?1:Fig.Reach; if(Fig.Plan.Hands==0) Fig.Nibble=Math.Max(Fig.Nibble,.5f);
        if(work>1.3f*Harvests.Of(site.Kind)!.Hits*.7f+1)
        {
            foreach(var (id,a,b,ch) in Harvests.Of(site.Kind)!.Drops) if(G.R.NextSingle()<ch) { int n=G.R.Next(a,b+1); if(n>0) { int left=Bag.Put(id,n); if(left>0) G.Spill(new(){Id=id,N=left},P); } }
            G.Land.Fell(site,Harvests.Of(site.Kind)!.Regrow); site=null; Gain(2);
        }
        return Vector3.Zero;
    }
    void Gain(float x)
    {
        Xp+=x; if(Xp<60*(Stars+1) || Stars>=5) return;
        Xp=0; Stars++; Adult*=1.03f; if(Age>=Youth) Size=Adult;
        for(int i=0;i<14;i++) Gene.Body[i]=Math.Min(1.6f,Gene.Body[i]+.05f);
        foreach(var id in Gene.Expressed.ToArray()) Gene.Practice(id,.3f);
        M=Gene.Effect(); G.Float(P+Vector3.Up*Size*1.3f,$"{Label} progresse",new("ffe27a")); G.Fx.Burst(P+Vector3.Up*Size*.5f,new("ffe27a"),14,Size*.07f,Size*2,1,1);
    }
    public void Bless(Genes g) { Gene=g; M=g.Effect(); }

    // ---- Titans : attaques annoncées, donc évitables --------------------
    Vector3 TitanMind(float dt,Hero near,float gap,ref float pace)
    {
        if(!Roused)
        {
            Fig.Sleep=1;
            if(gap<Size*1.6f+near.Size && !near.Gone && near.Noise>.3f) { Roused=true; Prey=near; G.Announce(Label,"Un titan s’éveille."); G.Sound.Play("boom",.6f,4); }
            return Vector3.Zero;
        }
        Fig.Sleep=0; Prey=near;
        if(near.Gone || gap>Size*13 || near.P.DistanceTo(Kind.Nest)>95) { Hp=Math.Min(1,Hp+dt*.03f); pace=1; if(P.DistanceTo(Kind.Nest)<4 && gap>Size*10) Roused=false; return Kind.Nest-P; }
        float rage=Hp<.4f?1.45f:1;
        if(wind>0)
        {
            wind-=dt*rage; Fig.Squash=.5f;
            if(wind>0) return Vector3.Zero;
            switch(pattern)
            {
                case 0: V=aim*Size*7.5f; move=.7f; break;
                case 1: Fig.Reach=1; G.Fx.Burst(P-Vector3.Up*Size*.3f,new("cbb98a"),40,Size*.09f,Size*4,1,-3); G.Sound.Play("boom",.9f,3); break;
                default: for(int i=-2;i<=2;i++) G.Shoot(Kind.Home switch { Biome.Volcano or Biome.Deep=>"feu",Biome.Snow=>"glace",Biome.Swamp or Biome.Jungle=>"venin",_=>"roc" },P+Vector3.Up*Size*.5f,aim.Rotated(Vector3.Up,i*.2f)*15+Vector3.Up*2.4f,this,Force*.45f); Fig.Jaw=1; break;
            }
            bite=G.F(1.5f,2.6f)/rage;
        }
        if(move>0) { move-=dt; foreach(var h in G.Heroes) if(!h.Gone && h.P.DistanceTo(P)<Size*.8f+h.Size*.5f) { h.Hurt(Force*1.1f,P,null); move=0; } P+=aim*Size*6.5f*dt; return Vector3.Zero; }
        if(bite<=0)
        {
            pattern=gap<Size*1.9f?1:G.R.Next(2)==0?0:2; aim=(near.P-P) with { Y=0 }; aim=aim.Normalized(); wind=pattern==1?.95f:.85f;
            if(pattern==1) G.Warn(P,Size*1.75f,.95f/rage,Force*1.25f,this);
            else if(pattern==0) for(int i=1;i<=4;i++) G.Warn(P+aim*Size*i*1.05f,Size*.55f,.85f/rage,0,this);
            Fig.Jaw=1; G.Sound.Play("bad",.4f,3);
        }
        pace=.95f*rage; return gap<Size*1.1f?Vector3.Zero:near.P-P;
    }
    float Force=>(6+2.3f*Fig.Plan.Totals.Attack)*MathF.Pow(Size,1.2f)*(1+M.Damage)*(Kind.Titan?.62f:1)*(1+Stars*.1f);

    void Settle(float dt,Vector3 wish,float speed,float pace,bool wet,Hero near)
    {
        if(wish.LengthSquared()>.0001f) { wish=wish.Normalized(); Heading=Mathf.LerpAngle(Heading,Mathf.Atan2(-wish.X,-wish.Z),Math.Min(1,dt*(pace>1?5:2.6f)/(Kind.Titan?2.2f:1))); }
        V=V.Lerp(wish*speed*pace,Math.Min(1,dt*4));
        var old=P; P+=V*dt;
        if(!Kind.Land && !(Friend!=null && !wet))
        {
            float bed=G.Land.Ground(P),top=Terrain.Sea(P);
            if(top-bed<Size*1.1f && Friend==null) { P.X=old.X; P.Z=old.Z; bed=G.Land.Ground(P); goal=old+(old-P)*3; if(P.DistanceTo(Vector3.Zero)<150) goal=new(0,P.Y,0); think=2; if(chase>0) { chase=0; Prey=null; tire=5; } }
            float gap=near.P.DistanceTo(P);
            if(!Backdrop && Fear<=0 && near.Swimming && gap<near.Size*14) P.Y=Mathf.Lerp(P.Y,near.P.Y,Math.Min(1,dt*(G.Phase==0?2.5f:.55f)));
            P.Y=Mathf.Clamp(P.Y,bed+Size*.35f,Math.Max(bed+Size*.35f,top-Size*.3f)); wet=true;
        }
        else
        {
            float floor=G.Land.Ground(P)+Fig.Stand*Size*(1-Fig.Slump),top=Terrain.Sea(P)-Size*.1f;
            bool cliff=Terrain.Below(P) && G.Land.Normal(P).Y<.5f;
            if(cliff || Friend==null && Terrain.Sea(P)-G.Land.Ground(P)>Size*.45f || G.Land.Lava(P) && !Gene.Has("ignifuge")) { P.X=old.X; P.Z=old.Z; V*=.2f; floor=G.Land.Ground(P)+Fig.Stand*Size*(1-Fig.Slump); if(Friend==null) { goal=Kind.Den; think=Math.Min(think,.4f); if(Prey is Hero && !cliff) { Prey=null; chase=Anger=0; tire=4; } } else site=null; }
            P.Y=Mathf.Lerp(P.Y,Math.Max(floor,top),Math.Min(1,dt*14)); wet=top>floor;
            foreach(var t in G.Towns) t.Block(ref P,Size); G.Wall(ref P,Size,Friend!=null);
        }
        Fig.Youth=Child?1-Age/Youth:0; if(Own) Fig.Old=Mathf.SmoothStep(.72f,1.2f,(Age-Youth)/Gene.Span(M)); Fig.Extent(Size); Fig.Animate(dt,new Vector2(V.X,V.Z).Length()/Math.Max(.05f,Size),wet);
        float lean=wet?Mathf.Clamp(V.Y/Math.Max(.1f,speed),-.6f,.6f):0;
        Fig.Root.Transform=new((new Basis(Vector3.Up,Heading)*new Basis(Vector3.Right,lean)).Scaled(Vector3.One*Size),P);
    }
    bool Within(Hero h)=>h.Craft==null && Terrain.Below(h.P)==Terrain.Below(P) && (Kind.Land ? !h.Swimming : h.Swimming) && h.Aloft<3;
    bool armed; float windup;
    void Bite(ITarget t,float distance)
    {
        float reach=Size*.75f+t.Girth*.55f; if(bite>0) return;
        // Un sauvage arme toujours son coup : la ruée ou un pas de côté suffit à l’éviter.
        if(t is Hero && Friend==null)
        {
            if(!armed) { if(distance>reach) return; armed=true; windup=.34f; Fig.Squash=.4f; return; }
            if(windup>0) { Fig.Jaw=1; return; }
            armed=false; if(distance>reach*1.2f) { bite=.7f; Fig.Jaw=0; return; }
        }
        else if(distance>reach) return;
        bite=1.15f/(1+M.Speed); Fig.Jaw=1; Fig.Reach=1;
        if(t is Hero) chase-=1.4f;
        t.Hurt(Force*(Friend!=null?.75f:1)*(t is Beast{Friend:null} && Friend==null?2:1),P,Friend);
        if(Gene.Has("venin") && G.R.Next(3)>0) t.Afflict(Ill.Poison,7);
        if(Fig.Plan.Has("crocs") && G.R.Next(4)==0) t.Afflict(Ill.Bleed,8);
        if(t is Hero hero && hero.M.Spikes>0) { Hurt(hero.M.Spikes*.05f*Life,hero.P,hero); if(hero.Gene.Has("peautoxique")||hero.Gene.Has("venin")&&hero.Gene.Has("epineux")) Afflict(Ill.Poison,6); }
        if(t is Beast{Friend:not null} b && b.M.Spikes>0) Hp-=b.M.Spikes*.05f;
        if(!t.Alive) { Hunger=0; Food=Math.Min(100,Food+15); if(Friend!=null) Gain(6); }
    }
}

internal static class Bestiary
{
    sealed record Seed(Biome Home,int Shape,bool Hunter,float Size,string[] Traits,string Skin,string Belly,string Mark,int Clan,int Cap,bool Night=false,bool Herd=false);
    static string[] T(params string[] t)=>t;
    static readonly Seed[] Land={
        new(Biome.Forest,0,false,1.45f,T("ruminant"),"8fb35a","f0ecc4","4f6b2f",1,9,false,true),
        new(Biome.Forest,4,false,1.15f,T("bondisseur","flair"),"d6a06a","fff0d8","8a5a33",1,8),
        new(Biome.Forest,1,true,1.55f,T("coureur","carnassier"),"8a8f9c","e6e8ee","3f4552",2,6,true),
        new(Biome.Jungle,2,false,3.1f,T("geant","ruminant"),"e3b44f","fff2cf","b0622d",1,6,false,true),
        new(Biome.Jungle,3,true,1.5f,T("venin","foie"),"3f9f6b","dcf7d8","b8e04a",3,7),
        new(Biome.Jungle,1,true,1.8f,T("camouflage","grimpeur"),"3d7a4a","cfe6b8","1f3f2a",2,5),
        new(Biome.Swamp,5,false,1.7f,T("foie","peautoxique"),"6f8a4a","d8e0a8","b04fa0",3,7),
        new(Biome.Swamp,3,true,1.35f,T("venin","foie","mycophage"),"7a5fa0","e8d8f6","c8f060",3,7,true),
        new(Biome.Desert,4,false,1.3f,T("sudation","flair"),"e8c27a","fff6dc","b5733a",1,7,true),
        new(Biome.Desert,3,true,1.75f,T("sudation","epineux"),"c9753f","f6dcae","5f2a1f",3,6),
        new(Biome.Volcano,5,false,1.9f,T("lithophage","broyeur","ignifuge","sudation"),"5a4a52","a8948a","ff7a2a",4,6),
        new(Biome.Volcano,1,true,2,T("feu","ignifuge","sudation"),"a8332a","ffb45a","2f1a1f",2,5),
        new(Biome.Snow,0,false,2.1f,T("fourrure","graisse"),"eef2f7","ffffff","9fb4cc",1,7,false,true),
        new(Biome.Snow,1,true,1.9f,T("fourrure","sangchaud","carnassier"),"dfe8f2","ffffff","5f7fae",2,5),
        new(Biome.Crystal,5,false,1.8f,T("cristallin","lithophage","broyeur"),"b9a6f0","f0eaff","6f4fd0",4,6),
        new(Biome.Crystal,4,true,1.6f,T("echo","nocturne"),"6f6ab8","d8d4ff","2f2a6f",2,5,true),
        new(Biome.Cave,3,false,1.2f,T("mycophage","lumiere"),"7fd8d0","e8fffb","2f7f86",3,8),
        new(Biome.Cave,4,true,1.4f,T("echo","nocturne"),"b8a8b0","f0e6ea","5f4a58",2,7),
        new(Biome.Deep,1,true,2.2f,T("ignifuge","sudation","nocturne","carnassier"),"4a3038","c98a6a","ff5a2a",2,5),
        new(Biome.Deep,5,false,1.7f,T("lithophage","broyeur","regen"),"6f6468","c9b8b0","5fd0ff",4,5),
    };
    static readonly (Biome,int,string)[] Lords={(Biome.Jungle,2,"Vieille-Mère des lianes"),(Biome.Swamp,5,"Le Noyé"),(Biome.Desert,3,"Reine des dunes"),(Biome.Volcano,5,"Gueule-de-braise"),(Biome.Snow,0,"Père Blizzard"),(Biome.Crystal,1,"Le Miroir"),(Biome.Deep,3,"Celle d’en bas")};
    public static readonly string[] TitanNames=Lords.Select(l=>l.Item3).ToArray();

    static Genes Blood(Random r,int id,string[] traits)
    {
        var g=Genes.Founder(r,id,.4f);
        foreach(var t in traits) g.Copies[t]=3;
        return g;
    }
    static void Fit(Design d,Seed s,Random r)
    {
        static string Shift(string hex,Random r) { var c=new Color(hex); c.ToHsv(out float h,out float a,out float v); return Color.FromHsv(Mathf.PosMod(h+(r.NextSingle()-.5f)*.07f,1),Mathf.Clamp(a+(r.NextSingle()-.5f)*.16f,0,1),Mathf.Clamp(v+(r.NextSingle()-.5f)*.12f,.1f,1)).ToHtml(false); }
        d.Skin=Shift(s.Skin,r); d.Belly=Shift(s.Belly,r); d.Mark=Shift(s.Mark,r);
        void Add(string id,float u,float a,float k=1) { if(d.Parts.Count<Design.MaxParts) d.Parts.Add(new(){Id=id,U=u,Angle=a,Scale=k}); }
        foreach(var t in s.Traits) switch(t)
        {
            case "fourrure": Add("toison",.32f,0,1.3f); Add("toison",.5f,0,1.4f); Add("toison",.64f,.9f,1.1f); break;
            case "venin": d.Parts.RemoveAll(p=>p.U>.97f); Add("dard",1,0,1.1f); break;
            case "feu": Add("glande",.3f,Mathf.Pi,1.1f); break;
            case "broyeur": foreach(var p in d.Parts) if(Design.Info(p.Id).Group==Group.Mouth) p.Id="broyeur"; break;
            case "cristallin": d.Parts.RemoveAll(p=>p.Id is "plaque" or "epine"); Add("prisme",.4f,0,1.3f); Add("prisme",.54f,.4f,1.2f); Add("prisme",.66f,0,1); break;
            case "lumiere": Add("lanterne",.16f,.4f,.9f); break;
            case "nocturne": foreach(var p in d.Parts) if(Design.Info(p.Id).Group==Group.Eye) p.Id="oeilnuit"; break;
            case "echo": Add("oreille",.17f,.55f,1.1f); break;
            case "epineux": Add("epine",.4f,.5f,1.2f); Add("epine",.55f,.5f,1.2f); break;
            case "ruminant": foreach(var p in d.Parts) if(Design.Info(p.Id).Group==Group.Mouth) p.Id="trompe"; break;
        }
    }
    // Les espèces changent à chaque monde : silhouette, tailles, couleurs, effectifs et nids.
    public static void Fill(Game g,Random r)
    {
        for(int i=0;i<10;i++) { bool hunt=i%5==2||i==5||i==8; g.Kinds.Add(new(){Id=i,D=Design.Wild(r,false,i,hunt),Hunter=hunt,Pop=60,Cap=60,Clan=9,Gene=Blood(r,1000+i,T("branchies"))}); }
        Vector3 Lair(Biome b,float away)
        {
            for(int t=0;t<900;t++)
            {
                Vector3 p;
                if(b is Biome.Cave or Biome.Deep) { var rooms=g.Land.Rooms.Where(q=>q.Deep==(b==Biome.Deep)).ToList(); if(rooms.Count==0) rooms=g.Land.Rooms; var q=rooms[r.Next(rooms.Count)]; p=new(q.P.X,0,q.P.Y); p.Y=g.Land.Floor(p.X,p.Z); if(t<600 && g.Kinds.Any(k=>k.Land&&k.Nest.DistanceTo(p)<10)) continue; return p; }
                var site=g.Land.Sites.Find(s=>s.Kind==b).P; float a=r.NextSingle()*Mathf.Tau,d=(b==Biome.Forest?95:12)+r.NextSingle()*(b==Biome.Forest?85:95);
                p=g.Land.On(site.X+Mathf.Cos(a)*d,site.Y+Mathf.Sin(a)*d);
                if(g.Land.Where(p)!=b || p.Y-Terrain.Sea(p)<(b==Biome.Swamp?.3f:2) || g.Land.Normal(p.X,p.Z).Y<(t<500?.86f:.7f) || g.Land.Lava(p)) continue;
                // Un titan ne garde pas la porte d’un peuple voisin : le ralliement doit rester possible.
                if(away>40 && t<700 && g.Land.Rivals.Any(q=>q.DistanceTo(new(p.X,p.Z))<112)) continue;
                if(t<500 && (g.Kinds.Any(k=>k.Land&&k.Nest.DistanceTo(p)<away) || g.Land.Rivals.Any(q=>q.DistanceTo(new(p.X,p.Z))<50))) continue;
                return p;
            }
            var f=g.Land.Sites.Find(s=>s.Kind==b); return g.Land.On(f.P.X,f.P.Y);
        }
        foreach(var s in Land)
        {
            var d=Design.Wild(r,true,s.Shape,s.Hunter); Fit(d,s,r); int id=g.Kinds.Count;
            var extra=r.Next(3)==0?Tree.All[r.Next(Tree.All.Length)].Id:"";
            var k=new Species{Id=id,Land=true,Hunter=s.Hunter,D=d,Base=s.Size*(.88f+.26f*r.NextSingle()),Home=s.Home,Clan=s.Clan,Cap=s.Cap*(.8f+.5f*r.NextSingle()),Night=s.Night,Herd=s.Herd,Gene=Blood(r,1000+id,s.Traits)};
            if(extra!="" && !k.Gene.Copies.ContainsKey(extra)) k.Gene.Copies[extra]=1; // gène caché à découvrir par croisement
            k.Pop=k.Cap*(.6f+.4f*r.NextSingle()); k.Nest=Lair(s.Home,34); k.Den=k.Nest;
            // En hiver, ceux de la forêt gagnent la jungle, ceux des neiges descendent en forêt. On retient l’étape la mieux reliée par la terre.
            k.Winter=s.Herd?Enumerable.Range(0,14).Select(_=>Lair(s.Home==Biome.Snow?Biome.Forest:Biome.Jungle,0)).OrderBy(w=>Enumerable.Range(1,24).Count(i=>{ var q=k.Nest.Lerp(w,i/25f); return g.Land.Depth(q)>.2f; })*30+k.Nest.DistanceTo(w)*.1f).First():k.Nest;
            g.Kinds.Add(k);
        }
        foreach(var (home,shape,name) in Lords)
        {
            var seed=Land.First(x=>x.Home==home&&x.Hunter) with { Shape=shape };
            var d=Design.Wild(r,true,shape,true); Fit(d,seed,r); d.Name=name;
            foreach(var p in d.Parts) if(Design.Info(p.Id).Group is Group.Guard) p.Scale=Math.Min(2,p.Scale*1.4f);
            g.Kinds.Add(new(){Id=g.Kinds.Count,Land=true,Hunter=true,Titan=true,Giant=true,D=d,Title=name,Base=5.2f+r.NextSingle()*1.6f,Home=home,Clan=9,Pop=1,Cap=1,Nest=Lair(home,42),Gene=Blood(r,1000+g.Kinds.Count,seed.Traits)}); g.Kinds[^1].Den=g.Kinds[^1].Nest;
        }
    }
}
