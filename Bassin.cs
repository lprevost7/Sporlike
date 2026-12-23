using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;

using Phase = BasinSimulation.Phase;
using Effect = BasinSimulation.Effect;

public partial class Bassin : Node2D
{
    BasinSimulation world = null!;
    float clock, lockTime;
    int memory, best;
    [Export] public int WorldSeed { get; set; }
    record struct Spark(Vector2 P, Vector2 V, Color Tint, float Time);
    readonly List<Spark> sparks = new();
    readonly RandomNumberGenerator rng = new();
    readonly ConfigFile save = new();
    const string FileName = "user://lignee.cfg";
    static bool Down(Key k) => Input.IsKeyPressed(k);

    public override void _Ready()
    {
        NewPool();
        cover=true;
        rng.Randomize();
        save.Load(FileName);
        memory = Clamp(save.GetValue("record","memory",0).AsInt32(),0,10);
        best = save.GetValue("record","rank",0).AsInt32();
        Start();
        world.phase = Phase.Intro;
    }

    void Start()
    {
        sparks.Clear();
        world = new BasinSimulation(WorldSeed==0 ? Random.Shared.Next() : WorldSeed, memory, best);
        world.Finished += SaveRecord;
        world.EffectProduced += ShowEffect;
    }

    void SaveRecord()
    {
        memory=world.memory;
        best=world.best;
        lockTime=.45f;
        save.SetValue("record","rank",best);
        save.SetValue("record","memory",memory);
        var err = save.Save(FileName);
        if(err!=Error.Ok) GD.PushWarning(err.ToString());
    }

    void ShowEffect(Vector2 point, Effect effect)
    {
        var (color,count) = effect switch
        {
            Effect.Evolution => (Palette[world.g.Family],30),
            Effect.Dash => (Palette[world.g.Family],2),
            Effect.Food => (Mint,5),
            Effect.Kill => (Coral,18),
            Effect.Bite => (Gold,6),
            _ => (Coral,12)
        };
        Burst(point,color,count);
    }

    static Rect2 Card(int i) => new(107+360*i,190,346,350);
    static Rect2 Button => new(480,512,320,58);
    public override void _Input(InputEvent e)
    {
        bool click=e is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left };
        var key=e is InputEventKey { Pressed:true, Echo:false } k ? k.Keycode : Key.None;
        var mouse=e is InputEventMouseButton pointer
            ? GetGlobalTransformWithCanvas().AffineInverse()*pointer.Position : GetLocalMousePosition();
        if(factoryView && !classic && pool.Delegated && !pool.Extinct &&
           e is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Right })
        {
            FactoryInput(Key.None,false,mouse,true);
            return;
        }
        if(!click && key==Key.None) return;
        if(!classic) { OriginInput(key,click,mouse); return; }
        if(key==Key.Escape && world.phase is Phase.Intro or Phase.Won or Phase.Lost)
        {
            classic=false;
            cover=true;
            world.phase=Phase.Intro;
            return;
        }
        if(world.phase==Phase.Play)
        {
            if(key is Key.Escape or Key.P) world.phase=Phase.Pause;
            else if(key==Key.Space || click)
                world.Dash(click ? world.pos.DirectionTo(mouse) : MoveInput());
            return;
        }
        if(lockTime>0) return;
        if(world.phase==Phase.Choice)
        {
            int num=key switch { Key.Key1 or Key.Kp1=>0, Key.Key2 or Key.Kp2=>1, Key.Key3 or Key.Kp3=>2,_=>-1 };
            for(int i=0;i<3;i++)
                if(num==i || click && Card(i).HasPoint(mouse)) { world.Choose(i); break; }
            return;
        }
        if(world.phase==Phase.Pause && (key is Key.Escape or Key.P)) world.phase=Phase.Play;
        else if(key is Key.Enter or Key.Space || click && Button.HasPoint(mouse))
        {
            if(world.phase==Phase.Pause) world.phase=Phase.Play;
            else Start();
        }
    }

    static Vector2 MoveInput() => new Vector2(
        (Down(Key.Right)||Down(Key.D)?1:0)-(Down(Key.Left)||Down(Key.Q)||Down(Key.A)?1:0),
        (Down(Key.Down)||Down(Key.S)?1:0)-(Down(Key.Up)||Down(Key.Z)||Down(Key.W)?1:0)).Normalized();

    void Burst(Vector2 p,Color c,int count)
    {
        for(int i=0;i<count;i++) sparks.Add(new(p,Vector2.FromAngle(rng.Randf()*Tau)*rng.RandfRange(35,210),c,rng.RandfRange(.18f,.55f)));
    }

    public override void _Process(double delta)
    {
        float dt=Min((float)delta,.05f);
        clock+=dt;
        lockTime-=dt;
        QueueRedraw();
        if(!classic)
        {
            noticeTime-=dt;
            if(!cover && !paused && !transect && !inspecting && !observing)
            {
                if(pool.Delegated)
                {
                    for(int i=0;i<rate;i++) pool.Advance(delta,Vector2.Zero);
                }
                else pool.Advance(delta,MoveInput());
            }
            RefreshDive();
            return;
        }
        if(world.phase!=Phase.Play) return;
        for(int i=sparks.Count-1;i>=0;i--)
        {
            var s=sparks[i];
            if(s.Time<dt) sparks.RemoveAt(i);
            else sparks[i]=s with { P=s.P+s.V*dt, Time=s.Time-dt };
        }
        world.Advance(delta,MoveInput());
        if(world.phase==Phase.Choice) lockTime=.2f;
    }
}
