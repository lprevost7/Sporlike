using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;

internal sealed class BasinSimulation
{
    internal enum Effect { Evolution, Dash, Food, Kill, Bite, Hurt }
    internal event Action<Vector2, Effect>? EffectProduced;
    internal event Action? Finished;
    internal const double Step = 1.0 / 60;
    double remainder;
    readonly Random rng;
    internal int Seed { get; }
    internal long Tick { get; private set; }

    internal BasinSimulation(int seed, int inherited = 0, int record = 0)
    {
        Seed = seed;
        rng = new Random(seed);
        memory = inherited;
        best = record;
        Start();
    }

    internal enum Phase { Intro, Play, Choice, Pause, Lost, Won }
    internal class Animal
    {
        public Vector2 P, V, Aim;
        public float Size, Hp, Max, Flash, Timer;
        public int Kind; // 0 herbivore, 1 chasseur, 2 gardien
    }
    internal readonly List<Animal> animals = new();
    internal readonly List<Vector2> food = new();
    internal readonly int[] options = new int[3];
    internal Phase phase;
    internal Genome g = new();
    internal Vector2 pos, dir, velocity;
    internal float hp, elapsed, dash, reload, bite, hurt, spawn, feed;
    internal int xp, kills, memory, best;
    internal int Need => 7 + g.Rank*2;
    internal int MaxLife => g.Life + memory*4;
    internal int earned;
    internal Animal? guardian;
    Vector2 RandomPoint() => new(40+1200*rng.NextSingle(),110+530*rng.NextSingle());
    Vector2 Unit() => Vector2.FromAngle(rng.NextSingle()*Tau);
    static Vector2 Bound(Vector2 p,float r) => p.Clamp(new Vector2(r+10,80+r),new(1270-r,672-r));
    void Start()
    {
        g = new();
        pos = new(640,370);
        dir = Vector2.Right;
        velocity = Vector2.Zero;
        hp = MaxLife;
        xp = kills = earned = 0;
        elapsed = dash = reload = bite = hurt = spawn = feed = 0;
        animals.Clear();
        food.Clear();

        guardian = null;
        for(int i=0;i<36;i++) food.Add(RandomPoint());
        for(int i=0;i<7;i++) Spawn(i<5 ? 0 : 1);
        phase = Phase.Play;
    }

    void Spawn(int kind)
    {
        Vector2 p = RandomPoint();
        while(p.DistanceTo(pos)<360) p=RandomPoint();
        float life = kind switch { 0=>18+g.Rank*3, 1=>32+g.Rank*7, _=>470 };
        var a = new Animal { P=p, Kind=kind, Max=life, Hp=life, Timer=1.5f,
            Size=kind switch {0=>12+g.Rank,1=>21+g.Rank*1.6f,_=>62}, V=Unit()*65 };
        animals.Add(a);
        if(kind==2) guardian=a;
    }

    void Finish(bool win)
    {
        best = Math.Max(best,g.Rank);
        earned = Math.Min(10-memory,g.Rank/3+(win?1:0));
        memory += earned;
        phase = win ? Phase.Won : Phase.Lost;
        Finished?.Invoke();
    }

    internal void Choose(int i)
    {
        if(phase!=Phase.Choice || (uint)i>=options.Length) return;
        int before=MaxLife;
        g=g.Evolve(options[i]);
        hp=Min(MaxLife,hp+MaxLife-before+16);
        xp=0;
        hurt=.9f;
        EffectProduced?.Invoke(pos,Effect.Evolution);
        phase=Phase.Play;
        if(g.Rank==Genome.Final) Spawn(2);
    }

    internal void Dash(Vector2 direction)
    {
        if(phase!=Phase.Play || reload>0) return;
        if(direction!=Vector2.Zero) dir=direction.Normalized();
        dash=.19f;
        reload=g.Cooldown;
        bite=0;
    }

    internal void Advance(double delta, Vector2 input)
    {
        if(phase!=Phase.Play) return;
        remainder+=Math.Min(delta,.25);
        while(remainder+1e-12>=Step)
        {
            remainder-=Step;
            Tick++;
            Simulate(input);
            if(phase!=Phase.Play)
            {
                remainder=0;
                break;
            }
        }
    }

