using Godot;
using System;
using System.Collections.Generic;

namespace Continuum;

internal interface ITarget
{
    Vector3 Where { get; }
    float Girth { get; }
    bool Alive { get; }
    void Hurt(float damage,Vector3 from,Hero? by);
}

// Corps affiché d’un être vivant ou d’un vaisseau. L’animation se fait dans le shader.
internal sealed class Figure
{
    static readonly Dictionary<Design,(ArrayMesh Mesh,float Stand)> cache=new();
    public readonly Node3D Root=new();
    public readonly MeshInstance3D Shape=new();
    public readonly ShaderMaterial Skin=Terrain.Material("creature");
    public Design Plan=null!;
    public float Stand,Phase,Flash,Jaw,Reach;
    float gait,swim;

    public Figure(Node parent,Design d,bool shared=false)
    {
        Root.AddChild(Shape);
        parent.AddChild(Root);
        Shape.MaterialOverride=Skin;
        Wear(d,shared);
    }
    public void Wear(Design d,bool shared=false)
    {
        Plan=d;
        if(shared)
        {
            if(!cache.TryGetValue(d,out var entry)) cache[d]=entry=(Sculptor.Build(d),Sculptor.Stand(d));
            Shape.Mesh=entry.Mesh; Stand=entry.Stand;
        }
        else { Shape.Mesh=Sculptor.Build(d); Stand=Sculptor.Stand(d); }
        Paint();
    }
    public void Paint()
    {
        Skin.SetShaderParameter("skin",new Color(Plan.Skin));
        Skin.SetShaderParameter("belly",new Color(Plan.Belly));
        Skin.SetShaderParameter("mark",new Color(Plan.Mark));
        Skin.SetShaderParameter("pattern",Plan.Pattern);
    }
    // pace : vitesse rapportée à la taille du corps.
    public void Animate(float dt,float pace,bool water)
    {
        float k=Math.Min(1,dt*7);
        gait=Mathf.Lerp(gait,water ? 0 : Mathf.Clamp(pace*.45f,0,1),k);
        swim=Mathf.Lerp(swim,water ? .35f+Mathf.Clamp(pace*.22f,0,1) : .05f,k);
        Phase+=dt*(water ? 3+pace*1.7f : 1+pace*3.4f);
        if(Phase>62.831852f) Phase-=62.831852f;
        Flash=Math.Max(0,Flash-dt*4); Jaw=Math.Max(0,Jaw-dt*3.2f); Reach=Math.Max(0,Reach-dt*3.5f);
        Skin.SetShaderParameter("phase",Phase);
        Skin.SetShaderParameter("gait",gait);
        Skin.SetShaderParameter("swim",swim);
        Skin.SetShaderParameter("flash",Flash);
        Skin.SetShaderParameter("jaw",Mathf.Sin(Mathf.Min(1,Jaw)*Mathf.Pi)+.12f);
        Skin.SetShaderParameter("reach",Mathf.Sin(Mathf.Min(1,Reach)*Mathf.Pi));
    }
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
