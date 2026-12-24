using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Peau lissée autour de la colonne vertébrale.
internal sealed class Profile
{
    public readonly List<Vector3> Center=new();
    public readonly List<float> Radius=new();
    readonly List<Vector3> tangent=new();
    public int Count=>Center.Count;
    public float Bottom,Front,Back;

    public Profile(Design d)
    {
        var bones=d.Spine.OrderBy(b=>b.Z).ToArray();
        int n=bones.Length;
        Vector3 At(int i)=>new(0,bones[Math.Clamp(i,0,n-1)].Y,bones[Math.Clamp(i,0,n-1)].Z);
        float Size(int i)=>bones[Math.Clamp(i,0,n-1)].R;
        static float Cat(float a,float b,float c,float e,float t)=>.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-e)*t*t+(3*b-a-3*c+e)*t*t*t);
        var line=new List<Vector3>(); var width=new List<float>();
        for(int i=0;i<n-1;i++) for(int j=0;j<7;j++)
        {
            float t=j/7f;
            Vector3 a=At(i-1),b=At(i),c=At(i+1),e=At(i+2);
            line.Add(new(0,Cat(a.Y,b.Y,c.Y,e.Y,t),Cat(a.Z,b.Z,c.Z,e.Z,t)));
            width.Add(Math.Max(.012f,Cat(Size(i-1),Size(i),Size(i+1),Size(i+2),t)));
        }
        line.Add(At(n-1)); width.Add(Size(n-1));
        Vector3 head=(line[0]-line[1]).Normalized(),tail=(line[^1]-line[^2]).Normalized();
        for(int k=0;k<5;k++)
        {
            float a=Mathf.Pi/2*(1-k/5f);
            Center.Add(line[0]+head*width[0]*Mathf.Sin(a)); Radius.Add(width[0]*Mathf.Cos(a)); tangent.Add(head);
        }
        for(int i=0;i<line.Count;i++)
        {
            Center.Add(line[i]); Radius.Add(width[i]);
            tangent.Add(i==0 ? head : i==line.Count-1 ? -tail : (line[i-1]-line[i+1]).Normalized());
        }
        for(int k=1;k<=5;k++)
        {
            float a=Mathf.Pi/2*k/5;
            Center.Add(line[^1]+tail*width[^1]*Mathf.Sin(a)); Radius.Add(width[^1]*Mathf.Cos(a)); tangent.Add(-tail);
        }
        Bottom=float.MaxValue;
        for(int i=0;i<Count;i++) Bottom=Math.Min(Bottom,Center[i].Y-Radius[i]);
        Front=Center[0].Z; Back=Center[^1].Z;
    }

    public Vector3 Point(int i,float angle,out Vector3 normal)
    {
        var forward=tangent[i];
        var up=forward.Cross(Vector3.Right).Normalized();
        if(up.Y<0) up=-up;
        var radial=Vector3.Right*Mathf.Sin(angle)+up*Mathf.Cos(angle);
        int a=Math.Max(0,i-1),b=Math.Min(Count-1,i+1);
        float run=Center[a].DistanceTo(Center[b]);
        float slope=run<1e-5f ? 0 : (Radius[b]-Radius[a])/run;
        normal=i==0 ? forward : i==Count-1 ? -forward : (radial+forward*Mathf.Clamp(slope,-6,6)).Normalized();
        return Center[i]+radial*Radius[i];
    }

    // Repère posé sur la peau : Y sort du corps, −Z suit la direction de référence.
    public Transform3D Frame(float u,float angle,bool face)
    {
        float x=Mathf.Clamp(u,0,1)*(Count-1);
        int i=Math.Min(Count-2,(int)x);
        float t=x-i;
        var p=Point(i,angle,out var n0).Lerp(Point(i+1,angle,out var n1),t);
        var n=n0.Lerp(n1,t).Normalized();
        var want=face ? Vector3.Up : tangent[i];
        var f=want-n*want.Dot(n);
        if(f.LengthSquared()<.02f) { want=face ? Vector3.Forward : Vector3.Up; f=want-n*want.Dot(n); }
        f=f.Normalized();
        return new(new Basis(n.Cross(-f).Normalized(),n,-f),p);
    }

    public bool Pick(Vector3 origin,Vector3 dir,out float u,out float angle)
    {
        const int sides=20;
        float best=float.MaxValue;
        u=angle=0;
        for(int i=0;i<Count-1;i++) for(int k=0;k<sides;k++)
        {
            float a0=Mathf.Tau*k/sides,a1=Mathf.Tau*(k+1)/sides;
            Vector3 a=Point(i,a0,out _),b=Point(i,a1,out _),c=Point(i+1,a1,out _),d=Point(i+1,a0,out _);
            foreach(var tri in new[]{(a,b,c),(a,c,d)})
            {
                var hit=Geometry3D.RayIntersectsTriangle(origin,dir,tri.Item1,tri.Item2,tri.Item3);
                if(hit.VariantType==Variant.Type.Nil) continue;
                var p=hit.AsVector3();
                float distance=origin.DistanceTo(p);
                if(distance>=best) continue;
                best=distance;
                float span=(Center[i+1]-Center[i]).LengthSquared();
                u=(i+(span<1e-8f ? .5f : Mathf.Clamp((p-Center[i]).Dot(Center[i+1]-Center[i])/span,0,1)))/(Count-1);
                var up=tangent[i].Cross(Vector3.Right).Normalized();
                if(up.Y<0) up=-up;
                var r=p-Center[i];
                angle=Mathf.Atan2(r.X,r.Dot(up));
            }
        }
        return best<float.MaxValue;
    }
}

