using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class World
{
    public string Name="";
    public Vector3 P;
    public float R,Air,Sea,Life,ShowAir,ShowSea,ShowLife;
    public MeshInstance3D Node=null!,Halo=null!;
    public ShaderMaterial Skin=null!,Glow=null!;
    public Design? People; // monde déjà habité
    public bool Allied,Seen,Settled,Home;
    public readonly List<(Vector3 Dir,Node3D Node)> Wells=new();
    public float Charge;
    public bool Alive=>Home || (People!=null ? Allied : Life>=.99f);
    public string Stage=>Air<.99f?"Atmosphère":Sea<.99f?"Océans":Life<.99f?"Vie":"Monde vivant";
}

internal sealed class Drone : ITarget
{
    readonly Game G; readonly World post;
    public readonly Node3D Node=new();
    public Vector3 P,V;
    public float Hp=1; float shot=2,turn;
    public Vector3 Where=>P;
    public float Girth=>9;
    public bool Alive=>Hp>0;
    public Drone(Game g,World w,Vector3 p)
    {
        G=g; post=w; P=p; turn=g.F(0,6);
        var d=new Draft();
        d.Tint=Draft.Flat("3b3f52"); d.Rock(Vector3.Zero,new(3.4f,2,3.4f),7);
        for(int i=0;i<3;i++) { float a=Mathf.Tau*i/3; var r=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)); d.Tint=Draft.Flat("6b4152"); d.Tube(new[]{r*2.5f,r*6+Vector3.Up*1.5f,r*8-Vector3.Up*1.5f},new[]{.8f,.5f,.05f},6); }
        d.Tint=Draft.Glow("ff4f5e"); d.Ball(new(0,1.1f,0),new(1.4f,1.2f,1.4f),10);
        var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f);
        Node.AddChild(new MeshInstance3D{Mesh=d.Mesh(),MaterialOverride=m});
        g.AddChild(Node);
    }
    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        Hp-=damage; G.Fx.Burst(P,new("ff8f6b"),8,.9f,20);
        if(Hp>0) return;
        G.Fx.Burst(P,new("ffd07a"),34,2.2f,60,1.3f); G.Sound.Play("boom"); Node.QueueFree();
        if(by!=null) G.Gain(by,15,P);
    }
    public void Step(float dt)
    {
        turn+=dt;
        var foe=G.Heroes.Where(h=>h.Craft!=null).OrderBy(h=>h.Craft!.P.DistanceTo(P)).FirstOrDefault();
        var goal=post.P+new Vector3(Mathf.Cos(turn*.3f),.3f*Mathf.Sin(turn*.5f),Mathf.Sin(turn*.3f))*post.R*1.5f;
        float limit=130;
        if(foe?.Craft is {} c && c.P.DistanceTo(P)<1500)
        {
            goal=c.P+new Vector3(Mathf.Cos(turn*.9f),Mathf.Sin(turn*1.3f)*.5f,Mathf.Sin(turn*.9f))*130;
            limit=110+c.Speed*.85f;
            shot-=dt;
            if(shot<=0 && c.P.DistanceTo(P)<420) { shot=G.F(1.8f,3); G.Space.Bolt(P,c.P,new("ff5566")); c.Hurt(.085f); }
        }
        V=V.Lerp((goal-P).LimitLength(limit),Math.Min(1,dt*1.6f));
        P+=V*dt; Node.Position=P; Node.Rotation=new(0,turn*2,0);
    }
}

internal sealed class Ship
{
    public const float Scale=4.2f;
    readonly Game G;
    public readonly Figure Fig;
    public readonly Stats Kit;
    public Vector3 P;
    public float Yaw,Pitch,Speed,Hull=1,Energy=1,Bank;
    float cool,launch=2.6f,sinceHit=9;
    readonly MeshInstance3D jet;
    Vector3 eye; bool placed;
    public World? Near;
    public float Altitude;
    public Vector3 Front=>new(-Mathf.Sin(Yaw)*Mathf.Cos(Pitch),Mathf.Sin(Pitch),-Mathf.Cos(Yaw)*Mathf.Cos(Pitch));

