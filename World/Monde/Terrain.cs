using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

public sealed class Prop
{
    public PropKind Kind;
    public Vector3 P;
    public float Scale,Turn,Regrow;
    public int Slot,Hits;
    internal MultiMesh Field=null!; internal MultiMesh? Far;
    internal void Set(Transform3D t) { Field?.SetInstanceTransform(Slot,t); Far?.SetInstanceTransform(Slot,t); }
    internal Vector3 Origin;
    public bool Gone=>Regrow>0;
}
public sealed class Gateway { public Vector3 Top,Down; public Node3D? A,B; public bool Dug; }

// Île tirée au sort, posée sur la calotte d’une planète, avec un sous-sol que l’on peut creuser.
public partial class Terrain : Node3D
{
    public const float Planet=5000,Cell=4.6f,Under=-300,Reach=620;
    const int Half=150,W=2*Half+1;
    const float MidZ=-200;
    public static readonly Vector3 Core=new(0,-Planet,MidZ);
    public static readonly Vector2 Birth=new(-6,14);
    public readonly int Seed;
    readonly float ox,oz;
    readonly float[] grid=new float[W*W];
    readonly byte[] lands=new byte[W*W];
    public readonly List<Prop> Props=new();
    readonly Dictionary<(int,int),List<Prop>> cells=new();
    readonly List<Prop> growing=new();
    public ShaderMaterial Water=null!;
    // Site de chaque biome de surface. Le premier entoure le lagon.
    public readonly List<(Biome Kind,Vector2 P)> Sites=new();
    public readonly List<Vector2> Rivals=new();
    public readonly List<Gateway> Gates=new();
    public Vector2 Crater;
    public Terrain():this(20) { }
    public Terrain(int seed)
    {
        Seed=seed;
        var r=new Random(seed);
        ox=r.Next(4000); oz=r.Next(4000);
        Sites.Add((Biome.Forest,new(0,10)));
        Biome[] mild={Biome.Jungle,Biome.Swamp,Biome.Desert},harsh={Biome.Volcano,Biome.Snow,Biome.Crystal};
        r.Shuffle(mild); r.Shuffle(harsh);
        bool flip=r.Next(2)==0;
        // Les biomes cruels restent loin du lieu de naissance.
        var order=new[]{(1,mild[0]),(5,mild[1]),(flip?2:4,mild[2]),(flip?4:2,harsh[0]),(3,harsh[1])};
        foreach(var (slot,kind) in order)
        {
            float a=(slot*60+(r.NextSingle()-.5f)*22)*Mathf.Pi/180,d=slot is 1 or 5?300+r.NextSingle()*30:285+r.NextSingle()*50;
            Sites.Add((kind,new(Mathf.Sin(a)*d,MidZ+Mathf.Cos(a)*d)));
        }
        Sites.Add((harsh[2],new((r.NextSingle()-.5f)*70,MidZ-70+(r.NextSingle()-.5f)*40)));
        Crater=Sites.Find(s=>s.Kind==Biome.Volcano).P;
        // Trois peuples, chacun entre deux régions.
        for(int t=0;t<400 && Rivals.Count<3;t++)
        {
            float a=r.NextSingle()*Mathf.Tau,d=170+r.NextSingle()*170; var p=new Vector2(Mathf.Sin(a)*d,MidZ+Mathf.Cos(a)*d);
            if(p.Length()<190 || p.DistanceTo(Crater)<120 || Rivals.Any(q=>q.DistanceTo(p)<230)) continue;
            Rivals.Add(p);
        }
    }

