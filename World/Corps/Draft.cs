using Godot;
using System;
using System.Collections.Generic;

namespace Continuum;

// Accumulateur de géométrie. Tout le monde est modelé par le code, sans fichier 3D.
// Couleur alpha : 1 tronc à motif, 0,86 membre, 0,75 peau unie, 0,5 lumineux, 0,38 œil, 0,25 membrane teintée, 0 couleur propre.
// Sur la peau, la couleur porte des mesures : creux, part du membre, muqueuse.
internal sealed class Draft
{
    readonly List<Vector3> points=new(), normals=new();
    readonly List<Vector2> map=new(), motion=new();
    readonly List<Color> colors=new();
    readonly List<int> index=new();
    public Transform3D At=Transform3D.Identity;
    public Color Tint=Colors.White;
    // x : type de mouvement, y : amplitude (voir creature.gdshader).
    public Vector2 Move=Vector2.Zero;
    // Moins d’un : mailles allégées pour les modèles vus de loin.
    public float Thrift=1; int Few(int sides,int least)=>Thrift>=1?sides:Math.Max(least,(int)(sides*Thrift));
    public int Count=>points.Count;

    public static Color Flat(string hex)=>new(new Color(hex),0);
    public static Color Glow(string hex)=>new(new Color(hex),.5f);
    public static readonly Color Skin=new(1,1,1,.75f);

    int Add(Vector3 p,Vector3 n,Vector2 uv,Vector2 move)
    {
        points.Add(At*p);
        normals.Add((At.Basis*n).Normalized());
        map.Add(uv); motion.Add(move); colors.Add(Tint);
        return points.Count-1;
    }
    void Quad(int a,int b,int c,int d) { index.AddRange(new[]{a,b,c,a,c,d}); }

    // Tube effilé suivant une courbe. Les extrémités sont arrondies.
    public void Tube(Vector3[] path,float[] radius,int sides=8,float kind=0,float from=0,float to=0,bool smooth=true)
    {
        sides=Few(sides,3); var line=new List<Vector3>(); var width=new List<float>(); var along=new List<float>();
        int steps=smooth && path.Length>2 && Thrift>=1 ? 4 : 1;
        for(int i=0;i<path.Length-1;i++)
            for(int j=0;j<steps;j++)
            {
                float t=j/(float)steps;
                line.Add(steps==1 ? path[i] : Curve(path,i,t));
                width.Add(Mathf.Lerp(radius[i],radius[i+1],t));
                along.Add((i+t)/(path.Length-1));
            }
        line.Add(path[^1]); width.Add(radius[^1]); along.Add(1);
        Vector3 first=(line[1]-line[0]).Normalized(),last=(line[^1]-line[^2]).Normalized();
        Vector3 side=Mathf.Abs(first.Y)<.9f ? Vector3.Up.Cross(first).Normalized() : Vector3.Right;
        int previous=-1;
        void Ring(Vector3 p,float r,float t,Vector3 dir,float lean)
        {
            side=(side-dir*side.Dot(dir)).Normalized();
            Vector3 up=dir.Cross(side);
            int start=points.Count;
            for(int k=0;k<=sides;k++)
            {
                float a=Mathf.Tau*k/sides;
                Vector3 n=side*Mathf.Cos(a)+up*Mathf.Sin(a);
                Add(p+n*r,n*Mathf.Sqrt(Math.Max(0,1-lean*lean))+dir*lean,new(t,Mathf.Sin(a)),new(kind,Mathf.Lerp(from,to,t)));
            }
            if(previous>=0) for(int k=0;k<sides;k++) Quad(previous+k,previous+k+1,start+k+1,start+k);
            previous=start;
        }
        for(int k=0;k<2;k++) { float a=Mathf.Pi/2*(1-k*.55f); Ring(line[0]-first*width[0]*Mathf.Sin(a),width[0]*Mathf.Cos(a),0,first,-Mathf.Sin(a)); }
        for(int i=0;i<line.Count;i++)
        {
            var dir=i==0 ? first : i==line.Count-1 ? last : (line[i+1]-line[i-1]).Normalized();
            Ring(line[i],width[i],along[i],dir,0);
        }
        for(int k=1;k<3;k++) { float a=Mathf.Pi/2*(k==1?.45f:1); Ring(line[^1]+last*width[^1]*Mathf.Sin(a),width[^1]*Mathf.Cos(a),1,last,Mathf.Sin(a)); }
    }
    static Vector3 Curve(Vector3[] p,int i,float t)
    {
        var a=p[Math.Max(0,i-1)]; var b=p[i]; var c=p[i+1]; var d=p[Math.Min(p.Length-1,i+2)];
        return .5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
    }

