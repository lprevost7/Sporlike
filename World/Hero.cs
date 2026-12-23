using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal enum Act { Attack, Jump, Down, Dash, Use, Evolve, Build, Whistle, Focus, ZoomIn, ZoomOut }

// Entrées d’un joueur : clavier, souris ou manette, sans distinction pour le reste du jeu.
internal sealed class Pad
{
    public readonly int Player;
    public Vector2 Move,Look;
    readonly bool[] now=new bool[11],before=new bool[11];
    public bool Mouse;
    // Pilotage automatique des tests.
    public Vector2? BotMove; public readonly HashSet<Act> Bot=new();
    public float SinceLook=9;
    static readonly Key[][] Keys={
        new[]{Key.J,Key.Space,Key.C,Key.Shift,Key.F,Key.E,Key.B,Key.R,Key.T,Key.X,Key.W},
        new[]{Key.Enter,Key.L,Key.K,Key.J,Key.I,Key.U,Key.H,Key.O,Key.P,Key.M,Key.N}};
    static readonly string[][] Names={
        new[]{"Clic","Espace","C","Maj","F","E","B","R","T","+","−"},
        new[]{"Entrée","L","K","J","I","U","H","O","P","+","−"}};
    static readonly JoyButton[] Buttons={JoyButton.X,JoyButton.A,JoyButton.LeftStick,JoyButton.B,JoyButton.Y,JoyButton.Back,JoyButton.DpadDown,JoyButton.LeftShoulder,JoyButton.RightShoulder,JoyButton.DpadUp,JoyButton.DpadLeft};
    static readonly string[] Labels={"X","A","L3","B","Y","Select","▼","LB","RB","▲","◄"};
    public Pad(int player)=>Player=player;

    // Un appui plus court qu’une image reste pris en compte.
    public static readonly HashSet<Key> Taps=new(); public static bool Click;
    static bool Phys(Key k)=>Input.IsPhysicalKeyPressed(k) || Taps.Contains(k);
    int Joy(int heroes)
    {
        var pads=Input.GetConnectedJoypads();
        if(pads.Count==0) return -1;
        if(heroes==1) return pads[0];
        return pads.Count==1 ? (Player==1 ? pads[0] : -1) : pads[Math.Min(Player,pads.Count-1)];
    }
    bool usingPad;
    public string Name(Act a)=>usingPad ? Labels[(int)a] : Names[Player][(int)a];
    public string MoveName=>usingPad ? "Stick" : Player==0 ? "ZQSD" : "Flèches";

    public void Read(int heroes,Vector2 mouse,float dt)
    {
        Array.Copy(now,before,now.Length);
        Move=Vector2.Zero; Look=Vector2.Zero;
        for(int i=0;i<now.Length;i++) now[i]=Bot.Contains((Act)i);
        if(BotMove is {} auto) { Move=auto; return; }
        bool solo=heroes==1;
        if(Player==0) Move=new((Phys(Key.D)?1:0)-(Phys(Key.A)?1:0),(Phys(Key.S)?1:0)-(Phys(Key.W)?1:0));
        if(Player==1 || solo) Move+=new Vector2((Phys(Key.Right)?1:0)-(Phys(Key.Left)?1:0),(Phys(Key.Down)?1:0)-(Phys(Key.Up)?1:0));
        for(int i=0;i<now.Length;i++)
            if(!(Player==0 && i>=9) && Phys(Keys[Player][i])) now[i]=true;
        if(Player==0)
        {
            Look=mouse*.0032f;
            if(!solo && Phys(Key.J)) now[0]=false; // J sert au second joueur
            if(Mouse && (Click || Input.IsMouseButtonPressed(MouseButton.Left))) now[0]=true;
            if(!solo && Phys(Key.G)) now[0]=true;
            if(Phys(Key.Pagedown) || Phys(Key.Key2)) now[(int)Act.ZoomOut]=true;
            if(Phys(Key.Pageup) || Phys(Key.Key1)) now[(int)Act.ZoomIn]=true;
        }
        int joy=Joy(heroes);
        if(joy>=0)
        {
            var stick=new Vector2(Input.GetJoyAxis(joy,JoyAxis.LeftX),Input.GetJoyAxis(joy,JoyAxis.LeftY));
            var look=new Vector2(Input.GetJoyAxis(joy,JoyAxis.RightX),Input.GetJoyAxis(joy,JoyAxis.RightY));
            if(stick.Length()>.2f) { Move=stick; usingPad=true; }
            else if(Move!=Vector2.Zero) usingPad=false;
            if(look.Length()>.18f) Look+=look*dt*2.6f;
            for(int i=0;i<now.Length;i++) if(Input.IsJoyButtonPressed(joy,Buttons[i])) { now[i]=true; usingPad=true; }
            if(Input.GetJoyAxis(joy,JoyAxis.TriggerRight)>.5f) now[(int)Act.Attack]=true;
            if(Input.GetJoyAxis(joy,JoyAxis.TriggerLeft)>.5f) now[(int)Act.Down]=true;
        }
        if(Move.Length()>1) Move=Move.Normalized();
        SinceLook=Look.Length()>.0005f ? 0 : SinceLook+dt;
    }
    public bool Held(Act a)=>now[(int)a];
    public bool Hit(Act a)=>now[(int)a] && !before[(int)a];
    public void Swallow() { for(int i=0;i<now.Length;i++) before[i]=now[i]=true; }
}

