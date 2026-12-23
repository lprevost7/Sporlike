using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Éditeur ouvert dans le décor : le monde s’arrête, la caméra tourne autour du corps, on le modèle à la main.
internal sealed class Editor
{
    readonly Game G;
    public readonly Hero Who;
    public readonly bool ForShip;
    public Design D;
    readonly Design original;
    readonly Node3D stage=new();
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
    readonly Dictionary<string,Texture2D> icons=new();
    readonly List<SubViewport> booths=new();
    float Scale=>ForShip?1.15f:1;
    Vector3 Base;

    static readonly (string Name,Group[] Groups)[] Tabs={
        ("Bouche",new[]{Group.Mouth}),("Sens",new[]{Group.Eye}),("Nage",new[]{Group.Fin}),("Pattes",new[]{Group.Leg}),("Bras",new[]{Group.Arm}),("Défense",new[]{Group.Guard}),("Charme",new[]{Group.Charm})};
    static readonly (string Name,Group[] Groups)[] ShipTabs={("Coque",new[]{Group.Hull}),("Vol",new[]{Group.Drive}),("Outils",new[]{Group.Tool})};
    (string Name,Group[] Groups)[] Pages=>ForShip?ShipTabs:Tabs;
    public static readonly string[] Palette={"ffc24d","4fd6a8","58c7e8","6c8cff","c77dff","f2749a","ff6b57","ff9a5c","ffd257","9bd45f","37762f","0f5d63","1c2f5e","5a2a4c","8c2f39","6b5a48","e4d7c3","2b2d3a"};
    // Un héritier peut naître avec un corps plus cher que l’ADN amassé : il garde le droit de le retoucher.
    int Budget=>ForShip?260:Math.Max(G.Dna,original.Cost);
    public float Scroll;
    public int Left=>Budget-D.Cost;