    public void Ball(Vector3 center,Vector3 size,int sides=12,Basis? turn=null)
    {
        sides=Few(sides,5); var b=turn ?? Basis.Identity;
        int rings=Math.Max(Thrift<1?3:4,sides*2/3),start=points.Count;
        for(int i=0;i<=rings;i++)
            for(int j=0;j<=sides;j++)
            {
                float a=Mathf.Pi*i/rings,c=Mathf.Tau*j/sides;
                Vector3 n=new(Mathf.Sin(a)*Mathf.Cos(c),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(c));
                Add(center+b*(n*size),b*(n/size).Normalized(),new(.5f,n.Y),Move);
            }
        for(int i=0;i<rings;i++) for(int j=0;j<sides;j++)
        { int k=start+i*(sides+1)+j; Quad(k,k+1,k+sides+2,k+sides+1); }
    }

    // Œil : une seule boule. L’iris, la pupille et les paupières sont peints par le shader à partir de l’angle au regard.
    public void Globe(Vector3 center,float r,Vector3 gaze,Vector3 up,Color iris,bool slit)
    {
        var inv=At.Basis.Inverse(); gaze=(inv*gaze).Normalized(); up=inv*up; up=(up-gaze*up.Dot(gaze)).Normalized(); var right=gaze.Cross(up); if((At.Basis*right).Z>0) right=-right; var old=Tint; Tint=new(iris,slit?.40f:.36f);
        const int rings=9,sides=16; int start=points.Count;
        for(int i=0;i<=rings;i++) for(int j=0;j<=sides;j++)
        {
            float a=Mathf.Pi*.72f*i/rings,c=Mathf.Tau*j/sides; var n=gaze*Mathf.Cos(a)+(right*Mathf.Cos(c)+up*Mathf.Sin(c))*Mathf.Sin(a);
            Add(center+n*r,n,new Vector2(Mathf.Cos(c),Mathf.Sin(c))*(a/(Mathf.Pi*.5f)),Move);
        }
        for(int i=0;i<rings;i++) for(int j=0;j<sides;j++) { int k=start+i*(sides+1)+j; Quad(k,k+1,k+sides+2,k+sides+1); }
        Tint=old;
    }

    static Vector3[] Finer(Vector3[] p) { var r=new Vector3[(p.Length-1)*3+1]; for(int i=0;i<p.Length-1;i++) for(int k=0;k<3;k++) r[i*3+k]=Curve(p,i,k/3f); r[^1]=p[^1]; return r; }
    // Masse de feuillage : une boule bosselée, plus sombre dessous, plus claire là où tombe la lumière.
    public void Puff(Vector3 center,Vector3 size,int seed,int sides=12)
    {
        sides=Few(sides,6); var own=Tint; int rings=sides*2/3,start=points.Count; float a0=seed*1.7f; var grid=new Vector3[rings+1,sides+1];
        for(int i=0;i<=rings;i++) for(int j=0;j<=sides;j++)
        {
            float a=Mathf.Pi*i/rings,c=Mathf.Tau*(j%sides)/sides; Vector3 n=new(Mathf.Sin(a)*Mathf.Cos(c),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(c));
            float bump=.10f*Mathf.Sin(n.X*3.4f+a0)*Mathf.Sin(n.Y*3.1f+a0*1.3f)+.10f*Mathf.Sin(n.Z*3.8f+a0*.7f)*Mathf.Cos(n.X*2.9f-a0)+.03f*Mathf.Sin(n.Y*5+n.Z*4+a0); grid[i,j]=center+n*(1+bump*1.6f)*size*(n.Y<-.35f?new Vector3(1,.72f,1):Vector3.One);
        }
        for(int i=0;i<=rings;i++) for(int j=0;j<=sides;j++)
        {
            var u=grid[i,(j+1)%sides]-grid[i,(j+sides-1)%sides]; var v=grid[Math.Min(rings,i+1),j]-grid[Math.Max(0,i-1),j]; var n=v.Cross(u); if(n.LengthSquared()<1e-8f) n=i==0?Vector3.Up:Vector3.Down; n=n.Normalized(); if(n.Dot(grid[i,j]-center)<0) n=-n;
            float lit=Mathf.Clamp(.5f+(grid[i,j].Y-center.Y)/size.Y*.5f,0,1); Tint=new(own.R*(.52f+.62f*lit),own.G*(.55f+.58f*lit),own.B*(.62f+.4f*lit),own.A); Add(grid[i,j],n,new(.5f,n.Y),Move);
        }
        for(int i=0;i<rings;i++) for(int j=0;j<sides;j++) { int k=start+i*(sides+1)+j; Quad(k,k+1,k+sides+2,k+sides+1); }
        Tint=own;
    }

    // Voile mince tendue entre une racine et un bord libre.
    public void Sheet(Vector3[] root,Vector3[] edge,float kind,float swing,int ribs=3)
    {
        if(kind>0 && root.Length>2) (root,edge)=(Finer(root),Finer(edge));
        int n=root.Length,start=points.Count;
        Vector3 normal=(root[^1]-root[0]).Cross(edge[n/2]-root[n/2]).Normalized();
        if(normal==Vector3.Zero) normal=Vector3.Up;
        for(int i=0;i<n;i++)
            for(int j=0;j<=ribs;j++)
            {
                float t=j/(float)ribs;
                Add(root[i].Lerp(edge[i],t)+normal*Mathf.Sin(t*Mathf.Pi)*.012f,normal,new(t,i/(n-1f)+(kind>0?10:0)),new(kind,swing*t));
            }
        for(int i=0;i<n-1;i++) for(int j=0;j<ribs;j++)
        { int k=start+i*(ribs+1)+j; Quad(k,k+1,k+ribs+2,k+ribs+1); }
    }