    void Simulate(Vector2 input)
    {
        const float dt=(float)Step;
        elapsed+=dt;
        reload-=dt; dash-=dt; bite-=dt; hurt-=dt;
        if(dash>0)
        {
            velocity=dir*865;
            EffectProduced?.Invoke(pos,Effect.Dash);
        }
        else
        {
            if(input!=Vector2.Zero) dir=input;
            velocity=velocity.Lerp(input*g.Speed,1-Exp(-15*dt));
        }
        pos=Bound(pos+velocity*dt,g.Radius);
        if((feed-=dt)<=0 && food.Count<38)
        {
            food.Add(RandomPoint());
            feed=.38f;
        }
        if((spawn-=dt)<=0 && animals.Count<10+g.Rank && guardian==null)
        {
            Spawn(rng.NextSingle()<.32f+g.Rank*.044f ? 1 : 0);
            spawn=Max(.7f,2.4f-.18f*g.Rank);
        }
        for(int i=food.Count-1;i>=0;i--)
        {
            var p=food[i];
            float dist=pos.DistanceTo(p);
            if(dist<g.Radius+8)
            {
                food.RemoveAt(i);
                EffectProduced?.Invoke(p,Effect.Food);
                xp++;
                hp=Min(MaxLife,hp+2+g.Traits[5]);
            }
            else if(dist<g.Radius+34+50*g.Traits[5]) food[i]=p.MoveToward(pos,dt*450);
        }
        for(int i=animals.Count-1;i>=0;i--)
        {
            var a=animals[i];
            UpdateAnimal(a,dt);
            if(hp<=0) { Finish(false); return; }
            if(a.Hp<=0)
            {
                animals.RemoveAt(i);
                EffectProduced?.Invoke(a.P,Effect.Kill);
                kills++;
                xp+=a.Kind==0?3:5;
                hp=Min(MaxLife,hp+4+2*g.Traits[1]);
                if(a==guardian) { Finish(true); return; }
            }

        }
        if(xp>=Need && g.Rank<Genome.Final)
        {
            for(int i=0;i<3;i++) options[i]=2*i+rng.Next(2);
            phase=Phase.Choice;
        }
    }

    void UpdateAnimal(Animal a,float dt)
    {
        a.Flash-=dt;
        a.Timer-=dt;
        Vector2 toward=a.P.DirectionTo(pos);
        float dist=a.P.DistanceTo(pos);
        if(a.Kind==0)
        {
            if(a.Timer<0) { a.V=Unit()*75; a.Timer=1.8f; }
            if(dist<130+g.Hunt*12) a.V=a.V.Lerp(-toward*155,dt*5);
        }
        else if(a.Kind==2 && a.Timer<.85f)
        {
            if(a.Timer>=0)
            {
                a.V=Vector2.Zero;
                if(a.Timer>.3f) a.Aim=toward;
            }
            else
            {
                a.V=a.Aim*690;
                if(a.Timer<-.54f) a.Timer=3.3f;
            }
        }
        else a.V=a.V.Lerp(toward*(a.Kind==2?115:88+g.Rank*9),dt*4);
        foreach(var b in animals)
        {
            if(b==a) continue;
            float overlap=b.Size+a.Size-a.P.DistanceTo(b.P);
            if(overlap>0) a.P+=b.P.DirectionTo(a.P)*overlap*dt*4;
        }
        a.P=Bound(a.P+a.V*dt,a.Size);
        float gap=pos.DistanceTo(a.P)-g.Radius-a.Size;
        if(gap<13+10*g.Traits[0] && bite<=0)
        {
            a.Hp-=g.Damage*(dash>0?2.5f:1);
            a.Flash=.14f;
            bite=g.Hunt>=4?.25f:.39f;
            EffectProduced?.Invoke(a.P+toward*a.Size,Effect.Bite);
            if(a.Kind!=2) a.V-=toward*195;
        }
        if(a.Kind!=0 && gap<0 && dash<=0 && hurt<=0 && a.Hp>0)
        {
            hp-=(a.Kind==2?(a.Timer<0?38:22):13+g.Rank)*(1-.1f*g.Traits[2]);
            hurt=.75f;
            a.Hp-=10*g.Traits[3];
            pos=Bound(pos+toward*32,g.Radius);
            EffectProduced?.Invoke(pos,Effect.Hurt);
        }
    }
}