internal sealed class Hero : ITarget
{
    public readonly Game G;
    public readonly int Index;
    public readonly Pad Pad;
    public Design Plan;
    public Figure Fig;
    public Stats Body;
    public Vector3 P,V;
    public float Heading,Hp=1,Stamina=1,Hatch=1;
    public bool Swimming=true,Grounded,Torch;
    float bite,dash,rest,step,stuck;
    public float LastHurt=99; public int Deaths;
    public readonly int[] Bag=new int[Town.Goods];
    public int BagCount=>Bag.Sum();
    public int BagLimit=>6+(int)(Body.Work*3);
    public Node3D? TorchNode;
    public string Prompt="",Hint=""; float hintTime;
    public Song? Song;
    public int Building=-1; // indice du plan en main
    public Ship? Craft; // non nul quand le joueur pilote
    public ITarget? Target;

    // Vue
    public readonly SubViewport View;
    public readonly TextureRect Screen;
    public readonly Camera3D Cam;
    public readonly Godot.Environment Env;
    public readonly ShaderMaterial Sky;
    public float Yaw,Pitch=1.2f,Zoom=1,CamDist=2,Under=1;
    Vector3 focus; bool placed; float clear=1;

    public Vector3 Where=>P;
    public float Girth=>G.Size;
    public bool Alive=>Hp>0;
    public float Size=>G.Size;

