using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Laboratoire : le monde s’arrête, on façonne l’œuf à venir. Héritage, arbre des mutations et corps parlent du même petit.
// Sans œuf, le même atelier dessine le vaisseau.
internal sealed class Editor
{
    readonly Game G;
    public readonly Hero Who;
    public readonly bool ForShip;
    public Design D;
    public readonly Embryo? Egg; public readonly Design Parent; Design inherited;
    public int Page;              // 0 héritage, 1 évolution, 2 corps
    public string Focus="";       // mutation regardée dans l’arbre
    readonly Node3D stage=new(); readonly SubViewport view; readonly Camera3D cam; readonly TextureRect frame,wall;
    readonly Figure figure;
    MeshInstance3D shadow=null!;
    Profile skin;
    readonly List<Design> past=new(), future=new();
    float yaw=.75f,pitch=.18f,dist=3.1f,wantDist=3.1f,time;
    Vector2 pointer,press;
    public int Tab,Tint;
    public Part? Held,Picked;
    int bone=-1; bool grabbed,orbit,dirty,hovering,loose,sliding; Design? before;
    public string Tip="",Naming="";
    public bool Typing;
    float Scale=>ForShip?1.15f:1;

    static readonly (string Name,Group[] Groups)[] Tabs={
        ("Bouche",new[]{Group.Mouth}),("Sens",new[]{Group.Eye}),("Nage",new[]{Group.Fin}),("Pattes",new[]{Group.Leg}),("Bras",new[]{Group.Arm}),("Défense",new[]{Group.Guard}),("Charme",new[]{Group.Charm})};
    static readonly (string Name,Group[] Groups)[] ShipTabs={("Coque",new[]{Group.Hull}),("Vol",new[]{Group.Drive}),("Outils",new[]{Group.Tool})};
    (string Name,Group[] Groups)[] Pages=>ForShip?ShipTabs:Tabs;
    public static readonly string[] Palette={"ffc24d","4fd6a8","58c7e8","6c8cff","c77dff","f2749a","ff6b57","ff9a5c","ffd257","9bd45f","37762f","0f5d63","1c2f5e","5a2a4c","8c2f39","6b5a48","e4d7c3","2b2d3a"};
    // Un héritier peut naître avec un corps plus cher que l’ADN amassé : il garde le droit de le retoucher.
    // La pièce offerte par une mutation inscrite ne se paie pas.
    int Budget=>ForShip?260:Math.Max(G.Dna,Math.Max(Parent.Cost,inherited.Cost))+Gifts;
    int Gifts=>Egg==null?0:Egg.Gene.Expressed.Where(id=>!Who.Gene.Has(id)).Select(id=>Tree.Get(id).Parts.FirstOrDefault(D.Has)).Where(p=>p!=null).Sum(p=>Design.Info(p!).Cost);
    public float Scroll;
    public int Left=>Budget-D.Cost;