    public void Box(Vector3 center,Vector3 size,Basis? turn=null)
    {
        var b=turn ?? Basis.Identity;
        foreach(var n in new[]{Vector3.Up,Vector3.Down,Vector3.Left,Vector3.Right,Vector3.Forward,Vector3.Back})
        {
            Vector3 u=n.Y!=0 ? Vector3.Right : Vector3.Up,v=n.Cross(u);
            int k=points.Count;
            foreach(var (s,t) in new[]{(-1,-1),(1,-1),(1,1),(-1,1)})
                Add(center+b*((n+u*s+v*t)*size*.5f),b*n,new(s,t),Move);
            Quad(k,k+1,k+2,k+3);
        }
    }

    // Tronc de cône à facettes, pour rochers, toits, tours et troncs.
    public void Drum(Vector3 foot,float height,float low,float high,int sides=8,float twist=0,float sway=0)
    {
        for(int i=0;i<sides;i++)
        {
            Vector3 P(float r,int k,float y) { float a=Mathf.Tau*(k+(y>0?twist:0))/sides; return foot+new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r); }
            Vector3 a=P(low,i,0),b=P(low,i+1,0),c=P(high,i+1,height),d=P(high,i,height);
            Vector3 n=(b-a).Cross(high>low?d-a:(d+c)*.5f-a);
            n=n.Dot((a+b)*.5f-foot)<0 && Math.Abs(low-high)<height*4 ? -n.Normalized() : n.Normalized();
            int k=points.Count;
            Add(a,n,new(0,0),Move); Add(b,n,new(1,0),Move);
            Add(c,n,new(1,1),new(Move.X,sway)); Add(d,n,new(0,1),new(Move.X,sway));
            Quad(k,k+1,k+2,k+3);
            if(high>.001f)
            {
                k=points.Count;
                Add(d,Vector3.Up,new(0,1),new(Move.X,sway)); Add(c,Vector3.Up,new(0,1),new(Move.X,sway));
                Add(foot+Vector3.Up*height,Vector3.Up,new(0,1),new(Move.X,sway));
                index.AddRange(new[]{k,k+1,k+2});
            }
        }
    }

    public void Rock(Vector3 center,Vector3 size,int seed)
    {
        var random=new Random(seed);
        int sides=7,rings=4;
        var grid=new Vector3[rings+1,sides];
        for(int i=0;i<=rings;i++) for(int j=0;j<sides;j++)
        {
            float a=Mathf.Pi*i/rings,c=Mathf.Tau*(j+(i%2)*.5f)/sides,r=.78f+.34f*random.NextSingle();
            grid[i,j]=center+new Vector3(Mathf.Sin(a)*Mathf.Cos(c),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(c))*size*(i==0||i==rings?.9f:r);
        }
        for(int i=0;i<rings;i++) for(int j=0;j<sides;j++)
        {
            var a=grid[i,j]; var b=grid[i,(j+1)%sides]; var c=grid[i+1,(j+1)%sides]; var d=grid[i+1,j];
            Face(a,b,c,center); Face(a,c,d,center);
        }
    }
    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 inside)
    {
        var n=(b-a).Cross(c-a);
        if(n.LengthSquared()<1e-9f) return;
        n=n.Normalized();
        if(n.Dot((a+b+c)/3-inside)<0) n=-n;
        int k=points.Count;
        Add(a,n,Vector2.Zero,Move); Add(b,n,Vector2.Zero,Move); Add(c,n,Vector2.Zero,Move);
        index.AddRange(new[]{k,k+1,k+2});
    }

    // Surface libre fournie par l’appelant (corps, terrain local).
    public int Vertex(Vector3 p,Vector3 n,Vector2 uv,Vector2 move=default)=>Add(p,n,uv,move);
    public void Cell(int a,int b,int c,int d)=>Quad(a,b,c,d);

    public ArrayMesh Mesh()
    {
        var mesh=new ArrayMesh();
        if(points.Count==0) return mesh;
        var data=new Godot.Collections.Array();
        data.Resize((int)Godot.Mesh.ArrayType.Max);
        data[(int)Godot.Mesh.ArrayType.Vertex]=points.ToArray();
        data[(int)Godot.Mesh.ArrayType.Normal]=normals.ToArray();
        data[(int)Godot.Mesh.ArrayType.TexUV]=map.ToArray();
        data[(int)Godot.Mesh.ArrayType.TexUV2]=motion.ToArray();
        data[(int)Godot.Mesh.ArrayType.Color]=colors.ToArray();
        data[(int)Godot.Mesh.ArrayType.Index]=index.ToArray();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles,data);
        return mesh;
    }
}
