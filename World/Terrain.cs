using Godot;
using System;
using System.Collections.Generic;

namespace Continuum;

public enum PropKind { Kelp, Coral, Fan, Pebble, Boulder, Tree, Palm, Pine, Bush, Grass, Ore, Micro }

public sealed class Prop
{
    public PropKind Kind;
    public Vector3 P;
    public float Scale,Turn,Regrow;
    public int Slot,Hits;
    internal MultiMesh Field=null!;
    internal Vector3 Origin;
    public bool Gone=>Regrow>0;
}

// Île unique posée sur la calotte d’une planète. Toutes les phases s’y déroulent.
public partial class Terrain : Node3D
{
    public const float Planet=5000,Cell=3.6f;
    const int Half=165;
    const float MidZ=-200;
    public static readonly Vector3 Core=new(0,-Planet,MidZ);
    public static readonly Vector2 Birth=new(-6,14);
    public static readonly Vector2[] Rivals={new(-178,-232),new(168,-262)};
    readonly float[] grid=new float[(2*Half+1)*(2*Half+1)];
    public readonly List<Prop> Props=new();
    readonly List<Prop> growing=new(),solid=new();
    public ShaderMaterial Water=null!;

    static float Hash(int x,int y) { uint h=(uint)(x*374761393+y*668265263); h=(h^(h>>13))*1274126177; return ((h^(h>>16))&0xffffff)/16777216f; }
    static float Noise(float x,float y)
    {
        int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);
        float u=x-i,v=y-j; u=u*u*(3-2*u); v=v*v*(3-2*v);
        return Mathf.Lerp(Mathf.Lerp(Hash(i,j),Hash(i+1,j),u),Mathf.Lerp(Hash(i,j+1),Hash(i+1,j+1),u),v);
    }
    static float Fbm(float x,float y)=>Noise(x,y)*.52f+Noise(x*2.1f+5,y*2.1f)*.27f+Noise(x*4.3f,y*4.3f+9)*.14f+Noise(x*8.7f,y*8.7f)*.07f;

    public static float Sea(float x,float z) { z-=MidZ; return -(x*x+z*z)/(2*Planet); }
    public static float Sea(Vector3 p)=>Sea(p.X,p.Z);
    static float Shape(float x,float z)
    {
        float d=new Vector2(x,z-MidZ).Length()+(Fbm(x*.012f+40,z*.012f)-.5f)*110;
        float island=Mathf.SmoothStep(345,215,d);
        float h=Mathf.Lerp(-30,7,island);
        h+=island*(Fbm(x*.011f,z*.011f)*26-8);
        float peak=new Vector2(x-30,z+372).Length();
        h+=62*Mathf.Exp(-peak*peak/5200)+island*9*Mathf.Exp(-Sq(x+120,z+320)/3800);
        foreach(var r in Rivals) h=Mathf.Lerp(h,7,Mathf.SmoothStep(62,30,r.DistanceTo(new(x,z)))*.93f);
        // Le lagon de naissance, entouré de plages douces.
        float l=new Vector2(x,z).Length()+(Fbm(x*.03f,z*.03f)-.5f)*34;
        float lagoon=Mathf.SmoothStep(124,48,l);
        h=Mathf.Lerp(h,-15+6*Fbm(x*.05f+9,z*.05f),lagoon);
        // Un vallon relie le lagon à l’intérieur de l’île.
        float valley=Mathf.Exp(-Sq(x+Mathf.Sin(z*.02f)*18,0)/1500)*Mathf.SmoothStep(-60,-120,z)*Mathf.SmoothStep(-330,-230,z);
        return Mathf.Lerp(h,4.5f+2.5f*Fbm(x*.03f,z*.03f),valley*.8f);
    }
    static float Sq(float a,float b)=>a*a+b*b;

    public float Ground(float x,float z)
    {
        float u=x/Cell+Half,v=(z-MidZ)/Cell+Half;
        int i=Math.Clamp((int)u,0,2*Half-1),j=Math.Clamp((int)v,0,2*Half-1);
        float s=Mathf.Clamp(u-i,0,1),t=Mathf.Clamp(v-j,0,1);
        int w=2*Half+1,k=j*w+i;
        float a=grid[k],b=grid[k+1],c=grid[k+w],d=grid[k+w+1];
        return s+t<1 ? a+(b-a)*s+(c-a)*t : d+(c-d)*(1-s)+(b-d)*(1-t);
    }
    public float Ground(Vector3 p)=>Ground(p.X,p.Z);
    public Vector3 Normal(float x,float z)
    {
        const float e=1.8f;
        return new Vector3(Ground(x-e,z)-Ground(x+e,z),2*e,Ground(x,z-e)-Ground(x,z+e)).Normalized();
    }
    public float Depth(Vector3 p)=>Sea(p)-Ground(p);
    public Vector3 On(float x,float z)=>new(x,Ground(x,z),z);

    public static ShaderMaterial Material(string name)=>new(){Shader=GD.Load<Shader>($"res://World/shaders/{name}.gdshader")};

    public override void _Ready()
    {
        int w=2*Half+1;
        for(int j=0;j<w;j++) for(int i=0;i<w;i++)
        {
            float x=(i-Half)*Cell,z=(j-Half)*Cell+MidZ;
            grid[j*w+i]=Shape(x,z)+Sea(x,z);
        }
        var points=new Vector3[w*w]; var normals=new Vector3[w*w]; var index=new int[(w-1)*(w-1)*6];
        for(int j=0;j<w;j++) for(int i=0;i<w;i++)
        {
            float G(int a,int b)=>grid[Math.Clamp(b,0,w-1)*w+Math.Clamp(a,0,w-1)];
            points[j*w+i]=new((i-Half)*Cell,G(i,j),(j-Half)*Cell+MidZ);
            normals[j*w+i]=new Vector3(G(i-1,j)-G(i+1,j),2*Cell,G(i,j-1)-G(i,j+1)).Normalized();
        }
        int n=0;
        for(int j=0;j<w-1;j++) for(int i=0;i<w-1;i++)
        {
            int k=j*w+i;
            index[n++]=k; index[n++]=k+1; index[n++]=k+w;
            index[n++]=k+1; index[n++]=k+w+1; index[n++]=k+w;
        }
        AddMesh(points,normals,null,index,Material("ground")).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;

        // Nappe d’eau : maille serrée près de l’île, large au loin.
        var axis=new List<float>();
        for(int i=-150;i<=150;i++) axis.Add(i*Cell);
        for(int i=1;i<=14;i++) { float v=150*Cell+i*i*13; axis.Add(v); axis.Insert(0,-v); }
        int m=axis.Count;
        var sheet=new Vector3[m*m]; var flat=new Vector3[m*m]; var deep=new Vector2[m*m]; var tiles=new List<int>();
        for(int j=0;j<m;j++) for(int i=0;i<m;i++)
        {
            float x=axis[i],z=axis[j]+MidZ;
            sheet[j*m+i]=new(x,Sea(x,z),z);
            flat[j*m+i]=Vector3.Up;
            deep[j*m+i]=new(Math.Abs(x)<Half*Cell && Math.Abs(z-MidZ)<Half*Cell ? Sea(x,z)-Ground(x,z) : 30,0);
            if(i==0 || j==0) continue;
            int k=(j-1)*m+i-1;
            if(Math.Max(Math.Max(deep[k].X,deep[k+1].X),Math.Max(deep[k+m].X,deep[k+m+1].X))<-1.5f) continue;
            tiles.AddRange(new[]{k,k+1,k+m,k+1,k+m+1,k+m});
        }
        Water=Material("water");
        AddMesh(sheet,flat,deep,tiles.ToArray(),Water).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        Scatter();
    }

    MeshInstance3D AddMesh(Vector3[] p,Vector3[] n,Vector2[]? uv,int[] index,Material material)
    {
        var data=new Godot.Collections.Array(); data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=p; data[(int)Mesh.ArrayType.Normal]=n; data[(int)Mesh.ArrayType.Index]=index;
        if(uv!=null) data[(int)Mesh.ArrayType.TexUV]=uv;
        var mesh=new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        var node=new MeshInstance3D{Mesh=mesh,MaterialOverride=material};
        AddChild(node);
        return node;
    }

    void Scatter()
    {
        var r=new Random(20);
        float F(float a,float b)=>a+(b-a)*r.NextSingle();
        void Place(PropKind kind,int wanted,float radius,Vector2 center,Func<float,float,float,bool> fits,float small,float large)
        {
            for(int i=0,tries=0;i<wanted && tries<wanted*14;tries++)
            {
                float a=F(0,Mathf.Tau),d=radius*Mathf.Sqrt(r.NextSingle());
                float x=center.X+Mathf.Cos(a)*d,z=center.Y+Mathf.Sin(a)*d;
                float h=Ground(x,z)-Sea(x,z);
                if(!fits(h,x,z)) continue;
                Props.Add(new(){Kind=kind,P=On(x,z),Scale=F(small,large),Turn=F(0,Mathf.Tau)});
                i++;
            }
        }
        var isle=new Vector2(0,MidZ);
        bool Gentle(float x,float z)=>Normal(x,z).Y>.86f;
        bool Away(float x,float z) { foreach(var q in Rivals) if(q.DistanceTo(new(x,z))<27) return false; return true; }
        Place(PropKind.Micro,420,16,Birth,(h,x,z)=>h<-3,.10f,.4f);
        Place(PropKind.Kelp,520,100,Vector2.Zero,(h,x,z)=>h<-5 && Noise(x*.07f,z*.07f)>.42f,.7f,1.5f);
        Place(PropKind.Coral,260,100,Vector2.Zero,(h,x,z)=>h<-2.5f,.4f,1.7f);
        Place(PropKind.Fan,220,100,Vector2.Zero,(h,x,z)=>h<-3,.5f,1.8f);
        Place(PropKind.Pebble,500,330,isle,(h,x,z)=>h>-14,.2f,1.1f);
        Place(PropKind.Boulder,150,290,isle,(h,x,z)=>h>1 && Away(x,z),.7f,1.5f);
        Place(PropKind.Palm,130,300,isle,(h,x,z)=>h is >.9f and <3.4f,.8f,1.3f);
        Place(PropKind.Tree,430,270,isle,(h,x,z)=>h is >3.2f and <24 && Gentle(x,z) && Away(x,z) && Noise(x*.03f+7,z*.03f)>.4f,.8f,1.5f);
        Place(PropKind.Pine,200,270,isle,(h,x,z)=>h is >16 and <44 && Normal(x,z).Y>.7f,.8f,1.5f);
        Place(PropKind.Bush,190,280,isle,(h,x,z)=>h is >1.6f and <22 && Gentle(x,z) && Away(x,z),.8f,1.3f);
        Place(PropKind.Ore,70,280,isle,(h,x,z)=>h>7 && Away(x,z),.8f,1.4f);
        Place(PropKind.Grass,5200,285,isle,(h,x,z)=>h is >1.7f and <30 && Gentle(x,z),.6f,1.3f);
        solid.AddRange(Props.FindAll(p=>p.Kind is PropKind.Tree or PropKind.Palm or PropKind.Pine or PropKind.Boulder or PropKind.Ore));
        foreach(PropKind kind in Enum.GetValues<PropKind>())
        {
            var list=Props.FindAll(p=>p.Kind==kind);
            var shape=PropMesh(kind);
            var material=Material("solid");
            material.SetShaderParameter("top",1000f);
            material.SetShaderParameter("sway",kind switch { PropKind.Kelp=>.55f,PropKind.Fan=>.12f,PropKind.Grass=>.1f,PropKind.Tree or PropKind.Palm=>.16f,PropKind.Micro=>.4f,_=>0 });
            // Un champ par parcelle : seules les parcelles visibles et assez proches sont dessinées.
            float tile=kind switch { PropKind.Micro=>12,PropKind.Grass=>36,_=>75 };
            float range=kind switch { PropKind.Micro=>22,PropKind.Grass=>85,PropKind.Pebble or PropKind.Coral or PropKind.Fan=>170,_=>0 };
            foreach(var group in System.Linq.Enumerable.GroupBy(list,p=>(Mathf.FloorToInt(p.P.X/tile),Mathf.FloorToInt(p.P.Z/tile))))
            {
                var members=new List<Prop>(group);
                var origin=members[0].P;
                var field=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shape,InstanceCount=members.Count};
                for(int i=0;i<members.Count;i++) { members[i].Slot=i; members[i].Field=field; members[i].Origin=origin; field.SetInstanceTransform(i,Pose(members[i],1)); }
                var node=new MultiMeshInstance3D{Multimesh=field,MaterialOverride=material,Position=origin,VisibilityRangeEnd=range};
                if(kind is PropKind.Grass or PropKind.Micro) node.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                AddChild(node);
            }
        }
    }
    static Transform3D Pose(Prop p,float size)=>new(new Basis(Vector3.Up,p.Turn).Scaled(Vector3.One*Math.Max(.001f,p.Scale*size)),p.P-p.Origin);

    public void Fell(Prop p,float delay) { p.Regrow=delay; p.Hits=0; growing.Add(p); p.Field.SetInstanceTransform(p.Slot,Pose(p,0)); }
    public void Shake(Prop p,float amount)=>p.Field.SetInstanceTransform(p.Slot,Pose(p,1)*new Transform3D(new Basis(Vector3.Forward,amount),Vector3.Zero));
    public void Tick(float dt)
    {
        for(int i=growing.Count-1;i>=0;i--)
        {
            var p=growing[i];
            p.Regrow-=dt;
            if(p.Regrow<8) p.Field.SetInstanceTransform(p.Slot,Pose(p,1-Math.Max(0,p.Regrow)/8));
            if(p.Regrow<=0) { p.Regrow=0; growing.RemoveAt(i); }
        }
    }
    // Les troncs et les rochers arrêtent le joueur.
    public void Block(ref Vector3 p,float girth)
    {
        foreach(var s in solid)
        {
            float x=p.X-s.P.X,z=p.Z-s.P.Z;
            if(Math.Abs(x)>4 || Math.Abs(z)>4 || s.Gone) continue;
            bool rock=s.Kind is PropKind.Boulder or PropKind.Ore;
            float r=(rock?.85f:.28f)*s.Scale+girth*.18f,d=Mathf.Sqrt(x*x+z*z);
            if(d>=r || rock && p.Y>s.P.Y+1.5f*s.Scale+girth*.3f) continue;
            if(d<.01f) { x=1; d=1; }
            p.X=s.P.X+x/d*r; p.Z=s.P.Z+z/d*r;
        }
    }
    // Part de la distance que la caméra peut parcourir avant d’entrer dans un feuillage.
    public float Clearance(Vector3 from,Vector3 to)
    {
        float best=1; var way=to-from; float length=way.Length();
        if(length<.5f) return 1;
        foreach(var s in solid)
        {
            if(s.Gone || Math.Abs(s.P.X-from.X)>length+4 || Math.Abs(s.P.Z-from.Z)>length+4) continue;
            var (lift,r)=s.Kind switch { PropKind.Tree=>(3.6f,2.1f),PropKind.Pine=>(2.6f,1.5f),PropKind.Palm=>(3.9f,1.3f),_=>(.6f,1.3f) };
            var c=s.P+Vector3.Up*lift*s.Scale; r*=s.Scale;
            var o=c-from; float along=Mathf.Clamp(o.Dot(way)/length,0,length),off=(from+way/length*along).DistanceTo(c);
            if(off>=r || o.Length()<r) continue;
            best=Math.Min(best,Math.Max(.28f,(along-Mathf.Sqrt(r*r-off*off))/length));
        }
        return best;
    }
    public void Clear(Vector3 center,float radius)
    {
        foreach(var p in Props)
            if(p.Kind!=PropKind.Kelp && new Vector2(p.P.X-center.X,p.P.Z-center.Z).Length()<radius) Fell(p,float.MaxValue);
    }

    static ArrayMesh PropMesh(PropKind kind)
    {
        var g=new Draft(); var r=new Random((int)kind+3);
        float F(float a,float b)=>a+(b-a)*r.NextSingle();
        Vector3 V(float x,float y,float z)=>new(x,y,z);
        switch(kind)
        {
            case PropKind.Kelp:
                for(int s=0;s<3;s++)
                {
                    float x=F(-.4f,.4f),z=F(-.4f,.4f),h=F(4,7);
                    g.Tint=Draft.Flat("2f6d3a"); g.Tube(new[]{V(x,-.2f,z),V(x,h*.5f,z),V(x,h,z)},new[]{.05f,.04f,.015f},5,0,0,1);
                    for(int i=1;i<9;i++)
                    {
                        float y=h*i/9f,a=i*2.4f; Vector3 d=V(Mathf.Cos(a),.35f,Mathf.Sin(a));
                        g.Tint=Draft.Flat(i%2==0?"4f9a3f":"7bb24a");
                        var q=V(x,y,z); g.Sheet(new[]{q,q+d*.3f-V(0,.13f,0),q+d*.65f-V(0,.09f,0),q+d*1.05f},new[]{q,q+d*.3f+V(0,.13f,0),q+d*.65f+V(0,.11f,0),q+d*1.05f},0,y/h,1);
                    }
                }
                break;
            case PropKind.Coral:
                for(int i=0;i<9;i++)
                {
                    float a=i*2.4f,l=F(.5f,1.1f); Vector3 d=V(Mathf.Cos(a)*.5f,1,Mathf.Sin(a)*.5f);
                    g.Tint=Draft.Flat(i%3==0?"ff8f7a":i%3==1?"ff6f91":"ffb469");
                    g.Tube(new[]{Vector3.Zero,d*l*.5f,d*l+V(F(-.2f,.2f),0,F(-.2f,.2f))},new[]{.11f,.08f,.06f},7);
                    g.Ball(d*l+V(0,.03f,0),V(.09f,.09f,.09f),7);
                }
                break;
            case PropKind.Fan:
                for(int s=-1;s<=1;s++)
                {
                    g.Tint=Draft.Flat(s==0?"9d6bd8":"c77dda");
                    var root=new Vector3[7]; var edge=new Vector3[7];
                    for(int i=0;i<7;i++) { float a=Mathf.Lerp(-1.1f,1.1f,i/6f); root[i]=V(Mathf.Sin(a)*.05f,0,s*.2f); edge[i]=V(Mathf.Sin(a)*.8f,Mathf.Cos(a)*(1.1f-Math.Abs(s)*.3f),s*.35f); }
                    g.Sheet(root,edge,0,1,4);
                }
                break;
            case PropKind.Micro:
                g.Tint=Draft.Flat("5fa35a");
                for(int i=0;i<6;i++) { float a=i*1.05f; g.Tube(new[]{V(0,0,0),V(Mathf.Cos(a)*.35f,.6f,Mathf.Sin(a)*.35f),V(Mathf.Cos(a)*.5f,1.2f,Mathf.Sin(a)*.5f)},new[]{.05f,.035f,.01f},5,0,0,1); }
                break;
            case PropKind.Pebble: g.Tint=Draft.Flat("8a8480"); g.Rock(V(0,.1f,0),V(.5f,.35f,.42f),4); g.Rock(V(.5f,0,.2f),V(.22f,.18f,.2f),5); break;
            case PropKind.Boulder:
                g.Tint=Draft.Flat("9a9189"); g.Rock(V(0,.6f,0),V(1.3f,1.1f,1.1f),8);
                g.Tint=Draft.Flat("7f7872"); g.Rock(V(1,.25f,.5f),V(.6f,.5f,.55f),9);
                g.Tint=Draft.Flat("6f9447"); g.Ball(V(-.1f,1.35f,0),V(.6f,.15f,.5f),8);
                break;
            case PropKind.Ore:
                g.Tint=Draft.Flat("857d8c"); g.Rock(V(0,.4f,0),V(1.1f,.8f,1),12);
                for(int i=0;i<6;i++) { float a=i*1.1f; g.Tint=Draft.Glow(i%2==0?"d9803a":"ffb25e"); g.Tube(new[]{V(Mathf.Cos(a)*.5f,.6f,Mathf.Sin(a)*.5f),V(Mathf.Cos(a)*.9f,F(1.1f,1.7f),Mathf.Sin(a)*.9f)},new[]{.15f,.01f},5); }
                break;
            case PropKind.Tree:
                g.Tint=Draft.Flat("6b4a35"); g.Tube(new[]{V(0,-.4f,0),V(.12f,1.6f,0),V(0,3.2f,.1f)},new[]{.32f,.2f,.13f},8,0,0,.5f);
                g.Tube(new[]{V(.08f,1.8f,0),V(1,3,.3f)},new[]{.1f,.05f},6,0,.2f,.6f);
                foreach(var (c,s,t) in new[]{(V(0,4,0),1.6f,"4d8f3c"),(V(1.1f,3.4f,.4f),1.05f,"5fa345"),(V(-1,3.4f,-.4f),1.15f,"3f7f39"),(V(.1f,3.4f,-1.1f),1,"6cb04a"),(V(-.2f,3.3f,1.1f),1,"55994a")})
                { g.Tint=Draft.Flat(t); g.Move=new(0,.7f); g.Ball(c,V(s,s*.78f,s),11); g.Move=Vector2.Zero; }
                break;
            case PropKind.Palm:
                g.Tint=Draft.Flat("9b7a52"); g.Tube(new[]{V(0,-.3f,0),V(.3f,1.8f,0),V(1,3.9f,0)},new[]{.2f,.15f,.11f},7,0,0,.6f);
                for(int i=0;i<8;i++)
                {
                    float a=Mathf.Tau*i/8; Vector3 d=V(Mathf.Cos(a),0,Mathf.Sin(a)),s=V(-d.Z,0,d.X)*.24f,o=V(1,3.95f,0);
                    g.Tint=Draft.Flat(i%2==0?"5da24a":"79b84f");
                    g.Sheet(new[]{o,o+d*.8f+V(0,.35f,0)-s,o+d*1.6f+V(0,.05f,0)-s*.8f,o+d*2.2f+V(0,-.7f,0)},new[]{o,o+d*.8f+V(0,.35f,0)+s,o+d*1.6f+V(0,.05f,0)+s*.8f,o+d*2.25f+V(0,-.7f,0)},0,1,1);
                }
                g.Tint=Draft.Flat("7a4b2a"); g.Ball(V(1.1f,3.75f,.15f),V(.14f,.16f,.14f),7); g.Ball(V(.9f,3.72f,-.15f),V(.14f,.16f,.14f),7);
                break;
            case PropKind.Pine:
                g.Tint=Draft.Flat("5c4333"); g.Drum(V(0,-.3f,0),1.6f,.22f,.16f,7);
                for(int i=0;i<4;i++) { g.Tint=Draft.Flat(i%2==0?"2f6b4d":"3b7d57"); g.Drum(V(0,1+i*.95f,0),1.6f,1.45f-i*.3f,.03f,9,.2f); }
                break;
            case PropKind.Bush:
                foreach(var (c,s) in new[]{(V(0,.5f,0),.7f),(V(.55f,.4f,.1f),.5f),(V(-.45f,.4f,.25f),.55f)}) { g.Tint=Draft.Flat(s>.6f?"4a8a42":"5c9d48"); g.Ball(c,V(s,s*.8f,s),9); }
                for(int i=0;i<10;i++) { float a=i*2.4f; g.Tint=Draft.Flat("ff4f6d"); g.Ball(V(Mathf.Cos(a)*F(.4f,.75f),F(.5f,1),Mathf.Sin(a)*F(.4f,.7f)),V(.09f,.09f,.09f),6); }
                break;
            case PropKind.Grass:
                for(int i=0;i<7;i++)
                {
                    float a=i*2.4f,x=Mathf.Cos(a)*.22f*(i%3),z=Mathf.Sin(a)*.22f*(i%3),h=F(.25f,.55f);
                    g.Tint=Draft.Flat(i%3==0?"8fb84a":"6da43f");
                    g.Sheet(new[]{V(x-.03f,0,z),V(x,0,z),V(x+.03f,0,z)},new[]{V(x+.1f,h*.95f,z+.05f),V(x+.11f,h,z+.05f),V(x+.12f,h*.95f,z+.05f)},0,1,1);
                }
                break;
        }
        return g.Mesh();
    }
}
