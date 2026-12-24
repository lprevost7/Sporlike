using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed partial class Hero : ITarget
{
    public readonly Game G;
    public readonly int Index;
    public readonly Pad Pad;
    public Design Plan;
    public Figure Fig;
    public Stats Body;
    public Vector3 P,V;
    public float Heading,Hp=1,Stamina=1,Hatch=1;
    public bool Swimming=true,Grounded;
    float bite,dash,rest,step,stuck;
    public float LastHurt=99; public int Deaths;
    public string Prompt="",Hint=""; float hintTime;
    public Song? Song;
    public int Building=-1; // plan de la cité en main
    public int Placing=-1;  // emplacement du sac dont on pose l’objet
    public Ship? Craft;
    public ITarget? Target;
    public bool Gone; // attend un descendant pendant que l’autre joueur continue

    // Vue
    public readonly SubViewport View;
    public readonly TextureRect Screen;
    public readonly Camera3D Cam;
    public readonly Godot.Environment Env;
    public readonly ShaderMaterial Sky;
    public float Yaw,Pitch=1.2f,Zoom=1,CamDist=2,Under=1,Shake;
    Vector3 focus; bool placed; float clear=1;

    public Vector3 Where=>P;
    public float Girth=>Size;
    public bool Alive=>Hp>0 && !Gone;
    public float Grown=1;
    public float Size=>G.Size*(G.Phase<1?1:Math.Clamp(1+M.Size,.6f,1.7f))*Grown;

    public Hero(Game g,int index,Design plan,Genes gene)
    {
        G=g; Index=index; Pad=new(index); Plan=plan; Gene=gene; Name=plan.Name;
        Fig=new(g,plan){Star=true}; Fig.Paint(); Body=plan.Totals; Refresh();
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
        lamp=new(){LightColor=new("ffc98a"),LightEnergy=0,OmniRange=10,ShadowEnabled=false}; g.AddChild(lamp);
        held=new(){Visible=false,MaterialOverride=Terrain.Material("solid")}; ((ShaderMaterial)held.MaterialOverride).SetShaderParameter("top",1000f); g.AddChild(held);
    }
    public void Leave() { Fig.Free(); View.QueueFree(); Screen.QueueFree(); lamp.QueueFree(); held.QueueFree(); }

    public void Wear(Design plan)
    {
        Plan=plan; Fig.Wear(plan); Body=plan.Totals; Hatch=0; Refresh();
    }
    public void Say(string text,float time=4) { Hint=text; hintTime=time; }
    public float Armor=>1+Body.Guard*.13f+M.Armor*.17f+Cover*.17f+G.Legacy[0]*.003f;
    public float Force=>(6+3f*Body.Attack)*(1+M.Damage)*(1+G.Legacy[0]*.003f)*(Dozy?.75f:1)*(M.Pack<-5&&!G.Beasts.Any(b=>b.Friend==this)?1.15f:1);
    public float SwimSpeed=>MathF.Pow(Size,.8f)*(2.9f+.62f*MathF.Min(Body.Swim,9))*(1+M.Swim)*Burden/MathF.Pow(Math.Max(.5f,Plan.Mass),.18f);
    public float WalkSpeed=>MathF.Pow(Size,.6f)*(Plan.HasLegs ? 2.7f+.62f*MathF.Min(Body.Walk,8) : .6f)*(1+M.Speed)*Burden/MathF.Pow(Math.Max(.5f,Plan.Mass),.15f);
    // Froid, fracture, fatigue et sac trop plein se paient en vitesse.
    float Burden=>(Fracture>0?.55f:1)*(Dozy?.82f:1)*(Math.Abs(Warm)>70?.8f:1)*(Sick=="fievre"?.82f:1)*(M.Speed<0&&!G.IsDay?.95f:1)*(1-.12f*Elder*(G.Phase>=2?1:0));
    public Vector3 Front=>new(-Mathf.Sin(Heading),0,-Mathf.Cos(Heading));
    public float LifePool=>30*MathF.Pow(Size,1.2f)*(1+(Plan.Mass-1)*.25f)*Math.Max(.4f,1+M.Life);
    // Bruit et visibilité : ce que perçoivent les autres.
    public float Noise { get; private set; }=.5f;
    public float Visible=>Math.Clamp((.55f+Noise*.55f)*(1-Math.Max(-.5f,M.Stealth)*(Noise<.5f?1:.35f))*(G.IsDay||Terrain.Below(P)?1:.75f)*(Light>0?1.35f:1),.12f,1.7f);

    public void Afflict(Ill kind,float s)
    {
        switch(kind)
        {
            case Ill.Burn: if(!Gene.Has("ignifuge")) { Burning=Math.Max(Burning,s); } break;
            case Ill.Poison: Tox=Math.Min(100,Tox+s*3*(Gene.Has("venin")?.3f:1)); Live(Drive.Toxic,3); break;
            case Ill.Bleed: Bleed=Math.Max(Bleed,s); break;
            case Ill.Chill: Warm-=s*4; break;
            case Ill.Stun: Stunned=Math.Max(Stunned,s*.5f); break;
        }
    }
    public void Hurt(float damage,Vector3 from,Hero? by)
    {
        if(!Alive || Hatch<1 || G.Passage>0 || G.Now!=Game.State.Play) return;
        // Jamais de mort en un coup : il reste toujours le temps de réagir.
        float hit=Math.Min(damage/(LifePool*Armor),.38f)*G.Danger;
        Hp-=hit; cause="Dévoré";
        LastHurt=0; Fig.Flash=1; Fig.Squash=.7f; Shake=Math.Min(1,Shake+.35f); Asleep=false;
        Live(Drive.Wound,hit*26); Gene.Practice("carapace",.02f); Gene.Practice("epineux",.02f); Wear(ref cloth,hit*60);
        if(hit>.16f && G.Phase>=2 && G.R.NextSingle()<.3f) { Bleed=Math.Max(Bleed,9); Say("Blessure ouverte. Un onguent ou du repos l’arrêtera.",3); }
        V+=(P-from).Normalized()*Size*3;
        G.Sound.Play("hit",1.1f);
        G.Fx.Burst(P,new("ff6b5e"),10,Size*.07f,Size*2.5f);
        if(Placing>=0) Stow();
        if(Hp<=0) G.Perish(this,cause);
    }
    internal string cause="Dévoré";
    // Reprend la vie dans un autre corps.
    // keep : transmission choisie, le sac et la tenue passent de main en main.
    public void Reborn(Design plan,Genes gene,Vector3 at,float grown,bool keep)
    {
        Gene=gene; Hp=1; Food=70; Tox=0; Warm=0; Fatigue=10; Bleed=Fracture=Burning=Stunned=0; Sick=""; Breath=1; Age=0; warned=0; Grown=grown; Gone=false; Asleep=false; Menu=null;
        Song=null; LastHurt=99; Stamina=1; if(!keep) { cloth=null; pouch=null; light=null; Bag=Kit.Of(4); Slot=0; }
        Wear(plan); Fit(); P=at; V=Vector3.Zero; if(!keep) placed=false; fallen=at.Y; Hatch=keep?1:0; Swimming=Terrain.Sea(at)-G.Land.Ground(at)>1;
        if(Building>=0) { Building=-1; G.EndPlan(); } Stow();
        foreach(var b in G.Beasts) b.Forget(this);
    }

    public void Step(float dt)
    {
        hintTime-=dt; if(hintTime<=0) Hint="";
        LastHurt+=dt; bite-=dt; dash-=dt; rest-=dt; Stunned-=dt; Shake=Math.Max(0,Shake-dt*2.4f);
        Hatch=Math.Min(1,Hatch+dt*.8f);
        Prompt="";
        if(Gone) { Fig.Root.Visible=false; lamp.LightEnergy=0; held.Visible=false; return; }
        if(G.Phase<2 && Grown<1) Grown=Math.Min(1,Grown+dt/11);
        if(G.Phase<2) { if(LastHurt>4) Hp=Math.Min(1,Hp+dt*(G.Phase==0?.09f:.05f)); Stamina=Math.Min(1,Stamina+dt*.22f); }
        else Survive(dt);
        if(Hp<=0) return;
        Glimmer(dt);
        if(Asleep) { Doze(dt); return; }
        Fig.Sleep=0;
        if(Song!=null) { Song.Step(dt,this); V*=MathF.Exp(-6*dt); Fig.Animate(dt,0,Swimming); Pose(dt); Noise=.7f; return; }

        Vector3 ahead=new(-Mathf.Sin(Yaw),0,-Mathf.Cos(Yaw)),right=new(Mathf.Cos(Yaw),0,-Mathf.Sin(Yaw));
        Vector3 wish=Menu!=null||Stunned>0 ? Vector3.Zero : right*Pad.Move.X-ahead*Pad.Move.Y;
        float sea=Terrain.Sea(P),ground=G.Land.Ground(P),tall=Fig.Stand*Size,depth=sea-ground;
        bool legs=Plan.HasLegs,wasSwimming=Swimming;
        Swimming=depth>tall*(legs?.95f:.3f)+.02f && P.Y<sea+tall*.35f;
        if(Swimming!=wasSwimming && G.Phase>=1)
        {
            G.Fx.Burst(new(P.X,sea,P.Z),new("d8fbff"),14,Size*.07f,Size*3,.8f,-9);
            G.Sound.Play("dash",Swimming?.8f:1.2f,-4);
        }
        bool sprint=Pad.Held(Act.Dash) && Stamina>.03f && wish!=Vector3.Zero;
        bool tireless=Gene.Has("carnassier")&&Gene.Has("coureur");
        if(sprint) { Stamina=Math.Max(0,Stamina-dt*(tireless?.12f:.3f)/(1+M.Stamina+(Plan.Has("echasse")?.2f:0))); Live(Drive.Run,dt*.7f); if(Gene.Practice("coureur",dt*.004f)) Master("coureur"); }
        float speed=(Swimming?SwimSpeed:WalkSpeed)*(sprint?1.55f:1)*(Swimming||!Grounded?1:1+G.Roads.On(P)*.6f);
        // Avancer doucement réduit le bruit. Le stick ou Plonger maintenu suffisent.
        bool sneak=!Swimming && G.Phase>=2 && Pad.Held(Act.Down); if(sneak) speed*=.45f;
        Noise=Mathf.Lerp(Noise,wish==Vector3.Zero?.25f:sneak?.32f:sprint?1.35f:.85f,Math.Min(1,dt*4));
        if(wish.LengthSquared()>.01f)
            Heading=Mathf.LerpAngle(Heading,Mathf.Atan2(-wish.X,-wish.Z),Math.Min(1,dt*(Swimming?6:10+Body.Balance*2)));
        float grip=Math.Min(1,dt*(Swimming?3.4f:Grounded?10+Body.Balance:2.5f));
        V.X=Mathf.Lerp(V.X,wish.X*speed,grip); V.Z=Mathf.Lerp(V.Z,wish.Z*speed,grip);

        if(Swimming)
        {
            Grounded=false; fallen=P.Y;
            float climb=(Pad.Held(Act.Jump)?1:0)-(Pad.Held(Act.Down)?1:0);
            if(G.Phase==0) V.Y=Mathf.Lerp(V.Y,(G.Plane-P.Y)*2,grip);
            else V.Y=Mathf.Lerp(V.Y,climb*speed*.8f,grip);
            float top=sea-Size*.12f;
            if(G.Phase>=1 && P.Y>top-.05f*Size && sprint && Pad.Held(Act.Jump)) V.Y=2.6f+Size*2.2f;
            P+=V*dt;
            P.Y=Math.Max(P.Y,G.Land.Ground(P)+tall*(legs?1:.6f));
            if(P.Y>top && V.Y<2) { P.Y=Mathf.Lerp(P.Y,top,Math.Min(1,dt*8)); V.Y=Math.Min(V.Y,0); }
        }
        else
        {
            float g=9.8f+Size*2;
            if(Grounded && Pad.Hit(Act.Jump) && Menu==null && Fracture<=0) { V.Y=3.4f+1.6f*MathF.Sqrt(Size)+(Body.Jump+M.Jump)*1.05f; Grounded=false; Fig.Squash=.8f; G.Sound.Play("swing",.8f,-8); if(G.Phase>=2) Live(Drive.Climb,.25f); }
            V.Y-=g*dt;
            bool air=!Grounded && Pad.Held(Act.Jump);
            if(air && Gene.Has("vol") && Body.Glide>=2 && Stamina>.05f)
            {
                if(Pad.Hit(Act.Jump) || V.Y<-2.5f) { V.Y=5.4f+Size*.5f; Stamina-=.075f/(1+M.Stamina); Fig.Reach=1; Food-=.12f; G.Sound.Play("swing",.6f,-6); G.Fx.Burst(P-Vector3.Up*Size*.3f,new("eafaff"),5,Size*.05f,Size*1.4f,.5f,0); if(Gene.Practice("vol",.01f)) Master("vol"); }
                V+=Front*speed*dt*1.2f;
            }
            else if(air && Body.Glide>0 && V.Y<-1.5f) { V.Y=-1.5f/Math.Min(2,Body.Glide); V+=Front*speed*dt*1.5f; if(Gene.Practice("planeur",dt*.01f)) Master("planeur"); }
            var before=P;
            P+=V*dt;
            float floor=G.Land.Ground(P)+tall;
            // Sans griffes d’accroche, les pentes raides repoussent. Avec elles, on grimpe en se fatiguant.
            float hold=Gene.Has("grimpeur")||Plan.Has("griffe")?.12f:Plan.Has("insecte")?.38f:.55f;
            float tilt=G.Land.Normal(P).Y;
            if(floor-before.Y>0 && Grounded && tilt<hold) { P.X=before.X; P.Z=before.Z; floor=G.Land.Ground(P)+tall; }
            else if(Grounded && tilt<.62f && wish!=Vector3.Zero && floor>before.Y) { Live(Drive.Climb,dt*1.4f); Stamina=Math.Max(0,Stamina-dt*.09f); if(Gene.Practice("grimpeur",dt*.012f)) Master("grimpeur"); if(Stamina<=0) { P.X=before.X; P.Z=before.Z; floor=G.Land.Ground(P)+tall; } }
            if(Terrain.Below(P)) { float roof=Terrain.Under+Terrain.Roof-2.4f-(G.Land.Deep(P.X,P.Z)?4:0); if(P.Y>roof) { P.Y=roof; V.Y=Math.Min(0,V.Y); } }
            if(!Grounded) fallen=Math.Max(fallen,P.Y);
            if(P.Y<=floor || Grounded && P.Y-floor<.35f*Size && V.Y<=0)
            {
                if(!Grounded) Land(fallen-floor);
                P.Y=floor; V.Y=0; Grounded=true; fallen=floor;
            }
            else Grounded=false;
            if(!legs && depth<0)
            {
                stuck+=dt;
                if(stuck>.6f) Say($"Sans pattes, impossible. Retourne à l’eau : ton petit pourra en avoir ({Pad.Name(Act.Evolve)}).",3);
                var back=new Vector3(-P.X,0,-P.Z).Normalized(); V+=back*dt*6;
            }
            else stuck=0;
            step-=new Vector2(V.X,V.Z).Length()*dt/Size;
            if(step<0 && Grounded) { step=1.4f; if(V.Length()>1) G.Fx.Burst(P-Vector3.Up*tall,G.Dust(P),3,Size*.05f,Size*.7f,.5f); }
        }
        var flat=new Vector2(P.X,P.Z-Terrain.Core.Z);
        if(flat.Length()>Terrain.Reach) { flat=flat.Normalized()*Terrain.Reach; P.X=flat.X; P.Z=flat.Y+Terrain.Core.Z; }
        if(G.Phase==0)
        {
            var off=new Vector2(P.X-Terrain.Birth.X,P.Z-Terrain.Birth.Y);
            if(off.Length()>26) { off=off.Normalized()*26; P.X=Terrain.Birth.X+off.X; P.Z=Terrain.Birth.Y+off.Y; }
        }
        foreach(var t in G.Towns) t.Block(ref P,Size);
        if(!Swimming && Aloft<2) { G.Land.Block(ref P,Size); G.Wall(ref P,Size,true); }

        if(Menu==null && Placing<0 && Building<0)
        {
            if(Pad.Held(Act.Attack) && bite<=0 && Stunned<=0) Strike();
            if(Pad.Hit(Act.Dash) && rest<=0 && Stamina>.25f && Fracture<=0)
            {
                rest=.8f; dash=.22f; Stamina-=.17f/(1+M.Stamina);
                V+=(wish==Vector3.Zero?Front:wish.Normalized())*speed*1.7f; Fig.Squash=.6f;
                G.Sound.Play("dash",1.2f-Size*.15f,-3);
                if(Swimming) G.Fx.Burst(P-Front*Size*.5f,new("b9fff2"),9,Size*.05f,Size*1.4f,.8f,1);
            }
            if(Pad.Hit(Act.Power)) Unleash();
        }
        // Regarde ce qui compte : cible, menace, ressource proche.
        var gaze=Target is {Alive:true}?Target.Where:G.Threat(this)?.P;
        if(gaze is {} z && z.DistanceTo(P)<Size*12+6) { var d=z-P; Fig.Look=new(Mathf.Clamp(Mathf.Wrap(Mathf.Atan2(-d.X,-d.Z)-Heading,-Mathf.Pi,Mathf.Pi),-.8f,.8f),Mathf.Clamp(d.Y/Math.Max(1,d.Length()),-.5f,.5f)); }
        else Fig.Look=new(Mathf.Clamp(Mathf.Wrap(Mathf.Atan2(-wish.X,-wish.Z)-Heading,-1,1),-.6f,.6f)*(wish==Vector3.Zero?0:1),0);
        Fig.Animate(dt,new Vector2(V.X,V.Z).Length()/Math.Max(.05f,Size),Swimming);
        Pose(dt);
    }
    float fallen;
    public float Aloft=>P.Y-G.Land.Ground(P)-Fig.Stand*Size;
    public bool Dashing=>dash>0;
    void Land(float drop)
    {
        Fig.Squash=Math.Min(1.2f,.3f+drop*.12f);
        if(drop>1.5f) G.Fx.Burst(P-Vector3.Up*Fig.Stand*Size*.8f,G.Dust(P),8,Size*.07f,Size*1.8f,.7f);
        float safe=4.5f+Size*1.6f+Body.Balance*1.5f+(Body.Glide>0?40:0)+M.Jump*1.5f;
        if(G.Phase<2 || drop<safe) return;
        float hit=(drop-safe)*.055f*(Gene.Has("osfragiles")?2:1); Hp-=hit; cause="Chute"; LastHurt=0; Fig.Flash=1; Shake=.8f; G.Sound.Play("hit",.7f);
        if(hit>.12f) { Fracture=Math.Max(Fracture,Gene.Has("osfragiles")?110:65); Say("Patte cassée. Un onguent ou du temps la remettra.",4); }
        if(Hp<=0) G.Perish(this,cause);
    }

    void Pose(float dt)
    {
        float show=Hatch<1 ? Mathf.Clamp(1+MathF.Pow(2,-9*Hatch)*Mathf.Sin((Hatch*9-.75f)*2.1f),.05f,1.4f) : 1;
        if(Hatch<.02f) show=.05f;
        float lean=Swimming ? Mathf.Clamp(V.Y/Math.Max(.1f,SwimSpeed),-.8f,.8f) : Grounded?0:Mathf.Clamp(V.Y*.05f,-.35f,.35f);
        var basis=new Basis(Vector3.Up,Heading)*new Basis(Vector3.Right,lean);
        if(!Swimming && Grounded)
        {
            var n=G.Land.Normal(P);
            var axis=Vector3.Up.Cross(n);
            if(axis.Length()>.02f) basis=new Basis(axis.Normalized(),Math.Min(.45f,Vector3.Up.AngleTo(n)*.7f))*basis;
        }
        Fig.Wound=Fracture>0?1:Hp<.3f?.5f:0; Fig.Frost=Math.Clamp((-Warm-30)/55,0,1); Fig.Sweat=Math.Clamp((Warm-30)/55,0,1); Fig.Youth=Grown<1?Math.Clamp((1-Grown)/.55f,0,1):0; Fig.Old=G.Phase>=2?Elder:0; Fig.Extent(Size); Fig.Burn=Burning>0?1:0;
        Fig.Hide=Mathf.Lerp(Fig.Hide,Gene.Has("camouflage")&&Noise<.45f?.42f:0,Math.Min(1,dt*3));
        Fig.Root.Transform=new(basis.Scaled(Vector3.One*Size*show),P-Vector3.Up*Fig.Slump*Fig.Stand*Size);
        Fig.Root.Visible=Craft==null && !Gone;
        // L’outil ou la lumière en main
        heldTime-=dt; string show2=heldTime>0&&heldId!=""?heldId:light!=null?light.Id:Hands>0&&!Asleep&&Selected is {} grip&&Goods.Get(grip.Id).Kind==ItemKind.Tool?grip.Id:""; Fig.Dress(cloth?.Id,pouch?.Id);
        held.Visible=show2!="" && Craft==null && Hatch>=1;
        if(held.Visible)
        {
            held.Mesh=Models.Of(show2); float swing=Fig.Reach>0?Mathf.Sin(Math.Min(1,Fig.Reach)*Mathf.Pi)*1.5f:0; float k=Size*.62f;
            var side=new Vector3(Mathf.Cos(Heading),0,-Mathf.Sin(Heading));
            held.Transform=new((new Basis(Vector3.Up,Heading)*new Basis(Vector3.Right,-.35f-swing)).Scaled(Vector3.One*k),P+(Front*(.52f+swing*.12f)+side*.34f+Vector3.Up*.12f)*Size);
        }
    }
    readonly MeshInstance3D held; float heldTime; string heldId="";
    void Show(string id) { heldId=id; heldTime=2.6f; }

    void Strike()
    {
        var weapon=Arm(); float reach=weapon==null?0:Goods.Get(weapon.Id).Reach;
        bite=weapon!=null?.5f:Gene.Has("broyeur")?.52f:.42f; Fig.Jaw=1; Fig.Reach=1;
        float range=Size*(.95f+Math.Min(.4f,Body.Attack*.04f))+reach;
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
            float gear=weapon==null?0:Goods.Get(weapon.Id).Damage*(.8f+.2f*weapon.Q)*(G.Phase>=2?1:0);
            bool horn=dash>0; float dive=!Grounded&&!Swimming&&V.Y<-4&&Body.Glide>0?(Gene.Has("planeur")&&Gene.Has("solitaire")?2:1.4f):1;
            float damage=(Force*(Sick=="fievre"?.7f:1)+gear*.8f)*MathF.Pow(Size,1.2f)*(horn?(Plan.Has("corne")?2.1f:1.6f):1)*dive;
            if(weapon!=null) { Show(weapon.Id); Spend(weapon,1); if(weapon.Id=="lancev") best.Afflict(Ill.Poison,9); }
            V+=(best.Where-P).Normalized()*Size*2;
            best.Hurt(damage,P,this);
            if(Gene.Has("venin")) { best.Afflict(Ill.Poison,5+3*Gene.Level("venin")+(Plan.Has("dard")?4:0)); if(Gene.Practice("venin",.03f)) Master("venin"); }
            if(Plan.Has("crocs")) best.Afflict(Ill.Bleed,6);
            Live(Drive.Fight,1.4f); if(Gene.Practice("carnassier",.02f)) Master("carnassier"); if(M.Stealth>0) Gene.Practice("camouflage",.02f);
            G.Shudder(P,.12f);
            return;
        }
        if(G.Phase>=2 && G.Mine(this)) return;
        if(G.Harvest(this,range)) return;
        G.Sound.Play("swing",1.4f-Math.Min(.7f,Size*.25f),-8);
    }

    // La caméra recule avec la taille : la même vue raconte toutes les échelles.
    public void Watch(float dt,bool frozen)
    {
        if(Craft!=null) { Craft.Watch(this,dt); return; }
        bool below=Terrain.Below(P);
        if(!frozen)
        {
            Yaw-=Pad.Look.X;
            Pitch+=Pad.Look.Y;
            if(Pad.Held(Act.ZoomIn)) Zoom/=1+dt*1.6f;
            if(Pad.Held(Act.ZoomOut)) Zoom*=1+dt*1.6f;
            Zoom=Mathf.Clamp(Zoom,.55f,below?1.4f:G.Phase>=3 ? 13 : 2.6f);
            bool top=G.Phase==0;
            if(top) { Pitch=Mathf.Lerp(Pitch,1.28f,Math.Min(1,dt*2)); Yaw=Mathf.LerpAngle(Yaw,0,Math.Min(1,dt*3)); }
            else
            {
                float ideal=(Swimming?.34f:.38f)+Mathf.Clamp((Zoom-2)*.075f,0,.62f);
                if(Pad.SinceLook>1.4f) Pitch=Mathf.Lerp(Pitch,ideal,Math.Min(1,dt*1.3f));
                Pitch=Mathf.Clamp(Pitch,-.35f,1.4f);
                if(Pad.SinceLook>.9f && Pad.Move!=Vector2.Zero && Zoom<4 && Menu==null)
                    Yaw=Mathf.LerpAngle(Yaw,Heading,Math.Min(1,dt*1.5f*Math.Abs(Mathf.Sin(Heading-Yaw))));
            }
        }
        float want=Size*(G.Phase==0?12.5f:Swimming?5.2f:5.4f)*Zoom+(G.Phase>=2?1.2f:0);
        if(G.Heroes.Count>1) want*=1.12f;
        CamDist=placed ? Mathf.Lerp(CamDist,want,Math.Min(1,dt*(G.Passage>0?1.1f:3))) : want;
        focus=placed && focus.DistanceTo(P)<60 ? focus.Lerp(P,Math.Min(1,dt*9)) : P;
        var look=focus+Vector3.Up*Size*(G.Phase==0?0:.5f);
        var eye=look+new Vector3(Mathf.Sin(Yaw)*Mathf.Cos(Pitch),Mathf.Sin(Pitch),Mathf.Cos(Yaw)*Mathf.Cos(Pitch))*CamDist;
        if(G.Phase>=1 && !Swimming && Zoom<3) { clear=Mathf.Lerp(clear,G.Land.Clearance(look,eye),Math.Min(1,dt*7)); eye=look+(eye-look)*clear; }
        float sea=Terrain.Sea(eye),low=G.Land.Ground(eye)+Size*.3f+.05f;
        bool deep=P.Y<Terrain.Sea(P)-Size*.75f && Zoom<2.5f;
        if(!below || low<Terrain.Under+9) if(eye.Y<low) eye.Y=low;
        if(G.Phase>=1 && !below) { if(deep) eye.Y=Math.Min(eye.Y,sea-.12f-Size*.1f); else eye.Y=Math.Max(eye.Y,sea+.15f+Size*.18f); }
        Cam.Position=placed && Cam.Position.DistanceTo(eye)<80 ? Cam.Position.Lerp(eye,Math.Min(1,dt*14)) : eye;
        if((look-Cam.Position).Length()>.001f) Cam.LookAt(look,G.Phase==0 ? new Vector3(-Mathf.Sin(Yaw),.2f,-Mathf.Cos(Yaw)) : Vector3.Up);
        if(Shake>0) { Cam.HOffset=Mathf.Sin(G.Time*71)*Shake*Size*.07f; Cam.VOffset=Mathf.Sin(G.Time*53)*Shake*Size*.07f; } else Cam.HOffset=Cam.VOffset=0;
        placed=true;
        // Un compagnon ou une bête qui passe devant l’objectif devient translucide.
        var line=look-Cam.Position; float span=Math.Max(.1f,line.Length()); line/=span;
        if(G.Phase>=2 && Craft==null && G.Heroes.Count==1) foreach(var b in G.Beasts) { var to=b.P+Vector3.Up*b.Size*.2f-Cam.Position; float t=to.Dot(line); bool veil=t>-b.Size*.6f && t<span-b.Size*.15f && (to-line*t).Length()<b.Size*.62f; b.Fig.Hide=Mathf.MoveToward(b.Fig.Hide,veil?.72f:0,dt*4); }
        Atmosphere(dt);
    }

    public void Atmosphere(float dt)
    {
        var p=Cam.Position;
        bool below=Terrain.Below(p) && Craft==null;
        float sea=Terrain.Sea(p);
        float high=Craft==null?0:Mathf.SmoothStep(120,1500,p.DistanceTo(Terrain.Core)-Terrain.Planet);
        bool wet=Craft==null && p.Y<sea;
        Under=Mathf.Lerp(Under,wet?1:0,Math.Min(1,dt*9));
        float day=G.Daylight,see=Math.Clamp(M.Night+Body.Night*.35f,0,1.2f);
        float sight=Mathf.Lerp(24,56,Mathf.Clamp((Size-.12f)/1.1f,0,1));
        var water=new Color("1a8790").Lerp(new("0f5c78"),Mathf.Clamp((sea-p.Y)/16,0,1))*(.35f+.65f*day);
        var air=G.Haze(P,out float thick).Lerp(new("e79a6b"),G.Dusk*.45f)*(.1f+.9f*day);
        if(G.RedMoon) air=air.Lerp(new("5a1420"),.6f);
        if(below)
        {
            var dark=(G.Land.Deep(P.X,P.Z)?new Color("3a1610"):new Color("0d0c16"))*(.6f+see*.5f);
            Env.FogLightColor=dark; Env.FogDensity=.042f/(1+see*1.2f);
            Env.AmbientLightColor=G.Land.Deep(P.X,P.Z)?new("c08070"):new("8a90c8"); Env.AmbientLightEnergy=.15f+see*.32f+G.Pulse*.12f;
        }
        else
        {
            Env.FogLightColor=air.Lerp(water,Under);
            Env.FogDensity=Mathf.Lerp(Mathf.Lerp(thick,0,high),1.55f/sight,Under);
            Env.AmbientLightColor=new Color("9fc4dd").Lerp(new("4fc0b8"),Under).Lerp(new("ff6a6a"),G.RedMoon?.5f:0);
            float gloom=G.Phase>=2?.115f+see*.2f:.16f;
            Env.AmbientLightEnergy=Mathf.Lerp((gloom+(.5f-gloom)*day)*(1-high*.7f),.2f+.32f*day,Under)*(Gene.Has("nocturne")&&day>.8f&&!wet?1.5f:1);
        }
        Sky.SetShaderParameter("under",Under);
        Sky.SetShaderParameter("water",new Vector3(water.R,water.G,water.B));
        Sky.SetShaderParameter("height",high);
        Sky.SetShaderParameter("day",day*(1-G.Overcast*.35f));
        Sky.SetShaderParameter("cloud",G.Overcast);
        Sky.SetShaderParameter("blood",G.RedMoon?1f:0f);
        Sky.SetShaderParameter("sun",G.SunDir);
        Cam.Near=Mathf.Clamp(CamDist*.04f,.01f,4);
        Cam.Far=Craft!=null ? 90000 : 6000;
    }
    public void Snap() { placed=false; fallen=P.Y; }
}