    public Hero(Game g,int index,Design plan)
    {
        G=g; Index=index; Pad=new(index); Plan=plan;
        Fig=new(g,plan); Body=plan.Totals;
        View=new(){World3D=g.GetViewport().World3D,Msaa3D=Viewport.Msaa.Msaa2X,HandleInputLocally=false,RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        Screen=new(){ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,MouseFilter=Control.MouseFilterEnum.Ignore};
        g.Screens.AddChild(Screen); g.AddChild(View);
        Screen.Texture=View.GetTexture();
        Sky=Terrain.Material("sky");
        Env=new(){BackgroundMode=Godot.Environment.BGMode.Sky,Sky=new(){SkyMaterial=Sky,RadianceSize=Godot.Sky.RadianceSizeEnum.Size32,ProcessMode=Godot.Sky.ProcessModeEnum.Quality},
            AmbientLightSource=Godot.Environment.AmbientSource.Color,ReflectedLightSource=Godot.Environment.ReflectionSource.Disabled,
            TonemapMode=Godot.Environment.ToneMapper.Filmic,TonemapExposure=1f,TonemapWhite=2.2f,FogEnabled=true,FogSkyAffect=0,FogAerialPerspective=0,
            GlowEnabled=true,GlowIntensity=.55f,GlowBloom=.04f,GlowHdrThreshold=1.1f};
        Cam=new(){Environment=Env,Fov=62};
        View.AddChild(Cam); Cam.Current=true;
    }
    public void Leave() { Fig.Free(); View.QueueFree(); Screen.QueueFree(); }

    public void Wear(Design plan)
    {
        Plan=plan; Fig.Wear(plan); Body=plan.Totals; Hp=1; Hatch=0;
    }
    public void Say(string text,float time=4) { Hint=text; hintTime=time; }
    public float Armor=>1+Body.Guard*.16f+G.Legacy[0]*.004f;
    public float Force=>(6+3.2f*Body.Attack)*(1+G.Legacy[0]*.004f);
    public float SwimSpeed=>MathF.Pow(Size,.8f)*(2.9f+.62f*MathF.Min(Body.Swim,9))/MathF.Pow(Math.Max(.5f,Plan.Mass),.18f);
    public float WalkSpeed=>MathF.Pow(Size,.6f)*(Plan.HasLegs ? 2.7f+.72f*MathF.Min(Body.Walk,9) : .6f)/MathF.Pow(Math.Max(.5f,Plan.Mass),.15f);
    public Vector3 Front=>new(-Mathf.Sin(Heading),0,-Mathf.Cos(Heading));

    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        if(!Alive || Hatch<1 || G.Passage>0) return;
        float life=30*MathF.Pow(Size,1.2f)*(1+(Plan.Mass-1)*.25f);
        // Jamais de mort en un coup : il reste toujours le temps de réagir.
        Hp-=Math.Min(damage/(life*Armor),.44f)*G.Danger; Deaths+=Hp<=0?1:0;
        LastHurt=0; Fig.Flash=1;
        V+=(P-from).Normalized()*Size*3;
        G.Sound.Play("hit",1.1f);
        G.Fx.Burst(P,new("ff6b5e"),8,Size*.07f,Size*2.5f);
        if(Hp<=0) Die();
    }
    void Die()
    {
        Hp=1; Hatch=0; Song=null; LastHurt=99; if(Building>=0) { Building=-1; G.EndPlan(); }
        G.Fx.Burst(P,new("ffd9a0"),26,Size*.12f,Size*4,1.1f);
        G.Sound.Play("bad",.8f);
        // Une mort coûte un peu de temps, jamais un quart de phase déjà franchi.
        G.Growth=G.Growth>=1?1:Math.Max(MathF.Floor(G.Growth*4)/4,G.Growth-.05f); G.Grace=7;
        Array.Clear(Bag);
        P=G.Nest+new Vector3((Index*2-1)*Size,0,0); V=Vector3.Zero; placed=false;
        Say("Ton descendant reprend la lignée au nid.",5);
        foreach(var b in G.Beasts) b.Forget(this);
    }