    public Editor(Game g,Hero who,Embryo? egg)
    {
        G=g; Who=who; Egg=egg; bool ship=ForShip=egg==null; Page=ship?2:egg!.Water||egg.Draft?2:0; Parent=(ship?g.ShipPlan:who.Plan).Copy();
        inherited=ship?Parent.Copy():egg!.Heritage.Copy(); D=inherited.Copy(); if(!ship) { if(who.Project!=null) Adopt(true); Sprout(); inherited.Name=D.Name=who.Plan.Name; }
        // L’atelier est un monde à part : rien ne passe devant l’œuf, et le vrai décor n’est plus dessiné.
        view=new(){OwnWorld3D=true,TransparentBg=true,Msaa3D=Viewport.Msaa.Msaa4X,Size=who.View.Size,HandleInputLocally=false,RenderTargetUpdateMode=g.Blind?SubViewport.UpdateMode.Disabled:SubViewport.UpdateMode.Always}; g.AddChild(view); view.AddChild(stage);
        cam=new(){Fov=48,Near=.02f,Environment=new(){BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(0,0,0,0),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("a9cfe0"),AmbientLightEnergy=.62f,TonemapMode=Godot.Environment.ToneMapper.Filmic,TonemapWhite=2.2f}}; view.AddChild(cam);
        view.AddChild(new DirectionalLight3D{RotationDegrees=new(-44,150,0),LightEnergy=1.25f,LightColor=new("fff1d8"),ShadowEnabled=true,DirectionalShadowMode=DirectionalLight3D.ShadowMode.Orthogonal,DirectionalShadowMaxDistance=14}); view.AddChild(new DirectionalLight3D{RotationDegrees=new(-18,-35,0),LightEnergy=.7f,LightColor=new("7fd8ff")});
        var tint=ship?new Color("1b2c4e"):g.Haze(who.P,out _).Lerp(new("1c6a72"),.55f); var wash=new Gradient{Colors=new[]{tint.Darkened(.12f),tint.Darkened(.62f),new("06141c")},Offsets=new[]{0f,.55f,1f}}; wall=new(){Texture=new GradientTexture2D{Gradient=wash,Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new(.5f,.52f),FillTo=new(1.02f,.95f),Width=256,Height=144},ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,MouseFilter=Control.MouseFilterEnum.Ignore}; wall.SetAnchorsPreset(Control.LayoutPreset.FullRect); g.Screens.AddChild(wall);
        frame=new(){Texture=view.GetTexture(),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,MouseFilter=Control.MouseFilterEnum.Ignore}; frame.SetAnchorsPreset(Control.LayoutPreset.FullRect); g.Screens.AddChild(frame);
        figure=new(stage,D){Star=!ship}; figure.Paint(); skin=new(D);
        if(!ship)
        {
            var d=new Draft(); d.Tint=Draft.Flat("14384a"); d.Drum(new(0,-.05f,0),.05f,1.25f,1.2f,40); d.Tint=Draft.Glow("5ff5c4"); 
            var ring=new Vector3[41]; var w=new float[41]; for(int i=0;i<41;i++) { float a=Mathf.Tau*i/40; ring[i]=new(Mathf.Cos(a)*1.22f,.005f,Mathf.Sin(a)*1.22f); w[i]=.012f; } d.Tube(ring,w,6);
            var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f);
            shadow=new(){Mesh=d.Mesh(),MaterialOverride=m}; stage.AddChild(shadow);
        }
        Seat();
    }
    // Corps de départ : celui que donnent les parents, ou le projet préparé d’avance.
    public bool Projected; public bool CanProject=>Egg!=null && Who.Project!=null;
    void Adopt(bool project) { Projected=project; D=(project?Who.Project!:inherited).Copy(); D.Name=Who.Plan.Name; Egg!.Trim(D); }
    public void Switch(bool project) { if(project==Projected) return; Remember(); Adopt(project); Sprout(); Remodel(); figure.Bloom=0; G.Sound.Play("click"); }
    // Les mutations inscrites poussent sur le corps, celles qu’on retire emportent leur pièce.
    // Tant que la terre est hors d’atteinte, tendons et griffes restent une promesse.
    void Sprout() { foreach(var id in Egg!.Chosen.Append(Egg.Gift).Where(id=>id!="")) { var t=Tree.Get(id); bool early=t.Parts.Length>0 && Design.Info(t.Parts[0]).Group is Group.Leg or Group.Arm && !G.Known.Contains("patte"); if(t.Parts.Length>0 && !early && !t.Parts.Any(D.Has) && D.Parts.Count<Design.MaxParts) Game.Graft(D,t.Parts[0]); } Egg.Trim(D); }
    public bool Mutate(string id)
    {
        if(Egg==null) return false; string no=Egg.Refusal(id); Remember();
        if(!Egg.Toggle(id)) { past.RemoveAt(past.Count-1); Warn(no+"."); return false; }
        Sprout(); Remodel(); figure.Bloom=0; bool on=Egg.Chosen.Contains(id)||Egg.Gift==id; G.Sound.Play(on?"grow":"swing",on?1.3f:.9f,-2); return true;
    }
    public bool Marked(string id)=>Egg!=null&&(Egg.Chosen.Contains(id)||Egg.Gift==id);
    public void Finish(bool keep)
    {
        view.QueueFree(); frame.QueueFree(); wall.QueueFree();
        if(!keep) D=Parent;
    }
    void Seat() { figure.Root.Position=ForShip?Vector3.Zero:Vector3.Up*figure.Stand; }
    float pulse,span=3.1f; bool rough;
    void Remodel() { rough=false; skin=new(D); figure.Wear(D); Seat(); }
    void Remember() { past.Add(D.Copy()); if(past.Count>60) past.RemoveAt(0); future.Clear(); }
    void Commit(Design old) { past.Add(old); if(past.Count>60) past.RemoveAt(0); future.Clear(); }

    public void Step(float dt)
    {
        time+=dt;
        bool wet=!ForShip&&(Egg!.Water||Who.Swimming); if(figure.Bloom<1.2f) pulse=1; pulse=Math.Max(0,pulse-dt*.7f); figure.Animate(dt,ForShip?0:wet||!D.HasLegs?.5f:Page==2?0:.75f*(1-pulse),wet); if(Page!=2) yaw+=dt*.22f;
        // Pendant le geste, une maille légère suit la main ; la peau fine revient dès qu’on lâche.
        if(dirty) { dirty=false; if(Held!=null||bone>=0) { skin=new(D); figure.Sketch(D); Seat(); rough=true; } else Remodel(); } else if(rough && Held==null && bone<0) Remodel();
        dist=Mathf.Lerp(dist,wantDist,Math.Min(1,dt*7));
        var want=(Vector2I)G.GetWindow().Size; float fit=Math.Min(1,1920f/Math.Max(1,want.X)); want=new(Math.Max(64,(int)(want.X*fit)),Math.Max(64,(int)(want.Y*fit))); if(view.Size!=want) view.Size=want; view.RenderTargetUpdateMode=G.Blind?SubViewport.UpdateMode.Disabled:SubViewport.UpdateMode.Always;
        var look=Vector3.Up*(ForShip?0:figure.Stand*.9f);
        // Chaque page réserve une fenêtre plus ou moins haute : la distance suit pour que le corps y tienne.
        float reach=dist*(ForShip||Page==2?1:Page==0?1.25f:G.Hud.Size.Y/Window.Size.Y*.62f); span=time<.1f?reach:Mathf.Lerp(span,reach,Math.Min(1,dt*6)); var off=new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*span;
        cam.Position=look+off;
        cam.LookAt(look,Vector3.Up);
        // Le sujet glisse vers la fenêtre que la page lui réserve.
        float unit=G.Hud.Size.Y/(2*Mathf.Tan(Mathf.DegToRad(24))*span); var shift=(Window.GetCenter()-G.Hud.Size*.5f)/unit; float pace=time<.1f?1:Math.Min(1,dt*6); cam.HOffset=Mathf.Lerp(cam.HOffset,-shift.X,pace); cam.VOffset=Mathf.Lerp(cam.VOffset,shift.Y,pace);
    }
    Rect2 Screen=>new(Vector2.Zero,G.Hud.Size);
    Vector2 ToView(Vector2 p)=>p/G.Hud.Size*(Vector2)view.Size;
    public Vector2 FromView(Vector3 world)=>cam.UnprojectPosition(world)/(Vector2)view.Size*G.Hud.Size;
    Vector3 BodyToWorld(Vector3 p)=>stage.Transform*(figure.Root.Position+p);
    bool Ray(Vector2 p,out Vector3 o,out Vector3 d)
    {
        var v=ToView(p); var inv=(stage.Transform*new Transform3D(Basis.Identity,figure.Root.Position)).AffineInverse();
        o=inv*cam.ProjectRayOrigin(v); d=(inv.Basis*cam.ProjectRayNormal(v)).Normalized();
        return true;
    }

    // ---- Zones de l’interface ------------------------------------------
    // Fenêtre où la créature apparaît, selon la page.
    public Rect2 Window=>Page==1?new(G.Hud.Size.X-318,70,300,190):Page==0?new(G.Hud.Size.X*.5f-190,90,380,G.Hud.Size.Y-190):new(Side.End.X,74,Right.Position.X-Side.End.X,G.Hud.Size.Y-150);
    public Rect2 Side=>new(18,74,292,G.Hud.Size.Y-92);
    public Rect2 TabBox(int i) { int n=Pages.Length; int per=ForShip?3:4; float w=(Side.Size.X-20)/per; return new(Side.Position.X+10+i%per*w,Side.Position.Y+12+i/per*32,w-5,28); }
    float GridTop=>Side.Position.Y+(ForShip?52:84);
    public List<PartInfo> Shown=>Design.Catalog.Where(p=>Pages[Tab].Groups.Contains(p.Group)).ToList();
    public Rect2 Slot(int i)=>new(Side.Position.X+12+i%2*137,GridTop+i/2*122-Scroll,131,116);
    public Rect2 Grid=>new(Side.Position.X,GridTop-4,Side.Size.X,Side.End.Y-GridTop-4);
    public Rect2 Right=>new(G.Hud.Size.X-288,74,270,G.Hud.Size.Y-92);
    public Rect2 TintTab(int i)=>ForShip?new(Right.Position.X+14+i*82,Right.Position.Y+250,78,28):new(Right.Position.X+12+i*62,Right.Position.Y+250,59,28);
    public Rect2 Swatch(int i)=>new(Right.Position.X+14+i%6*41,Right.Position.Y+288+i/6*36,36,31);
    public Rect2 PatternBox(int i)=>new(Right.Position.X+14+i%3*82,Right.Position.Y+404+i/3*34,78,29);
    float Mid=>(Side.End.X+Right.Position.X)/2;
    public Rect2 NameBox=>ForShip?new(Mid-150,16,300,40):new(Mid-120,78,240,34);

    bool OverUi(Vector2 p)=>Page!=2 ? !Window.HasPoint(p) : Side.HasPoint(p) || Right.HasPoint(p) || p.Y>G.Hud.Size.Y-68 || p.Y<62;
    Vector3 Joint(int i)=>new(0,D.Spine[i].Y,D.Spine[i].Z);
    Part? PartAt(Vector2 p)
    {
        Part? best=null; float gap=26;
        foreach(var part in D.Parts)
        {
            var at=Sculptor.Socket(skin,part);
            foreach(int side in part.Single?new[]{1}:new[]{1,-1})
            {
                var q=at.Origin+at.Basis.Y*.13f; if(Design.Info(part.Id).Group==Group.Leg) q=at.Origin+new Vector3(at.Origin.X>0?.05f:-.05f,-.15f*part.Scale,0);
                q.X*=side;
                var s=FromView(BodyToWorld(q)); float d=s.DistanceTo(p); if(d<gap) { gap=d; best=part; }
            }
        }
        return best;
    }

    public void Input(InputEvent e,Key key)
    {
        if(Typing)
        {
            if(e is InputEventKey {Pressed:true} t)
            {
                if(t.Keycode is Key.Enter or Key.Escape or Key.KpEnter) { Typing=false; if(Naming.Trim()!="") D.Name=Naming.Trim(); }
                else if(t.Keycode==Key.Backspace) { if(Naming.Length>0) Naming=Naming[..^1]; }
                else if(t.Unicode>=32 && Naming.Length<18) Naming+=char.ConvertFromUtf32((int)t.Unicode);
                return;
            }
            if(e is InputEventMouseButton {Pressed:true}) { Typing=false; if(Naming.Trim()!="") D.Name=Naming.Trim(); }
        }
        if(e is InputEventKey {Pressed:true} k)
        {
            bool ctrl=k.CtrlPressed || k.MetaPressed;
            if(ctrl && k.Keycode==Key.Z) { if(k.ShiftPressed) Redo(); else Undo(); return; }
            if(ctrl && k.Keycode==Key.Y) { Redo(); return; }
            if(Page==2 && key is Key.Delete or Key.Backspace && Picked!=null) { Remember(); D.Parts.Remove(Picked); Picked=null; dirty=true; G.Sound.Play("swing"); }
            if(key==Key.Enter) { Close(true); return; }
            if(key==Key.Escape) { Close(false); return; }
            if(key==Key.Tab && !ForShip) { Turn((k.ShiftPressed?-1:1)); return; }
            if(Page==2 && (Picked!=null || Held!=null))
            {
                var p=Held??Picked!;
                if(k.Keycode is Key.Plus or Key.Equal or Key.KpAdd or Key.Up) Resize(p,1.06f);
                if(k.Keycode is Key.Minus or Key.KpSubtract or Key.Down) Resize(p,1/1.06f);
                if(k.Keycode==Key.Left) Turn(p,-.12f);
                if(k.Keycode==Key.Right) Turn(p,.12f);
            }
        }
        if(e is InputEventPanGesture pan) { Wheel(-pan.Delta.Y*.22f,pan.ShiftPressed); return; }
        if(e is InputEventMagnifyGesture pinch) { wantDist=Mathf.Clamp(wantDist/pinch.Factor,1.5f,6); return; }
        if(e is InputEventMouseMotion m) Move(m.Position,m.Relative);
        if(e is not InputEventMouseButton b) return;
        pointer=b.Position;
        if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} && G.Hud.Tap(b.Position)) return;
        if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { if(b.Pressed) Wheel(b.ButtonIndex==MouseButton.WheelUp?1:-1,b.ShiftPressed); return; }
        if(b.ButtonIndex is MouseButton.Right or MouseButton.Middle) { orbit=b.Pressed; return; }
        if(b.ButtonIndex!=MouseButton.Left) return;
        if(b.Pressed) Press(b.Position); else Release(b.Position);
    }
    // Manette : le stick déplace un curseur, A saisit et lâche, LB et RB changent de page.
    public void Turn(int d) { Page=(Page+3+d)%3; Picked=null; G.Sound.Play("click"); }
    public void Show(int page) { Page=page; Picked=null; }
    public void Touch(Vector2 p,bool down) { pointer=p; if(down) { if(!G.Hud.Tap(p)) Press(p); } else Release(p); }
    public void Glide(Vector2 p,Vector2 rel)=>Move(p,rel);
    public void Orbit(Vector2 v) { yaw-=v.X; pitch=Mathf.Clamp(pitch+v.Y,-1.2f,1.4f); }
    void Resize(Part p,float k) { if(p!=Held) Remember(); float old=p.Scale; p.Scale=Mathf.Clamp(p.Scale*k,.5f,2); if(D.Cost>Budget && p.Scale>old) { p.Scale=old; Warn("Pas assez d’ADN pour l’agrandir."); } dirty=true; }
    void Turn(Part p,float a) { if(p!=Held) Remember(); p.Roll+=a; dirty=true; }
    void Warn(string s) { Tip=s; tipTime=time+2.6f; G.Sound.Play("bad"); }
    float tipTime; public string Message=>time<tipTime?Tip:"";
    void Wheel(float n,bool shift)
    {
        if(Grid.HasPoint(pointer)) { Scroll=Mathf.Clamp(Scroll-n*46,0,Math.Max(0,(Shown.Count+1)/2*122-Grid.Size.Y+8)); return; }
        if(OverUi(pointer)) return; if(Page!=2) { wantDist=Mathf.Clamp(wantDist*(1-n*.07f),1.5f,6); return; }
        if(Held!=null) { if(shift) Turn(Held,n*.14f); else Resize(Held,1+n*.07f); return; }
        int j=BoneAt(pointer);
        var part=PartAt(pointer);
        if(j>=0) { Remember(); D.Spine[j].R=Mathf.Clamp(D.Spine[j].R*(1+n*.07f),.03f,.46f); dirty=true; return; }
        if(part!=null) { Picked=part; if(shift) Turn(part,n*.14f); else Resize(part,1+n*.06f); return; }
        wantDist=Mathf.Clamp(wantDist*(1-n*.07f),1.5f,6);
    }
    public int BoneAt(Vector2 p)
    {
        int best=-1; float gap=15;
        for(int i=0;i<D.Spine.Count;i++) { float d=FromView(BodyToWorld(Joint(i))).DistanceTo(p); if(d<gap) { gap=d; best=i; } }
        return best;
    }
    public bool ShowBones=>Page==2 && Held==null;
    public IEnumerable<(Vector2 P,bool Hot)> Bones() { int hot=bone>=0?bone:BoneAt(pointer); for(int i=0;i<D.Spine.Count;i++) yield return (FromView(BodyToWorld(Joint(i))),i==hot); }
    public Vector2? PickedAt { get { if(Page!=2 || Picked==null || Held!=null || !D.Parts.Contains(Picked)) return null; var s=Sculptor.Socket(skin,Picked); return FromView(BodyToWorld(s.Origin)); } }
    public Vector2 Pointer=>pointer;

    void Press(Vector2 p)
    {
        press=p; if(Page!=2) { if(!OverUi(p)) orbit=true; return; }
        for(int i=0;i<Pages.Length;i++) if(TabBox(i).HasPoint(p)) { Tab=i; Scroll=0; G.Sound.Play("click"); return; }
        var list=Shown;
        for(int i=0;i<list.Count;i++) if(Slot(i).HasPoint(p) && Grid.HasPoint(p))
        {
            var info=list[i];
            if(!Can(info.Id)) { Warn($"{info.Name} : {Design.HowTo(info.Id)}."); return; }
            if(D.Parts.Count>=Design.MaxParts) { Warn("Ce corps porte déjà 20 pièces."); return; }
            if(info.Cost>Left) { Warn($"Il manque {info.Cost-Left} ADN."); return; }
            before=D.Copy(); Held=new(){Id=info.Id,U=.5f}; loose=true; Picked=null; G.Sound.Play("click"); return;
        }
        for(int i=0;i<(ForShip?3:4);i++) if(TintTab(i).HasPoint(p)) { Tint=i; return; }
        for(int i=0;i<Palette.Length;i++) if(Swatch(i).HasPoint(p)) { Remember(); if(Tint==0) D.Skin=Palette[i]; else if(Tint==1) D.Belly=Palette[i]; else if(Tint==2) D.Mark=Palette[i]; else D.Emblem=Palette[i]; figure.Paint(); G.Sound.Play("click"); return; }
        for(int i=0;i<Design.Patterns.Length;i++) if(PatternBox(i).HasPoint(p)) { Remember(); D.Pattern=i; figure.Paint(); G.Sound.Play("click"); return; }
        if(NameBox.HasPoint(p)) { Typing=true; Naming=D.Name; return; }
        if(OverUi(p)) return;
        var part=PartAt(p); int j=BoneAt(p);
        if(j>=0 && (part==null || FromView(BodyToWorld(Joint(j))).DistanceTo(p)<9)) { bone=j; before=D.Copy(); return; }
        if(part!=null) { before=D.Copy(); Held=part; Picked=part; loose=false; sliding=false; return; }
        Picked=null; orbit=true;
    }
    void Move(Vector2 p,Vector2 rel)
    {
        pointer=p;
        if(orbit) { yaw-=rel.X*.009f; pitch=Mathf.Clamp(pitch+rel.Y*.008f,-1.2f,1.4f); return; }
        if(bone>=0)
        {
            // Projette le geste sur le plan de symétrie du corps.
            Ray(p,out var o,out var d);
            var b=D.Spine[bone];
            if(Math.Abs(d.X)>.18f)
            {
                var hit=o+d*(-o.X/d.X);
                float low=bone>0?D.Spine[bone-1].Z+.07f:-1.15f,high=bone<D.Spine.Count-1?D.Spine[bone+1].Z-.07f:1.25f;
                b.Z=Mathf.Clamp(hit.Z,low,high); b.Y=Mathf.Clamp(hit.Y,-.45f,1.1f);
            }
            else b.Y=Mathf.Clamp(b.Y-rel.Y*.004f,-.45f,1.1f);
            dirty=true; grabbed=true; return;
        }
        if(Held==null) return;
        if(!loose && !sliding && p.DistanceTo(press)<4) return;
        sliding=true;
        Ray(p,out var from,out var dir);
        float u=0,angle=0;
        bool on=!OverUi(p) && skin.Pick(from,dir,out u,out angle);
        if(on)
        {
            Held.U=u<.035f?0:u>.965f?1:u; Held.Angle=Math.Abs(angle);
            if(Held.Angle<.16f) Held.Angle=0; if(Held.Angle>Mathf.Pi-.16f) Held.Angle=Mathf.Pi;
            if(loose) { D.Parts.Add(Held); loose=false; }
            dirty=true;
        }
        else if(!loose) { D.Parts.Remove(Held); loose=true; dirty=true; }
        hovering=on;
    }
    void Release(Vector2 p)
    {
        orbit=false;
        if(bone>=0) { if(grabbed) Commit(before!); bone=-1; grabbed=false; return; }
        if(Held==null) return;
        if(loose) { G.Sound.Play("swing",.9f); if(before!=null && before.Parts.Count!=D.Parts.Count) Commit(before); Picked=null; }
        else { Picked=Held; if(sliding || before!.Parts.Count!=D.Parts.Count) { Commit(before!); G.Sound.Play("chop",1.6f); } }
        Held=null; loose=false; sliding=false; dirty=true;
    }
    public bool Floating=>Held!=null && loose;
    // Une pièce est possible si la lignée la connaît, ou si le gène qui la donne s’exprime chez ce petit.
    public bool Can(string id)=>ForShip||Egg!.Grows(id);
    public int Undos=>past.Count; public int Redos=>future.Count;
    public void Undo() { if(past.Count==0) return; future.Add(D.Copy()); D=past[^1]; past.RemoveAt(past.Count-1); Picked=null; Remodel(); }
    public void Redo() { if(future.Count==0) return; past.Add(D.Copy()); D=future[^1]; future.RemoveAt(future.Count-1); Picked=null; Remodel(); }
    public void Shuffle()
    {
        Remember();
        if(ForShip) { D.Skin=Palette[G.R.Next(Palette.Length)]; D.Mark=Palette[G.R.Next(Palette.Length)]; D.Pattern=G.R.Next(6); foreach(var b in D.Spine) b.R=Mathf.Clamp(b.R*G.F(.75f,1.3f),.08f,.4f); }
        else { D=Design.Dream(G.R,Design.Catalog.Select(p=>p.Id).Where(Egg!.Grows).ToHashSet(),Budget,G.Phase>=2 || G.Phase==1&&G.Known.Contains("patte")&&G.R.Next(2)==0,D); Sprout(); }
        Picked=null; Remodel(); figure.Bloom=0;
    }
    public string Problem
    {
        get
        {
            if(D.Cost>Budget) return "Budget d’ADN dépassé";
            if(ForShip) return D.Totals.Thrust<=0?"Il faut une tuyère ou une nacelle":D.Totals.Beam<=0?"Il faut un semeur ou un anneau":"";
            if(!D.Parts.Any(p=>Design.Info(p.Id).Group==Group.Mouth)) return "Il faut une bouche";
            if(D.Totals.Sense<=0) return "Il faut un œil, une oreille ou une antenne";
            if(G.Phase>=2 && !D.HasLegs) return "Il faut des pattes hors de l’eau";
            return "";
        }
    }
    public void Close(bool keep)
    {
        if(keep && Problem!="") { Page=2; Warn(Problem+"."); return; }
        G.CloseEditor(keep);
    }
    // Utilisé par les tests pour vérifier la pose sur la peau.
    internal bool TestPlace(string id,Vector2 at) { before=D.Copy(); Held=new(){Id=id,U=.5f}; loose=true; press=at; Move(at,Vector2.Zero); bool ok=!loose; Release(at); return ok; }
    internal Vector2 TestCenter=>FromView(BodyToWorld(Joint(D.Spine.Count/2)+Vector3.Up*.05f));
    internal void TestView(float y,float p,float d) { yaw=y; pitch=p; wantDist=dist=d; }
}
