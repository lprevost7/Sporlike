using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class Species
{
    public int Id;
    public Design D=null!;
    public bool Land,Hunter,Known,Giant;
    public float Base=1; // taille adulte sur terre
    public int Bond;     // 100 : espèce amie
    public Vector3 Nest;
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

internal sealed class Beast : ITarget
{
    readonly Game G;
    public readonly Species Kind;
    public readonly Figure Fig;
    public Vector3 P,V;
    public float Size,Hp=1,Heading,Anger,Fear;
    public Hero? Friend;
    public bool Own; // petit de ta propre espèce
    ITarget? prey;
    float think,bite,chase,tire;
    Vector3 goal;
    public bool Backdrop; // géant de l’arrière-plan
    public Vector3 Where=>P;
    public float Girth=>Size;
    public bool Alive=>Hp>0;
    public Vector3 Front=>new(-Mathf.Sin(Heading),0,-Mathf.Cos(Heading));

    public Beast(Game g,Species kind,float size,Vector3 p,Design? skin=null)
    {
        G=g; Kind=kind; Size=size; P=p; goal=p;
        Fig=new(g,skin??kind.D,true);
        Heading=g.F(0,Mathf.Tau);
        Fig.Phase=g.F(0,6);
    }
    public void Forget(Hero h) { if(prey==h) prey=null; Anger=0; chase=0; }

    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        if(!Alive) return;
        float life=22*MathF.Pow(Size,1.2f)*(1+Fig.Plan.Totals.Guard*.1f)*(Kind.Giant?3:1);
        Hp-=damage/life;
        Fig.Flash=1; V+=(P-from).Normalized()*Size*2.5f;
        G.Fx.Burst(P,new("ff7a66"),7,Size*.06f,Size*2.4f);
        G.Sound.Play("hit",1.3f-Math.Min(.6f,Size*.2f),-2);
        if(by!=null)
        {
            bool brave=Kind.Hunter || Size>by.Size*1.25f || Fig.Plan.Totals.Attack>=2;
            if(brave) { Anger=9; prey=by; } else Fear=5;
            if(Kind.Land) foreach(var b in G.Beasts) if(b!=this && b.Kind==Kind && b.Friend==null && b.P.DistanceTo(P)<Size*9) { if(b.Fig.Plan.Totals.Attack>=2) { b.Anger=6; b.prey=by; } else b.Fear=4; }
        }
        if(Hp>0) return;
        G.Fx.Burst(P,new("ffb08a"),18,Size*.1f,Size*3,.9f);
        int bits=Math.Clamp((int)(2+Size/Math.Max(.1f,G.Size)*2),2,8);
        for(int i=0;i<bits;i++)
            G.Food.Add(new(){P=P,V=new(G.F(-1,1)*Size*1.6f,Kind.Land?G.F(1,2.5f):G.F(-.3f,.5f)*Size,G.F(-1,1)*Size*1.6f),Size=Math.Max(G.Size*.1f,Size*.12f),Value=1.3f,Life=45});
        if(by!=null) G.Slain(this,by);
    }

    public void Step(float dt)
    {
        Hero near=G.Nearest(P);
        float gap=near.P.DistanceTo(P);
        Anger-=dt; Fear-=dt; bite-=dt; think-=dt; tire-=dt;
        float sea=Terrain.Sea(P),ground=G.Land.Ground(P),depth=sea-ground;
        float speed=Kind.Land || Friend!=null&&!near.Swimming ? MathF.Pow(Size,.6f)*2.3f : MathF.Pow(Size,.8f)*(Kind.Hunter?2.9f:2.1f);
        Vector3 wish=Vector3.Zero;
        float pace=.45f;
        if(Backdrop) { wish=Front; pace=.35f; }
        else if(Friend!=null)
        {
            var foe=Friend.Target;
            if(foe is {Alive:true} && foe!=this && foe.Where.DistanceTo(Friend.P)<Friend.Size*9 && !(foe is Beast{Friend:not null}))
            { wish=foe.Where-P; pace=1.25f; Bite(foe,wish.Length()); }
            else
            {
                int slot=G.Pack.IndexOf(this);
                float a=Friend.Heading+Mathf.Pi+(slot%2==0?-1:1)*(.5f+.35f*(slot/2));
                var spot=Friend.P+new Vector3(-Mathf.Sin(a),0,-Mathf.Cos(a))*(Friend.Size*(1.8f+slot*.4f));
                wish=spot-P; wish.Y=0;
                float far=wish.Length();
                if(far<Size*.7f) wish=Vector3.Zero;
                pace=far>Friend.Size*9 ? 3.4f : far>Friend.Size*3 ? 2 : .9f;
                if(far>Friend.Size*40) P=Friend.P-Friend.Front*Friend.Size*4;
            }
        }
        else if(Fear>0) { wish=P-near.P; pace=1.25f; }
        else if(prey is {Alive:true} && (Anger>0 || chase>0))
        {
            chase-=dt;
            var to=prey.Where-P;
            wish=to; pace=1.18f;
            // Un sprint suffit toujours à semer un poursuivant.
            if(prey is Hero target) pace=Math.Min(pace,(target.Swimming?target.SwimSpeed:target.WalkSpeed)*(chase>0?1.12f:.95f)/speed);
            Bite(prey,to.Length());
            if(to.Length()>Size*14 || prey is Hero h && (h.Hatch<1 || !Reach(h))) { prey=null; Anger=0; chase=0; }
            if(chase<=0 && Anger<=0) { tire=7; prey=null; }
        }
        else
        {
            if(think<=0)
            {
                think=G.F(1.2f,3.4f);
                bool eats=Kind.Hunter && tire<=0;
                // Un prédateur choisit toute proie à sa mesure, joueur compris.
                if(eats && near.Hatch>=1 && near.LastHurt>2.5f && Reach(near) && gap<Size*(Kind.Land?8:7)+1.5f*near.Size && Size>near.Size*.8f && Size<near.Size*4.5f && G.Grace<=0 && G.Beasts.Count(b=>b.prey==near)<2)
                { prey=near; chase=G.F(4,7); G.Alert(near,this); }
                else if(eats && G.R.Next(3)==0)
                {
                    var other=G.Beasts.Find(b=>b!=this && b.Kind!=Kind && b.Size<Size*.8f && !b.Backdrop && b.Friend==null && b.P.DistanceTo(P)<Size*7);
                    if(other!=null) { prey=other; chase=5; other.Fear=3; }
                }
                var hub=Kind.Land ? Kind.Nest : near.P;
                float range=Kind.Land ? 16+Size*3 : near.Size*17;
                goal=hub+new Vector3(G.F(-1,1),0,G.F(-1,1))*range;
                if(!Kind.Land) goal.Y=P.Y+G.F(-1,1)*Size*1.5f;
            }
            // Les petites proies s’écartent d’un joueur plus gros.
            if(!Kind.Land && near.Size>Size*1.1f && gap<Size*2.2f+near.Size*1.7f) { wish=P-near.P; pace=1.05f; }
            else { wish=goal-P; if(Kind.Land) wish.Y=0; if(wish.Length()<Size) wish=Vector3.Zero; }
        }
        if(wish.LengthSquared()>.0001f)
        {
            wish=wish.Normalized();
            Heading=Mathf.LerpAngle(Heading,Mathf.Atan2(-wish.X,-wish.Z),Math.Min(1,dt*(pace>1?5:2.6f)));
        }
        V=V.Lerp(wish*speed*pace,Math.Min(1,dt*4));
        var old=P;
        P+=V*dt;
        bool wet=!Kind.Land || Friend!=null && depth>Fig.Stand*Size;
        if(!Kind.Land)
        {
            float bed=G.Land.Ground(P),top=Terrain.Sea(P);
            if(top-bed<Size*1.1f) { P.X=old.X; P.Z=old.Z; bed=G.Land.Ground(P); goal=new(0,P.Y,0); think=2; if(chase>0) { chase=0; prey=null; tire=5; } }
            // Toutes les proies restent dans la couche où nage le joueur.
            if(!Backdrop && Fear<=0 && gap<near.Size*14) P.Y=Mathf.Lerp(P.Y,near.P.Y,Math.Min(1,dt*(G.Phase==0?2.5f:.55f)));
            P.Y=Mathf.Clamp(P.Y,bed+Size*.35f,Math.Max(bed+Size*.35f,top-Size*.3f));
        }
        else
        {
            float floor=G.Land.Ground(P)+Fig.Stand*Size,top=Terrain.Sea(P)-Size*.1f;
            if(Friend==null && Terrain.Sea(P)-G.Land.Ground(P)>Size*.45f) { P.X=old.X; P.Z=old.Z; goal=Kind.Nest; think=2; if(prey is Hero) { prey=null; chase=Anger=0; tire=4; } }
            P.Y=Mathf.Lerp(P.Y,Math.Max(floor,top),Math.Min(1,dt*14));
            wet=top>floor;
        }
        foreach(var t in G.Towns) if(Kind.Land) t.Block(ref P,Size);
        float run=new Vector2(V.X,V.Z).Length()/Math.Max(.05f,Size);
        Fig.Animate(dt,run,wet);
        float lean=wet ? Mathf.Clamp(V.Y/Math.Max(.1f,speed),-.6f,.6f) : 0;
        Fig.Root.Transform=new((new Basis(Vector3.Up,Heading)*new Basis(Vector3.Right,lean)).Scaled(Vector3.One*Size),P);
    }
    bool Reach(Hero h)=>h.Craft==null && (Kind.Land ? !h.Swimming : h.Swimming);
    void Bite(ITarget t,float distance)
    {
        if(bite>0 || distance>Size*.75f+t.Girth*.55f) return;
        bite=1.15f; Fig.Jaw=1; Fig.Reach=1;
        if(t is Hero) chase-=1.6f; // un prédateur se lasse, la fuite reste toujours possible
        float force=(5+2.2f*Fig.Plan.Totals.Attack)*MathF.Pow(Size,1.2f)*(Friend!=null?.7f:1);
        t.Hurt(force*(t is Beast && Friend==null?2:1),P,Friend);
    }
}