internal static class Sculptor
{
    // Hauteur du centre du corps au-dessus du sol, en unités du plan.
    public static float Stand(Design d)
    {
        var skin=new Profile(d);
        float best=-skin.Bottom;
        foreach(var p in d.Parts)
        {
            float leg=LegLength(p);
            if(leg>0) best=Math.Max(best,-skin.Frame(p.U,p.Angle,false).Origin.Y+leg);
        }
        return best;
    }
    static float LegLength(Part p)=>p.Scale*(p.Id switch { "patte"=>.4f,"echasse"=>.72f,"sauteuse"=>.55f,"insecte"=>.42f,_=>0 });

    // Finesse des mailles : de près, pendant une retouche, et de loin (qui sert aussi à projeter l’ombre).
    public const float Fine=.035f,Quick=.05f,Coarse=.075f;
    public static ArrayMesh Build(Design d,float cell=Fine)=>Model(d,cell).Mesh();
    // Calcul pur, sans appel au moteur : il peut se faire en tâche de fond.
    public static Draft Model(Design d,float cell)
    {
        var g=new Draft(); var skin=new Profile(d); if(d.Ship) { Hull(g,skin,d); return g; }
        var flesh=new Flesh(skin); float ground=-Stand(d),middle=(skin.Front+skin.Back)*.5f; int order=0;
        foreach(var p in d.Parts)
        {
            var at=Socket(skin,p); bool leg=Design.Info(p.Id).Group==Group.Leg; float head=Mathf.Clamp(d.Spine.MinBy(b=>b.Z)!.R/.17f,.75f,1.35f);
            if(Design.Info(p.Id).Group==Group.Mouth) at.Basis*=Basis.Identity.Scaled(Vector3.One*head);
            for(int side=0;side<(p.Single?1:2);side++)
            {
                var place=side==0?at:Mirror*at; float phase=(order%2+side)%2*.5f;
                if(leg) { g.At=Transform3D.Identity; Paw(g,p,place.Origin,place.Origin.X>=0?1:-1,ground,1+phase*.98f,at.Origin.Z<middle); }
                else { g.At=place; Shape(g,p.Id,side); }
                g.At=Transform3D.Identity; g.Move=Vector2.Zero;
            }
            if(leg) Leg(flesh,p,at.Origin,ground,1+order%2*.49f,1+(order+1)%2*.49f,at.Origin.Z<middle); else Soft(flesh,p,at);
            order++;
        }
        flesh.Into(g,cell); return g;
    }
    static readonly Transform3D Mirror=new(new Basis(new(-1,0,0),new(0,1,0),new(0,0,1)),Vector3.Zero);
    // Le vaisseau garde une coque tournée, faite d’anneaux.
    static void Hull(Draft g,Profile skin,Design d)
    {
        const int sides=26; int previous=-1; g.Tint=new(1,0,1,1);
        for(int i=0;i<skin.Count;i++)
        {
            int start=g.Count; for(int k=0;k<=sides;k++) { float a=Mathf.Tau*k/sides; var p=skin.Point(i,a,out var n); g.Vertex(p,n,new(i/(float)(skin.Count-1),Mathf.Cos(a))); }
            if(previous>=0) for(int k=0;k<sides;k++) g.Cell(previous+k,previous+k+1,start+k+1,start+k); previous=start;
        }
        foreach(var p in d.Parts) { var at=Socket(skin,p); for(int side=0;side<(p.Single?1:2);side++) { g.At=side==0?at:Mirror*at; Shape(g,p.Id,side); g.At=Transform3D.Identity; g.Move=Vector2.Zero; } }
    }

    static bool Face(string id)=>Design.Info(id).Group is Group.Mouth or Group.Eye;
    public static Transform3D Socket(Profile skin,Part p)
    {
        float angle=p.Single ? (Mathf.Cos(p.Angle)>=0 || p.U is <.02f or >.98f ? 0 : Mathf.Pi) : p.Angle;
        var at=skin.Frame(p.U,angle,Face(p.Id));
        return at with { Basis=at.Basis*new Basis(Vector3.Up,p.Roll)*Basis.Identity.Scaled(Vector3.One*p.Scale) };
    }

