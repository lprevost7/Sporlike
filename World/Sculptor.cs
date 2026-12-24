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

    public static ArrayMesh Build(Design d,Part? skip=null)
    {
        var g=new Draft();
        var skin=new Profile(d);
        const int sides=22;
        int previous=-1;
        g.Tint=new Color(1,1,1,1);
        for(int i=0;i<skin.Count;i++)
        {
            int start=g.Count;
            for(int k=0;k<=sides;k++)
            {
                float a=Mathf.Tau*k/sides;
                var p=skin.Point(i,a,out var n);
                g.Vertex(p,n,new(i/(float)(skin.Count-1),Mathf.Cos(a)));
            }
            if(previous>=0) for(int k=0;k<sides;k++) g.Cell(previous+k,previous+k+1,start+k+1,start+k);
            previous=start;
        }
        float ground=-Stand(d);
        int order=0;
        foreach(var part in d.Parts)
        {
            if(part==skip) continue;
            Attach(g,skin,part,ground,order++);
        }
        return g.Mesh();
    }

    static bool Face(string id)=>Design.Info(id).Group is Group.Mouth or Group.Eye;
    public static Transform3D Socket(Profile skin,Part p)
    {
        float angle=p.Single ? (Mathf.Cos(p.Angle)>=0 || p.U is <.02f or >.98f ? 0 : Mathf.Pi) : p.Angle;
        var at=skin.Frame(p.U,angle,Face(p.Id));
        return at with { Basis=at.Basis*new Basis(Vector3.Up,p.Roll)*Basis.Identity.Scaled(Vector3.One*p.Scale) };
    }

    static void Attach(Draft g,Profile skin,Part p,float ground,int order)
    {
        var at=Socket(skin,p);
        var mirror=new Transform3D(new Basis(new(-1,0,0),new(0,1,0),new(0,0,1)),Vector3.Zero);
        for(int side=0;side<(p.Single?1:2);side++)
        {
            var place=side==0 ? at : mirror*at;
            if(Design.Info(p.Id).Group==Group.Leg)
            {
                g.At=Transform3D.Identity;
                Leg(g,p,place.Origin,place.Origin.X>=0?1:-1,ground,(order%2+side)%2*.5f);
            }
            else { g.At=place; Shape(g,p.Id,side); }
            g.At=Transform3D.Identity; g.Move=Vector2.Zero;
        }
    }

    static void Leg(Draft g,Part p,Vector3 hip,int side,float ground,float phase)
    {
        float s=p.Scale,kind=1+phase*.98f;
        g.Tint=Draft.Skin;
        float drop=hip.Y-ground;
        switch(p.Id)
        {
            case "patte":
            {
                Vector3 foot=new(hip.X+side*.05f*s,ground+.045f*s,hip.Z-.02f);
                g.Tube(new[]{new Vector3(hip.X*.75f,hip.Y+.03f*s,hip.Z),new(hip.X+side*.05f*s,hip.Y-drop*.5f,hip.Z-.05f*s),foot},new[]{.12f*s,.085f*s,.07f*s},10,kind,0,1);
                g.Move=new(kind,1);
                g.Ball(foot+new Vector3(0,-.01f*s,-.05f*s),new Vector3(.085f,.045f,.12f)*s,10);
                g.Tint=Draft.Flat("fff3dc");
                for(int i=-1;i<=1;i++) g.Ball(foot+new Vector3(i*.05f,-.02f,-.155f)*s,new Vector3(.022f,.022f,.035f)*s,6);
                break;
            }
            case "echasse":
            {
                Vector3 knee=new(hip.X+side*.06f*s,hip.Y-drop*.38f,hip.Z-.16f*s),ankle=new(hip.X+side*.07f*s,ground+drop*.24f,hip.Z+.12f*s),foot=new(hip.X+side*.07f*s,ground+.03f*s,hip.Z-.02f*s);
                g.Tube(new[]{new Vector3(hip.X*.75f,hip.Y+.03f*s,hip.Z),knee,ankle,foot},new[]{.12f*s,.06f*s,.034f*s,.03f*s},9,kind,0,1);
                g.Tint=Draft.Flat("3a3340"); g.Move=new(kind,1);
                for(int i=-1;i<=1;i++) g.Tube(new[]{foot,foot+new Vector3(i*.09f,-.015f,-.15f)*s},new[]{.026f*s,.008f*s},6,kind,1,1);
                g.Tube(new[]{foot,foot+new Vector3(0,-.01f,.1f)*s},new[]{.024f*s,.008f*s},6,kind,1,1);
                break;
            }
            case "sauteuse":
            {
                Vector3 knee=new(hip.X+side*.09f*s,hip.Y-drop*.3f,hip.Z-.2f*s),ankle=new(hip.X+side*.09f*s,ground+drop*.2f,hip.Z+.2f*s),foot=new(hip.X+side*.09f*s,ground+.035f*s,hip.Z+.06f*s);
                g.Tube(new[]{new Vector3(hip.X*.7f,hip.Y+.03f*s,hip.Z),knee,ankle,foot},new[]{.17f*s,.1f*s,.045f*s,.045f*s},10,kind,0,1);
                g.Move=new(kind,1);
                g.Ball(foot+new Vector3(0,-.005f,-.12f)*s,new Vector3(.06f,.035f,.2f)*s,9);
                break;
            }
            default:
            {
                g.Tint=Draft.Flat("3b2f45");
                Vector3 knee=new(hip.X+side*.24f*s,hip.Y+.12f*s,hip.Z),foot=new(hip.X+side*.4f*s,ground,hip.Z-.03f*s);
                g.Tube(new[]{hip*new Vector3(.8f,1,1),knee},new[]{.035f*s,.03f*s},7,kind,0,.3f);
                g.Tube(new[]{knee,foot},new[]{.032f*s,.008f*s},7,kind,.3f,1);
                break;
            }
        }
    }

    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    static void Shape(Draft g,string id,int side)
    {
        g.Move=Vector2.Zero;
        switch(id)
        {
            case "trompe":
                g.Tint=Draft.Skin;
                g.Tube(new[]{V(0,-.06f,0),V(0,.06f,0),V(0,.13f,.01f)},new[]{.09f,.065f,.085f},12);
                g.Tint=Draft.Flat("5a1f3b"); g.Ball(V(0,.175f,.01f),V(.068f,.045f,.068f),12);
                g.Tint=Draft.Flat("ffb1a1");
                for(int i=0;i<8;i++)
                {
                    float a=Mathf.Tau*i/8; Vector3 r=V(Mathf.Cos(a),0,Mathf.Sin(a));
                    g.Tube(new[]{r*.07f+V(0,.17f,.01f),r*.12f+V(0,.24f,.01f),r*.1f+V(0,.29f,.01f)},new[]{.014f,.011f,.005f},5,9,.2f,1);
                }
                break;
            case "machoire":
            case "crocs":
            {
                float wide=id=="crocs"?1.25f:1;
                for(int j=-1;j<=1;j+=2)
                {
                    g.Tint=Draft.Skin; g.Move=new(7,-j*.5f);
                    g.Ball(V(0,.06f,j*.05f),V(.13f*wide,.17f*wide,.055f),14);
                    g.Tint=Draft.Flat("7c2440"); g.Move=new(7,-j*.52f);
                    g.Ball(V(0,.065f,j*.018f),V(.105f*wide,.15f*wide,.022f),12);
                    g.Tint=Draft.Flat("fffbe8");
                    int teeth=id=="crocs"?7:5;
                    for(int i=0;i<teeth;i++)
                    {
                        float a=Mathf.Lerp(-1.2f,1.2f,i/(teeth-1f));
                        Vector3 root=V(Mathf.Sin(a)*.1f*wide,.07f+Mathf.Cos(a)*.125f*wide,j*.024f);
                        float big=id=="crocs"?(i is 1 or 5?.1f:.06f):.045f;
                        g.Tube(new[]{root,root+V(0,.005f,-j*big)},new[]{.02f*wide,.003f},5,7,-j*.52f,-j*.52f);
                    }
                }
                break;
            }
            case "bec":
                for(int j=-1;j<=1;j+=2)
                {
                    g.Tint=Draft.Flat(j<0?"ffb648":"e8932e");
                    g.Tube(new[]{V(0,-.03f,j*.035f),V(0,.11f,j*.035f),V(0,j<0?.27f:.2f,j<0?.045f:.03f)},new[]{.1f,.062f,.006f},10,7,-j*.1f,-j*.55f);
                }
                break;
            case "oeil": Eye(g,V(0,.035f,0),.085f,side,false); break;
            case "felin": Eye(g,V(0,.03f,0),.08f,side,true); break;
            case "pedoncule":
                g.Tint=Draft.Skin;
                g.Tube(new[]{V(0,-.03f,0),V(0,.13f,-.01f),V(0,.24f,.02f)},new[]{.045f,.028f,.034f},8,9,0,.5f);
                g.Move=new(9,.5f); Eye(g,V(0,.29f,.02f),.075f,side,false);
                break;
            case "flagelle":
                g.Tint=Draft.Skin;
                g.Tube(new[]{V(0,-.03f,0),V(0,.2f,0),V(0,.42f,0),V(0,.66f,0)},new[]{.06f,.038f,.022f,.006f},8,5,0,1);
                break;
            case "caudale":
                g.Tint=Draft.Skin;
                g.Tube(new[]{V(0,-.05f,0),V(0,.12f,0)},new[]{.06f,.03f},8,5,0,.3f);
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                g.Sheet(new[]{V(0,.05f,-.02f),V(0,.08f,-.01f),V(0,.1f,0),V(0,.08f,.01f),V(0,.05f,.02f)},
                    new[]{V(0,.46f,-.34f),V(0,.36f,-.17f),V(0,.26f,0),V(0,.36f,.17f),V(0,.46f,.34f)},5,1,4);
                break;
            case "nageoire":
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                g.Sheet(new[]{V(0,-.02f,-.1f),V(0,-.02f,-.03f),V(0,-.02f,.04f),V(0,-.02f,.1f)},
                    new[]{V(0,.2f,-.02f),V(0,.31f,.1f),V(0,.28f,.22f),V(0,.13f,.24f)},3+side*.0f,1,4);
                break;
            case "voile":
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                g.Sheet(new[]{V(0,-.04f,-.22f),V(0,-.03f,-.1f),V(0,-.03f,.02f),V(0,-.03f,.13f),V(0,-.04f,.24f)},
                    new[]{V(0,.06f,-.2f),V(0,.26f,-.02f),V(0,.3f,.12f),V(0,.22f,.24f),V(0,.05f,.32f)},9,.35f,3);
                break;
            case "main":
            case "griffe":
            case "pince":
            {
                g.Tint=Draft.Skin;
                Vector3 elbow=V(0,.2f,.09f),wrist=V(0,.34f,-.1f);
                g.Tube(new[]{V(0,-.04f,0),elbow,wrist},new[]{.065f,.045f,.04f},9,10,0,1);
                g.Move=new(10,1);
                if(id=="main")
                {
                    g.Ball(wrist+V(0,.03f,-.03f),V(.05f,.055f,.05f),9);
                    for(int i=-1;i<=2;i++)
                        g.Tube(new[]{wrist+V(i*.03f-.015f,.05f,-.04f),wrist+V(i*.055f-.02f,.12f,-.09f),wrist+V(i*.06f-.02f,.13f,-.15f)},new[]{.02f,.016f,.014f},6,10,1,1);
                }
                else if(id=="griffe")
                {
                    g.Ball(wrist,V(.05f,.05f,.05f),8);
                    g.Tint=Draft.Flat("fff0cf");
                    for(int i=-1;i<=1;i++)
                        g.Tube(new[]{wrist+V(i*.035f,.02f,-.02f),wrist+V(i*.07f,.12f,-.09f),wrist+V(i*.07f,.12f,-.22f)},new[]{.024f,.018f,.002f},6,10,1,1);
                }
                else
                {
                    g.Tint=Draft.Flat("d9503f");
                    g.Ball(wrist+V(0,.05f,-.04f),V(.07f,.09f,.08f),10);
                    for(int j=-1;j<=1;j+=2)
                        g.Tube(new[]{wrist+V(j*.05f,.1f,-.06f),wrist+V(j*.09f,.2f,-.12f),wrist+V(j*.015f,.29f,-.17f)},new[]{.042f,.034f,.004f},7,10,1,1);
                }
                break;
            }
            case "aile":
                g.Tint=Draft.Skin;
                g.Tube(new[]{V(0,-.03f,-.05f),V(0,.3f,-.16f),V(0,.62f,-.02f)},new[]{.045f,.028f,.008f},7,4,0,1.4f);
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                g.Sheet(new[]{V(0,0,-.05f),V(0,.15f,-.12f),V(0,.3f,-.16f),V(0,.46f,-.1f),V(0,.62f,-.02f)},
                    new[]{V(0,.03f,.26f),V(0,.14f,.34f),V(0,.3f,.3f),V(0,.47f,.24f),V(0,.64f,.12f)},4,1.4f,4);
                break;
            case "epine":
                g.Tint=Draft.Flat("fff4d6");
                g.Tube(new[]{V(0,-.03f,0),V(0,.1f,.02f),V(0,.22f,.08f)},new[]{.05f,.032f,.003f},8);
                break;
            case "corne":
                g.Tint=Draft.Flat("f0dcb4");
                g.Tube(new[]{V(0,-.03f,0),V(0,.13f,.03f),V(0,.26f,-.05f),V(0,.34f,-.2f)},new[]{.055f,.045f,.028f,.003f},9);
                break;
            case "plaque":
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                g.Ball(V(0,.015f,0),V(.17f,.06f,.15f),14);
                g.Tint=Draft.Flat("fff0cf");
                g.Tube(new[]{V(0,.05f,.02f),V(0,.13f,.07f)},new[]{.035f,.004f},6);
                break;
            case "massue":
                g.Tint=Draft.Skin; g.Tube(new[]{V(0,-.05f,0),V(0,.18f,0)},new[]{.06f,.04f},8,5,0,.6f);
                g.Tint=Draft.Flat("e8d3a8"); g.Move=new(5,.6f); g.Ball(V(0,.26f,0),V(.13f,.11f,.13f),12);
                for(int i=0;i<6;i++) { float a=Mathf.Tau*i/6; Vector3 r=V(Mathf.Cos(a),0,Mathf.Sin(a)); g.Tube(new[]{r*.1f+V(0,.26f,0),r*.21f+V(0,.28f,0)},new[]{.035f,.003f},6,5,.6f,.6f); }
                break;
            case "antenne":
                g.Tint=Draft.Skin;
                g.Tube(new[]{V(0,-.02f,0),V(0,.18f,-.05f),V(0,.34f,-.16f)},new[]{.022f,.014f,.009f},6,9,0,1);
                g.Tint=Draft.Flat("ffffff") with { A=.25f }; g.Move=new(9,1); g.Ball(V(0,.35f,-.17f),V(.035f,.035f,.035f),8);
                break;
            case "plume":
                for(int i=-2;i<=2;i++)
                {
                    g.Tint=i%2==0 ? Draft.Flat("ffffff") with { A=.25f } : Draft.Flat("ffe27a");
                    float a=i*.36f; Vector3 dir=V(Mathf.Sin(a),Mathf.Cos(a),0),w=V(Mathf.Cos(a),-Mathf.Sin(a),0)*.045f;
                    g.Sheet(new[]{V(0,-.02f,0),dir*.2f-w,dir*.36f-w*.6f},new[]{V(0,-.02f,.01f),dir*.2f+w,dir*.42f+V(0,0,.05f)},9,.6f,2);
                }
                break;
            case "crete":
                for(int i=0;i<6;i++)
                {
                    float t=i/5f;
                    g.Tint=i%2==0 ? Draft.Flat("ff5f7e") : Draft.Flat("ffb13d");
                    float h=.16f+.2f*Mathf.Sin(t*2.6f+.35f);
                    g.Tube(new[]{V(0,-.03f,-.17f+t*.34f),V(0,h*.6f,-.15f+t*.38f),V(0,h,-.06f+t*.44f)},new[]{.045f,.05f,.012f},7,9,0,.5f);
                }
                break;
            case "lanterne":
                g.Tint=Draft.Skin;
                g.Tube(new[]{V(0,-.02f,0),V(0,.2f,-.03f),V(0,.26f,-.2f)},new[]{.025f,.016f,.01f},6,9,0,1);
                g.Tint=Draft.Glow("9dfff0"); g.Move=new(9,1); g.Ball(V(0,.23f,-.24f),V(.05f,.05f,.05f),10);
                break;
            case "broyeur":
                for(int j=-1;j<=1;j+=2)
                {
                    g.Tint=Draft.Flat("a8a29a"); g.Move=new(7,-j*.4f); g.Ball(V(0,.08f,j*.06f),V(.16f,.19f,.07f),12);
                    g.Tint=Draft.Flat("e8dcc0"); for(int i=-2;i<=2;i++) g.Box(V(i*.05f,.2f-.03f*Math.Abs(i),j*.02f),V(.045f,.07f,.05f));
                }
                break;
            case "oeilnuit":
                g.Tint=Draft.Flat("10202c"); g.Ball(V(0,.04f,0),Vector3.One*.105f,16); g.Tint=Draft.Glow("b6ff6a"); g.Ball(V(side==0?-.02f:.02f,.075f,-.004f),V(.075f,.075f,.075f),14); g.Tint=Draft.Flat("0b141c"); g.Ball(V(side==0?-.026f:.026f,.115f,-.004f),V(.02f,.04f,.055f),10);
                break;
            case "oreille":
                g.Tint=Draft.Skin; g.Sheet(new[]{V(-.05f,-.02f,.03f),V(0,-.02f,0),V(.05f,-.02f,.03f)},new[]{V(-.11f,.3f,-.02f),V(0,.46f,.04f),V(.11f,.3f,-.02f)},9,.5f,4);
                g.Tint=Draft.Flat("ff9fae"); g.Sheet(new[]{V(-.03f,0,.0f),V(0,0,-.02f),V(.03f,0,.0f)},new[]{V(-.07f,.26f,-.05f),V(0,.38f,.01f),V(.07f,.26f,-.05f)},9,.5f,3);
                break;
            case "ouies":
                for(int i=0;i<3;i++) { g.Tint=Draft.Flat(i%2==0?"ff8fa6":"e8607e"); g.Sheet(new[]{V(-.09f,-.01f,-.08f+i*.075f),V(0,.015f,-.09f+i*.075f),V(.09f,-.01f,-.08f+i*.075f)},new[]{V(-.1f,.06f,-.02f+i*.075f),V(0,.12f,.0f+i*.075f),V(.1f,.06f,-.02f+i*.075f)},9,.5f,2); }
                break;
            case "mainhabile":
            {
                g.Tint=Draft.Skin; Vector3 elbow=V(0,.24f,.11f),wrist=V(0,.42f,-.12f);
                g.Tube(new[]{V(0,-.04f,0),elbow,wrist},new[]{.06f,.04f,.034f},9,10,0,1); g.Move=new(10,1);
                g.Tint=Draft.Flat("ffffff") with { A=.25f }; g.Ball(wrist,V(.045f,.045f,.045f),8); g.Tint=Draft.Skin; g.Ball(wrist+V(0,.04f,-.03f),V(.055f,.06f,.045f),9);
                for(int i=0;i<4;i++) g.Tube(new[]{wrist+V(-.045f+i*.03f,.07f,-.04f),wrist+V(-.065f+i*.044f,.17f,-.09f),wrist+V(-.06f+i*.04f,.2f,-.18f)},new[]{.016f,.013f,.01f},6,10,1,1);
                g.Tube(new[]{wrist+V(.05f,.02f,-.03f),wrist+V(.11f,.05f,-.1f)},new[]{.017f,.012f},6,10,1,1);
                break;
            }
            case "pelle":
            {
                g.Tint=Draft.Skin; Vector3 wrist=V(0,.26f,-.06f);
                g.Tube(new[]{V(0,-.04f,0),V(0,.15f,.05f),wrist},new[]{.09f,.075f,.075f},9,10,0,1); g.Move=new(10,1); g.Ball(wrist,V(.11f,.06f,.09f),10);
                g.Tint=Draft.Flat("e9dcc2"); for(int i=-2;i<=2;i++) g.Tube(new[]{wrist+V(i*.04f,.03f,-.05f),wrist+V(i*.055f,.09f,-.15f),wrist+V(i*.05f,.06f,-.25f)},new[]{.028f,.026f,.004f},6,10,1,1);
                break;
            }
            case "voilure":
                g.Tint=Draft.Skin; g.Tube(new[]{V(0,-.03f,-.08f),V(0,.45f,-.3f),V(0,.98f,-.1f)},new[]{.055f,.034f,.008f},7,4,0,2);
                g.Tint=Draft.Flat("ffffff") with { A=.25f };
                g.Sheet(new[]{V(0,0,-.08f),V(0,.22f,-.2f),V(0,.45f,-.3f),V(0,.72f,-.22f),V(0,.98f,-.1f)},new[]{V(0,.03f,.36f),V(0,.2f,.5f),V(0,.46f,.46f),V(0,.74f,.34f),V(0,1.02f,.12f)},4,2,5);
                break;
            case "toison":
                for(int i=0;i<22;i++)
                {
                    float a=i*2.4f,d=.025f*i*.38f+.02f; Vector3 p=V(Mathf.Cos(a)*d,-.01f,Mathf.Sin(a)*d);
                    g.Tint=i%3==0?Draft.Flat("ffffff"):Draft.Flat("efe6d6"); g.Tube(new[]{p,p+V(p.X*.5f,.1f+.03f*(i%3),.05f+p.Z*.5f)},new[]{.035f,.004f},5,9,0,.25f);
                }
                break;
            case "prisme":
                for(int i=0;i<4;i++) { float a=i*1.6f; g.Tint=i%2==0?Draft.Glow("b9a0ff"):Draft.Flat("d6ccff"); g.Tube(new[]{V(Mathf.Cos(a)*.03f*i,-.03f,Mathf.Sin(a)*.03f*i),V(Mathf.Cos(a)*.08f*i,.3f-.045f*i,Mathf.Sin(a)*.08f*i)},new[]{.045f,.004f},5); }
                break;
            case "dard":
                g.Tint=Draft.Skin; g.Tube(new[]{V(0,-.05f,0),V(0,.16f,-.02f),V(0,.34f,-.14f)},new[]{.06f,.045f,.05f},8,5,0,.7f); g.Tint=Draft.Glow("a6f04a"); g.Move=new(5,.7f); g.Ball(V(0,.36f,-.16f),V(.075f,.07f,.08f),10);
                g.Tint=Draft.Flat("2b2433"); g.Tube(new[]{V(0,.36f,-.2f),V(0,.3f,-.32f),V(0,.2f,-.38f)},new[]{.035f,.022f,.003f},6,5,.7f,.7f);
                break;
            case "balancier":
                g.Tint=Draft.Skin; g.Tube(new[]{V(0,-.05f,0),V(0,.22f,0),V(0,.5f,-.04f),V(0,.78f,-.16f)},new[]{.085f,.06f,.045f,.055f},9,5,0,.8f); g.Tint=Draft.Flat("ffffff") with { A=.25f }; g.Move=new(5,.8f); g.Ball(V(0,.82f,-.18f),V(.075f,.085f,.075f),10);
                break;
            case "glande":
                g.Tint=Draft.Flat("7a2a1c"); g.Ball(V(0,.01f,0),V(.13f,.07f,.15f),14); g.Tint=Draft.Glow("ff7a2a"); g.Ball(V(0,.045f,0),V(.09f,.065f,.11f),14); g.Tint=Draft.Glow("ffd35a"); g.Ball(V(0,.085f,-.02f),V(.04f,.035f,.05f),10);
                break;
            case "feuilles":
                for(int i=0;i<7;i++) { float a=i*.9f,l=.16f+.05f*(i%3); var d=V(Mathf.Cos(a),0,Mathf.Sin(a)); var w=V(-d.Z,0,d.X)*.055f; g.Tint=Draft.Flat(i%2==0?"6fb84a":"8fd05c"); g.Sheet(new[]{V(0,0,0),d*l*.6f+V(0,.1f,0)-w,d*l*1.4f+V(0,.13f,0)},new[]{V(0,.005f,0),d*l*.6f+V(0,.1f,0)+w,d*l*1.45f+V(0,.13f,0)},9,.4f,1); }
                break;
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

    static void Eye(Draft g,Vector3 c,float r,int side,bool cat)
    {
        var move=g.Move;
        g.Tint=Draft.Flat(cat?"ffe169":"ffffff"); g.Ball(c,Vector3.One*r,16);
        // Le regard converge légèrement vers l’avant.
        var look=V(side==0?-.2f:.2f,1,-.05f).Normalized();
        g.Tint=Draft.Flat("152033"); g.Ball(c+look*r*.42f,cat ? V(r*.3f,r*.62f,r*.66f) : Vector3.One*r*.66f,14);
        g.Tint=Draft.Glow("ffffff"); g.Ball(c+(look+V(.22f,0,-.38f)).Normalized()*r*1.0f,Vector3.One*r*.15f,8);
        g.Move=move;
    }

    // Vignette d’une pièce seule pour la palette.
    public static ArrayMesh Sample(string id)
    {
        var g=new Draft();
        if(Design.Info(id).Group==Group.Leg) Leg(g,new Part{Id=id},V(.1f,.45f,0),1,-.25f,0);
        else Shape(g,id,0);
        return g.Mesh();
    }
}
