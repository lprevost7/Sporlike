using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Continuum;

// La chair d’une créature : tronc, membres et museau sont des volumes fondus ensemble, puis maillés en une seule peau.
// Le corps est symétrique, on ne calcule donc que son côté droit.
internal sealed class Flesh
{
    internal struct Lobe { public Vector3 A,D,N; public float L2,Ra,Rb,W0,W1,F; }
    internal sealed class Limb
    {
        internal readonly List<Lobe> Lobes=new();
        internal float K,Right,Left,U,Reach; internal Vector3 Heart;
        // Os de chair : deux extrémités, deux rayons, et la part du mouvement reçue à chaque bout.
        public Limb Cone(Vector3 a,Vector3 b,float ra,float rb,float w0=0,float w1=0) { Lobes.Add(new(){A=a,D=b-a,L2=Math.Max(1e-8f,(b-a).LengthSquared()),Ra=ra,Rb=rb,W0=w0,W1=w1,F=1}); return this; }
        Lobe[]? hard; internal Lobe[] Hard=>hard??=Lobes.ToArray();
    }
    readonly Vector3[] line; readonly float[] width,along; readonly Vector3[] up;
    readonly List<Limb> limbs=new(); readonly List<Lobe> cuts=new();
    Limb[] parts=Array.Empty<Limb>(); Lobe[] holes=Array.Empty<Lobe>();
    float fat;

    public Flesh(Profile skin)
    {
        // Les bouts arrondis du profil viennent du rayon lui-même.
        int from=5,to=skin.Count-6; line=new Vector3[to-from+1]; width=new float[line.Length]; along=new float[line.Length]; up=new Vector3[line.Length];
        for(int i=from;i<=to;i++) { line[i-from]=skin.Center[i]; width[i-from]=skin.Radius[i]; along[i-from]=i/(float)(skin.Count-1); }
        for(int i=0;i<line.Length;i++) { var t=line[Math.Max(0,i-1)]-line[Math.Min(line.Length-1,i+1)]; var u=t.Cross(Vector3.Right); if(u.Y<0) u=-u; up[i]=u.Normalized(); }
    }
    // kind : mouvement confié au shader. Les deux côtés d’une paire de pattes n’avancent pas en même temps.
    public Limb Add(float u,float blend,float right=0,float left=0) { var l=new Limb{U=u,K=blend,Right=right,Left=left}; limbs.Add(l); return l; }
    public void Cut(Vector3 a,Vector3 b,float ra,float rb,Vector3 flatAxis,float flat) => cuts.Add(new(){A=a,D=b-a,L2=Math.Max(1e-8f,(b-a).LengthSquared()),Ra=ra,Rb=rb,N=flatAxis,F=flat});

    static float Reach(in Lobe l,Vector3 p,out float t)
    {
        var q=p-l.A; if(l.F>1) q+=l.N*(q.Dot(l.N)*(l.F-1));
        t=Math.Clamp(q.Dot(l.D)/l.L2,0,1); float d=(q-l.D*t).Length()-(l.Ra+(l.Rb-l.Ra)*t);
        return l.F>1?d/Mathf.Sqrt(l.F):d;
    }
    static float Melt(float a,float b,float k) { float h=Math.Max(k-Math.Abs(a-b),0)/k; return Math.Min(a,b)-h*h*k*.25f; }
    float Trunk(Vector3 p,out int at,out float t)
    {
        float best=float.MaxValue; at=0; t=0;
        for(int i=0;i<line.Length-1;i++)
        {
            float bx=line[i+1].X-line[i].X,by=line[i+1].Y-line[i].Y,bz=line[i+1].Z-line[i].Z,px=p.X-line[i].X,py=p.Y-line[i].Y,pz=p.Z-line[i].Z;
            float s=(px*bx+py*by+pz*bz)/(bx*bx+by*by+bz*bz+1e-9f); s=s<0?0:s>1?1:s; float dx=px-bx*s,dy=py-by*s,dz=pz-bz*s;
            float d=MathF.Sqrt(dx*dx+dy*dy+dz*dz)-Math.Max(fat,width[i]+(width[i+1]-width[i])*s); if(d<best) { best=d; at=i; t=s; }
        }
        return best;
    }
    // Place le long de la colonne : l’axe le plus proche, sans tenir compte des rayons, pour des motifs réguliers.
    void Axis(Vector3 p,out int at,out float t)
    {
        float best=float.MaxValue; at=0; t=0; for(int i=0;i<line.Length-1;i++) { var b=line[i+1]-line[i]; var q=p-line[i]; float s=Math.Clamp(q.Dot(b)/(b.LengthSquared()+1e-9f),0,1),d=(q-b*s).LengthSquared(); if(d<best) { best=d; at=i; t=s; } }
    }
    float Field(Vector3 p)
    {
        float trunk=Trunk(p,out _,out _),d=trunk;
        foreach(var l in parts)
        {
            if((p-l.Heart).Length()-l.Reach>Math.Max(d,trunk)+l.K) continue;
            var lobes=l.Hard; float own=float.MaxValue; for(int i=0;i<lobes.Length;i++) { float x=Reach(lobes[i],p,out _); own=own==float.MaxValue?x:Melt(own,x,.05f); }
            d=Math.Min(d,l.K>0?Melt(trunk,own,l.K):own);
        }
        foreach(var c in holes) { float x=-Reach(c,p,out _); if(x>d-.03f) d=-Melt(-d,-x,.03f); }
        return d;
    }
    Vector3 Slope(Vector3 p,float e)
    {
        Vector3 a=new(e,-e,-e),b=new(-e,-e,e),c=new(-e,e,-e),d=new(e,e,e);
        var n=a*Field(Half(p+a))+b*Field(Half(p+b))+c*Field(Half(p+c))+d*Field(Half(p+d)); return n.LengthSquared()<1e-14f?Vector3.Up:n.Normalized();
    }
    static Vector3 Half(Vector3 p)=>p.X<0?p with { X=-p.X }:p;