    // ---- Chair : ce qui se fond dans le corps ---------------------------------------
    // Pattes : la cuisse naît dans le tronc. À l’avant le coude plie vers l’arrière, à l’arrière le genou plie vers l’avant.
    static (Vector3 Knee,Vector3 Ankle,Vector3 Foot) Bones(string id,float s,Vector3 hip,int side,float ground,bool front)
    {
        float drop=hip.Y-ground; Vector3 J(float x,float y,float z)=>new(hip.X+side*x*s,y,hip.Z+z*s);
        return id switch {
            "echasse"=>(J(.05f,hip.Y-drop*.36f,front?.1f:-.15f),J(.06f,ground+drop*.24f,front?-.05f:.12f),J(.06f,ground+.035f*s,front?-.06f:.0f)),
            "sauteuse"=>(J(.09f,hip.Y-drop*.34f,-.2f),J(.1f,ground+drop*.24f,.17f),J(.1f,ground+.04f*s,.02f)),
            _=>(J(.05f,hip.Y-drop*.46f,front?.06f:-.08f),J(.05f,ground+drop*.2f,front?.0f:.06f),J(.05f,ground+.055f*s,-.03f)) };
    }
    static void Leg(Flesh f,Part p,Vector3 hip,float ground,float right,float left,bool front)
    {
        if(p.Id=="insecte") { f.Add(p.U,.07f).Cone(hip*new Vector3(.8f,1,1),hip+new Vector3(.03f,.02f,0),.06f*p.Scale,.045f*p.Scale); return; }
        float s=p.Scale; var (knee,ankle,foot)=Bones(p.Id,s,hip,1,ground,front); var root=new Vector3(Math.Max(.03f,hip.X*.62f),hip.Y+.05f*s,hip.Z); var l=f.Add(p.U,.11f,right,left);
        if(p.Id=="echasse") l.Cone(root,knee,.135f*s,.062f*s,0,.4f).Cone(knee,ankle,.06f*s,.036f*s,.4f,.88f).Cone(ankle,foot,.036f*s,.036f*s,.88f,1).Cone(foot,foot+new Vector3(0,-.004f,-.05f)*s,.036f*s,.03f*s,1,1);
        else if(p.Id=="sauteuse") l.Cone(root,knee,.19f*s,.105f*s,0,.4f).Cone(knee,ankle,.095f*s,.048f*s,.4f,.88f).Cone(ankle,foot,.046f*s,.046f*s,.88f,1).Cone(foot,foot+new Vector3(0,-.006f,-.2f)*s,.05f*s,.042f*s,1,1);
        else l.Cone(root,knee,.15f*s,.098f*s,0,.45f).Cone(knee,ankle,.094f*s,.066f*s,.45f,.88f).Cone(ankle,foot,.066f*s,.07f*s,.88f,1).Cone(foot,foot+new Vector3(0,-.012f,-.075f)*s,.07f*s,.052f*s,1,1);
    }
    static void Soft(Flesh f,Part p,Transform3D at)
    {
        float s=at.Basis.Y.Length(); Vector3 O(float x,float y,float z)=>at*new Vector3(x,y,z); var flat=(at.Basis.Z).Normalized(); float left(float right)=>right;
        Flesh.Limb L(float blend,float kind=0)=>f.Add(p.U,blend*s,kind,left(kind));
        void Hump(float r,float blend) => L(blend).Cone(O(0,-r*.6f,0),O(0,r*.35f,0),r*s,r*.7f*s);
        switch(p.Id)
        {
            case "machoire": case "crocs": case "broyeur":
            {
                float w=p.Id=="crocs"?1.16f:p.Id=="broyeur"?1.22f:1,l=p.Id=="broyeur"?.85f:p.Id=="crocs"?1.25f:1;
                L(.12f).Cone(O(0,-.1f,-.03f),O(0,.1f*l,-.026f),.135f*w*s,.086f*w*s).Cone(O(0,.1f*l,-.026f),O(0,.15f*l,-.02f),.086f*w*s,.07f*w*s);
                L(.05f,7).Cone(O(0,-.07f,.07f),O(0,.12f*l,.062f),(p.Id=="broyeur"?.115f:.08f)*w*s,(p.Id=="broyeur"?.09f:.052f)*w*s,0,-.55f);
                f.Cut(O(0,.03f,.034f),O(0,.3f*l,.03f),.085f*w*s,.12f*w*s,flat,6); break;
            }
            case "trompe": L(.1f).Cone(O(0,-.06f,-.01f),O(0,.08f,.014f),.115f*s,.076f*s).Cone(O(0,.08f,.014f),O(0,.17f,.05f),.076f*s,.07f*s); f.Cut(O(0,.17f,.05f),O(0,.3f,.11f),.03f*s,.055f*s,flat,1); break;
            case "bec": L(.09f).Cone(O(0,-.08f,-.005f),O(0,.05f,0),.125f*s,.088f*s); break;
            case "oeil": case "felin": Lid(.088f,.03f); break; case "oeilnuit": Lid(.108f,.03f); break;
            case "pedoncule": L(.06f,9).Cone(O(0,-.04f,0),O(0,.12f,-.012f),.055f*s,.034f*s,0,.3f).Cone(O(0,.12f,-.012f),O(0,.25f,.01f),.034f*s,.066f*s,.3f,.5f); break;
            case "flagelle": L(.07f,5).Cone(O(0,-.06f,0),O(0,.2f,0),.07f*s,.046f*s,0,.35f).Cone(O(0,.2f,0),O(0,.52f,0),.046f*s,.03f*s,.35f,.95f); break;
            case "caudale": L(.07f,5).Cone(O(0,-.06f,0),O(0,.15f,0),.07f*s,.036f*s,0,.3f); break;
            case "massue": L(.07f,5).Cone(O(0,-.06f,0),O(0,.2f,0),.075f*s,.05f*s,0,.6f).Cone(O(0,.24f,0),O(0,.29f,0),.12f*s,.11f*s,.6f,.6f); break;
            case "dard": L(.07f,5).Cone(O(0,-.06f,0),O(0,.17f,-.02f),.066f*s,.046f*s,0,.4f).Cone(O(0,.17f,-.02f),O(0,.33f,-.13f),.046f*s,.05f*s,.4f,.7f); break;
            case "balancier": L(.08f,5).Cone(O(0,-.06f,0),O(0,.25f,0),.09f*s,.062f*s,0,.3f).Cone(O(0,.25f,0),O(0,.56f,-.06f),.062f*s,.046f*s,.3f,.6f).Cone(O(0,.56f,-.06f),O(0,.8f,-.17f),.046f*s,.062f*s,.6f,.8f); break;
            case "pince": case "main": case "griffe": case "mainhabile": case "pelle":
            {
                float k=p.Id=="pelle"?1.45f:1; var (elbow,wrist)=Joints(p.Id);
                L(.09f,10).Cone(O(0,-.07f,0),O(elbow.X,elbow.Y,elbow.Z),.088f*k*s,.052f*k*s,0,.5f).Cone(O(elbow.X,elbow.Y,elbow.Z),O(wrist.X,wrist.Y,wrist.Z),.056f*k*s,.04f*k*s,.5f,1).Cone(O(wrist.X,wrist.Y,wrist.Z),O(wrist.X,wrist.Y+.035f,wrist.Z-.03f),.05f*k*s,.05f*k*s,1,1); break;
            }
            case "aile": L(.08f,4).Cone(O(0,-.05f,-.04f),O(0,.3f,-.16f),.07f*s,.03f*s,0,.65f); break;
            case "voilure": L(.09f,4).Cone(O(0,-.05f,-.06f),O(0,.45f,-.3f),.085f*s,.036f*s,0,.95f); break;
            case "nageoire": L(.06f,3).Cone(O(0,-.03f,-.05f),O(0,.09f,.05f),.05f*s,.03f*s,0,.25f); break;
            case "voile": Hump(.05f,.08f); break;
            case "corne": Hump(.075f,.07f); break; case "epine": Hump(.055f,.06f); break; case "plaque": Hump(.09f,.08f); break;
            case "antenne": case "lanterne": Hump(.034f,.05f); break; case "plume": case "crete": Hump(.05f,.07f); break; case "oreille": L(.06f).Cone(O(0,-.03f,.01f),O(0,.1f,.0f),.06f*s,.04f*s); break;
            case "glande": Hump(.12f,.09f); break; case "prisme": Hump(.07f,.07f); break;
        }
        // L’orbite entoure l’œil : il est posé dans la tête, pas dessus.
        void Lid(float r,float up) { var hub=O(0,up,0)-at.Basis.Y.Normalized()*r*.34f*s+new Vector3(0,.05f,.42f)*r*s; L(.075f).Cone(O(0,-r*.55f,0),hub,r*1.12f*s,r*1.08f*s); }
    }
    static (Vector3 Elbow,Vector3 Wrist) Joints(string id)=>id switch { "mainhabile"=>(V(0,.23f,.11f),V(0,.4f,-.12f)),"pelle"=>(V(0,.14f,.06f),V(0,.25f,-.06f)),_=>(V(0,.2f,.09f),V(0,.33f,-.1f)) };