    public void Step(float dt)
    {
        hintTime-=dt; if(hintTime<=0) Hint="";
        LastHurt+=dt; bite-=dt; dash-=dt; rest-=dt;
        Hatch=Math.Min(1,Hatch+dt*.8f);
        if(LastHurt>4) Hp=Math.Min(1,Hp+dt*(G.Phase==0?.09f:.05f));
        Stamina=Math.Min(1,Stamina+dt*.22f);
        Prompt="";
        if(Song!=null) { Song.Step(dt,this); V*=MathF.Exp(-6*dt); Fig.Animate(dt,0,Swimming); Pose(dt); return; }

        // Déplacement relatif à la caméra
        Vector3 ahead=new(-Mathf.Sin(Yaw),0,-Mathf.Cos(Yaw)),right=new(Mathf.Cos(Yaw),0,-Mathf.Sin(Yaw));
        Vector3 wish=right*Pad.Move.X-ahead*Pad.Move.Y;
        float sea=Terrain.Sea(P),ground=G.Land.Ground(P),tall=Fig.Stand*Size,depth=sea-ground;
        bool legs=Plan.HasLegs;
        bool wasSwimming=Swimming;
        Swimming=depth>tall*(legs?.95f:.3f)+.02f && P.Y<sea+tall*.35f;
        if(Swimming!=wasSwimming && G.Phase>=1)
        {
            G.Fx.Burst(new(P.X,sea,P.Z),new("d8fbff"),14,Size*.07f,Size*3,.8f,-9);
            G.Sound.Play("dash",Swimming?.8f:1.2f,-4);
        }
        bool sprint=Pad.Held(Act.Dash) && Stamina>.03f && wish!=Vector3.Zero;
        if(sprint) Stamina=Math.Max(0,Stamina-dt*.4f);
        float speed=(Swimming?SwimSpeed:WalkSpeed)*(sprint?1.6f:1)*(Torch?.9f:1);
        if(wish.LengthSquared()>.01f)
            Heading=Mathf.LerpAngle(Heading,Mathf.Atan2(-wish.X,-wish.Z),Math.Min(1,dt*(Swimming?6:10)));
        float grip=Math.Min(1,dt*(Swimming?3.4f:Grounded?10:2.5f));
        V.X=Mathf.Lerp(V.X,wish.X*speed,grip); V.Z=Mathf.Lerp(V.Z,wish.Z*speed,grip);

        if(Swimming)
        {
            Grounded=false;
            float climb=(Pad.Held(Act.Jump)?1:0)-(Pad.Held(Act.Down)?1:0);
            if(G.Phase==0) V.Y=Mathf.Lerp(V.Y,(G.Plane-P.Y)*2,grip);
            else V.Y=Mathf.Lerp(V.Y,climb*speed*.8f,grip);
            // Un bond hors de l’eau reste possible près de la surface.
            float top=sea-Size*.12f;
            if(G.Phase>=1 && P.Y>top-.05f*Size && sprint && Pad.Held(Act.Jump)) V.Y=2.6f+Size*2.2f;
            P+=V*dt;
            P.Y=Math.Max(P.Y,G.Land.Ground(P)+tall*(legs?1:.6f));
            if(P.Y>top && V.Y<2) { P.Y=Mathf.Lerp(P.Y,top,Math.Min(1,dt*8)); V.Y=Math.Min(V.Y,0); }
        }
        else
        {
            float g=9.8f+Size*2;
            if(Grounded && Pad.Hit(Act.Jump)) { V.Y=3.4f+1.6f*MathF.Sqrt(Size)+Body.Jump*1.15f; Grounded=false; G.Sound.Play("swing",.8f,-8); }
            V.Y-=g*dt;
            if(!Grounded && Body.Glide>0 && Pad.Held(Act.Jump) && V.Y<-1.4f/Body.Glide) { V.Y=-1.4f/Body.Glide; V+=Front*speed*dt*1.6f; }
            var before=P;
            P+=V*dt;
            float floor=G.Land.Ground(P)+tall;
            // Les pentes raides freinent la montée.
            if(floor-(before.Y)>0 && Grounded && G.Land.Normal(P.X,P.Z).Y<.55f) { P.X=before.X; P.Z=before.Z; floor=G.Land.Ground(P)+tall; }
            if(P.Y<=floor || Grounded && P.Y-floor<.35f*Size && V.Y<=0) { P.Y=floor; V.Y=0; Grounded=true; }
            else Grounded=false;
            if(!legs && depth<0)
            {
                // Sans pattes, on rampe à peine et on suffoque.
                stuck+=dt;
                if(stuck>.6f) Say($"Il te faut des pattes. Reviens dans l’eau et appuie sur {Pad.Name(Act.Evolve)}.",3);
                var back=new Vector3(-P.X,0,-P.Z).Normalized(); V+=back*dt*6;
            }
            else stuck=0;
            step-=new Vector2(V.X,V.Z).Length()*dt/Size;
            if(step<0 && Grounded) { step=1.4f; if(V.Length()>1) G.Fx.Burst(P-Vector3.Up*tall,new("cbb98a"),3,Size*.05f,Size*.7f,.5f); }
        }
        // Limite du monde et obstacles
        var flat=new Vector2(P.X,P.Z-Terrain.Core.Z);
        if(flat.Length()>470) { flat=flat.Normalized()*470; P.X=flat.X; P.Z=flat.Y+Terrain.Core.Z; }
        if(G.Phase==0)
        {
            var off=new Vector2(P.X-Terrain.Birth.X,P.Z-Terrain.Birth.Y);
            if(off.Length()>26) { off=off.Normalized()*26; P.X=Terrain.Birth.X+off.X; P.Z=Terrain.Birth.Y+off.Y; }
        }
        foreach(var t in G.Towns) t.Block(ref P,Size);
        if(!Swimming) G.Land.Block(ref P,Size);

        if(Pad.Held(Act.Attack) && bite<=0) Strike();
        if(Pad.Hit(Act.Dash) && rest<=0 && Stamina>.25f)
        {
            rest=.8f; dash=.2f; Stamina-=.2f;
            V+=(wish==Vector3.Zero?Front:wish.Normalized())*speed*1.7f;
            G.Sound.Play("dash",1.2f-Size*.15f,-3);
            if(Swimming) G.Fx.Burst(P-Front*Size*.5f,new("b9fff2"),9,Size*.05f,Size*1.4f,.8f,1);
        }
        float pace=new Vector2(V.X,V.Z).Length()/Math.Max(.05f,Size);
        Fig.Animate(dt,pace,Swimming);
        Pose(dt);
    }
    public bool Dashing=>dash>0;