    public Ship(Game g,Vector3 p)
    {
        G=g; P=p; Fig=new(g,g.ShipPlan); Kit=g.ShipPlan.Totals; Pitch=1.15f; Near=g.Space.Closest(p,out Altitude);
        var m=Terrain.Material("glow"); m.SetShaderParameter("tint",new Color("ffb46b")); m.SetShaderParameter("beam",1f); m.SetShaderParameter("power",1.6f);
        var d=new Draft(); d.Tube(new[]{Vector3.Zero,Vector3.Back*.5f,Vector3.Back*1.6f},new[]{.1f,.12f,.01f},10);
        jet=new(){Mesh=d.Mesh(),MaterialOverride=m,Position=new(0,0,.85f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        Fig.Root.AddChild(jet);
    }
    public void Hurt(float d) { sinceHit=0; Hull-=d/(1+Kit.Guard*.18f+G.Legacy[0]*.004f); Fig.Flash=1; G.Sound.Play("hit",.7f); }
    public void Free()=>Fig.Free();

    public void Step(Hero h,float dt)
    {
        cool-=dt; launch-=dt; sinceHit+=dt;
        if(sinceHit>5) Hull=Math.Min(1,Hull+dt*.06f);
        Energy=Math.Min(1,Energy+dt*(.055f+.012f*Kit.Tank));
        float turn=1+Kit.Turn*.12f;
        var pad=h.Pad;
        Yaw-=pad.Look.X*.8f*turn+pad.Move.X*dt*1.15f*turn;
        Pitch=Mathf.Clamp(Pitch-pad.Look.Y*.8f*turn+((pad.Held(Act.Jump)?1:0)-(pad.Held(Act.Down)?1:0))*dt*1.1f*turn,-1.45f,1.45f);
        Bank=Mathf.Lerp(Bank,Mathf.Clamp(-pad.Move.X*.7f-pad.Look.X*9,-.9f,.9f),Math.Min(1,dt*4));
        Near=G.Space.Closest(P,out Altitude);
        bool boost=pad.Held(Act.Dash);
        // Plus on s’éloigne d’un monde, plus la vitesse s’ouvre : jamais de trajet interminable.
        float limit=Mathf.Clamp(16+Altitude*.62f,18,2700)*(1+Kit.Thrust*.07f)*(boost?1.9f:1);
        float want=launch>0 ? 24 : -pad.Move.Y>0 ? limit : pad.Move.Y>0 ? 0 : boost ? limit*.7f : Math.Min(Speed,limit)*.985f;
        Speed=Mathf.Lerp(Speed,want,Math.Min(1,dt*(want<Speed?2.4f:1.2f)));
        P+=Front*Speed*dt;
        if(Near.Home)
        {
            float floor=Math.Max(G.Land.Ground(P),Terrain.Sea(P))+2.4f;
            if(Math.Abs(P.X)<560 && P.Y<floor) { P.Y=floor; if(Pitch<0) Pitch=Mathf.Lerp(Pitch,.1f,dt*4); }
        }
        var from=P-Near.P;
        if(from.Length()<Near.R+(Near.Home?1:14)) { P=Near.P+from.Normalized()*(Near.R+(Near.Home?1:14)); Speed*=.9f; }
        if(P.Length()>70000) P=P.Normalized()*70000;
        h.P=P;

        bool can=cool<=0;
        if(pad.Held(Act.Attack) && can)
        {
            var foe=G.Space.Drones.Where(d=>d.Alive && d.P.DistanceTo(P)<900 && (d.P-P).Normalized().Dot(Front)>.35f).OrderBy(d=>d.P.DistanceTo(P)).FirstOrDefault();
            if(foe!=null) { cool=.26f; foe.Hurt(.16f+Kit.Attack*.05f,P,h); G.Space.Bolt(P,foe.P,new("8dfcff")); G.Sound.Play("laser"); }
            else if(!G.Space.Seed(this,h,dt)) { cool=.26f; G.Space.Bolt(P,P+Front*600,new("8dfcff")); G.Sound.Play("laser",1.1f,-6); }
        }
        h.Prompt=Prompt(h);
        if(pad.Hit(Act.Use) && launch<=0) G.Space.Use(this,h);
        if(Hull<=0)
        {
            G.Fx.Burst(P,new("ffc27a"),40,2.4f,60,1.6f); G.Sound.Play("boom",.8f,3);
            G.Dock(h); h.Say("Ton vaisseau a été perdu. La cité en a construit un autre.",5);
            return;
        }
        Fig.Animate(dt,0,false);
        Fig.Root.Transform=new((new Basis(Vector3.Up,Yaw)*new Basis(Vector3.Right,Pitch)*new Basis(Vector3.Back,Bank)).Scaled(Vector3.One*Scale),P);
        jet.Scale=new(1,1,.3f+Mathf.Clamp(Speed/300,.1f,2.4f));
    }
    string Prompt(Hero h)
    {
        var w=Near!;
        if(w.Home) return launch<=0 && G.Home!=null && P.DistanceTo(G.Home.Pad)<70 ? $"{h.Pad.Name(Act.Use)}  Se poser" : "";
        if(Altitude>w.R*1.5f) return "";
        if(w.People!=null && !w.Allied) return $"{h.Pad.Name(Act.Use)}  Saluer les habitants de {w.Name}";
        if(w.Alive && !w.Settled) return $"{h.Pad.Name(Act.Use)}  Fonder une colonie";
        return w.Alive ? "" : $"{h.Pad.Name(Act.Attack)}  Ensemencer le puits le plus proche  ·  {w.Stage}";
    }

    public void Watch(Hero h,float dt)
    {
        var up=Vector3.Up;
        float away=(17+Mathf.Clamp(Speed/110,0,9))*Mathf.Clamp(h.Zoom,.7f,2.5f);
        var want=P-Front*away+up*away*.36f;
        if(Near is {Home:true}) want.Y=Math.Max(want.Y,Math.Max(G.Land.Ground(want),Terrain.Sea(want))+.8f);
        // Le suivi reste relatif au vaisseau pour absorber les grandes vitesses.
        eye=placed ? eye.Lerp(want-P,Math.Min(1,dt*5)) : want-P;
        placed=true;
        h.Cam.Position=P+eye; h.CamDist=away;
        h.Cam.LookAt(P+Front*away*1.1f,up);
        h.Atmosphere(dt);
    }
}

internal sealed class SpaceField
{
    readonly Game G;
    public readonly List<World> Worlds=new();
    public readonly List<Drone> Drones=new();
    readonly List<(MeshInstance3D Node,float Life)> bolts=new();
    public MeshInstance3D? Gate; public Vector3 GateAt; public bool Won;
    readonly CylinderMesh rod=new(){TopRadius=1,BottomRadius=1,Height=1,RadialSegments=6,Rings=0};
    static readonly string[] Titles={"Terre-mère","Ocra","Myrlune","Vesper","Calice","Orphée"};

    public SpaceField(Game g)
    {
        G=g;
        var r=new Random(77);
        Vector3[] spots={Terrain.Core,new(9800,5200,-9000),new(-15500,2500,-13500),new(6500,-9000,-24500),new(-9500,9800,10500),new(21500,1800,9500)};
        float[] sizes={Terrain.Planet-4,720,980,1350,620,1120};
        string[,] tones={{"8a7a52","b9a36e"},{"7d3a22","d08a4c"},{"5b6472","b9c2cc"},{"4b3a66","a98bd0"},{"8f8a5c","e6dda6"},{"6b2f3a","c98b7a"}};
        var mesh=new SphereMesh{Radius=1,Height=2,RadialSegments=128,Rings=64};
        for(int i=0;i<6;i++)
        {
            var w=new World{Name=Titles[i],P=spots[i],R=sizes[i],Home=i==0,Skin=Terrain.Material("planet"),Glow=Terrain.Material("halo")};
            if(i is 0) { w.Air=w.Sea=w.Life=1; }
            if(i is 2 or 5) { w.Air=w.Sea=w.Life=.9f; w.People=Design.Wild(r,true,i,false); }
            w.Skin.SetShaderParameter("low",new Color(tones[i,0])); w.Skin.SetShaderParameter("high",new Color(tones[i,1]));
            w.Skin.SetShaderParameter("seed",i*1.7f); w.Skin.SetShaderParameter("home",i==0?1f:0f);
            w.Node=new(){Mesh=i==0 ? new SphereMesh{Radius=1,Height=2,RadialSegments=360,Rings=180} : mesh,MaterialOverride=w.Skin,Position=w.P,Scale=Vector3.One*w.R,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            w.Halo=new(){Mesh=mesh,MaterialOverride=w.Glow,Position=w.P,Scale=Vector3.One*w.R*1.07f,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            g.AddChild(w.Node); g.AddChild(w.Halo);
            w.ShowAir=w.Air; w.ShowSea=w.Sea; w.ShowLife=w.Life;
            Worlds.Add(w); Paint(w);
        }
    }
    public int Living=>Worlds.Count(w=>w.Alive)-1;
    void Paint(World w)
    {
        w.Skin.SetShaderParameter("air",w.ShowAir); w.Skin.SetShaderParameter("sea",w.ShowSea*(.75f+.25f*w.ShowLife)); w.Skin.SetShaderParameter("life",w.ShowLife);
        w.Skin.SetShaderParameter("lights",w.Settled||w.People!=null||w.Home&&G.Home is {Level:>=4}?1f:0f);
        w.Glow.SetShaderParameter("power",w.ShowAir);
    }
    public World Closest(Vector3 p,out float altitude)
    {
        World best=Worlds[0]; altitude=float.MaxValue;
        foreach(var w in Worlds) { float d=p.DistanceTo(w.P)-w.R; if(d<altitude) { altitude=d; best=w; } }
        altitude=Math.Max(0,altitude);
        return best;
    }
    public void Bolt(Vector3 a,Vector3 b,Color c,float width=.35f)
    {
        var d=b-a; if(d.Length()<1) return;
        var up=d.Normalized(); var side=Math.Abs(up.Y)<.95f?up.Cross(Vector3.Up).Normalized():Vector3.Right;
        var node=new MeshInstance3D{Mesh=rod,MaterialOverride=Fx.Light(c,3),Transform=new(new Basis(side*width,d,side.Cross(up)*width),(a+b)*.5f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        G.AddChild(node); bolts.Add((node,.09f));
    }
    void Drill(World w)
    {
        foreach(var x in w.Wells) x.Node.QueueFree();
        w.Wells.Clear();
        if(w.Alive || w.People!=null) return;
        var color=w.Air<.99f?new Color("9fd8ff"):w.Sea<.99f?new Color("4f9dff"):new Color("8dff7a");
        float a=G.F(0,Mathf.Tau);
        for(int i=0;i<3;i++)
        {
            var dir=new Vector3(Mathf.Cos(a+i*2.1f),G.F(-.6f,.6f),Mathf.Sin(a+i*2.1f)).Normalized();
            var node=Fx.Beacon(color,w.R*.42f,w.R*.03f);
            var side=dir.Cross(Vector3.Up).Normalized();
            node.Transform=new(new Basis(side,dir,side.Cross(dir)),w.P+dir*w.R*.99f);
            G.AddChild(node); w.Wells.Add((dir,node));
        }
    }
    // Faisceau vers le puits le plus proche. Trois puits par étape : air, eau, puis vie.
    public bool Seed(Ship s,Hero h,float dt)
    {
        var w=s.Near;
        if(w==null || w.Home || w.People!=null || w.Alive || s.Altitude>w.R*1.5f || w.Wells.Count==0) return false;
        int best=0; float gap=float.MaxValue;
        for(int i=0;i<w.Wells.Count;i++) { float d=s.P.DistanceTo(w.P+w.Wells[i].Dir*w.R); if(d<gap) { gap=d; best=i; } }
        if(gap>w.R*1.05f) { h.Say("Rapproche-toi d’une colonne de lumière.",1.5f); return true; }
        if(s.Energy<.02f) { h.Say("Énergie épuisée. Elle se recharge toute seule.",1.5f); return true; }
        s.Energy-=dt*.16f;
        w.Charge+=dt*(.55f+.22f*s.Kit.Beam+G.Legacy[2]*.002f);
        var target=w.P+w.Wells[best].Dir*w.R;
        Bolt(s.P,target,w.Air<.99f?new("c8ecff"):w.Sea<.99f?new("62a8ff"):new("9dff86"),1.2f+w.Charge*1.5f);
        if(w.Charge<1) return true;
        w.Charge=0; w.Wells[best].Node.QueueFree(); w.Wells.RemoveAt(best);
        G.Fx.Burst(target,new("e9fff2"),40,w.R*.02f,w.R*.3f,1.8f,0); G.Sound.Play("found"); G.Legacy[2]+=1;
        if(w.Air<.99f) w.Air=Math.Min(1,w.Air+.334f); else if(w.Sea<.99f) w.Sea=Math.Min(1,w.Sea+.334f); else w.Life=Math.Min(1,w.Life+.334f);
        if(w.Wells.Count==0)
        {
            if(w.Alive) { G.Announce($"{w.Name} respire",$"Mondes vivants : {Living} sur 5"); G.Gain(h,50,s.P); }
            else { h.Say($"Étape suivante : {w.Stage.ToLowerInvariant()}.",4); Drill(w); }
        }
        return true;
    }
    public void Use(Ship s,Hero h)
    {
        var w=s.Near!;
        if(w.Home) { if(G.Home!=null && s.P.DistanceTo(G.Home.Pad)<70) G.Dock(h); return; }
        if(s.Altitude>w.R*1.5f) return;
        if(w.People!=null && !w.Allied)
            h.Song=new(G,w.Name,w.P,4,2,h.Body.Charm+s.Kit.Charm+G.Legacy[1]*.03f,win=>{
                if(!win) { h.Say($"{w.Name} n’a pas compris ton chant. Réessaie.",4); return; }
                w.Allied=true; w.Air=w.Sea=w.Life=1; G.Legacy[1]+=10; G.Gain(h,60,s.P);
                G.Announce($"{w.Name} rejoint la constellation",$"Mondes vivants : {Living} sur 5"); });
        else if(w.Alive && !w.Settled)
        {
            w.Settled=true; G.Fx.Burst(w.P+(s.P-w.P).Normalized()*w.R,new("ffe39a"),50,w.R*.02f,w.R*.3f,2,0);
            G.Sound.Play("found",.8f,3); h.Say($"Une colonie s’allume sur {w.Name}.",4); G.Gain(h,30,s.P);
        }
    }
    public void Step(float dt)
    {
        bool flying=G.Heroes.Any(h=>h.Craft!=null);
        for(int i=bolts.Count-1;i>=0;i--) { bolts[i]=(bolts[i].Node,bolts[i].Life-dt); if(bolts[i].Life<=0) { bolts[i].Node.QueueFree(); bolts.RemoveAt(i); } }
        float high=G.Heroes.Max(h=>h.Craft?.P.DistanceTo(Terrain.Core)-Terrain.Planet ?? 0);
        Worlds[0].Glow.SetShaderParameter("power",Mathf.SmoothStep(300,1400,high)); Worlds[0].Halo.Visible=high>300;
        Worlds[0].Node.Visible=high>120; // sous ce seuil, le globe passerait dans le lagon
        Worlds[0].Halo.Scale=Vector3.One*Worlds[0].R*1.035f;
        G.Land.Water.SetShaderParameter("cap",Mathf.SmoothStep(150,900,high));
        foreach(var w in Worlds)
        {
            if(!w.Home) { w.Node.Visible=w.Halo.Visible=G.Phase>=5; w.Node.RotateY(dt*.004f); }
            float k=Math.Min(1,dt*.7f);
            float a=w.ShowAir,b=w.ShowSea,c=w.ShowLife;
            w.ShowAir=Mathf.Lerp(a,w.Air,k); w.ShowSea=Mathf.Lerp(b,w.Sea,k); w.ShowLife=Mathf.Lerp(c,w.Life,k);
            if(Math.Abs(a-w.Air)+Math.Abs(b-w.Sea)+Math.Abs(c-w.Life)>.002f || G.R.Next(120)==0) if(!w.Home || G.R.Next(60)==0) Paint(w);
            if(!flying || w.Home || w.Seen) continue;
            if(G.Heroes.Any(h=>h.Craft!=null && h.Craft.P.DistanceTo(w.P)<w.R*2.6f))
            {
                w.Seen=true;
                if(w.People!=null || w.Alive) { G.Announce(w.Name,"Un peuple vit ici. Approche-toi et salue-le."); continue; }
                if(w.Wells.Count==0) Drill(w);
                G.Announce(w.Name,"Un monde stérile, gardé par des sentinelles.");
                for(int i=0;i<3;i++) Drones.Add(new(G,w,w.P+new Vector3(G.F(-1,1),G.F(-.4f,.4f),G.F(-1,1)).Normalized()*w.R*1.6f));
            }
        }
        for(int i=Drones.Count-1;i>=0;i--) { if(!Drones[i].Alive) Drones.RemoveAt(i); else if(flying) Drones[i].Step(dt); }
        if(Gate==null && Living>=5) OpenGate();
        if(Gate!=null)
        {
            Gate.RotateZ(dt*.2f);
            if(!Won && G.Heroes.Any(h=>h.Craft!=null && h.Craft.P.DistanceTo(GateAt)<360)) { Won=true; G.Sound.Play("grow",.6f,5); G.Announce("La vie a essaimé","D’une goutte d’eau à cinq mondes vivants. Le voyage continue librement.",9); }
        }
    }
    public void Restore() { foreach(var w in Worlds) { w.ShowAir=w.Air; w.ShowSea=w.Sea; w.ShowLife=w.Life; if(w.Seen && !w.Alive) Drill(w); Paint(w); } }
    void OpenGate()
    {
        GateAt=new(0,9000,-9000);
        var g=new Draft(); var p=new Vector3[33]; var r=new float[33];
        for(int i=0;i<33;i++) { float a=Mathf.Tau*i/32; p[i]=new(Mathf.Cos(a)*340,Mathf.Sin(a)*340,0); r[i]=22; }
        g.Tint=Draft.Glow("ffe08a"); g.Tube(p,r,10);
        var m=Terrain.Material("solid"); m.SetShaderParameter("top",100000f);
        Gate=new(){Mesh=g.Mesh(),MaterialOverride=m,Position=GateAt};
        G.AddChild(Gate);
        if(!Won) G.Announce("La porte des étoiles s’ouvre","Cinq mondes vivants chantent ensemble. Traverse l’anneau d’or.",7);
    }
}