    static float Hash(int x,int y) { uint h=(uint)(x*374761393+y*668265263); h=(h^(h>>13))*1274126177; return ((h^(h>>16))&0xffffff)/16777216f; }
    static float Noise(float x,float y)
    {
        int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);
        float u=x-i,v=y-j; u=u*u*(3-2*u); v=v*v*(3-2*v);
        return Mathf.Lerp(Mathf.Lerp(Hash(i,j),Hash(i+1,j),u),Mathf.Lerp(Hash(i,j+1),Hash(i+1,j+1),u),v);
    }
    float N(float x,float z,float f)=>Noise(x*f+ox,z*f+oz);
    float Fbm(float x,float z,float f)=>N(x,z,f)*.52f+N(x,z,f*2.1f)*.27f+N(x,z,f*4.3f)*.14f+N(x,z,f*8.7f)*.07f;
    static float Sq(float a,float b)=>a*a+b*b;

    public static float Sea(float x,float z) { z-=MidZ; return -(x*x+z*z)/(2*Planet); }
    public static bool Below(Vector3 p)=>p.Y<-120;
    public static float Sea(Vector3 p)=>Below(p)?-9999:Sea(p.X,p.Z);

    readonly float[] share=new float[7];
    void Shares(float x,float z)
    {
        float wx=x+(Fbm(x,z,.012f)-.5f)*120,wz=z+(Fbm(x+900,z,.012f)-.5f)*120,total=0;
        for(int i=0;i<Sites.Count;i++) { float d=Sites[i].P.DistanceTo(new(wx,wz))*(i==0?.92f:1); share[i]=Mathf.Exp(-d/15f); total+=share[i]; }
        for(int i=0;i<Sites.Count;i++) share[i]/=Math.Max(1e-30f,total);
    }
    float Shape(float x,float z,out Biome kind,out Color tint)
    {
        Shares(x,z);
        float d=new Vector2(x,z-MidZ).Length()+(Fbm(x,z,.008f)-.5f)*190;
        float island=Mathf.SmoothStep(545,395,d);
        float h=0; float top=0; kind=Biome.Forest; tint=Colors.Black;
        for(int i=0;i<Sites.Count;i++)
        {
            float w=share[i]; if(w<.004f) continue;
            var (b,p)=Sites[i]; float e=p.DistanceTo(new(x,z));
            float local=b switch {
                Biome.Forest=>6+Fbm(x,z,.011f)*15-4,
                Biome.Jungle=>7+Fbm(x,z,.02f)*20-5,
                Biome.Swamp=>.4f+(Fbm(x,z,.045f)-.5f)*4.2f,
                Biome.Desert=>7+6*Mathf.Pow(.5f+.5f*Mathf.Sin(x*.045f+z*.02f+Fbm(x,z,.012f)*9),1.6f),
                Biome.Volcano=>8+84*Mathf.Exp(-e*e/4600)-46*Mathf.Exp(-e*e/420)+Fbm(x,z,.03f)*9,
                Biome.Snow=>15+58*Mathf.Pow(1-Math.Abs(2*Fbm(x,z,.0105f)-1),2.6f)+Fbm(x,z,.03f)*7,
                Biome.Crystal=>7+4.5f*Mathf.Floor(Fbm(x,z,.013f)*7)+Fbm(x,z,.05f)*2.4f,
                _=>8 };
            h+=local*w; if(w>top) { top=w; kind=b; }
            tint+=new Color(Biomes.Of(b).Ground)*w;
        }
        h=Mathf.Lerp(-30,h,island);
        foreach(var r in Rivals) h=Mathf.Lerp(h,Math.Max(5,h*.35f+4),Mathf.SmoothStep(66,32,r.DistanceTo(new(x,z)))*.95f);
        float l=new Vector2(x,z).Length()+(Fbm(x,z,.03f)-.5f)*34,lagoon=Mathf.SmoothStep(124,48,l);
        h=Mathf.Lerp(h,-15+6*Fbm(x,z,.05f),lagoon);
        if(h<-.4f) kind=lagoon>.1f||new Vector2(x,z).Length()<170?Biome.Lagoon:kind==Biome.Swamp&&h>-3?Biome.Swamp:Biome.Ocean; else if(h<1.6f && kind!=Biome.Swamp) kind=Biome.Shore;
        return h;
    }

    int At(float x,float z)=>Math.Clamp(Mathf.RoundToInt((z-MidZ)/Cell)+Half,0,W-1)*W+Math.Clamp(Mathf.RoundToInt(x/Cell)+Half,0,W-1);
    public Biome Where(Vector3 p)=>Below(p)?(Deep(p.X,p.Z)?Biome.Deep:Biome.Cave):(Biome)lands[At(p.X,p.Z)];
    // La lave tue : cratère en surface, coulées dans les profondeurs.
    public bool Lava(Vector3 p)
    {
        if(Below(p)) return LavaBelow(p.X,p.Z) && p.Y<Ground(p)+1.6f;
        return Crater.DistanceTo(new(p.X,p.Z))<13.5f || Stream(p.X,p.Z);
    }
    bool Stream(float x,float z)
    {
        float e=Crater.DistanceTo(new(x,z)); if(e<20 || e>105) return false;
        float a=Mathf.Atan2(z-Crater.Y,x-Crater.X)+.35f*Mathf.Sin(e*.07f+ox);
        return Math.Abs(Mathf.PosMod(a+ox,Mathf.Tau/3)-1)<2.2f/e;
    }

    public float Ground(float x,float z)
    {
        float u=x/Cell+Half,v=(z-MidZ)/Cell+Half;
        int i=Math.Clamp((int)u,0,2*Half-1),j=Math.Clamp((int)v,0,2*Half-1);
        return Tri(grid,W,i,j,u-i,v-j);
    }
    static float Tri(float[] g,int w,int i,int j,float s,float t)
    {
        s=Mathf.Clamp(s,0,1); t=Mathf.Clamp(t,0,1); int k=j*w+i;
        float a=g[k],b=g[k+1],c=g[k+w],d=g[k+w+1];
        return s+t<1 ? a+(b-a)*s+(c-a)*t : d+(c-d)*(1-s)+(b-d)*(1-t);
    }
    public float Ground(Vector3 p)=>Below(p)?Floor(p.X,p.Z):Ground(p.X,p.Z);
    public Vector3 Normal(float x,float z)
    {
        const float e=2.2f;
        return new Vector3(Ground(x-e,z)-Ground(x+e,z),2*e,Ground(x,z-e)-Ground(x,z+e)).Normalized();
    }
    public Vector3 Normal(Vector3 p)
    {
        if(!Below(p)) return Normal(p.X,p.Z);
        const float e=.9f;
        return new Vector3(Floor(p.X-e,p.Z)-Floor(p.X+e,p.Z),2*e,Floor(p.X,p.Z-e)-Floor(p.X,p.Z+e)).Normalized();
    }
    public float Depth(Vector3 p)=>Sea(p)-Ground(p);
    public Vector3 On(float x,float z)=>new(x,Ground(x,z),z);
    public Vector3 Lay(Vector3 p)=>new(p.X,Ground(p),p.Z);
    public static ShaderMaterial Material(string name)=>new(){Shader=GD.Load<Shader>($"res://World/shaders/{name}.gdshader")};

    public override void _Ready()
    {
        var tint=new Color[W*W];
        for(int j=0;j<W;j++) for(int i=0;i<W;i++)
        {
            float x=(i-Half)*Cell,z=(j-Half)*Cell+MidZ;
            grid[j*W+i]=Shape(x,z,out var kind,out var c)+Sea(x,z); lands[j*W+i]=(byte)kind;
            bool hot=Crater.DistanceTo(new(x,z))<17 || Stream(x,z);
            tint[j*W+i]=new(c.R,c.G,c.B,hot?0:1);
        }
        var points=new Vector3[W*W]; var normals=new Vector3[W*W]; var index=new int[(W-1)*(W-1)*6];
        for(int j=0;j<W;j++) for(int i=0;i<W;i++)
        {
            float G(int a,int b)=>grid[Math.Clamp(b,0,W-1)*W+Math.Clamp(a,0,W-1)];
            points[j*W+i]=new((i-Half)*Cell,G(i,j),(j-Half)*Cell+MidZ);
            normals[j*W+i]=new Vector3(G(i-1,j)-G(i+1,j),2*Cell,G(i,j-1)-G(i,j+1)).Normalized();
        }
        int n=0;
        for(int j=0;j<W-1;j++) for(int i=0;i<W-1;i++)
        {
            int k=j*W+i;
            index[n++]=k; index[n++]=k+1; index[n++]=k+W; index[n++]=k+1; index[n++]=k+W+1; index[n++]=k+W;
        }
        soil=AddMesh(points,normals,null,index,Material("ground"),tint); soil.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;

        var axis=new List<float>();
        for(int i=-Half;i<=Half;i++) axis.Add(i*Cell);
        for(int i=1;i<=13;i++) { float v=Half*Cell+i*i*14; axis.Add(v); axis.Insert(0,-v); }
        int m=axis.Count;
        var sheet=new Vector3[m*m]; var flat=new Vector3[m*m]; var deep=new Vector2[m*m]; var tiles=new List<int>();
        for(int j=0;j<m;j++) for(int i=0;i<m;i++)
        {
            float x=axis[i],z=axis[j]+MidZ;
            sheet[j*m+i]=new(x,Sea(x,z),z); flat[j*m+i]=Vector3.Up;
            deep[j*m+i]=new(Math.Abs(x)<Half*Cell && Math.Abs(z-MidZ)<Half*Cell ? Sea(x,z)-Ground(x,z) : 30,0);
            if(i==0 || j==0) continue;
            int k=(j-1)*m+i-1;
            if(Math.Max(Math.Max(deep[k].X,deep[k+1].X),Math.Max(deep[k+m].X,deep[k+m+1].X))<-1.5f) continue;
            tiles.AddRange(new[]{k,k+1,k+m,k+1,k+m+1,k+m});
        }
        Water=Material("water");
        AddMesh(sheet,flat,deep,tiles.ToArray(),Water,null).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        Hollow();
        Scatter();
    }

    MeshInstance3D AddMesh(Vector3[] p,Vector3[] n,Vector2[]? uv,int[] index,Material material,Color[]? tint)
    {
        var node=new MeshInstance3D{Mesh=Surface(p,n,uv,index,tint),MaterialOverride=material};
        AddChild(node);
        return node;
    }
    static ArrayMesh Surface(Vector3[] p,Vector3[] n,Vector2[]? uv,int[] index,Color[]? tint)
    {
        var data=new Godot.Collections.Array(); data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=p; data[(int)Mesh.ArrayType.Normal]=n; data[(int)Mesh.ArrayType.Index]=index;
        if(uv!=null) data[(int)Mesh.ArrayType.TexUV]=uv;
        if(tint!=null) data[(int)Mesh.ArrayType.Color]=tint;
        var mesh=new ArrayMesh(); if(index.Length>0) mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        return mesh;
    }

    // ---- Sous-sol ---------------------------------------------------------
    const int Uw=201,Chunk=20; const float Uc=2.4f; public const float Roof=11;
    readonly float[] rock=new float[Uw*Uw];      // hauteur du sol, 14 dans la roche pleine
    readonly MeshInstance3D[] pieces=new MeshInstance3D[(Uw/Chunk)*(Uw/Chunk)];
    readonly HashSet<int> stale=new();
    public readonly List<int> Dug=new();
    public readonly List<(Vector2 P,float R,bool Deep)> Rooms=new();
    ShaderMaterial stone=null!;
    static float Ux(int i)=>(i-Uw/2)*Uc;
    static float Uz(int j)=>(j-Uw/2)*Uc+MidZ;
    public bool Deep(float x,float z)=>z<MidZ-60+18*Mathf.Sin(x*.03f+ox);
    float Base(float x,float z)=>(Deep(x,z)?-9:0)+(Fbm(x,z,.06f)-.5f)*2.6f;
    bool LavaBelow(float x,float z)=>Deep(x,z) && Fbm(x,z,.035f)>.64f;
    public float Floor(float x,float z)
    {
        float u=x/Uc+Uw/2,v=(z-MidZ)/Uc+Uw/2;
        if(u<1 || v<1 || u>Uw-2 || v>Uw-2) return Under+14;
        return Under+Tri(rock,Uw,(int)u,(int)v,u-(int)u,v-(int)v);
    }
    public bool Open(float x,float z)
    {
        int i=Mathf.RoundToInt(x/Uc)+Uw/2,j=Mathf.RoundToInt((z-MidZ)/Uc)+Uw/2;
        return i>1&&j>1&&i<Uw-2&&j<Uw-2&&rock[j*Uw+i]<6;
    }
    void Hollow()
    {
        var r=new Random(Seed+9);
        Array.Fill(rock,14);
        void Carve(Vector2 c,float radius)
        {
            for(int j=2;j<Uw-2;j++) for(int i=2;i<Uw-2;i++)
            {
                float x=Ux(i),z=Uz(j); if(Math.Abs(x-c.X)>radius+4 || Math.Abs(z-c.Y)>radius+4) continue;
                if(c.DistanceTo(new(x,z))<radius*(.82f+.36f*N(x,z,.13f))) rock[j*Uw+i]=Base(x,z);
            }
        }
        for(int t=0;t<3000 && Rooms.Count<20;t++)
        {
            bool deep=Rooms.Count>=13;
            var p=new Vector2((r.NextSingle()-.5f)*400,deep?MidZ-90-r.NextSingle()*110:MidZ-30+r.NextSingle()*210);
            float radius=9+r.NextSingle()*13;
            if(Rooms.Any(q=>q.P.DistanceTo(p)<q.R+radius+16)) continue;
            // Les quatre premières salles s’ouvrent sur la terre ferme.
            if(Rooms.Count<4 && (Ground(p.X,p.Y)-Sea(p.X,p.Y)<3.5f || Normal(p.X,p.Y).Y<.8f || p.Length()<120 || Rivals.Any(q=>q.DistanceTo(p)<45) || Rooms.Any(q=>q.P.DistanceTo(p)<120))) continue;
            Rooms.Add((p,radius,deep));
        }
        for(int i=0;i<Rooms.Count;i++)
        {
            Carve(Rooms[i].P,Rooms[i].R);
            if(i==0) continue;
            // Relie chaque salle à la plus proche déjà creusée.
            var from=Rooms[i].P; var to=Rooms.Take(i).OrderBy(q=>q.P.DistanceTo(from)).First().P;
            var at=from; float wander=r.NextSingle()*6;
            for(int s=0;s<200 && at.DistanceTo(to)>3;s++) { var d=(to-at).Normalized(); d=d.Rotated(.75f*Mathf.Sin(s*.22f+wander)); at+=d*2.6f; Carve(at,3.9f); }
        }
        stone=Material("ground"); stone.SetShaderParameter("cave",1f);
        for(int c=0;c<pieces.Length;c++) { pieces[c]=new(){MaterialOverride=stone,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off}; AddChild(pieces[c]); Rebuild(c); }
        for(int i=0;i<4 && i<Rooms.Count;i++) Pierce(Rooms[i].P,false);
    }
    public Gateway Pierce(Vector2 p,bool dug)
    {
        var top=On(p.X,p.Y); var g=new Gateway{Top=top,Down=new(p.X,Floor(p.X,p.Y),p.Y),Dug=dug};
        var skin=Material("solid"); skin.SetShaderParameter("top",1000f);
        var d=new Draft(); float s=dug?.6f:1;
        d.Tint=new Color(.01f,.01f,.02f,0); d.Drum(new(0,-.35f,0),.5f,2.6f*s,2.5f*s,18);
        for(int i=0;i<11;i++) { float a=Mathf.Tau*i/11; if(!dug && i is 2 or 3) continue; d.Tint=Draft.Flat(i%2==0?"7d766f":"5f5a58"); float h=(dug?.35f:.7f+1.5f*Mathf.Max(0,-Mathf.Sin(a)))*1; d.Rock(new(Mathf.Cos(a)*3*s,h*.4f,Mathf.Sin(a)*3*s),new(.9f*s,h,.8f*s),i+31); }
        g.A=new MeshInstance3D{Mesh=d.Mesh(),MaterialOverride=skin,Position=top}; AddChild(g.A);
        var shaft=Fx.Beacon(new("bfe3ff"),Roof+14,1.7f); g.B=new Node3D{Position=g.Down}; g.B.AddChild(shaft); g.B.AddChild(new OmniLight3D{LightColor=new("cfe6ff"),LightEnergy=1.4f,OmniRange=15,Position=Vector3.Up*4}); AddChild(g.B);
        Gates.Add(g);
        Clear(top,4.5f);
        return g;
    }
    void Rebuild(int c)
    {
        int n=Uw/Chunk,cx=c%n*Chunk,cz=c/n*Chunk,side=Chunk+1;
        var p=new List<Vector3>(); var nn=new List<Vector3>(); var tint=new List<Color>(); var index=new List<int>();
        for(int layer=0;layer<2;layer++)
        {
            int start=p.Count;
            for(int j=0;j<side;j++) for(int i=0;i<side;i++)
            {
                int gi=Math.Min(cx+i,Uw-1),gj=Math.Min(cz+j,Uw-1); float x=Ux(gi),z=Uz(gj);
                float R(int a,int b)=>rock[Math.Clamp(b,0,Uw-1)*Uw+Math.Clamp(a,0,Uw-1)];
                float h=R(gi,gj); bool deep=Deep(x,z);
                var col=new Color(Biomes.Of(deep?Biome.Deep:Biome.Cave).Ground)*(.8f+.4f*N(x,z,.2f));
                if(layer==0) { p.Add(new(x,Under+h,z)); nn.Add(new Vector3(R(gi-1,gj)-R(gi+1,gj),2*Uc,R(gi,gj-1)-R(gi,gj+1)).Normalized()); tint.Add(new(col.R,col.G,col.B,h<6&&LavaBelow(x,z)?0:1)); }
                else { float top=Under+Roof+(N(x,z,.09f)-.3f)*6-(deep?4:0); p.Add(new(x,Math.Max(top,Under+6),z)); nn.Add(new Vector3((N(x+2,z,.09f)-N(x-2,z,.09f))*2,-1,(N(x,z+2,.09f)-N(x,z-2,.09f))*2).Normalized()); tint.Add(new(col.R*.7f,col.G*.7f,col.B*.75f,1)); }
            }
            for(int j=0;j<side-1;j++) for(int i=0;i<side-1;i++)
            {
                int k=start+j*side+i;
                if(cx+i+1>=Uw || cz+j+1>=Uw) continue;
                index.AddRange(new[]{k,k+1,k+side,k+1,k+side+1,k+side});
            }
        }
        pieces[c].Mesh=Surface(p.ToArray(),nn.ToArray(),null,index.ToArray(),tint.ToArray());
    }
    // Creuse la paroi devant soi. Renvoie le nombre de blocs retirés.
    public int Dig(Vector3 at,float radius,bool record=true)
    {
        int n=0,cx=Mathf.RoundToInt(at.X/Uc)+Uw/2,cz=Mathf.RoundToInt((at.Z-MidZ)/Uc)+Uw/2,k=Mathf.CeilToInt(radius/Uc);
        for(int j=Math.Max(3,cz-k);j<=Math.Min(Uw-4,cz+k);j++) for(int i=Math.Max(3,cx-k);i<=Math.Min(Uw-4,cx+k);i++)
        {
            if(new Vector2(Ux(i)-at.X,Uz(j)-at.Z).Length()>radius || rock[j*Uw+i]<6) continue;
            rock[j*Uw+i]=Base(Ux(i),Uz(j)); n++;
            if(record) Dug.Add(j*Uw+i);
            int m=Uw/Chunk;
            foreach(int a in new[]{(i-1)/Chunk,i/Chunk}) foreach(int b in new[]{(j-1)/Chunk,j/Chunk}) if(a<m&&b<m) stale.Add(b*m+a);
        }
        return n;
    }
    public void Restore(IEnumerable<int> dug) { foreach(int k in dug) if(k>0 && k<rock.Length) { rock[k]=Base(Ux(k%Uw),Uz(k/Uw)); Dug.Add(k); } for(int c=0;c<pieces.Length;c++) stale.Add(c); }

    MeshInstance3D soil=null!;
    // La saison se lit dans le paysage : feuillages roux, puis neige sur le sol, les branches et les rochers.
    readonly List<ShaderMaterial> scenery=new(); float white=-1,russet=-1;
    public void Dress(float snow,float autumn)
    {
        if(Math.Abs(snow-white)<.004f && Math.Abs(autumn-russet)<.004f) return; white=snow; russet=autumn; var soilSkin=(ShaderMaterial)soil.MaterialOverride; soilSkin.SetShaderParameter("snow",snow); soilSkin.SetShaderParameter("autumn",autumn);
        foreach(var m in scenery) { m.SetShaderParameter("snow",snow); m.SetShaderParameter("autumn",autumn); }
    }
    public void Echo(float k) { float v=k<=0?-1:1-k; stone.SetShaderParameter("pulse",v); ((ShaderMaterial)soil.MaterialOverride).SetShaderParameter("pulse",v); }
    public void Pave(Texture2D sheet) { var skin=(ShaderMaterial)soil.MaterialOverride; skin.SetShaderParameter("roads",sheet); skin.SetShaderParameter("paved",1f); }
    public void Source(Vector3 p) { stone.SetShaderParameter("source",p); ((ShaderMaterial)soil.MaterialOverride).SetShaderParameter("source",p); }

    // ---- Décor --------------------------------------------------------------
    void Scatter()
    {
        var r=new Random(Seed+20);
        float F(float a,float b)=>a+(b-a)*r.NextSingle();
        void Place(PropKind kind,int wanted,float radius,Vector2 center,Func<float,float,float,Biome,bool> fits,float small,float large)
        {
            for(int i=0,tries=0;i<wanted && tries<wanted*9;tries++)
            {
                float a=F(0,Mathf.Tau),d=radius*Mathf.Sqrt(r.NextSingle()),x=center.X+Mathf.Cos(a)*d,z=center.Y+Mathf.Sin(a)*d;
                float h=Ground(x,z)-Sea(x,z);
                if(!fits(h,x,z,(Biome)lands[At(x,z)])) continue;
                Props.Add(new(){Kind=kind,P=On(x,z),Scale=F(small,large),Turn=F(0,Mathf.Tau)}); i++;
            }
        }
        void In(Biome b,PropKind kind,int wanted,float small,float large,bool flat=true)
        {
            var site=Sites.Find(s=>s.Kind==b).P;
            Place(kind,wanted,b==Biome.Forest?300:215,site,(h,x,z,k)=>k==b && h>.6f && (!flat || Normal(x,z).Y>.8f) && Away(x,z) && !Lava(On(x,z)) && Crater.DistanceTo(new(x,z))>24,small,large);
        }
        var isle=new Vector2(0,MidZ);
        bool Away(float x,float z) { foreach(var q in Rivals) if(q.DistanceTo(new(x,z))<27) return false; return true; }
        Place(PropKind.Micro,420,16,Birth,(h,x,z,b)=>h<-3,.10f,.4f);
        Place(PropKind.Kelp,430,100,Vector2.Zero,(h,x,z,b)=>h<-5 && N(x,z,.07f)>.42f,.7f,1.5f);
        Place(PropKind.Kelp,240,640,isle,(h,x,z,b)=>b==Biome.Ocean && h is <-5 and >-20,.9f,1.9f);
        Place(PropKind.Coral,230,100,Vector2.Zero,(h,x,z,b)=>h<-2.5f,.4f,1.7f);
        Place(PropKind.Coral,160,640,isle,(h,x,z,b)=>b==Biome.Ocean && h is <-2.5f and >-16,.7f,2);
        Place(PropKind.Fan,190,100,Vector2.Zero,(h,x,z,b)=>h<-3,.5f,1.8f);
        Place(PropKind.Pebble,620,540,isle,(h,x,z,b)=>h>-6 && Away(x,z),.35f,1.1f);
        Place(PropKind.Boulder,190,500,isle,(h,x,z,b)=>h>1 && Away(x,z),.7f,1.5f);
        Place(PropKind.Palm,190,560,isle,(h,x,z,b)=>b==Biome.Shore,.8f,1.3f);
        Place(PropKind.Shells,170,560,isle,(h,x,z,b)=>b==Biome.Shore,.7f,1.3f);
        Place(PropKind.Flint,130,500,isle,(h,x,z,b)=>h>1 && b is not Biome.Swamp && Away(x,z),.7f,1.2f);
        Place(PropKind.Bones,150,500,isle,(h,x,z,b)=>h>1 && b is Biome.Desert or Biome.Volcano or Biome.Jungle or Biome.Forest && h>1 && Away(x,z),.8f,1.4f);
        In(Biome.Forest,PropKind.Tree,330,.8f,1.5f); In(Biome.Forest,PropKind.Bush,120,.8f,1.3f); In(Biome.Forest,PropKind.Shroom,70,.8f,1.4f); In(Biome.Forest,PropKind.Amanita,26,.8f,1.3f);
        In(Biome.Forest,PropKind.Root,60,.8f,1.2f); In(Biome.Forest,PropKind.Reed,115,.8f,1.3f); In(Biome.Forest,PropKind.Ore,14,.8f,1.2f);
        In(Biome.Jungle,PropKind.Kapok,170,.9f,1.7f); In(Biome.Jungle,PropKind.Tree,90,.8f,1.3f); In(Biome.Jungle,PropKind.Bush,80,.9f,1.4f); In(Biome.Jungle,PropKind.Reed,110,1,1.7f); In(Biome.Jungle,PropKind.Root,50,.8f,1.2f); In(Biome.Jungle,PropKind.Nightshade,18,.8f,1.2f);
        In(Biome.Swamp,PropKind.Mangrove,130,.8f,1.5f); In(Biome.Swamp,PropKind.Reed,170,.9f,1.6f); In(Biome.Swamp,PropKind.Nightshade,70,.8f,1.3f); In(Biome.Swamp,PropKind.Amanita,60,.8f,1.4f); In(Biome.Swamp,PropKind.Shroom,60,.8f,1.4f);
        In(Biome.Desert,PropKind.Cactus,130,.8f,1.6f); In(Biome.Desert,PropKind.DeadTree,55,.8f,1.3f); In(Biome.Desert,PropKind.Ore,36,.8f,1.4f);
        In(Biome.Volcano,PropKind.Obsidian,95,.8f,1.6f,false); In(Biome.Volcano,PropKind.Vent,60,.8f,1.4f,false); In(Biome.Volcano,PropKind.Pepper,60,.8f,1.3f,false); In(Biome.Volcano,PropKind.DeadTree,40,.8f,1.2f,false); In(Biome.Volcano,PropKind.Ore,24,.8f,1.4f,false);
        In(Biome.Snow,PropKind.Pine,190,.8f,1.6f,false); In(Biome.Snow,PropKind.FrostBush,85,.8f,1.3f,false); In(Biome.Snow,PropKind.Ore,26,.8f,1.4f,false);
        In(Biome.Crystal,PropKind.Shard,150,.7f,2.1f,false); In(Biome.Crystal,PropKind.FrostBush,20,.8f,1.1f); In(Biome.Crystal,PropKind.Shroom,30,.8f,1.4f);
        Place(PropKind.Grass,5600,480,isle,(h,x,z,b)=>h>1.4f && b is Biome.Forest or Biome.Jungle && Normal(x,z).Y>.8f && h>1.4f,.6f,1.4f);
        // Sous terre
        foreach(var (p,radius,deep) in Rooms)
        {
            void Down(PropKind kind,int count,float a,float b) { for(int i=0,t=0;i<count && t<count*8;t++) { float w=F(0,Mathf.Tau),d=radius*F(.25f,.95f),x=p.X+Mathf.Cos(w)*d,z=p.Y+Mathf.Sin(w)*d; if(!Open(x,z) || LavaBelow(x,z)) continue; Props.Add(new(){Kind=kind,P=new(x,Floor(x,z),z),Scale=F(a,b),Turn=F(0,Mathf.Tau)}); i++; } }
            Down(PropKind.Glowcap,deep?3:7,.8f,1.9f); Down(PropKind.Stalagmite,6,.7f,1.5f); Down(PropKind.Shroom,deep?0:3,.8f,1.3f); Down(PropKind.Iron,deep?5:2,.8f,1.4f); Down(PropKind.Ore,deep?1:3,.8f,1.2f);
            if(deep) { Down(PropKind.Obsidian,4,.8f,1.4f); Down(PropKind.Shard,4,.8f,1.6f); } Down(PropKind.Bones,1,.8f,1.3f);
        }
        foreach(var p in Props) { var key=((int)MathF.Floor(p.P.X/14),(int)MathF.Floor(p.P.Z/14)); if(!cells.TryGetValue(key,out var list)) cells[key]=list=new(); list.Add(p); }
        foreach(PropKind kind in Enum.GetValues<PropKind>())
        {
            var list=Props.FindAll(p=>p.Kind==kind); if(list.Count==0) continue;
            var shape=PropMesh(kind); bool tall=kind is PropKind.Tree or PropKind.Kapok or PropKind.Mangrove or PropKind.Palm or PropKind.Pine; var plain=tall?PropMesh(kind,.5f):null;
            var material=Material("solid");
            material.SetShaderParameter("top",1000f);
            material.SetShaderParameter("sway",kind switch { PropKind.Kelp=>.55f,PropKind.Fan=>.12f,PropKind.Grass or PropKind.Reed=>.12f,PropKind.Tree or PropKind.Palm or PropKind.Kapok or PropKind.Mangrove=>.16f,PropKind.Micro=>.4f,_=>0 });
            bool bare=kind is PropKind.Tree or PropKind.Bush or PropKind.Mangrove or PropKind.Grass or PropKind.Reed; material.SetShaderParameter("leafy",bare||kind==PropKind.Kapok?1f:0f); material.SetShaderParameter("wither",bare?1f:0f); if(kind is not (PropKind.Kelp or PropKind.Coral or PropKind.Fan or PropKind.Micro or PropKind.Glowcap or PropKind.Stalagmite or PropKind.Cactus or PropKind.Kapok or PropKind.Vent)) scenery.Add(material);
            // Un champ par parcelle : seules les parcelles visibles et assez proches sont dessinées.
            float tile=kind switch { PropKind.Micro=>12,PropKind.Grass=>36,_=>95 };
            float range=kind switch { PropKind.Micro=>22,PropKind.Grass=>80,PropKind.Tree or PropKind.Pine or PropKind.Kapok or PropKind.Palm or PropKind.Mangrove=>430,PropKind.Shard or PropKind.Boulder or PropKind.Obsidian or PropKind.Kelp=>300,_=>150 };
            foreach(var group in list.GroupBy(p=>(Mathf.FloorToInt(p.P.X/tile),Mathf.FloorToInt(p.P.Z/tile),Below(p.P))))
            {
                var members=group.ToList(); var origin=members[0].P;
                var field=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shape,InstanceCount=members.Count};
                for(int i=0;i<members.Count;i++) { members[i].Slot=i; members[i].Field=field; members[i].Origin=origin; field.SetInstanceTransform(i,members[i].Gone?Pose(members[i],0):Pose(members[i],1)); }
                var node=new MultiMeshInstance3D{Multimesh=field,MaterialOverride=material,Position=origin,VisibilityRangeEnd=range+tile};
                if(kind is PropKind.Grass or PropKind.Micro or PropKind.Reed) node.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                AddChild(node);
                // Au loin, les grands arbres passent à une silhouette deux fois plus simple.
                if(plain==null) continue; const float near=85; node.VisibilityRangeEnd=near+tile*.5f; var far=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=plain,InstanceCount=members.Count}; for(int i=0;i<members.Count;i++) { members[i].Far=far; far.SetInstanceTransform(i,Pose(members[i],members[i].Gone?0:1)); }
                AddChild(new MultiMeshInstance3D{Multimesh=far,MaterialOverride=material,Position=origin,VisibilityRangeBegin=near+tile*.5f,VisibilityRangeEnd=range+tile});
            }
        }
    }
    static Transform3D Pose(Prop p,float size)=>new(new Basis(Vector3.Up,p.Turn).Scaled(Vector3.One*Math.Max(.001f,p.Scale*size)),p.P-p.Origin);

    public IEnumerable<Prop> Near(Vector3 p,float radius)
    {
        int a=(int)MathF.Floor((p.X-radius)/14),b=(int)MathF.Floor((p.X+radius)/14),c=(int)MathF.Floor((p.Z-radius)/14),d=(int)MathF.Floor((p.Z+radius)/14);
        for(int i=a;i<=b;i++) for(int j=c;j<=d;j++)
            if(cells.TryGetValue((i,j),out var list)) foreach(var s in list) if(!s.Gone && Math.Abs(s.P.Y-p.Y)<60 && Sq(s.P.X-p.X,s.P.Z-p.Z)<radius*radius) yield return s;
    }
    public void Fell(Prop p,float delay) { if(!p.Gone) growing.Add(p); p.Regrow=delay; p.Hits=0; p.Set(Pose(p,0)); }
    public void Shake(Prop p,float amount)=>p.Set(Pose(p,1)*new Transform3D(new Basis(Vector3.Forward,amount),Vector3.Zero));
    public void Tick(float dt,float growth)
    {
        for(int i=growing.Count-1;i>=0;i--)
        {
            var p=growing[i];
            if(p.Regrow>1e6f) continue;
            p.Regrow-=dt*growth;
            if(p.Regrow<8) p.Set(Pose(p,1-Math.Max(0,p.Regrow)/8));
            if(p.Regrow<=0) { p.Regrow=0; growing.RemoveAt(i); }
        }
        int built=0;
        foreach(int c in stale.ToArray()) { if(built++>=3) break; stale.Remove(c); Rebuild(c); }
    }
    public static bool Solid(PropKind k)=>Harvests.Of(k)?.Solid==true;
    public void Block(ref Vector3 p,float girth)
    {
        foreach(var s in Near(p,4))
        {
            if(!Solid(s.Kind)) continue;
            float x=p.X-s.P.X,z=p.Z-s.P.Z;
            bool wide=s.Kind is PropKind.Boulder or PropKind.Ore or PropKind.Iron or PropKind.Obsidian or PropKind.Shard or PropKind.Stalagmite;
            float r=(wide?.85f:s.Kind==PropKind.Kapok?.55f:.28f)*s.Scale+girth*.18f,d=Mathf.Sqrt(x*x+z*z);
            if(d>=r || wide && p.Y>s.P.Y+1.5f*s.Scale+girth*.3f) continue;
            if(d<.01f) { x=1; d=1; }
            p.X=s.P.X+x/d*r; p.Z=s.P.Z+z/d*r;
        }
    }
    public float Clearance(Vector3 from,Vector3 to)
    {
        float best=1; var way=to-from; float length=way.Length();
        if(length<.5f) return 1;
        foreach(var s in Near((from+to)*.5f,length*.5f+5))
        {
            if(!Solid(s.Kind)) continue;
            var (lift,r)=s.Kind switch { PropKind.Tree or PropKind.Mangrove=>(3.6f,2.1f),PropKind.Kapok=>(6.6f,3),PropKind.Pine=>(2.6f,1.5f),PropKind.Palm=>(3.9f,1.3f),PropKind.Shard=>(1.2f,1),_=>(.6f,1.3f) };
            var c=s.P+Vector3.Up*lift*s.Scale; r*=s.Scale;
            var o=c-from; float along=Mathf.Clamp(o.Dot(way)/length,0,length),off=(from+way/length*along).DistanceTo(c);
            if(off>=r || o.Length()<r) continue;
            best=Math.Min(best,Math.Max(.28f,(along-Mathf.Sqrt(r*r-off*off))/length));
        }
        if(Below(from)) for(float t=.15f;t<best;t+=.08f) { var q=from+way*t; if(Floor(q.X,q.Z)>q.Y-.25f || q.Y>Under+Roof-1.6f-(Deep(q.X,q.Z)?4:0)) { best=Math.Min(best,Math.Max(.2f,t-.08f)); break; } }
        return best;
    }
    public void Clear(Vector3 center,float radius)
    {
        foreach(var p in Props) if(p.Kind!=PropKind.Kelp && Math.Abs(p.P.Y-center.Y)<60 && Sq(p.P.X-center.X,p.P.Z-center.Z)<radius*radius) Fell(p,float.MaxValue);
    }

    static ArrayMesh PropMesh(PropKind kind,float thrift=1)
    {
        var g=new Draft{Thrift=thrift}; var r=new Random((int)kind+3);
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
                { g.Tint=Draft.Flat(t); g.Move=new(0,.7f); g.Puff(c,V(s,s*.8f,s),(int)(s*40),15); g.Move=Vector2.Zero; }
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
                foreach(var (c,s) in new[]{(V(0,.5f,0),.7f),(V(.55f,.4f,.1f),.5f),(V(-.45f,.4f,.25f),.55f)}) { g.Tint=Draft.Flat(s>.6f?"4a8a42":"5c9d48"); g.Puff(c,V(s,s*.8f,s),(int)(s*31),10); }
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
            case PropKind.Kapok:
                g.Tint=Draft.Flat("7a6a55"); g.Tube(new[]{V(0,-.5f,0),V(.1f,3,0),V(0,6.4f,.1f)},new[]{.62f,.36f,.26f},9,0,0,.4f);
                for(int i=0;i<5;i++) { float a=Mathf.Tau*i/5; g.Tube(new[]{V(Mathf.Cos(a)*1.3f,-.3f,Mathf.Sin(a)*1.3f),V(Mathf.Cos(a)*.35f,1.6f,Mathf.Sin(a)*.35f)},new[]{.16f,.12f},6); }
                foreach(var (c,s,t) in new[]{(V(0,7,0),2.3f,"2c7a3a"),(V(1.9f,6.4f,.6f),1.5f,"3b8f42"),(V(-1.8f,6.3f,-.5f),1.6f,"246b34"),(V(.2f,6.4f,-1.9f),1.5f,"3f9a45"),(V(-.2f,6.2f,1.9f),1.4f,"2f8440")})
                { g.Tint=Draft.Flat(t); g.Move=new(0,.6f); g.Puff(c,V(s,s*.55f,s),(int)(s*23),14); g.Move=Vector2.Zero; }
                for(int i=0;i<7;i++) { float a=i*2.4f,x=Mathf.Cos(a)*1.9f,z=Mathf.Sin(a)*1.9f; g.Tint=Draft.Flat("5a9a45"); g.Tube(new[]{V(x,6,z),V(x,F(2.6f,4),z)},new[]{.03f,.02f},4,0,.3f,1); }
                break;
            case PropKind.Mangrove:
                for(int i=0;i<6;i++) { float a=Mathf.Tau*i/6; g.Tint=Draft.Flat("5d5142"); g.Tube(new[]{V(Mathf.Cos(a)*1.1f,-.6f,Mathf.Sin(a)*1.1f),V(Mathf.Cos(a)*.6f,.9f,Mathf.Sin(a)*.6f),V(0,1.5f,0)},new[]{.07f,.09f,.12f},6); }
                g.Tube(new[]{V(0,1.4f,0),V(.2f,3.1f,.1f)},new[]{.2f,.12f},7);
                foreach(var (c,s,t) in new[]{(V(.2f,3.6f,0),1.5f,"5f7a3c"),(V(-1,3.2f,.5f),1,"6f8a44"),(V(1.1f,3.2f,-.4f),1,"556f36")}) { g.Tint=Draft.Flat(t); g.Move=new(0,.6f); g.Puff(c,V(s,s*.52f,s),(int)(s*19),11); g.Move=Vector2.Zero; }
                for(int i=0;i<9;i++) { float a=i*2.4f; g.Tint=Draft.Flat("7f9a58"); g.Tube(new[]{V(Mathf.Cos(a)*1.2f,3.2f,Mathf.Sin(a)*1.2f),V(Mathf.Cos(a)*1.25f,F(1.7f,2.5f),Mathf.Sin(a)*1.25f)},new[]{.03f,.01f},4,0,.4f,1); }
                break;
            case PropKind.Reed:
                for(int i=0;i<9;i++) { float a=i*2.4f,x=Mathf.Cos(a)*.1f*(i%4),z=Mathf.Sin(a)*.1f*(i%4),h=F(.9f,1.6f); g.Tint=Draft.Flat(i%3==0?"a8b45c":"7f9a48"); g.Tube(new[]{V(x,-.1f,z),V(x*1.4f,h,z*1.4f)},new[]{.03f,.012f},4,0,0,1); if(i%3==0) { g.Tint=Draft.Flat("7a4f2c"); g.Move=new(0,1); g.Ball(V(x*1.4f,h,z*1.4f),V(.05f,.15f,.05f),6); g.Move=Vector2.Zero; } }
                break;
            case PropKind.Nightshade:
                g.Tint=Draft.Flat("4a5a3a"); g.Ball(V(0,.3f,0),V(.5f,.36f,.5f),8); g.Ball(V(.35f,.25f,.2f),V(.32f,.28f,.32f),7);
                for(int i=0;i<9;i++) { float a=i*2.4f; g.Tint=Draft.Flat(i%3==0?"c08af0":"4b1f7a"); g.Ball(V(Mathf.Cos(a)*F(.3f,.55f),F(.35f,.65f),Mathf.Sin(a)*F(.3f,.5f)),V(.08f,.08f,.08f),6); }
                break;
            case PropKind.Cactus:
                g.Tint=Draft.Flat("5d9a58"); g.Tube(new[]{V(0,-.3f,0),V(0,2.2f,0)},new[]{.32f,.28f},9); g.Tube(new[]{V(.2f,1,0),V(.8f,1.1f,0),V(.85f,1.8f,0)},new[]{.16f,.16f,.15f},8); g.Tube(new[]{V(-.2f,.7f,0),V(-.7f,.8f,.1f),V(-.72f,1.35f,.1f)},new[]{.15f,.14f,.13f},8);
                g.Tint=Draft.Flat("f0609a"); g.Ball(V(0,2.55f,0),V(.17f,.15f,.17f),8); g.Ball(V(.85f,2.05f,0),V(.13f,.12f,.13f),7); g.Ball(V(-.72f,1.55f,.1f),V(.12f,.11f,.12f),7);
                break;
            case PropKind.DeadTree:
                g.Tint=Draft.Flat("8a7a68"); g.Tube(new[]{V(0,-.3f,0),V(.15f,1.4f,0),V(-.1f,2.8f,.1f)},new[]{.24f,.15f,.05f},7); g.Tube(new[]{V(.12f,1.4f,0),V(.9f,2.3f,.2f)},new[]{.09f,.02f},5); g.Tube(new[]{V(.05f,1.8f,0),V(-.8f,2.5f,-.3f)},new[]{.08f,.02f},5);
                break;
            case PropKind.FrostBush:
                g.Tint=Draft.Flat("cfe2ee"); g.Ball(V(0,.4f,0),V(.6f,.42f,.6f),8); g.Tint=Draft.Flat("b4d0e4"); g.Ball(V(.4f,.3f,.2f),V(.4f,.32f,.4f),7);
                for(int i=0;i<8;i++) { float a=i*2.4f; g.Tint=Draft.Flat("4fb4f0"); g.Ball(V(Mathf.Cos(a)*F(.35f,.65f),F(.4f,.8f),Mathf.Sin(a)*F(.35f,.6f)),V(.1f,.1f,.1f),6); }
                break;
            case PropKind.Pepper:
                g.Tint=Draft.Flat("4a3a34"); for(int i=0;i<5;i++) { float a=Mathf.Tau*i/5; g.Tube(new[]{V(0,0,0),V(Mathf.Cos(a)*.35f,.5f,Mathf.Sin(a)*.35f)},new[]{.05f,.03f},5); g.Tint=Draft.Glow("ff5a1f"); g.Tube(new[]{V(Mathf.Cos(a)*.35f,.5f,Mathf.Sin(a)*.35f),V(Mathf.Cos(a)*.45f,.22f,Mathf.Sin(a)*.45f)},new[]{.075f,.01f},6); g.Tint=Draft.Flat("6a4a3c"); }
                break;
            case PropKind.Obsidian:
                g.Tint=Draft.Flat("2b2436"); g.Rock(V(0,.5f,0),V(.9f,1,.8f),21); g.Tint=Draft.Flat("3f3452"); g.Tube(new[]{V(.3f,.2f,.1f),V(.6f,1.8f,.2f)},new[]{.32f,.02f},5); g.Tube(new[]{V(-.3f,.2f,-.1f),V(-.6f,1.4f,-.3f)},new[]{.28f,.02f},5);
                break;
            case PropKind.Vent:
                g.Tint=Draft.Flat("6a5a44"); g.Drum(V(0,-.2f,0),.8f,.8f,.35f,9); g.Tint=Draft.Flat("f0e04a"); for(int i=0;i<7;i++) { float a=i*.9f; g.Rock(V(Mathf.Cos(a)*.55f,.35f,Mathf.Sin(a)*.55f),V(.15f,.13f,.15f),i+40); } g.Tint=Draft.Glow("ff9a3a"); g.Ball(V(0,.6f,0),V(.26f,.06f,.26f),8);
                break;
            case PropKind.Shard:
                for(int i=0;i<6;i++) { float a=i*1.05f,l=F(1,2.6f),k=i==0?0:.55f; g.Tint=i%3==0?Draft.Glow("b79bff"):Draft.Flat(i%2==0?"9f86f2":"c9b8ff"); g.Tube(new[]{V(Mathf.Cos(a)*k*.4f,-.2f,Mathf.Sin(a)*k*.4f),V(Mathf.Cos(a)*k*1.1f,l,Mathf.Sin(a)*k*1.1f)},new[]{.26f,.02f},5); }
                break;
            case PropKind.Shroom: case PropKind.Amanita: case PropKind.Glowcap:
                for(int i=0;i<4;i++)
                {
                    float a=i*2.1f,s=i==0?1:.55f,x=i==0?0:Mathf.Cos(a)*.35f,z=i==0?0:Mathf.Sin(a)*.35f,h=(kind==PropKind.Glowcap?1:.45f)*s;
                    g.Tint=Draft.Flat(kind==PropKind.Glowcap?"9ad8d0":"f0e4d0"); g.Tube(new[]{V(x,-.1f,z),V(x,h,z)},new[]{.09f*s,.07f*s},7);
                    g.Tint=kind==PropKind.Glowcap?Draft.Glow("3fe0cf"):Draft.Flat(kind==PropKind.Amanita?"e2382f":"c9965f"); g.Ball(V(x,h,z),V(.32f,.19f,.32f)*s,10);
                    if(kind==PropKind.Amanita) { g.Tint=Draft.Flat("fff6e8"); for(int k=0;k<5;k++) { float b=k*1.26f; g.Ball(V(x+Mathf.Cos(b)*.17f*s,h+.14f*s,z+Mathf.Sin(b)*.17f*s),V(.045f,.03f,.045f)*s,5); } }
                }
                break;
            case PropKind.Iron:
                g.Tint=Draft.Flat("6f6a70"); g.Rock(V(0,.5f,0),V(1,.9f,.9f),14); g.Tint=Draft.Flat("b0563a"); for(int i=0;i<7;i++) { float a=i*.95f; g.Rock(V(Mathf.Cos(a)*.75f,.35f+.5f*(i%2),Mathf.Sin(a)*.7f),V(.24f,.2f,.24f),i+50); }
                break;
            case PropKind.Stalagmite:
                g.Tint=Draft.Flat("8a8290"); g.Tube(new[]{V(0,-.3f,0),V(0,2.2f,0)},new[]{.5f,.03f},7); g.Tint=Draft.Flat("766e7e"); g.Tube(new[]{V(.5f,-.3f,.2f),V(.55f,1.2f,.25f)},new[]{.32f,.03f},6); g.Tube(new[]{V(-.4f,-.3f,.3f),V(-.45f,.8f,.35f)},new[]{.26f,.03f},6);
                break;
            case PropKind.Bones:
                g.Tint=Draft.Flat("efe6cf"); for(int i=0;i<5;i++) for(int s=-1;s<=1;s+=2) g.Tube(new[]{V(0,.12f,-.6f+i*.3f),V(s*.4f,.55f,-.6f+i*.3f),V(s*.3f,.9f,-.55f+i*.3f)},new[]{.05f,.045f,.02f},5); g.Tube(new[]{V(0,.1f,-.9f),V(0,.12f,.8f)},new[]{.07f,.05f},6); g.Ball(V(0,.22f,-1.15f),V(.22f,.2f,.28f),8);
                break;
            case PropKind.Shells:
                for(int i=0;i<5;i++) { float a=i*2.4f,k=.16f*i; g.Tint=Draft.Flat(i%2==0?"ffd3c0":"f6a88f"); g.Ball(V(Mathf.Cos(a)*k,.05f,Mathf.Sin(a)*k),V(.15f,.07f,.12f),7); g.Tint=Draft.Flat("fff0e6"); g.Tube(new[]{V(Mathf.Cos(a)*k,.05f,Mathf.Sin(a)*k),V(Mathf.Cos(a)*k+.12f,.18f,Mathf.Sin(a)*k)},new[]{.07f,.01f},5); }
                break;
            case PropKind.Flint:
                for(int i=0;i<4;i++) { float a=i*1.7f; g.Tint=Draft.Flat(i%2==0?"4a525e":"6b7684"); g.Tube(new[]{V(Mathf.Cos(a)*.2f,-.05f,Mathf.Sin(a)*.2f),V(Mathf.Cos(a)*.4f,.3f+.1f*(i%2),Mathf.Sin(a)*.4f)},new[]{.17f,.01f},4); }
                break;
            case PropKind.Root:
                g.Tint=Draft.Flat("c98d5a"); g.Ball(V(0,.05f,0),V(.2f,.16f,.2f),8); for(int i=0;i<6;i++) { float a=Mathf.Tau*i/6; g.Tint=Draft.Flat("7fae48"); g.Sheet(new[]{V(0,.1f,0),V(Mathf.Cos(a)*.15f-.04f,.35f,Mathf.Sin(a)*.15f),V(Mathf.Cos(a)*.42f,.42f,Mathf.Sin(a)*.42f)},new[]{V(.02f,.1f,0),V(Mathf.Cos(a)*.15f+.06f,.35f,Mathf.Sin(a)*.15f),V(Mathf.Cos(a)*.44f,.42f,Mathf.Sin(a)*.42f)},0,.4f,1); }
                break;
        }
        return g.Mesh();
    }
}