internal sealed partial class Song
{
    // Duo d’imitation : l’autre chante une suite, le joueur la rejoue avec les directions.
    public static readonly string[] Arrows={"↑","→","↓","←"};
    static readonly float[] Pitch={1.5f,1.25f,1,.75f};
    readonly Action<bool> done;
    public readonly string With;
    public readonly List<int> Notes=new();
    public int Round,Rounds,At,Slips;
    public bool Listening=true;
    public float Time,Limit,Glow;
    public int Lit=-1,Wrong=-1;
    readonly Game G;
    readonly int first;
    readonly float charm;
    public Vector3 Partner;
    Vector2 last;
    public Song(Game g,string with,Vector3 partner,int start,int rounds,float charm,Action<bool> end)
    {
        G=g; With=with; Partner=partner; first=start; Rounds=rounds; this.charm=charm; done=end;
        Slips=1+(int)(charm/4);
        Next();
    }
    void Next()
    {
        Notes.Clear();
        for(int i=0;i<first+Round;i++) Notes.Add(G.R.Next(4));
        Listening=true; At=0; Time=.7f; Lit=-1;
    }
    public void Step(float dt,Hero h)
    {
        Time-=dt; Glow-=dt; if(Glow<=0) { Lit=-1; Wrong=-1; }
        var to=Partner-h.P;
        h.Heading=Mathf.LerpAngle(h.Heading,Mathf.Atan2(-to.X,-to.Z),Math.Min(1,dt*6));
        if(h.Pad.Hit(Act.Evolve) || h.Pad.Hit(Act.Dash)) { h.Song=null; return; }
        if(Listening)
        {
            if(Time>0) return;
            if(At>=Notes.Count) { Listening=false; At=0; Limit=Time=3.2f+charm*.15f; last=Vector2.One; return; }
            Lit=Notes[At++]; Glow=.36f; Time=.52f;
            G.Sound.Play("note",Pitch[Lit]);
            return;
        }
        if(Time<=0) { Finish(h,false); return; }
        var m=h.Pad.Move;
        int key=-1;
        if(m.Length()>.6f && last.Length()<.4f) key=Math.Abs(m.X)>Math.Abs(m.Y) ? (m.X>0?1:3) : (m.Y<0?0:2);
        last=m;
        if(key<0) return;
        G.Sound.Play("note",Pitch[key]*2,2);
        if(key!=Notes[At])
        {
            Wrong=key; Glow=.4f; G.Sound.Play("bad");
            if(--Slips<0) Finish(h,false);
            return;
        }
        Lit=key; Glow=.25f; Time=Limit; At++;
        h.Fig.Reach=1;
        G.Fx.Burst(h.P+Vector3.Up*h.Size,new("ffe27a"),5,h.Size*.05f,h.Size*1.5f,.6f,1);
        if(At<Notes.Count) return;
        if(++Round>=Rounds) Finish(h,true);
        else { G.Sound.Play("found",1,-4); Next(); }
    }
    void Finish(Hero h,bool win) { h.Song=null; h.Pad.Swallow(); G.Sound.Play(win?"found":"bad"); done(win); }
}