    // ---- Pièces dures ou fines : griffes, dents, yeux, voiles -------------------------------
    static void Paw(Draft g,Part p,Vector3 hip,int side,float ground,float kind,bool front)
    {
        float s=p.Scale; var (_,_,foot)=Bones(p.Id,s,hip,side,ground,front); g.Move=new(kind,1);
        if(p.Id=="insecte")
        {
            g.Tint=Draft.Flat("3b2f45"); Vector3 knee=new(hip.X+side*.24f*s,hip.Y+.12f*s,hip.Z),heel=new(hip.X+side*.36f*s,ground+(hip.Y-ground)*.28f,hip.Z-.01f*s),tip=new(hip.X+side*.4f*s,ground,hip.Z-.04f*s);
            g.Tube(new[]{hip+new Vector3(side*.01f,.01f,0),knee},new[]{.042f*s,.032f*s},9,kind,0,.3f); g.Move=new(kind,.3f); g.Ball(knee,Vector3.One*.04f*s,9); g.Tube(new[]{knee,heel},new[]{.034f*s,.022f*s},9,kind,.3f,.8f); g.Move=new(kind,.8f); g.Ball(heel,Vector3.One*.026f*s,8); g.Tube(new[]{heel,tip},new[]{.021f*s,.005f*s},8,kind,.8f,1);
            return;
        }
        g.Tint=Draft.Flat("40353f"); var toe=foot+new Vector3(0,-.012f,p.Id switch { "sauteuse"=>-.2f,"echasse"=>-.05f,_=>-.075f })*s; float wide=p.Id=="echasse"?.034f:.036f,length=p.Id=="echasse"?.12f:.055f,thick=p.Id=="echasse"?.02f:.022f;
        for(int i=-1;i<=1;i++) g.Tube(new[]{toe+new Vector3(i*wide,.004f,-.02f)*s,toe+new Vector3(i*wide*1.5f,.008f,-.02f-length*.6f)*s,toe+new Vector3(i*wide*1.7f,-.022f,-.02f-length)*s},new[]{thick*s,thick*.75f*s,.003f*s},7,kind,1,1);
        if(p.Id=="echasse") g.Tube(new[]{foot,foot+new Vector3(0,-.014f,.1f)*s},new[]{.022f*s,.005f*s},6,kind,1,1);
    }

    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    static void Shape(Draft g,string id,int side)
    {
        g.Move=Vector2.Zero; var film=Draft.Flat("ffffff") with { A=.25f }; var horn=Draft.Flat("eadbbd"); var claw=Draft.Flat("40353f");
        void Fingers(int n,float spread,float length,float r,Color c) { var (_,w)=Joints(id); g.Tint=c; for(int i=0;i<n;i++) { float t=n==1?0:i/(n-1f)*2-1; g.Tube(new[]{w+V(t*spread*.55f,.05f,-.04f),w+V(t*spread,.05f+length*.55f,-.05f-length*.35f),w+V(t*spread*.95f,.05f+length*.62f,-.05f-length)},new[]{r,r*.82f,c.A>.5f?r*.6f:r*.1f},7,10,1,1); } }
        switch(id)
        {
            case "trompe":
                g.Tint=film; for(int i=0;i<6;i++) { float a=Mathf.Tau*(i+.5f)/6; var r=V(Mathf.Cos(a),0,Mathf.Sin(a)); g.Tube(new[]{r*.055f+V(0,.2f,.055f),r*.085f+V(0,.25f,.075f),r*.07f+V(0,.29f,.09f)},new[]{.014f,.011f,.004f},6,9,.2f,.8f); }
                break;
            case "machoire": case "crocs":
            {
                bool big=id=="crocs"; float w=big?1.16f:1,l=big?1.25f:1; g.Tint=Draft.Flat("fffbe8"); int n=big?7:5;
                for(int j=-1;j<=1;j+=2) for(int i=0;i<n;i++) { float t=i/(n-1f)*2-1,a=t*1.15f; g.Move=new(7,j>0?-.42f:0); var root=V(Mathf.Sin(a)*.074f*w,.055f*l+Mathf.Cos(a)*.105f*l,j<0?.012f:.058f); float h=(big&&Math.Abs(Math.Abs(t)-.66f)<.1f?.085f:big?.05f:.036f); if(h>.06f) g.Tube(new[]{root+V(0,0,j*.01f),root+V(0,.008f,-j*h*.5f),root+V(0,.0f,-j*h)},new[]{.018f,.014f,.002f},7,7,j>0?-.42f:0,j>0?-.42f:0); else g.Ball(root+V(0,0,-j*h*.35f),V(.0135f*w,.011f,h*.62f),7); }
                g.Move=new(7,-.4f); g.Tint=Draft.Flat("d9596f"); g.Ball(V(0,.09f*l,.052f),V(.045f*w,.08f*l,.014f),10); g.Move=Vector2.Zero; Nostrils(g,.036f*w,.165f*l,-.06f*w); break;
            }
            case "broyeur": g.Tint=horn; for(int j=-1;j<=1;j+=2) for(int i=-2;i<=2;i++) { g.Move=new(7,j>0?-.42f:0); g.Ball(V(i*.036f,.135f-.018f*i*i,j<0?.018f:.052f),V(.021f,.02f,.024f),8); } g.Move=Vector2.Zero; Nostrils(g,.045f,.145f,-.07f); break;
            case "bec":
                for(int j=-1;j<=1;j+=2) { g.Tint=Draft.Flat(j<0?"f2a83e":"d98a2c"); g.Tube(new[]{V(0,-.02f,j*.03f),V(0,.1f,j*.034f),V(0,j<0?.2f:.16f,j<0?-.002f:.03f),V(0,j<0?.25f:.2f,j<0?.055f:.028f)},new[]{.088f,.068f,.036f,.005f},12,7,j>0?-.05f:0,j>0?-.5f:0); } Nostrils(g,.03f,.1f,-.09f); break;
            case "oeil": Globe(g,.03f,.088f,"9a6432",false); break; case "felin": Globe(g,.03f,.088f,"f2b52e",true); break; case "oeilnuit": Globe(g,.03f,.108f,"a8f05a",true); break;
            case "pedoncule": g.Move=new(9,.5f); Globe(g,.29f,.078f,"3f8fae",false); break;
            case "caudale": g.Tint=film; g.Sheet(new[]{V(0,.05f,-.03f),V(0,.09f,-.015f),V(0,.12f,0),V(0,.09f,.015f),V(0,.05f,.03f)},new[]{V(0,.5f,-.36f),V(0,.39f,-.2f),V(0,.27f,0),V(0,.39f,.2f),V(0,.5f,.36f)},5,1,5); break;
            case "nageoire": g.Tint=film; g.Sheet(new[]{V(0,-.02f,-.1f),V(0,.0f,-.03f),V(0,.0f,.04f),V(0,-.02f,.1f)},new[]{V(0,.2f,-.02f),V(0,.34f,.1f),V(0,.3f,.24f),V(0,.13f,.26f)},3,1,5); break;
            case "voile": g.Tint=film; g.Sheet(new[]{V(0,-.04f,-.24f),V(0,-.03f,-.12f),V(0,-.03f,.0f),V(0,-.03f,.13f),V(0,-.04f,.26f)},new[]{V(0,.08f,-.21f),V(0,.28f,-.04f),V(0,.33f,.11f),V(0,.24f,.25f),V(0,.05f,.35f)},9,.35f,4); break;
            case "main": Fingers(3,.045f,.12f,.019f,Draft.Skin); { var w=Joints(id).Wrist; g.Tube(new[]{w+V(.03f,.0f,-.03f),w+V(.085f,.03f,-.08f)},new[]{.019f,.013f},7,10,1,1); } break;
            case "mainhabile": Fingers(4,.056f,.16f,.016f,Draft.Skin); { var w=Joints(id).Wrist; g.Tube(new[]{w+V(.035f,.0f,-.02f),w+V(.09f,.02f,-.06f),w+V(.1f,.05f,-.12f)},new[]{.018f,.015f,.01f},7,10,1,1); g.Tint=film; g.Move=new(10,1); g.Tube(new[]{w+V(0,-.05f,.025f),w+V(0,-.02f,.01f)},new[]{.05f,.05f},12,10,.95f,1); } break;
            case "griffe": Fingers(3,.06f,.2f,.023f,horn); break;
            case "pelle": Fingers(5,.11f,.22f,.03f,horn); break;
            case "pince": { var w=Joints(id).Wrist; g.Move=new(10,1); g.Tint=film; g.Ball(w+V(0,.05f,-.04f),V(.068f,.085f,.074f),14); for(int j=-1;j<=1;j+=2) g.Tube(new[]{w+V(j*.045f,.09f,-.06f),w+V(j*.095f,.19f,-.12f),w+V(j*.02f,.29f,-.18f)},new[]{.044f,.036f,.004f},9,10,1,1); break; }
            case "aile": g.Tint=film; g.Tube(new[]{V(0,.28f,-.155f),V(0,.62f,-.02f)},new[]{.026f,.006f},7,4,.6f,1.4f); g.Sheet(new[]{V(0,0,-.05f),V(0,.15f,-.12f),V(0,.3f,-.16f),V(0,.46f,-.1f),V(0,.62f,-.02f)},new[]{V(0,.03f,.26f),V(0,.14f,.35f),V(0,.3f,.3f),V(0,.47f,.25f),V(0,.64f,.12f)},4,1.4f,5); break;
            case "voilure": g.Tint=film; g.Tube(new[]{V(0,.43f,-.295f),V(0,.98f,-.1f)},new[]{.034f,.007f},7,4,.9f,2); g.Sheet(new[]{V(0,0,-.08f),V(0,.22f,-.2f),V(0,.45f,-.3f),V(0,.72f,-.22f),V(0,.98f,-.1f)},new[]{V(0,.03f,.36f),V(0,.2f,.5f),V(0,.46f,.46f),V(0,.74f,.35f),V(0,1.02f,.12f)},4,2,6); break;
            case "epine": g.Tint=horn; g.Tube(new[]{V(0,-.0f,0),V(0,.12f,.02f),V(0,.24f,.09f)},new[]{.042f,.028f,.002f},10); break;
            case "corne": g.Tint=horn; g.Tube(new[]{V(0,0,0),V(0,.13f,.035f),V(0,.26f,-.03f),V(0,.36f,-.19f)},new[]{.054f,.045f,.029f,.002f},11); break;
            case "plaque": g.Tint=film; for(int i=0;i<3;i++) { float z=-.09f+i*.09f; g.Ball(V(0,.03f+.012f*i,z),V(.15f-.02f*Math.Abs(i-1),.055f,.085f),14,new Basis(Vector3.Right,-.35f)); } g.Tint=horn; g.Tube(new[]{V(0,.075f,.05f),V(0,.15f,.11f)},new[]{.032f,.003f},8); break;
            case "massue": g.Tint=horn; g.Move=new(5,.6f); for(int i=0;i<7;i++) { float a=Mathf.Tau*i/7; var r=V(Mathf.Cos(a),0,Mathf.Sin(a)); g.Tube(new[]{r*.09f+V(0,.265f,0),r*.2f+V(0,.29f,0)},new[]{.034f,.002f},8,5,.6f,.6f); } break;
            case "antenne": g.Tint=Draft.Skin; g.Tube(new[]{V(0,.0f,0),V(0,.18f,-.05f),V(0,.34f,-.16f)},new[]{.021f,.013f,.009f},7,9,0,1); g.Tint=film; g.Move=new(9,1); g.Ball(V(0,.35f,-.17f),V(.034f,.034f,.034f),10); break;
            case "plume":
                for(int i=-2;i<=2;i++) { g.Tint=i%2==0?film:Draft.Flat("ffe27a"); float a=i*.34f; var dir=V(Mathf.Sin(a),Mathf.Cos(a),0); var w=V(Mathf.Cos(a),-Mathf.Sin(a),0)*.05f; g.Sheet(new[]{V(0,.0f,0),dir*.14f-w*.7f,dir*.27f-w,dir*.38f-w*.5f},new[]{V(0,.0f,.01f),dir*.14f+w*.7f,dir*.27f+w,dir*.44f+V(0,0,.05f)},9,.6f,3); } break;
            case "crete":
                for(int i=0;i<6;i++) { float t=i/5f,h=.16f+.2f*Mathf.Sin(t*2.6f+.35f); g.Tint=i%2==0?film:Draft.Skin; g.Tube(new[]{V(0,0,-.17f+t*.34f),V(0,h*.6f,-.15f+t*.38f),V(0,h,-.06f+t*.44f)},new[]{.044f,.046f,.008f},9,9,0,.5f); } break;
            case "lanterne": g.Tint=Draft.Skin; g.Tube(new[]{V(0,.0f,0),V(0,.2f,-.03f),V(0,.26f,-.2f)},new[]{.024f,.015f,.01f},7,9,0,1); g.Tint=Draft.Glow("9dfff0"); g.Move=new(9,1); g.Ball(V(0,.23f,-.24f),V(.05f,.05f,.05f),12); break;
            case "oreille": g.Tint=Draft.Skin; g.Sheet(new[]{V(-.055f,-.0f,.03f),V(-.03f,.0f,.005f),V(0,.0f,-.005f),V(.03f,.0f,.005f),V(.055f,-.0f,.03f)},new[]{V(-.1f,.26f,-.03f),V(-.065f,.4f,.01f),V(0,.48f,.035f),V(.065f,.4f,.01f),V(.1f,.26f,-.03f)},9,.5f,5); g.Tint=Draft.Flat("f0a0aa"); g.Sheet(new[]{V(-.03f,.03f,.0f),V(0,.03f,-.02f),V(.03f,.03f,.0f)},new[]{V(-.06f,.27f,-.045f),V(0,.39f,.005f),V(.06f,.27f,-.045f)},9,.5f,3); break;
            case "ouies": for(int i=0;i<3;i++) { g.Tint=i%2==0?film:Draft.Flat("e8607e"); g.Sheet(new[]{V(-.1f,-.01f,-.08f+i*.075f),V(-.05f,.008f,-.09f+i*.075f),V(0,.014f,-.093f+i*.075f),V(.05f,.008f,-.09f+i*.075f),V(.1f,-.01f,-.08f+i*.075f)},new[]{V(-.11f,.05f,-.02f+i*.075f),V(-.06f,.1f,.0f+i*.075f),V(0,.125f,.0f+i*.075f),V(.06f,.1f,.0f+i*.075f),V(.11f,.05f,-.02f+i*.075f)},9,.5f,3); } break;
            case "toison": for(int i=0;i<26;i++) { float a=i*2.4f,d=.05f*Mathf.Sqrt(i); var p=V(Mathf.Cos(a)*d,-.02f,Mathf.Sin(a)*d); g.Tint=i%3==0?film:Draft.Skin; g.Tube(new[]{p,p+V(p.X*.25f,.055f,.03f+p.Z*.2f),p+V(p.X*.5f,.075f+.02f*(i%3),.1f+p.Z*.45f)},new[]{.036f,.026f,.002f},6,9,0,.22f); } break;
            case "prisme": for(int i=0;i<4;i++) { float a=i*1.6f; g.Tint=i%2==0?Draft.Glow("b9a0ff"):Draft.Flat("d6ccff"); g.Tube(new[]{V(Mathf.Cos(a)*.03f*i,0,Mathf.Sin(a)*.03f*i),V(Mathf.Cos(a)*.08f*i,.32f-.045f*i,Mathf.Sin(a)*.08f*i)},new[]{.045f,.004f},5); } break;
            case "dard": g.Tint=Draft.Glow("a6f04a"); g.Move=new(5,.7f); g.Ball(V(0,.36f,-.16f),V(.072f,.068f,.076f),12); g.Tint=claw; g.Tube(new[]{V(0,.36f,-.2f),V(0,.3f,-.32f),V(0,.2f,-.38f)},new[]{.035f,.022f,.002f},8,5,.7f,.7f); break;
            case "balancier": g.Tint=film; g.Move=new(5,.8f); g.Ball(V(0,.83f,-.185f),V(.072f,.08f,.072f),12); break;
            case "glande": g.Tint=Draft.Glow("ff7a2a"); g.Ball(V(0,.05f,0),V(.088f,.06f,.105f),14); g.Tint=Draft.Glow("ffd35a"); g.Ball(V(0,.085f,-.02f),V(.04f,.035f,.05f),10); break;
            case "feuilles": for(int i=0;i<7;i++) { float a=i*.9f,l=.16f+.05f*(i%3); var d=V(Mathf.Cos(a),0,Mathf.Sin(a)); var w=V(-d.Z,0,d.X)*.055f; g.Tint=Draft.Flat(i%2==0?"6fb84a":"8fd05c"); g.Sheet(new[]{V(0,0,0),d*l*.5f+V(0,.09f,0)-w,d*l+V(0,.13f,0)-w*.8f,d*l*1.4f+V(0,.12f,0)},new[]{V(0,.005f,0),d*l*.5f+V(0,.09f,0)+w,d*l+V(0,.13f,0)+w*.8f,d*l*1.45f+V(0,.12f,0)},9,.4f,2); } break;
            // Pièces de vaisseau
            case "cockpit":
                g.Tint=Draft.Flat("33475c"); g.Ball(V(0,0,0),V(.17f,.05f,.24f),14);
                g.Tint=Draft.Glow("7fe3ff"); g.Ball(V(0,.03f,-.02f),V(.14f,.12f,.2f),16);
                break;
            case "hublot":
                g.Tint=Draft.Flat("d8dee6"); g.Ball(V(0,0,0),V(.065f,.025f,.065f),12);
                g.Tint=Draft.Glow("ffe7a3"); g.Ball(V(0,.012f,0),V(.045f,.025f,.045f),12);
                break;
            case "bouclier":
                g.Tint=Draft.Flat("ffffff") with { A=.25f }; g.Ball(V(0,.01f,0),V(.2f,.055f,.26f),6);
                g.Tint=Draft.Flat("45505e"); g.Ball(V(0,.03f,0),V(.12f,.05f,.17f),6);
                break;
            case "soute":
                g.Tint=Draft.Flat("e4e0d2"); g.Tube(new[]{V(0,.07f,-.2f),V(0,.07f,.2f)},new[]{.1f,.1f},12);
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                foreach(float z in new[]{-.12f,.12f}) g.Tube(new[]{V(0,.07f,z-.02f),V(0,.07f,z+.02f)},new[]{.106f,.106f},12);
                break;
            case "tuyere":
                g.Tint=Draft.Flat("4b5563"); g.Tube(new[]{V(0,-.05f,0),V(0,.08f,0),V(0,.2f,0)},new[]{.1f,.08f,.13f},14);
                g.Tint=Draft.Glow("ffb36b"); g.Ball(V(0,.27f,0),V(.105f,.085f,.105f),14);
                break;
            case "nacelle":
                g.Tint=Draft.Flat("5a6472"); g.Tube(new[]{V(0,-.02f,0),V(0,.2f,.03f)},new[]{.05f,.04f},8);
                g.Tint=Draft.Flat("ffffff") with { A=.25f }; g.Tube(new[]{V(0,.24f,-.22f),V(0,.24f,.05f),V(0,.24f,.22f)},new[]{.05f,.095f,.07f},12);
                g.Tint=Draft.Glow("8be9ff"); g.Ball(V(0,.24f,.28f),V(.065f,.065f,.05f),12);
                break;
            case "ailev":
            case "aileron":
            {
                float k=id=="ailev"?1:.55f;
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                for(int j=-1;j<=1;j+=2)
                    g.Sheet(new[]{V(j*.012f,-.03f,-.24f)*k,V(j*.02f,-.03f,0)*k,V(j*.012f,-.03f,.2f)*k},new[]{V(0,.55f,.12f)*k,V(0,.56f,.2f)*k,V(0,.52f,.28f)*k},0,0,3);
                break;
            }
            case "canon":
                g.Tint=Draft.Flat("3f4a57"); g.Ball(V(0,.03f,0),V(.07f,.07f,.09f),10);
                g.Tube(new[]{V(0,.06f,0),V(0,.06f,-.26f)},new[]{.03f,.026f},8);
                g.Tint=Draft.Glow("ff6f6f"); g.Ball(V(0,.06f,-.29f),V(.026f,.026f,.026f),8);
                break;
            case "semeur":
                g.Tint=Draft.Flat("46505c"); g.Tube(new[]{V(0,-.02f,0),V(0,.09f,0)},new[]{.09f,.06f},12);
                g.Tint=Draft.Glow("9cff8a"); g.Ball(V(0,.13f,0),V(.06f,.06f,.06f),12);
                break;
            case "parabole":
                g.Tint=Draft.Flat("d9dee4"); g.Tube(new[]{V(0,-.02f,0),V(0,.12f,0)},new[]{.02f,.02f},6);
                g.Ball(V(0,.16f,0),V(.15f,.03f,.15f),14);
                g.Tint=Draft.Glow("ffd97a"); g.Ball(V(0,.24f,0),V(.022f,.022f,.022f),8);
                break;
            case "anneau":
            {
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                var ring=new Vector3[13]; var w=new float[13];
                for(int i=0;i<13;i++) { float a=Mathf.Tau*i/12; ring[i]=V(Mathf.Cos(a)*.5f,-.2f+Mathf.Sin(a)*.5f,0); w[i]=.035f; }
                g.Tube(ring,w,8);
                break;
            }
        }
    }

