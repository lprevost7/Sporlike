using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class Road
{
    public Town Home=null!; public House? Site; public Town? Ally; public List<Vector3> Line=new(); public float Length,Done; public int Drawn; public MeshInstance3D? Posts;
    public bool Ready=>Done>=Length;
}

// Le réseau : chaque route contourne l’eau, les pentes et les arbres, et rejoint les routes déjà tracées.
internal sealed class Roads
{
    const int N=467,Size=1400; const float C=3; static readonly float X0=-700,Z0=Terrain.Core.Z-700;
    readonly Game G; public readonly List<Road> All=new(); readonly Queue<(Town Home,House? Site,bool Old)> wanted=new();
    readonly float[] rough=new float[N*N],far=new float[N*N]; readonly int[] seen=new int[N*N],from=new int[N*N]; readonly bool[] trod=new bool[N*N]; int turn,spare; float ink; bool told;
    readonly byte[] mask=new byte[Size*Size*2]; ImageTexture? sheet; bool dirty;
    public Roads(Game g) { G=g; Array.Fill(rough,-1); }
    public bool Spare=>spare>0;

    // ---- Demandes -------------------------------------------------------------------------
    public void Link(Town t,House h,bool old) { if(h.Kind!=7) wanted.Enqueue((t,h,old)); }
    public void Trade(Town ally,bool old) => wanted.Enqueue((ally,null,old));
    public void Pave(Town t) { foreach(var r in All.Where(r=>r.Home==t)) { r.Drawn=0; Light(r); } }
    public bool Trading(Town t)=>All.Any(r=>r.Ally==t&&r.Ready);
    // Force de la route sous les pieds : 0 hors piste, puis selon l’âge du peuple qui l’entretient.
    public float On(Vector3 p)
    {
        if(Terrain.Below(p)) return 0; int x=(int)(p.X-X0),z=(int)(p.Z-Z0); if(x<0||z<0||x>=Size||z>=Size) return 0; int k=(z*Size+x)*2; return mask[k]<140?0:.25f+.1f*Math.Min(3,mask[k+1]/60);
    }

    public void Step(float dt)
    {
        spare=2;
        if(wanted.Count>0)
        {
            var (t,site,old)=wanted.Dequeue(); if(site==null && (G.Home==null||!t.Rallied) || site!=null && !t.Houses.Contains(site)) return;
            var a=site?.P??t.P; var b=site!=null?t.P:G.Home!.P; var line=Find(a,b,true,90000); if(line==null) return;
            float ra=site!=null?Town.Plans[site.Kind].Radius*.75f:t.Radius*.6f,rb=(site!=null?t.Radius:G.Home!.Radius)*.6f; line=Smooth(line).Where(p=>Flat(p,a)>ra&&Flat(p,b)>rb).ToList(); if(line.Count<2) return;
            var r=new Road{Home=site!=null?t:G.Home!,Site=site,Ally=site==null?t:null,Line=line}; for(int i=1;i<line.Count;i++) r.Length+=Flat(line[i],line[i-1]); if(old) r.Done=r.Length; All.Add(r); foreach(var p in line) { int c=Cell(p); if(c>=0) trod[c]=true; }
            if(t.Mine && !old && !told) { told=true; G.Notify("Une route se trace","Tes habitants y marchent un tiers plus vite, et toi aussi.","hache",new("e8c892")); }
            if(site==null && !old) G.Notify("Route marchande",$"{(int)r.Length} m de route vers {t.Name}. Ses caravanes seront plus chargées.","sac",new("ffd76b"));
        }
        foreach(var r in All) if(!r.Ready) { r.Done=Math.Min(r.Length,r.Done+dt*(r.Ally!=null?9:5)); if(r.Ready) Light(r); }
        ink-=dt; if(ink>0) return; ink=.4f; foreach(var r in All) Draw(r); if(dirty) { dirty=false; Upload(); }
    }

    // ---- Tracé au sol -------------------------------------------------------------------------
    void Draw(Road r)
    {
        float gone=0; for(int i=1;i<r.Line.Count;i++)
        {
            gone+=Flat(r.Line[i],r.Line[i-1]); if(i<=r.Drawn) continue; if(gone>r.Done+.01f) return; r.Drawn=i; dirty=true;
            Vector3 a=r.Line[i-1],b=r.Line[i]; byte age=(byte)(Math.Min(4,r.Home.Level)*60); const float w=4; foreach(var p in G.Land.Near(b,1.9f)) if(p.Kind is not (PropKind.Ore or PropKind.Iron)) G.Land.Fell(p,float.MaxValue);
            int x0=Math.Max(0,(int)(Math.Min(a.X,b.X)-w-X0)),x1=Math.Min(Size-1,(int)(Math.Max(a.X,b.X)+w-X0)),z0=Math.Max(0,(int)(Math.Min(a.Z,b.Z)-w-Z0)),z1=Math.Min(Size-1,(int)(Math.Max(a.Z,b.Z)+w-Z0)); float dx=b.X-a.X,dz=b.Z-a.Z,l=Math.Max(.0001f,dx*dx+dz*dz);
            for(int z=z0;z<=z1;z++) for(int x=x0;x<=x1;x++) { float px=X0+x+.5f-a.X,pz=Z0+z+.5f-a.Z,t=Math.Clamp((px*dx+pz*dz)/l,0,1),ex=px-dx*t,ez=pz-dz*t,d=MathF.Sqrt(ex*ex+ez*ez); if(d>=w) continue; int k=(z*Size+x)*2; mask[k]=Math.Max(mask[k],(byte)(255*(1-d/w))); mask[k+1]=Math.Max(mask[k+1],age); }
        }
    }
    void Upload() { if(DisplayServer.GetName()=="headless") return; var image=Image.CreateFromData(Size,Size,false,Image.Format.Rg8,mask); if(sheet==null) sheet=ImageTexture.CreateFromImage(image); else sheet.Update(image); G.Land.Pave(sheet); }
    // Dès l’âge de la cité, des bornes éclairent les abords.
    void Light(Road r)
    {
        r.Posts?.QueueFree(); r.Posts=null; if(r.Home.Level<3 || !r.Ready || r.Length<8) return; var g=new Draft(); float along=0,next=4; int side=1;
        for(int i=1;i<r.Line.Count;i++)
        {
            along+=Flat(r.Line[i],r.Line[i-1]); if(along<next) continue; next=along+(r.Ally!=null?26:12); var d=(r.Line[i]-r.Line[i-1]).Normalized(); side=-side; var p=r.Line[i]+new Vector3(-d.Z,0,d.X)*side*1.9f; if(On(p)>0) continue; p.Y=G.Land.Ground(p); if(Terrain.Sea(p)>p.Y-.2f) continue;
            g.Tint=Draft.Flat(r.Home.Level>3?"aab6c2":"8f8478"); g.Drum(p-Vector3.Up*.3f,1.5f,.16f,.11f,6); g.Tint=Draft.Glow("ffd88a"); g.Ball(p+Vector3.Up*1.3f,new(.2f,.24f,.2f),8);
        }
        if(g.Count==0) return; var skin=Terrain.Material("solid"); skin.SetShaderParameter("top",1000f); r.Posts=new(){Mesh=g.Mesh(),MaterialOverride=skin,VisibilityRangeEnd=150}; r.Home.Root.AddChild(r.Posts);
    }