    public Editor(Game g,Hero who,bool ship)
    {
        G=g; Who=who; ForShip=ship;
        D=(ship?g.ShipPlan:who.Plan).Copy(); original=D.Copy();
        // Le modèle attend sur place, à une taille confortable pour la caméra.
        Base=ship ? g.Home!.Pad+Vector3.Up*14 : who.P+Vector3.Up*(who.Swimming?0:Math.Max(0,1.1f-who.Fig.Stand*g.Size));
        g.AddChild(stage); stage.Position=Base;
        figure=new(stage,D){Star=!ship}; figure.Paint(); skin=new(D);
        who.Fig.Root.Visible=false;
        foreach(var b in g.Beasts) if(b.P.DistanceTo(who.P)<8*Unit+b.Size) b.Fig.Root.Visible=false;
        if(!ship)
        {
            var d=new Draft(); d.Tint=Draft.Flat("14384a"); d.Drum(new(0,-.05f,0),.05f,1.25f,1.2f,40); d.Tint=Draft.Glow("5ff5c4"); 
            var ring=new Vector3[41]; var w=new float[41]; for(int i=0;i<41;i++) { float a=Mathf.Tau*i/40; ring[i]=new(Mathf.Cos(a)*1.22f,.005f,Mathf.Sin(a)*1.22f); w[i]=.012f; } d.Tube(ring,w,6);
            var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f);
            shadow=new(){Mesh=d.Mesh(),MaterialOverride=m}; stage.AddChild(shadow);
        }
        var lamp=new OmniLight3D{Position=new(1.6f,2.2f,-1.8f),OmniRange=9,LightEnergy=1.1f,LightColor=new("fff0dc")}; stage.AddChild(lamp);
        stage.Scale=Vector3.One*Unit;
        foreach(var p in Design.Catalog) if(IsShip(p)==ship) Shoot(p.Id);
        Seat();
    }
    // En phase cellulaire le corps réel est minuscule : on l’édite à une taille qui évite le plan de coupe.
    float Unit=>ForShip?2.2f:Math.Max(.35f,Math.Min(1.4f,G.Size));
    static bool IsShip(PartInfo p)=>p.Group is Group.Hull or Group.Drive or Group.Tool;

    void Shoot(string id)
    {
        var booth=new SubViewport{Size=new(136,104),TransparentBg=true,OwnWorld3D=true,Msaa3D=Viewport.Msaa.Msaa4X,RenderTargetUpdateMode=SubViewport.UpdateMode.Once};
        var mesh=Sculptor.Sample(id); var box=mesh.GetAabb();
        var skinMat=Terrain.Material("creature"); skinMat.SetShaderParameter("skin",new Color(D.Skin)); skinMat.SetShaderParameter("mark",new Color(D.Mark)); skinMat.SetShaderParameter("belly",new Color(D.Belly)); skinMat.SetShaderParameter("swim",0f);
        booth.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=skinMat});
        booth.AddChild(new DirectionalLight3D{RotationDegrees=new(-42,-35,0),LightEnergy=1.5f});
        var env=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(0,0,0,0),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("bfd8e8"),AmbientLightEnergy=.7f};
        float reach=box.Size.Length();
        var c=box.GetCenter();
        var cam=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=Math.Max(box.Size.Y*1.25f,reach*.82f),Environment=env,Near=.01f};
        booth.AddChild(cam); G.AddChild(booth);
        cam.LookAtFromPosition(c+new Vector3(.75f,.4f,-.8f)*reach*1.5f,c,Vector3.Up);
        icons[id]=booth.GetTexture(); booths.Add(booth);
    }
    public Texture2D? Icon(string id)=>icons.GetValueOrDefault(id);
    public void Finish(bool keep)
    {
        stage.QueueFree(); foreach(var b in booths) b.QueueFree();
        Who.Fig.Root.Visible=true; foreach(var b in G.Beasts) b.Fig.Root.Visible=true;
        if(!keep) D=original;
    }
    void Seat() { figure.Root.Position=ForShip?Vector3.Zero:Vector3.Up*figure.Stand; }
    void Remodel() { skin=new(D); figure.Wear(D); Seat(); }
    void Remember() { past.Add(D.Copy()); if(past.Count>60) past.RemoveAt(0); future.Clear(); }
    void Commit(Design old) { past.Add(old); if(past.Count>60) past.RemoveAt(0); future.Clear(); }

    public void Step(float dt)
    {
        time+=dt;
        figure.Animate(dt,ForShip?0:Who.Swimming||!D.HasLegs?.5f:0,ForShip?false:Who.Swimming);
        if(dirty) { Remodel(); dirty=false; }
        dist=Mathf.Lerp(dist,wantDist,Math.Min(1,dt*7));
        var cam=Who.Cam; float u=Unit;
        var look=Base+Vector3.Up*(ForShip?0:figure.Stand*u*.9f);
        var off=new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*dist*u;
        cam.Position=look+off; cam.Fov=48;
        cam.LookAt(look,Vector3.Up);
        // Décale le sujet pour laisser la place à la palette.
        cam.HOffset=0;
        Who.CamDist=dist*u;
        Who.Under=!ForShip && cam.Position.Y<Terrain.Sea(cam.Position)?1:0;
        Who.Atmosphere(1);
        Who.Env.FogDensity*=.35f; cam.Near=.02f;
    }
    Rect2 Screen=>new(Vector2.Zero,G.Hud.Size);
    Vector2 ToView(Vector2 p)=>p/G.Hud.Size*(Vector2)Who.View.Size;
    public Vector2 FromView(Vector3 world)=>Who.Cam.UnprojectPosition(world)/(Vector2)Who.View.Size*G.Hud.Size;
    Vector3 BodyToWorld(Vector3 p)=>stage.Transform*(figure.Root.Position+p);
    bool Ray(Vector2 p,out Vector3 o,out Vector3 d)
    {
        var v=ToView(p); var inv=(stage.Transform*new Transform3D(Basis.Identity,figure.Root.Position)).AffineInverse();
        o=inv*Who.Cam.ProjectRayOrigin(v); d=(inv.Basis*Who.Cam.ProjectRayNormal(v)).Normalized();
        return true;
    }

    // ---- Zones de l’interface ------------------------------------------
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
    public Rect2 Button(int i) { float w=118,x=Mid-(5*w+32)/2+i*(w+8); return new(x,G.Hud.Size.Y-60,w,42); }
    public static readonly string[] Actions={"Annuler","Rétablir","Hasard","Quitter","Éclore"};
    public Rect2 NameBox=>new(Mid-150,16,300,40);
    public Rect2 Trash=>new(Side.Position,Side.Size);

    bool OverUi(Vector2 p)=>Side.HasPoint(p) || Right.HasPoint(p) || p.Y>G.Hud.Size.Y-68 || p.Y<62;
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
            if(key is Key.Delete or Key.Backspace && Picked!=null) { Remember(); D.Parts.Remove(Picked); Picked=null; dirty=true; G.Sound.Play("swing"); }
            if(key==Key.Enter) { Close(true); return; }
            if(key==Key.Escape) { Close(false); return; }
            if(Picked!=null || Held!=null)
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
        if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { if(b.Pressed) Wheel(b.ButtonIndex==MouseButton.WheelUp?1:-1,b.ShiftPressed); return; }
        if(b.ButtonIndex is MouseButton.Right or MouseButton.Middle) { orbit=b.Pressed; return; }
        if(b.ButtonIndex!=MouseButton.Left) return;
        if(b.Pressed) Press(b.Position); else Release(b.Position);
    }
    void Resize(Part p,float k) { if(p!=Held) Remember(); float old=p.Scale; p.Scale=Mathf.Clamp(p.Scale*k,.5f,2); if(D.Cost>Budget && p.Scale>old) { p.Scale=old; Warn("Pas assez d’ADN pour l’agrandir."); } dirty=true; }
    void Turn(Part p,float a) { if(p!=Held) Remember(); p.Roll+=a; dirty=true; }
    void Warn(string s) { Tip=s; tipTime=time+2.6f; G.Sound.Play("bad"); }
    float tipTime; public string Message=>time<tipTime?Tip:"";
    void Wheel(float n,bool shift)
    {
        if(Grid.HasPoint(pointer)) { Scroll=Mathf.Clamp(Scroll-n*46,0,Math.Max(0,(Shown.Count+1)/2*122-Grid.Size.Y+8)); return; }
        if(OverUi(pointer)) return;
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
    public bool ShowBones=>Held==null;
    public IEnumerable<(Vector2 P,bool Hot)> Bones() { int hot=bone>=0?bone:BoneAt(pointer); for(int i=0;i<D.Spine.Count;i++) yield return (FromView(BodyToWorld(Joint(i))),i==hot); }
    public Vector2? PickedAt { get { if(Picked==null || Held!=null || !D.Parts.Contains(Picked)) return null; var s=Sculptor.Socket(skin,Picked); return FromView(BodyToWorld(s.Origin)); } }
    public Vector2 Pointer=>pointer;

    void Press(Vector2 p)
    {
        press=p;
        for(int i=0;i<Pages.Length;i++) if(TabBox(i).HasPoint(p)) { Tab=i; Scroll=0; G.Sound.Play("click"); return; }
        var list=Shown;
        for(int i=0;i<list.Count;i++) if(Slot(i).HasPoint(p) && Grid.HasPoint(p))
        {
            var info=list[i];
            if(!G.Known.Contains(info.Id)) { Warn($"{info.Name} : {Design.HowTo(info.Id)}."); return; }
            if(D.Parts.Count>=Design.MaxParts) { Warn("Ce corps porte déjà 20 pièces."); return; }
            if(info.Cost>Left) { Warn($"Il manque {info.Cost-Left} ADN."); return; }
            before=D.Copy(); Held=new(){Id=info.Id,U=.5f}; loose=true; Picked=null; G.Sound.Play("click"); return;
        }
        for(int i=0;i<(ForShip?3:4);i++) if(TintTab(i).HasPoint(p)) { Tint=i; return; }
        for(int i=0;i<Palette.Length;i++) if(Swatch(i).HasPoint(p)) { Remember(); if(Tint==0) D.Skin=Palette[i]; else if(Tint==1) D.Belly=Palette[i]; else if(Tint==2) D.Mark=Palette[i]; else D.Emblem=Palette[i]; figure.Paint(); G.Sound.Play("click"); return; }
        for(int i=0;i<Design.Patterns.Length;i++) if(PatternBox(i).HasPoint(p)) { Remember(); D.Pattern=i; figure.Paint(); G.Sound.Play("click"); return; }
        for(int i=0;i<Actions.Length;i++) if(Button(i).HasPoint(p)) { Do(i); return; }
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
    void Undo() { if(past.Count==0) return; future.Add(D.Copy()); D=past[^1]; past.RemoveAt(past.Count-1); Picked=null; Remodel(); }
    void Redo() { if(future.Count==0) return; past.Add(D.Copy()); D=future[^1]; future.RemoveAt(future.Count-1); Picked=null; Remodel(); }
    void Do(int i)
    {
        G.Sound.Play("click");
        if(i==0) Undo(); else if(i==1) Redo();
        else if(i==2)
        {
            Remember();
            if(ForShip) { D.Skin=Palette[G.R.Next(Palette.Length)]; D.Mark=Palette[G.R.Next(Palette.Length)]; D.Pattern=G.R.Next(6); foreach(var b in D.Spine) b.R=Mathf.Clamp(b.R*G.F(.75f,1.3f),.08f,.4f); }
            else D=Design.Dream(G.R,G.Known,Budget,G.Phase>=2 || G.Phase==1&&G.Known.Contains("patte")&&G.R.Next(2)==0,D);
            Picked=null; Remodel();
        }
        else Close(i==4);
    }
    public string Problem
    {
        get
        {
            if(D.Cost>Budget) return "Budget d’ADN dépassé";
            if(ForShip) return D.Totals.Thrust<=0?"Il faut une tuyère ou une nacelle":D.Totals.Beam<=0?"Il faut un semeur ou un anneau":"";
            if(!D.Parts.Any(p=>Design.Info(p.Id).Group==Group.Mouth)) return "Il faut une bouche";
            if(D.Totals.Sense<=0) return "Il faut un œil, une oreille ou une antenne";
            if(!Who.Swimming && !D.HasLegs) return "Il faut des pattes hors de l’eau";
            return "";
        }
    }
    void Close(bool keep)
    {
        if(keep && Problem!="") { Warn(Problem+"."); return; }
        Who.Cam.Fov=62;
        G.CloseEditor(keep);
    }
    // Utilisé par les tests pour vérifier la pose sur la peau.
    internal bool TestPlace(string id,Vector2 at) { before=D.Copy(); Held=new(){Id=id,U=.5f}; loose=true; press=at; Move(at,Vector2.Zero); bool ok=!loose; Release(at); return ok; }
    internal Vector2 TestCenter=>FromView(BodyToWorld(Joint(D.Spine.Count/2)+Vector3.Up*.05f));
    internal void TestView(float y,float p,float d) { yaw=y; pitch=p; wantDist=dist=d; }
}