    void Pose(float dt)
    {
        float show=Hatch<1 ? Mathf.Clamp(1+MathF.Pow(2,-9*Hatch)*Mathf.Sin((Hatch*9-.75f)*2.1f),.05f,1.4f) : 1;
        if(Hatch<.02f) show=.05f;
        float lean=Swimming ? Mathf.Clamp(V.Y/Math.Max(.1f,SwimSpeed),-.8f,.8f) : 0;
        var basis=new Basis(Vector3.Up,Heading)*new Basis(Vector3.Right,lean);
        if(!Swimming && Grounded)
        {
            var n=G.Land.Normal(P.X,P.Z);
            var axis=Vector3.Up.Cross(n);
            if(axis.Length()>.02f) basis=new Basis(axis.Normalized(),Math.Min(.45f,Vector3.Up.AngleTo(n)*.7f))*basis;
        }
        Fig.Root.Transform=new(basis.Scaled(Vector3.One*Size*show),P);
        Fig.Root.Visible=Craft==null;
        if(TorchNode!=null) TorchNode.Position=P+Vector3.Up*Size*1.1f+Front*Size*.3f;
    }

    void Strike()
    {
        bite=.42f; Fig.Jaw=1; Fig.Reach=1;
        float range=Size*(.95f+Math.Min(.4f,Body.Attack*.04f));
        ITarget? best=null; float score=float.MaxValue;
        foreach(var t in G.Foes(this))
        {
            var to=t.Where-P;
            float gap=to.Length()-t.Girth*.55f;
            if(gap>range) continue;
            to.Y=0;
            float side=to.LengthSquared()<.001f?1:Front.Dot(to.Normalized());
            if(side<-.1f && gap>0) continue;
            float s=gap-side*Size;
            if(s<score) { score=s; best=t; }
        }
        if(best!=null)
        {
            Target=best;
            float damage=Force*MathF.Pow(Size,1.2f)*(dash>0?1.7f:1);
            V+=(best.Where-P).Normalized()*Size*2;
            best.Hurt(damage,P,this);
            return;
        }
        if(G.Harvest(this,range)) return;
        G.Sound.Play("swing",1.4f-Math.Min(.7f,Size*.25f),-8);
    }