    // ---- Recherche de chemin ---------------------------------------------------------------------
    static float Flat(Vector3 a,Vector3 b) { float x=a.X-b.X,z=a.Z-b.Z; return MathF.Sqrt(x*x+z*z); }
    static int Cell(Vector3 p) { int x=(int)((p.X-X0)/C),z=(int)((p.Z-Z0)/C); return x<1||z<1||x>=N-1||z>=N-1?-1:z*N+x; }
    static Vector3 Spot(int c)=>new(X0+(c%N+.5f)*C,0,Z0+(c/N+.5f)*C);
    float Rough(int c)
    {
        if(rough[c]>=0) return rough[c]; var p=Spot(c); float dry=G.Land.Ground(p.X,p.Z)-Terrain.Sea(p.X,p.Z),flat=1-G.Land.Normal(p.X,p.Z).Y; p.Y=G.Land.Ground(p.X,p.Z);
        return rough[c]=G.Land.Lava(p)?400:(dry<-.6f?14:dry<.4f?4:1)+flat*flat*160+flat*4;
    }
    // Pour bâtir, on évite arbres et maisons et on réutilise l’existant. Pour marcher, la route attire sans imposer un détour absurde.
    public List<Vector3>? Find(Vector3 a,Vector3 b,bool build,int limit=26000)
    {
        spare--; int s=Cell(a),e=Cell(b); if(s<0||e<0) return null; turn++; var open=new PriorityQueue<int,float>(); HashSet<int>? shut=null;
        if(build) { shut=new(); var mid=(a+b)/2; mid.Y=a.Y; foreach(var p in G.Land.Near(mid,Flat(a,b)*.75f+30)) if(Terrain.Solid(p.Kind)) shut.Add(Cell(p.P)); foreach(var t in G.Towns) foreach(var h in t.Houses) { float r=Town.Plans[h.Kind].Radius+.6f; for(float x=-r;x<=r;x+=1.5f) for(float z=-r;z<=r;z+=1.5f) shut.Add(Cell(h.P+new Vector3(x,0,z))); } }
        float worn=build?.45f:.68f; float Left(int c) { int x=Math.Abs(c%N-e%N),z=Math.Abs(c/N-e/N); return (Math.Max(x,z)+.414f*Math.Min(x,z))*worn*(build?1:1.25f); }
        seen[s]=turn; far[s]=0; from[s]=-1; open.Enqueue(s,0); int n=0;
        while(open.TryDequeue(out int c,out float rank))
        {
            if(c==e) break; if(rank>far[c]+Left(c)+.01f) continue; if(++n>limit) return null; int cx=c%N,cz=c/N; if(cx<1||cz<1||cx>=N-1||cz>=N-1) continue;
            for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++)
            {
                if(i==0&&j==0) continue; int q=c+j*N+i; float cost=trod[q]?worn:Rough(q)*(shut!=null&&q!=e&&shut.Contains(q)&&Flat(Spot(q),a)>4&&Flat(Spot(q),b)>4?9:1),g=far[c]+cost*(i!=0&&j!=0?1.414f:1);
                if(seen[q]==turn && far[q]<=g) continue; seen[q]=turn; far[q]=g; from[q]=c; open.Enqueue(q,g+Left(q));
            }
        }
        if(seen[e]!=turn) return null; var line=new List<Vector3>{b}; for(int c=from[e];c>=0&&c!=s;c=from[c]) line.Add(Spot(c)); line.Add(a); line.Reverse(); return line;
    }
    List<Vector3> Smooth(List<Vector3> p)
    {
        for(int turn=0;turn<3;turn++) { var q=new List<Vector3>{p[0]}; for(int i=0;i<p.Count-1;i++) { q.Add(p[i].Lerp(p[i+1],.25f)); q.Add(p[i].Lerp(p[i+1],.75f)); } q.Add(p[^1]); p=turn==0?q.Where((_,i)=>i%2==0||i==q.Count-1).ToList():q; }
        for(int i=0;i<p.Count;i++) p[i]=G.Land.On(p[i].X,p[i].Z); return p;
    }
}