    static void Nostrils(Draft g,float x,float y,float z) { g.Tint=Draft.Flat("241822"); for(int i=-1;i<=1;i+=2) g.Ball(V(i*x,y,z),V(.011f,.012f,.014f),7); }
    // L’œil regarde vers l’extérieur et un peu vers l’avant.
    static void Globe(Draft g,float y,float r,string iris,bool slit) { var o=g.At.Basis.Y.Normalized(); g.Globe(V(0,y,0),r,V(o.X,o.Y*.55f,o.Z*.5f-.38f),Vector3.Up,new Color(iris),slit); }

    // Vignette d’une pièce seule pour la palette.
    static readonly Dictionary<string,ArrayMesh> samples=new();
    public static ArrayMesh Sample(string id)=>samples.TryGetValue(id,out var m)?m:samples[id]=Solo(id);
    static ArrayMesh Solo(string id)
    {
        var g=new Draft(); if(Design.Info(id).Group is Group.Hull or Group.Drive or Group.Tool) { Shape(g,id,0); return g.Mesh(); }
        var p=new Part{Id=id,U=.5f,Angle=1.4f}; var stub=new Design{Spine={new(){Z=-.02f,R=.045f},new(){Z=0,R=.05f},new(){Z=.02f,R=.045f}}}; var flesh=new Flesh(new Profile(stub));
        if(Design.Info(id).Group==Group.Leg) { var hip=V(.04f,.12f,0); Leg(flesh,p,hip,-.42f,1,1,false); Paw(g,p,hip,1,-.42f,1,false); Paw(g,p,hip with { X=-hip.X },-1,-.42f,1,false); }
        else { Shape(g,id,0); Soft(flesh,p,Transform3D.Identity); }
        flesh.Into(g,.022f); return g.Mesh();
    }
}