    // Maille la peau avec la finesse demandée et l’ajoute au brouillon.
    public void Into(Draft g,float cell)
    {
        fat=cell*.92f; holes=cell>.045f?Array.Empty<Lobe>():cuts.ToArray();
        // De loin, un membre trop fin disparaîtrait entre deux mailles : on l’épaissit.
        parts=limbs.Select(l=>{ var x=new Limb{K=l.K,U=l.U,Right=l.Right,Left=l.Left}; foreach(var o in l.Lobes) { var q=o; q.Ra=Math.Max(q.Ra,fat); q.Rb=Math.Max(q.Rb,fat); x.Lobes.Add(q); } return x; }).ToArray();
        Vector3 lo=Vector3.One*99,hi=-lo; void Grow(Vector3 p,float r) { lo=lo.Min(p-Vector3.One*r); hi=hi.Max(p+Vector3.One*r); }
        for(int i=0;i<line.Length;i++) Grow(line[i],Math.Max(fat,width[i]));
        foreach(var l in parts) { Vector3 a=Vector3.One*99,b=-a; foreach(var o in l.Lobes) { float r=Math.Max(o.Ra,o.Rb); a=a.Min(o.A-Vector3.One*r).Min(o.A+o.D-Vector3.One*r); b=b.Max(o.A+Vector3.One*r).Max(o.A+o.D+Vector3.One*r); } l.Heart=(a+b)*.5f; l.Reach=(b-a).Length()*.5f; Grow(a,0); Grow(b,0); }
        float pad=cell*2; int nx=(int)MathF.Ceiling((hi.X+pad)/cell)+1,ny=(int)MathF.Ceiling((hi.Y-lo.Y+pad*2)/cell)+1,nz=(int)MathF.Ceiling((hi.Z-lo.Z+pad*2)/cell)+1; var corner=new Vector3(cell*.5f,lo.Y-pad,lo.Z-pad);
        var field=new float[nx*ny*nz]; const int B=4; float safe=cell*(B-1)*.5f*1.7321f*1.3f+.02f;
        Parallel.For(0,(nz+B-1)/B,bz=>{
            for(int by=0;by<ny;by+=B) for(int bx=0;bx<nx;bx+=B)
            {
                int z0=bz*B,z1=Math.Min(nz,z0+B),y1=Math.Min(ny,by+B),x1=Math.Min(nx,bx+B); var mid=corner+new Vector3(bx+x1-1,by+y1-1,z0+z1-1)*.5f*cell; float m=Field(mid); bool far=Math.Abs(m)>safe;
                for(int z=z0;z<z1;z++) for(int y=by;y<y1;y++) for(int x=bx;x<x1;x++) field[(z*ny+y)*nx+x]=far?m:Field(corner+new Vector3(x,y,z)*cell);
            }
        });
        // Un sommet par maille traversée, ramené sur la surface exacte. La colonne x=0 est à cheval sur le plan de symétrie.
        float At(int x,int y,int z)=>field[(z*ny+y)*nx+(x<0?-1-x:x)];
        int cx=nx,cy=ny-1,cz=nz-1; var index=new int[cx*cy*cz]; var slabs=new List<(int Id,Vector3 P)>[cz];
        Parallel.For(0,cz,z=>{
            var list=slabs[z]=new(); Span<float> v=stackalloc float[8];
            for(int y=0;y<cy;y++) for(int x=-1;x<nx-1;x++)
            {
                int inside=0; for(int i=0;i<8;i++) { v[i]=At(x+(i&1),y+(i>>1&1),z+(i>>2)); if(v[i]<0) inside++; } if(inside is 0 or 8) continue;
                Vector3 sum=Vector3.Zero; int n=0;
                for(int i=0;i<8;i++) for(int axis=0;axis<3;axis++) { int j=i|1<<axis; if(j==i || v[i]<0==v[j]<0) continue; float t=v[i]/(v[i]-v[j]); var a=new Vector3(i&1,i>>1&1,i>>2); a[axis]+=t; sum+=a; n++; }
                var p=corner+(new Vector3(x,y,z)+sum/n)*cell; if(x==-1) p.X=0; list.Add(((z*cy+y)*cx+x+1,p));
            }
        });
        var all=slabs.SelectMany(s=>s).ToArray(); int count=all.Length; var pos=new Vector3[count]; var nor=new Vector3[count]; var uv=new Vector2[count]; var right=new Vector2[count]; var left=new Vector2[count]; var tint=new Color[count];
        Parallel.For(0,count,i=>{
            var p=all[i].P; bool seam=p.X==0; float e=cell*.35f; Vector3 n=Vector3.Up;
            for(int k=0;k<2;k++) { n=Slope(p,e); if(seam) n=(n with { X=0 }).Normalized(); float d=Field(Half(p)); p-=n*Math.Clamp(d,-cell*.6f,cell*.6f); if(p.X<0) p.X=0; }
            n=Slope(p,cell*.45f); if(seam) n=(n with { X=0 }).Normalized();
            float trunk=Trunk(p,out _,out _); Axis(p,out int at,out float t); float u=Mathf.Lerp(along[at],along[at+1],t); var c=line[at].Lerp(line[at+1],t); var r=p-c; float cos=r.LengthSquared()<1e-9f?0:r.Normalized().Dot(up[at].Lerp(up[at+1],t).Normalized());
            float share=0,w=0,near=float.MaxValue; Limb? mine=null;
            foreach(var l in parts) { if((p-l.Heart).Length()-l.Reach>.1f) continue; foreach(var o in l.Hard) { float x=Reach(o,p,out float s); if(x<near) { near=x; mine=l; w=o.W0+(o.W1-o.W0)*s; } } }
            if(mine!=null) share=Math.Clamp(.5f+(trunk-near)/Math.Max(.03f,mine.K)*.9f,0,1);
            float hollow=0; foreach(var q in holes) { float x=Reach(q,p,out _); if(x<.012f) hollow=1; }
            float gap=Field(Half(p+n*.09f))/.09f;
            pos[i]=p; nor[i]=n; uv[i]=mine==null?new(u,cos):new(Mathf.Lerp(u,mine.U,share),Mathf.Lerp(cos,.3f+.25f*n.Y,share)); tint[i]=new(Math.Clamp(gap,0,1),mine!=null&&mine.Right>0?share:0,1-hollow,share>.5f?.86f:1);
            right[i]=share<=0?Vector2.Zero:new(mine!.Right,w*share); left[i]=share<=0?Vector2.Zero:new(mine!.Left,w*share);
        });
        var twin=new int[count]; int[] main=new int[count];
        for(int i=0;i<count;i++) { index[all[i].Id]=i+1; g.Tint=tint[i]; main[i]=g.Vertex(pos[i],nor[i],uv[i],right[i]); }
        for(int i=0;i<count;i++) { if(pos[i].X==0) { twin[i]=main[i]; continue; } g.Tint=tint[i]; twin[i]=g.Vertex(pos[i] with { X=-pos[i].X },nor[i] with { X=-nor[i].X },uv[i],left[i]); }
        int Id(int x,int y,int z)=>index[(z*cy+y)*cx+x+1]-1;
        void Quad(int a,int b,int c,int d,bool turn) { if(a<0||b<0||c<0||d<0) return; if(turn) (b,d)=(d,b); if(pos[a].DistanceSquaredTo(pos[c])<=pos[b].DistanceSquaredTo(pos[d])) { g.Cell(main[a],main[b],main[c],main[d]); g.Cell(twin[a],twin[d],twin[c],twin[b]); } else { g.Cell(main[b],main[c],main[d],main[a]); g.Cell(twin[b],twin[a],twin[d],twin[c]); } }
        for(int z=1;z<nz-1;z++) for(int y=1;y<ny-1;y++) for(int x=0;x<nx-1;x++)
        {
            float a=At(x,y,z); bool deep=a<0;
            if(deep!=At(x+1,y,z)<0) Quad(Id(x,y-1,z-1),Id(x,y,z-1),Id(x,y,z),Id(x,y-1,z),!deep);
            if(deep!=At(x,y+1,z)<0) Quad(Id(x-1,y,z-1),Id(x-1,y,z),Id(x,y,z),Id(x,y,z-1),!deep);
            if(deep!=At(x,y,z+1)<0) Quad(Id(x-1,y-1,z),Id(x,y-1,z),Id(x,y,z),Id(x-1,y,z),!deep);
        }
    }
}