    // La caméra recule avec la taille : la même vue raconte toutes les échelles.
    public void Watch(float dt,bool frozen)
    {
        if(Craft!=null) { Craft.Watch(this,dt); return; }
        if(!frozen)
        {
            Yaw-=Pad.Look.X;
            Pitch+=Pad.Look.Y;
            if(Pad.Held(Act.ZoomIn)) Zoom/=1+dt*1.6f;
            if(Pad.Held(Act.ZoomOut)) Zoom*=1+dt*1.6f;
            Zoom=Mathf.Clamp(Zoom,.55f,G.Phase>=3 ? 13 : 2.2f);
            bool top=G.Phase==0;
            if(top) { Pitch=Mathf.Lerp(Pitch,1.28f,Math.Min(1,dt*2)); Yaw=Mathf.LerpAngle(Yaw,0,Math.Min(1,dt*3)); }
            else
            {
                float ideal=(Swimming?.34f:.36f)+Mathf.Clamp((Zoom-2)*.075f,0,.62f);
                if(Pad.SinceLook>1.4f) Pitch=Mathf.Lerp(Pitch,ideal,Math.Min(1,dt*1.3f));
                Pitch=Mathf.Clamp(Pitch,-.35f,1.4f);
                if(Pad.SinceLook>.9f && Pad.Move!=Vector2.Zero && Zoom<4)
                    Yaw=Mathf.LerpAngle(Yaw,Heading,Math.Min(1,dt*1.5f*Math.Abs(Mathf.Sin(Heading-Yaw))));
            }
        }
        float want=Size*(G.Phase==0?12.5f:Swimming?5.2f:5.6f)*Zoom;
        if(G.Heroes.Count>1) want*=1.12f;
        CamDist=placed ? Mathf.Lerp(CamDist,want,Math.Min(1,dt*(G.Passage>0?1.1f:3))) : want;
        focus=placed ? focus.Lerp(P,Math.Min(1,dt*9)) : P;
        var look=focus+Vector3.Up*Size*(G.Phase==0?0:.45f);
        var eye=look+new Vector3(Mathf.Sin(Yaw)*Mathf.Cos(Pitch),Mathf.Sin(Pitch),Mathf.Cos(Yaw)*Mathf.Cos(Pitch))*CamDist;
        if(G.Phase>=1 && !Swimming && Zoom<3) { clear=Mathf.Lerp(clear,G.Land.Clearance(look,eye),Math.Min(1,dt*6)); eye=look+(eye-look)*clear; }
        float sea=Terrain.Sea(eye),low=G.Land.Ground(eye)+Size*.3f+.05f;
        bool deep=P.Y<Terrain.Sea(P)-Size*.75f && Zoom<2.5f;
        if(eye.Y<low) eye.Y=low;
        if(G.Phase>=1) { if(deep) eye.Y=Math.Min(eye.Y,sea-.12f-Size*.1f); else eye.Y=Math.Max(eye.Y,sea+.15f+Size*.18f); }
        Cam.Position=placed ? Cam.Position.Lerp(eye,Math.Min(1,dt*14)) : eye;
        if((look-Cam.Position).Length()>.001f) Cam.LookAt(look,G.Phase==0 ? new Vector3(-Mathf.Sin(Yaw),.2f,-Mathf.Cos(Yaw)) : Vector3.Up);
        placed=true;
        Atmosphere(dt);
    }

    public void Atmosphere(float dt)
    {
        var p=Cam.Position;
        float sea=Terrain.Sea(p);
        float high=Mathf.SmoothStep(120,1500,p.DistanceTo(Terrain.Core)-Terrain.Planet);
        bool wet=Craft==null && p.Y<sea;
        Under=Mathf.Lerp(Under,wet?1:0,Math.Min(1,dt*9));
        float day=G.Daylight;
        float sight=Mathf.Lerp(24,56,Mathf.Clamp((Size-.12f)/1.1f,0,1));
        var water=new Color("1a8790").Lerp(new("0f5c78"),Mathf.Clamp((sea-p.Y)/16,0,1))*(.35f+.65f*day);
        var air=new Color("a9cfdd").Lerp(new("e79a6b"),G.Dusk*.55f)*(.12f+.88f*day);
        Env.FogLightColor=air.Lerp(water,Under);
        Env.FogDensity=Mathf.Lerp(Mathf.Lerp(.0014f,0,high),1.55f/sight,Under);
        Env.AmbientLightColor=new Color("9fc4dd").Lerp(new("4fc0b8"),Under);
        Env.AmbientLightEnergy=Mathf.Lerp((.16f+.34f*day)*(1-high*.7f),.2f+.32f*day,Under);
        Sky.SetShaderParameter("under",Under);
        Sky.SetShaderParameter("water",new Vector3(water.R,water.G,water.B));
        Sky.SetShaderParameter("height",high);
        Sky.SetShaderParameter("day",day);
        Sky.SetShaderParameter("sun",G.SunDir);
        Cam.Near=Mathf.Clamp(CamDist*.04f,.01f,4);
        Cam.Far=Craft!=null ? 90000 : 6000;
    }
    public void Snap() { placed=false; }
}
