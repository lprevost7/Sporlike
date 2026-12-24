using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Interface dessinée par-dessus le monde. Elle accompagne l’action et ne la remplace jamais.
public partial class Hud : Control
{
    readonly Game G;
    readonly FontFile text,bold;
    internal int Cursor; string wait="";
    static readonly Color Ink=new("071b27"),Ice=new("eefcfa"),Soft=new("a9ccd0"),Mint=new("62f0be"),Gold=new("ffd06b"),Coral=new("ff7d6b"),Sky=new("7fd8ff");
    public Hud():this(null!) { }
    internal Hud(Game g)
    {
        G=g; MouseFilter=MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        text=Font("500"); bold=Font("600");
    }
    static FontFile Font(string weight)
    {
        string path=$"res://World/fonts/fredoka-latin-{weight}-normal.woff2";
        // Sur un dépôt fraîchement cloné, la police n’est pas encore importée par Godot.
        var f=(ResourceLoader.Exists(path)?GD.Load<FontFile>(path):null) ?? new FontFile{Data=FileAccess.GetFileAsBytes(path)};
        f.Fallbacks=new(){ThemeDB.FallbackFont};
        return f;
    }
    static Color Fade(Color c,float a)=>new(c.R,c.G,c.B,c.A*Mathf.Clamp(a,0,1));
    float Wide(string s,int size,bool b=false)=>(b?bold:text).GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
    void Say(Vector2 p,string s,int size,Color c,int align=0,bool strong=false,bool shade=false)
    {
        var f=strong?bold:text; float w=align==0?0:Wide(s,size,strong);
        p.X-=align==1?w/2:align==2?w:0;
        if(shade) DrawString(f,p+new Vector2(0,1.5f),s,HorizontalAlignment.Left,-1,size,Fade(Ink,.75f*c.A));
        DrawString(f,p,s,HorizontalAlignment.Left,-1,size,c);
    }
    readonly StyleBoxFlat box=new(){AntiAliasing=true};
    void Panel(Rect2 r,Color fill,float round=12,Color? edge=null,int width=2)
    {
        box.BgColor=fill; box.SetCornerRadiusAll((int)round); box.BorderColor=edge??fill; box.SetBorderWidthAll(edge==null?0:width);
        DrawStyleBox(box,r);
    }
    void Bar(Rect2 r,float v,Color c) { Panel(r,Fade(Ink,.7f),r.Size.Y/2); v=Mathf.Clamp(v,0,1); if(v>.01f) Panel(new(r.Position,new(Math.Max(r.Size.Y,r.Size.X*v),r.Size.Y)),c,r.Size.Y/2); }
    // Coupe un texte trop long en deux lignes.
    List<string> Wrap(string s,int size,float width,bool strong=false)
    {
        var lines=new List<string>(); string line="";
        foreach(var word in s.Split(' '))
        {
            string next=line==""?word:line+" "+word;
            if(line!="" && Wide(next,size,strong)>width) { lines.Add(line); line=word; } else line=next;
        }
        if(line!="") lines.Add(line);
        return lines;
    }
    void Pill(Vector2 center,string s,int size,Color ink,Color fill,float width)
    {
        var lines=Wrap(s,size,width-36);
        float w=lines.Max(l=>Wide(l,size))+36,h=lines.Count*(size+6)+14;
        Panel(new(center.X-w/2,center.Y-h/2,w,h),fill,Math.Min(20,h/2));
        for(int i=0;i<lines.Count;i++) Say(new(center.X,center.Y-h/2+size+5+i*(size+6)),lines[i],size,ink,1);
    }

    public override void _Draw()
    {
        if(G.Now==Game.State.Edit) { DrawEditor(G.Edit!); return; }
        zones.Clear();
        if(G.Now==Game.State.Title) { Title(); return; }
        if(G.Now==Game.State.Origin) { DrawOrigin(); return; }
        if(G.Now==Game.State.Over) { DrawOver(); return; }
        if(G.Now==Game.State.Panel) { DrawPanel(); return; }
        if(G.Now==Game.State.Fork) { DrawFork(); return; }
        foreach(var h in G.Heroes) Play(h,G.Region(h));
        if(G.Heroes.Count>1) DrawRect(new(Size.X/2-1.5f,0,3,Size.Y),Ink);
        Ribbon();
        if(G.Now==Game.State.Play) PhaseCard();
        if(G.Now==Game.State.Pause) Pause();
    }

    // Frise continue des échelles, commune aux deux joueurs.
    void Ribbon()
    {
        int n=Game.Stages.Length; float w=Math.Min(G.Phase>=2?300:430,Size.X*.36f),x=Size.X/2-w/2,y=26;
        Panel(new(x-26,8,w+52,54),Fade(Ink,.62f),27);
        float At(float t)=>x+w*t/(n-1);
        DrawLine(new(x,y),new(x+w,y),Fade(Ice,.2f),4,true);
        float now=G.Phase+(G.Phase<5?Mathf.Clamp(Progress(),0,1)*.96f:0);
        DrawLine(new(x,y),new(At(now),y),Mint,4,true);
        for(int i=0;i<n;i++)
        {
            bool done=i<=G.Phase;
            DrawCircle(new(At(i),y),i==G.Phase?8:5.5f,done?Mint:new Color("35525c"),true,-1,true);
            if(i==G.Phase) DrawCircle(new(At(i),y),3.4f,Ink,true,-1,true);
        }
        var s=Game.Stages[G.Phase];
        Say(new(Size.X/2,53),G.Phase>=2?$"{s.Name}   ·   jour {G.Day}, {Game.SeasonNames[G.Season].ToLowerInvariant()}":$"{s.Name}   ·   échelle {s.Scale}",14,Ice,1,true);
    }
    float Progress()
    {
        if(G.Phase<3) return G.Growth;
        if(G.Home==null) return 0;
        return G.Phase==3?(G.Home.Level-1)/2f:(G.Home.Level-3)/2f;
    }

    void Play(Hero h,Rect2 r)
    {
        float cx=r.GetCenter().X; bool split=G.Heroes.Count>1;
        Vector2 Project(Vector3 p)=>r.Position+h.Cam.UnprojectPosition(p)/(Vector2)h.View.Size*r.Size;
        bool Ahead(Vector3 p)=>!h.Cam.IsPositionBehind(p);

        // Marqueurs du monde
        if(h.Craft==null)
        {
            foreach(var b in G.Beasts)
            {
                float d=b.P.DistanceTo(h.P);
                if(b.Backdrop || d>h.Size*16+(b.Kind.Titan?30:4) || !Ahead(b.P)) continue;
                var p=Project(b.P+Vector3.Up*b.Size*.75f); if(!r.HasPoint(p)) continue;
                if(b.Hp<.99f) Bar(new(p.X-22,p.Y-8,44,6),b.Hp,b.Friend!=null?Mint:Coral);
                else if(b.Friend!=null) DrawCircle(p,3.5f,b.Loyalty<25?Coral:Mint,true,-1,true);
                if(b.Friend==null && b.Prey==h && b.Kind.Land) Say(p+new Vector2(0,-14),"!",22,Coral,1,true,true);
                else if(b.Kind.Land && d<h.Size*5+3 && (b.Friend==null||d<h.Size*3)) Say(p+new Vector2(0,-13),b.Label,14,b.Friend!=null?Mint:b.Kind.Hunter?Coral:Ice,1,false,true);
            }
            foreach(var t in G.Towns)
            {
                if(t.P.DistanceTo(h.P)>90 || G.Phase<2 || !Ahead(t.P)) continue;
                var p=Project(t.P+Vector3.Up*(5+t.Level*2)); if(!r.HasPoint(p)) continue;
                if(!t.Mine) { Say(p,t.Name,16,t.Rallied?Mint:t.Mood<0?Coral:Gold,1,true,true); if(t.Hearth<.99f) Bar(new(p.X-40,p.Y+7,80,7),t.Hearth,Coral); }
            }
            foreach(var f in G.AllFolk) if(f.Hp<.99f && f.P.DistanceTo(h.P)<50 && Ahead(f.P)) { var p=Project(f.P+Vector3.Up*f.Size*1.2f); if(r.HasPoint(p)) Bar(new(p.X-18,p.Y,36,5),f.Hp,f.Home.Mine?Mint:Coral); }
        }
        foreach(var f in G.Floats) if(Ahead(f.P) && f.P.DistanceTo(h.P)<(h.Craft!=null?700:130)) { var p=Project(f.P); if(r.HasPoint(p)) Say(p,f.Text,17,Fade(f.Tint,f.Life*1.6f),1,true,true); }
        if(h.Craft!=null) Orbit(h,r,Project,Ahead);
        if(G.Mark is {} mark && h.Song==null) Arrow(h,r,mark,Project);

        if(h.Craft==null && G.Phase>=2) World3(h,r,Project,Ahead);
        // État du joueur
        float x=r.Position.X+18,y=split&&r.Position.X<1?74:split?74:18;
        if(G.Phase>=2 && h.Craft==null) Body(h,x,y); else {
        Panel(new(x,y,214,86),Fade(Ink,.62f),16);
        DrawCircle(new(x+24,y+25),9,new Color(h.Plan.Skin),true,-1,true); DrawCircle(new(x+24,y+25),4,new Color(h.Plan.Mark),true,-1,true);
        Say(new(x+42,y+31),h.Plan.Name,17,Ice,0,true);
        string dna=$"{Math.Max(0,G.Dna-h.Plan.Cost)} ADN"; Say(new(x+200,y+31),dna,15,Mint,2,true);
        if(h.Craft is {} c) { Bar(new(x+16,y+46,182,9),c.Hull,Coral); Bar(new(x+16,y+64,182,7),c.Energy,Sky); }
        else { Bar(new(x+16,y+46,182,9),h.Hp,h.Hp<.3f && G.Time%.5f<.25f?Ice:Coral); Bar(new(x+16,y+64,182,7),h.Stamina,Gold); if(G.Phase<2) Say(new(x+4,y+106),$"Couvée : {Math.Max(0,G.Clutch)} œuf{(G.Clutch>1?"s":"")} de secours",14,G.Clutch>0?Soft:Coral,0,false,true); }
        }

        // Objectif
        float top=split?178:76;
        if(h.Song==null && G.Card.Time<=0 && (h.Index==0 || !split) && G.Goal!="") Pill(new(split?cx:Size.X/2,split?(G.Phase>=2?48+r.Position.Y+42:192):88),G.Goal,16,Ice,Fade(Ink,.55f),Math.Min(620,r.Size.X-(split?30:520)));

        float bottom=r.End.Y; if(G.Phase>=2 && h.Craft==null && h.Building<0) bottom-=Hotbar(h,r);
        if(h.Building>=0 && G.Home!=null) { Plans(h,r); bottom-=92; }
        if(h.Song!=null) Duet(h,r);
        else
        {
            if(h.Prompt!="") Pill(new(cx,bottom-72),h.Prompt,17,Ink,Gold,r.Size.X-30);
            if(h.Hint!="") Pill(new(cx,bottom-(h.Prompt!=""?124:72)),h.Hint,17,Ice,Fade(new("0d3a48"),.9f),r.Size.X-40);
        }
        if(h.Menu!=null) OrderStrip(h,r,bottom);
        if(h.Building<0 && h.Song==null && h.Menu==null) Keys(h,r);
        if(G.Home!=null && h.Craft==null && (h.Index==0 || !split)) Stocks(h,r,split);
        if(!split && h.Craft==null && G.Phase>=2) Dial(h,r);
        // Vignette d’alerte
        if(h.LastHurt<.5f) for(int i=0;i<5;i++) DrawRect(new Rect2(r.Position+Vector2.One*i*5,r.Size-Vector2.One*i*10),Fade(Coral,(.5f-h.LastHurt)*.5f*(1-i*.18f)),false,6);
    }
    void Keys(Hero h,Rect2 r)
    {
        var list=new List<(string,string)>(); var p=h.Pad;
        if(h.Craft!=null) { list.Add((p.Name(Act.Dash),"Accélérer")); list.Add((p.Name(Act.Attack),"Tirer")); list.Add((p.Name(Act.Jump),"Monter")); list.Add((p.Name(Act.Down),"Descendre")); }
        else if(G.Phase>=2)
        {
            // En survie, la colonne de droite ne rappelle que l’essentiel.
            list.Add((p.Name(Act.Panel),"Carnet")); list.Add((p.Name(Act.Item),"Utiliser")); if(h.Power!="") list.Add((p.Name(Act.Power),Hero.PowerNames[h.Power]));
            if(G.Pack.Count>0||G.Home!=null) list.Add((p.Name(Act.Whistle),G.Pack.Count>0?"Ordres":"Siffler")); list.Add((p.Name(Act.Evolve),"Muer")); if(G.Home!=null) list.Add((p.Name(Act.Build),"Bâtir"));
            float ry=r.End.Y-18-(list.Count-1)*25; if(G.Heroes.Count>1) return;
            foreach(var (key,label) in list) { bool wait=label==(h.Power==""?"-":Hero.PowerNames[h.Power])&&h.PowerRest>0; float kw=Wide(key,13,true)+12; Say(new(r.End.X-24-kw,ry),label,14,wait?Soft:Ice,2,false,true); Panel(new(r.End.X-18-kw,ry-15,kw,21),wait?Fade(Ice,.35f):Fade(Ice,.9f),6); Say(new(r.End.X-18-kw/2,ry),key,13,Ink,1,true); ry+=25; }
            return;
        }
        else
        {
            list.Add((p.Name(Act.Attack),"Mordre")); list.Add((p.Name(Act.Dash),"Ruée"));
            if(G.Phase>=1) { list.Add((p.Name(Act.Jump),"Monter")); list.Add((p.Name(Act.Down),"Plonger")); }
            list.Add((p.Name(Act.Evolve),"Évoluer")); if(G.Phase>=1) list.Add((p.Name(Act.Panel),"Carnet"));
        }
        float x=r.Position.X+18,y=r.End.Y-20;
        foreach(var (key,label) in list)
        {
            float w=Wide(key,14,true)+14;
            if(x+w+Wide(label,14)+12>r.End.X-(G.Heroes.Count>1?10:120)) break;
            Panel(new(x,y-16,w,22),Fade(Ice,.9f),6); Say(new(x+w/2,y),key,14,Ink,1,true);
            Say(new(x+w+6,y),label,14,Ice,0,false,true);
            x+=w+Wide(label,14)+22;
        }
    }
    void Stocks(Hero h,Rect2 r,bool split)
    {
        var t=G.Home!; float w=214,x=split?r.Position.X+18:r.End.X-w-18,y=split?168:104;
        if(split) y=r.End.Y-250;
        Panel(new(x,y,w,128),Fade(Ink,.62f),16);
        Say(new(x+16,y+25),Town.Ages[t.Level],17,Ice,0,true); Say(new(x+w-14,y+25),$"{t.People.Count}/{t.Room} hab.",14,Soft,2);
        for(int i=0;i<Town.Goods;i++)
        {
            float px=x+16+i%2*100,py=y+50+i/2*26;
            DrawCircle(new(px+5,py-5),5,Town.GoodColors[i],true,-1,true);
            Say(new(px+16,py),$"{t.Stock[i]}",15,i==0&&t.Stock[0]<5?Coral:Ice,0,true); Say(new(px+18+Wide($"{t.Stock[i]}",15,true),py),Town.GoodNames[i],13,G.Home!.Focus==i?Gold:Soft);
        }
    }
    void Plans(Hero h,Rect2 r)
    {
        int n=Town.Plans.Length-1; bool narrow=r.Size.X<800;
        float w=narrow?(r.Size.X-20)/n:124,x=r.GetCenter().X-w*n/2,y=r.End.Y-88;
        for(int i=0;i<n;i++)
        {
            var p=Town.Plans[i]; bool on=i==h.Building,open=G.Home!.Level>=p.Level;
            var b=new Rect2(x+i*w+3,y,w-6,78);
            Panel(b,on?new("15505a"):Fade(Ink,.8f),10,on?Mint:null);
            var name=Wrap(narrow?p.Name.Split(' ')[0]:p.Name,narrow?11:14,w-12,true);
            Say(new(b.GetCenter().X,y+22),name[0],narrow?11:14,open?Ice:Soft,1,true);
            if(!narrow) Say(new(b.GetCenter().X,y+41),open?p.Use:"Âge du village",12,Soft,1);
            float cx=b.GetCenter().X; var cost=new[]{(1,p.Wood),(2,p.Stone),(3,p.Metal)}.Where(c=>c.Item2>0).ToArray();
            cx-=(cost.Length-1)*21;
            foreach(var (good,count) in cost) { DrawCircle(new(cx-10,y+60),4,Town.GoodColors[good],true,-1,true); Say(new(cx-3,y+65),count.ToString(),14,G.Home.Stock[good]>=count?Ice:Coral,0,true); cx+=42; }
        }
    }
    void Glyph(Vector2 p,int dir,float s,Color c)
    {
        var d=new[]{Vector2.Up,Vector2.Right,Vector2.Down,Vector2.Left}[dir]; var o=d.Orthogonal();
        DrawColoredPolygon(new[]{p+d*s,p+o*s*.8f,p+o*s*.28f,p+o*s*.28f-d*s*.8f,p-o*s*.28f-d*s*.8f,p-o*s*.28f,p-o*s*.8f},c);
    }
    void Duet(Hero h,Rect2 r)
    {
        var s=h.Song!; var c=new Vector2(r.GetCenter().X,r.End.Y-150);
        Color[] tones={Gold,Mint,Coral,Sky};
        Panel(new(c.X-205,c.Y-92,410,196),Fade(Ink,.82f),22);
        Say(new(c.X,c.Y-64),s.Listening?$"{s.With} chante. Retiens la suite.":$"À toi ! Réponds avec {h.Pad.MoveName}.",17,Ice,1,true);
        Vector2[] at={new(0,-34),new(48,10),new(0,54),new(-48,10)};
        for(int i=0;i<4;i++)
        {
            bool lit=s.Lit==i,bad=s.Wrong==i; var p=c+at[i]+new Vector2(-90,0);
            DrawCircle(p,lit||bad?25:21,bad?Coral:lit?tones[i]:Fade(tones[i],.22f),true,-1,true);
            Glyph(p,i,11,lit?Ink:tones[i]);
        }
        for(int i=0;i<s.Notes.Count;i++) DrawCircle(c+new Vector2(34+i*24,-14),7,!s.Listening&&i<s.At?Mint:Fade(Ice,s.Listening&&i<s.At?.8f:.25f),true,-1,true);
        Say(c+new Vector2(26,22),$"Manche {Math.Min(s.Round+1,s.Rounds)} sur {s.Rounds}",15,Soft);
        Say(c+new Vector2(26,44),s.Slips>0?$"{s.Slips} erreur{(s.Slips>1?"s":"")} permise{(s.Slips>1?"s":"")}":"Plus droit à l’erreur",15,s.Slips>0?Soft:Coral);
        if(!s.Listening) Bar(new(c.X+26,c.Y+58,150,8),s.Time/s.Limit,Gold);
        Say(c+new Vector2(26,86),$"{h.Pad.Name(Act.Dash)}  Partir",13,Soft);
    }
    void Arrow(Hero h,Rect2 r,Vector3 mark,Func<Vector3,Vector2> project)
    {
        float d=h.P.DistanceTo(mark);
        if(h.Craft==null && d<h.Size*2.2f) return;
        var local=h.Cam.GlobalTransform.AffineInverse()*mark;
        var p=project(mark); bool inside=local.Z<0 && r.Grow(-46).HasPoint(p) && p.Y>110;
        string label=G.Phase<2&&h.Craft==null ? $"{d/h.Size:0} corps" : d>4000?$"{d/1000:0.0} km":$"{d:0} m";
        if(inside)
        {
            float bob=4*Mathf.Sin(G.Time*4);
            DrawColoredPolygon(new[]{p+new Vector2(-9,-24+bob),p+new Vector2(9,-24+bob),p+new Vector2(0,-11+bob)},Gold);
            Say(p+new Vector2(0,-31+bob),label,14,Gold,1,true,true);
            return;
        }
        var dir=new Vector2(local.X,-local.Y); if(local.Z>0 && dir.Length()<Math.Abs(local.Z)*.2f) dir=Vector2.Down;
        dir=dir.LengthSquared()<1e-6f?Vector2.Down:dir.Normalized();
        var area=r.Grow(-52); area.Position+=new Vector2(0,70); area.Size-=new Vector2(0,150); var c=area.GetCenter();
        float k=Math.Min(Math.Abs(area.Size.X/2/(dir.X==0?.001f:dir.X)),Math.Abs(area.Size.Y/2/(dir.Y==0?.001f:dir.Y)));
        var e=c+dir*k; var o=dir.Orthogonal();
        DrawCircle(e,20,Fade(Ink,.7f),true,-1,true);
        DrawColoredPolygon(new[]{e+dir*12,e+o*9-dir*7,e-o*9-dir*7},Gold);
        Say(e+new Vector2(0,36),label,13,Gold,1,true,true);
    }
    void Orbit(Hero h,Rect2 r,Func<Vector3,Vector2> project,Func<Vector3,bool> ahead)
    {
        var c=h.Craft!;
        foreach(var w in G.Space.Worlds)
        {
            float d=c.P.DistanceTo(w.P)-w.R; if(!ahead(w.P) || w.Home&&d<2000 || d<w.R*.5f) continue;
            var p=project(w.P+h.Cam.Basis.Y*w.R*1.15f); if(!r.HasPoint(p)) continue;
            Say(p+new Vector2(0,-6),w.Name,16,w.Alive?Mint:Ice,1,true,true); Say(p+new Vector2(0,11),$"{d/1000:0.0} km",13,Soft,1,false,true);
        }
        if(c.Near is {Home:true} && G.Home!=null && c.Altitude<4500 && c.P.DistanceTo(G.Home.Pad)>90 && ahead(G.Home.Pad)) { var p=project(G.Home.Pad+Vector3.Up*8); if(r.HasPoint(p)) { DrawArc(p,9,0,Mathf.Tau,24,Mint,2.5f,true); Say(p+new Vector2(0,-16),$"{G.Home.Name}  {c.P.DistanceTo(G.Home.Pad):0} m",15,Mint,1,true,true); } }
        foreach(var d in G.Space.Drones) if(d.P.DistanceTo(c.P)<1600 && ahead(d.P)) { var p=project(d.P); if(r.HasPoint(p)) { DrawArc(p,16,0,Mathf.Tau,24,Coral,2,true); Bar(new(p.X-16,p.Y+20,32,4),d.Hp,Coral); } }
        float speed=c.Speed; string v=speed>1000?$"{speed/1000:0.0} km/s":$"{speed:0} m/s";
        Say(new(r.End.X-20,r.End.Y-30),$"{v}   altitude {(c.Altitude>1000?$"{c.Altitude/1000:0.0} km":$"{c.Altitude:0} m")}",16,Ice,2,true,true);
        var near=c.Near!;
        if(!near.Home && c.Altitude<near.R*2.4f)
        {
            float x=r.End.X-232,y=G.Heroes.Count>1?74:18; Panel(new(x,y,214,112),Fade(Ink,.62f),16);
            Say(new(x+16,y+26),near.Name,17,Ice,0,true); Say(new(x+198,y+26),near.Alive?"Vivant":near.People!=null?"Habité":near.Stage,14,near.Alive?Mint:Gold,2);
            (string,float,Color)[] g={("Air",near.ShowAir,Sky),("Eau",near.ShowSea,new("4f9dff")),("Vie",near.ShowLife,Mint)};
            for(int i=0;i<3;i++) { Say(new(x+16,y+51+i*21),g[i].Item1,14,Soft); Bar(new(x+58,y+42+i*21,140,8),g[i].Item2,g[i].Item3); }
        }
    }
    void PhaseCard()
    {
        var (title,line,time,full)=G.Card; if(time<=0 || full<=0) return;
        float a=Math.Min(1,Math.Min(time*1.6f,(full-time)*2.4f)); bool phase=Game.Stages.Any(s=>s.Name==title) && full>4;
        float y=phase?Size.Y*.3f:Size.Y*.215f;
        if(phase) Say(new(Size.X/2,y-52),$"Échelle : {Game.Stages[G.Phase].Scale}",18,Fade(Mint,a),1,true,true);
        Say(new(Size.X/2,y),title,phase?58:32,Fade(Ice,a),1,true,true);
        var lines=Wrap(line,19,Math.Min(760,Size.X-60)); for(int i=0;i<lines.Count;i++) Say(new(Size.X/2,y+(phase?38:32)+i*25),lines[i],19,Fade(Ice,a*.95f),1,false,true);
    }

    // ---- Menus ----------------------------------------------------------
    (string Label,Action Do)[] Items()
    {
        if(G.Now==Game.State.Title)
        {
            var list=new List<(string,Action)>();
            if(Game.HasSave) list.Add(("Continuer",()=>{ if(G.Load()) G.Resume(); else wait="Sauvegarde illisible"; }));
            list.Add(("Nouvelle lignée",()=>{ players=1; G.Now=Game.State.Origin; })); list.Add(("Deux joueurs, écran partagé",()=>{ players=2; G.Now=Game.State.Origin; }));
            list.Add(("Plein écran",G.Fullscreen)); list.Add(("Version 1.7 (laboratoire)",G.Archive)); list.Add(("Quitter",G.Quit));
            return list.ToArray();
        }
        return new (string,Action)[]{("Reprendre",G.Resume),("Sauvegarder",()=>wait=G.Save()?"Partie sauvegardée":"La sauvegarde a échoué"),(G.Heroes.Count>1?"Retirer le joueur 2":"Ajouter un joueur 2",()=>{ G.Partner(); G.Resume(); }),
            ("Plein écran",G.Fullscreen),("Menu principal",()=>{ G.Save(); G.Fresh(1); G.Now=Game.State.Title; Cursor=0; }),("Quitter",G.Quit)};
    }
    Rect2 Item(int i)=>G.Now==Game.State.Title?new(Size.X*.075f,Size.Y*.46f+i*49,330,42):new(Size.X/2-430,Size.Y/2-110+i*50,300,42);
    internal void Menu(InputEvent e,Key key)
    {
        var items=Items(); if(Cursor>=items.Length) Cursor=0;
        if(e is InputEventMouseMotion m) { for(int i=0;i<items.Length;i++) if(Item(i).HasPoint(m.Position)) Cursor=i; }
        var joy=e is InputEventJoypadButton {Pressed:true} j?j.ButtonIndex:JoyButton.Invalid;
        if(key is Key.Down or Key.S || joy==JoyButton.DpadDown) { Cursor=(Cursor+1)%items.Length; G.Sound.Play("click"); }
        if(key is Key.Up or Key.W or Key.Z || joy==JoyButton.DpadUp) { Cursor=(Cursor+items.Length-1)%items.Length; G.Sound.Play("click"); }
        bool go=key is Key.Enter or Key.KpEnter or Key.Space || joy==JoyButton.A;
        if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} b) for(int i=0;i<items.Length;i++) if(Item(i).HasPoint(b.Position)) { Cursor=i; go=true; break; }
        if(go) { wait=""; G.Sound.Play("click"); items[Cursor].Do(); }
    }
    void Options()
    {
        var items=Items(); if(Cursor>=items.Length) Cursor=0;
        for(int i=0;i<items.Length;i++)
        {
            var r=Item(i); bool on=i==Cursor;
            Panel(r,on?Mint:Fade(Ink,.66f),21); Say(r.Position+new Vector2(22,28),items[i].Label,18,on?Ink:Ice,0,on);
        }
        if(wait!="") Say(Item(items.Length).Position+new Vector2(6,24),wait,16,Gold,0,true,true);
    }
    void Title()
    {
        DrawRect(new(0,0,Size.X,Size.Y),Fade(Ink,.16f));
        float x=Size.X*.075f;
        Say(new(x,Size.Y*.27f),"Sporlike",104,Ice,0,true,true);
        Say(new(x+4,Size.Y*.27f+42),"Ce que tu vis devient ce que tu es.",22,Ice,0,false,true);
        if(G.Codex.Lore>0) Say(new(x+4,Size.Y*.27f+72),$"Encyclopédie : {G.Codex.Traits.Count} mutations, {G.Codex.Recipes.Count} recettes, {G.Codex.Titans.Count} titans",16,Soft,0,false,true);
        Options();
        Say(new(Size.X-24,Size.Y-20),"Version 3.0",14,Soft,2,false,true);
    }
    void Pause()
    {
        DrawRect(new(0,0,Size.X,Size.Y),Fade(Ink,.62f));
        Say(new(Size.X/2-430,Size.Y/2-142),"Pause",44,Ice,0,true);
        Options();
        float x=Size.X/2-80,y=Size.Y/2-210; Panel(new(x,y,530,460),Fade(Ink,.8f),20);
        Say(new(x+262,y+36),"Joueur 1",15,Mint,1,true); Say(new(x+372,y+36),"Joueur 2",15,new("d48bff"),1,true); Say(new(x+472,y+36),"Manette",15,Sky,1,true);
        string[,] rows=new string[15,4]; var acts=new[]{(Act.Attack,"Mordre, frapper, récolter"),(Act.Jump,"Sauter, nager vers le haut"),(Act.Down,"Plonger, marcher sans bruit, creuser"),(Act.Dash,"Ruée, sprint"),(Act.Use,"Agir, chanter, nourrir"),(Act.Item,"Utiliser l’objet choisi"),(Act.Focus,"Objet suivant"),(Act.Power,"Pouvoir (avec Plonger : changer)"),(Act.Panel,"Carnet : sac, arbre, meute, monde"),(Act.Whistle,"Ordres à la meute"),(Act.Evolve,"Muer (éditeur)"),(Act.Build,"Poser, bâtir")};
        rows[0,0]="Se déplacer"; rows[0,1]=G.Heroes[0].Pad.MoveName; rows[0,2]="Flèches"; rows[0,3]="Stick"; var two=G.Heroes.Count>1?G.Heroes[1].Pad:new Pad(1);
        for(int i=0;i<acts.Length;i++) { rows[i+1,0]=acts[i].Item2; rows[i+1,1]=G.Heroes[0].Pad.Name(acts[i].Item1); rows[i+1,2]=two.Name(acts[i].Item1); rows[i+1,3]=Pad.JoyName(acts[i].Item1); }
        rows[13,0]="Choisir un objet"; rows[13,1]="1 à 9"; rows[13,2]=""; rows[13,3]="▲"; rows[14,0]="Reculer, avancer la vue"; rows[14,1]="Molette"; rows[14,2]=$"{Pad.Cap(Key.N)} / {Pad.Cap(Key.M)}"; rows[14,3]="◄";
        for(int i=0;i<rows.GetLength(0);i++)
        {
            float ry=y+66+i*26; Say(new(x+20,ry),rows[i,0],14,Ice);
            for(int k=1;k<4;k++) Say(new(x+(k==1?262:k==2?372:472),ry),rows[i,k],14,Soft,1);
        }
    }

    // ---- Éditeur ---------------------------------------------------------
    void DrawEditor(Editor e)
    {
        var mouse=e.Pointer;
        // Palette
        Panel(e.Side,Fade(Ink,.84f),18);
        var pages=e.ForShip?new[]{"Coque","Vol","Outils"}:new[]{"Bouche","Sens","Nage","Pattes","Bras","Défense","Charme"};
        for(int i=0;i<pages.Length;i++) { var r=e.TabBox(i); bool on=e.Tab==i; Panel(r,on?Mint:r.HasPoint(mouse)?new("1c4a57"):new("12333f"),9); Say(r.GetCenter()+new Vector2(0,5),pages[i],14,on?Ink:Ice,1,on); }
        var list=e.Shown;
        for(int i=0;i<list.Count;i++)
        {
            var p=list[i]; var r=e.Slot(i); if(r.Position.Y>e.Side.End.Y-100 || r.Position.Y<e.Grid.Position.Y-30) continue;
            bool known=G.Known.Contains(p.Id),pay=p.Cost<=e.Left,hot=r.HasPoint(mouse)&&e.Grid.HasPoint(mouse)&&e.Held==null;
            Panel(r,hot?new("1d5260"):new("0f2f3b"),12,hot?Mint:null);
            if(e.Icon(p.Id) is {} icon) DrawTextureRect(icon,new(r.Position.X+8,r.Position.Y+2,115,76),false,known?pay?Colors.White:new(1,1,1,.5f):new(.62f,.66f,.72f,.62f));
            Say(new(r.GetCenter().X,r.Position.Y+91),p.Name,13,known?Ice:Soft,1,true);
            if(known) Say(new(r.GetCenter().X,r.Position.Y+108),$"{p.Cost} ADN",12,pay?Mint:Coral,1,true);
            else { bool gene=Tree.PartSource.ContainsKey(p.Id); Say(new(r.GetCenter().X,r.Position.Y+108),gene?"par mutation":"à trouver",12,gene?new Color("c79bff"):Gold,1,true); }
            if(!known) { DrawCircle(r.Position+new Vector2(r.Size.X-15,15),9,Fade(Ink,.85f),true,-1,true); DrawRect(new(r.Position+new Vector2(r.Size.X-19,13),new(8,6)),Soft); DrawArc(r.Position+new Vector2(r.Size.X-15,13),3,Mathf.Pi,Mathf.Tau,10,Soft,1.6f,true); }
        }
        if(e.Held!=null && !e.Floating && e.Side.HasPoint(mouse)) { }
        // Fiche
        Panel(e.Right,Fade(Ink,.84f),18);
        var o=e.Right.Position; var s=e.D.Totals;
        Say(o+new Vector2(16,32),$"{e.Left} ADN",26,e.Left>=0?Mint:Coral,0,true); Say(o+new Vector2(254,30),"disponibles",14,Soft,2);
        (string,float,float)[] rows=e.ForShip?new[]{("Poussée",s.Thrust,8f),("Maniabilité",s.Turn,8),("Tir",s.Attack,8),("Terraformation",s.Beam,8),("Énergie",s.Tank,8),("Blindage",s.Guard,8),("Charme",s.Charm,8)}
            :new[]{("Nage",s.Swim,9f),("Marche",s.Walk,9),("Attaque",s.Attack,9),("Défense",s.Guard,9),("Charme",s.Charm,9),("Perception",s.Sense,9),("Travail",s.Work,9)};
        for(int i=0;i<rows.Length;i++)
        {
            float y=o.Y+62+i*22; Say(new(o.X+16,y),rows[i].Item1,14,Ice); Bar(new(o.X+128,y-9,96,8),rows[i].Item2/rows[i].Item3,i==4&&!e.ForShip?new("ffa8c8"):Mint); Say(new(o.X+254,y),rows[i].Item2.ToString("0.#"),14,Soft,2);
        }
        if(!e.ForShip) { string diet=s.Plant>0&&s.Meat>0?"Omnivore":s.Meat>0?"Carnivore":s.Plant>0?"Herbivore":"Sans bouche"; Say(new(o.X+16,o.Y+224),$"{diet}  ·  masse {e.D.Mass:0.0}  ·  {e.D.Parts.Count}/{Design.MaxParts} pièces",13,Soft); }
        string[] tints=e.ForShip?new[]{"Peau","Ventre","Motif"}:new[]{"Peau","Ventre","Motif","Signe"}; string[] now={e.D.Skin,e.D.Belly,e.D.Mark,e.D.Emblem};
        for(int i=0;i<tints.Length;i++) { var r=e.TintTab(i); bool on=e.Tint==i; Panel(r,on?new("1d5260"):new("12333f"),9,on?Mint:null); DrawCircle(r.Position+new Vector2(11,14),5,new Color(now[i]),true,-1,true); Say(r.Position+new Vector2(19,19),tints[i],e.ForShip?14:12,Ice,0,on); }
        for(int i=0;i<18;i++) { var r=e.Swatch(i); string hex=EditorSwatch(i); Panel(r,new Color(hex),9,now[e.Tint]==hex?Ice:r.HasPoint(mouse)?Mint:null,3); }
        for(int i=0;i<Design.Patterns.Length;i++) { var r=e.PatternBox(i); bool on=e.D.Pattern==i; Panel(r,on?Mint:r.HasPoint(mouse)?new("1c4a57"):new("12333f"),9); Say(r.GetCenter()+new Vector2(0,5),Design.Patterns[i],14,on?Ink:Ice,1,on); }
        if(o.Y+540<Size.Y)
        {
            string tip=Hover(e,list,mouse); var lines=Wrap(tip,14,238); for(int i=0;i<Math.Min((int)((Size.Y-o.Y-510)/20),lines.Count);i++) Say(new(o.X+16,o.Y+494+i*20),lines[i],14,Soft);
        }
        // Nom
        Panel(e.NameBox,Fade(Ink,.84f),20,e.Typing?Mint:null);
        Say(e.NameBox.GetCenter()+new Vector2(0,7),e.Typing?e.Naming+(G.Fx!=null&&Godot.Time.GetTicksMsec()%800<400?"|":" "):e.D.Name,20,Ice,1,true);
        // Poignées de la colonne
        if(e.ShowBones) foreach(var (p,hot) in e.Bones()) { DrawCircle(p,hot?10:6.5f,Fade(Ink,.7f),true,-1,true); DrawCircle(p,hot?7:4.2f,hot?Gold:Ice,true,-1,true); }
        if(e.PickedAt is {} q) DrawArc(q,20,0,Mathf.Tau,40,Gold,2.5f,true);
        if(e.Floating && e.Icon(e.Held!.Id) is {} ghost) DrawTextureRect(ghost,new(mouse-new Vector2(58,42),new(115,84)),false,new(1,1,1,.9f));
        for(int i=0;i<Editor.Actions.Length;i++)
        {
            var r=e.Button(i); bool main=i==4,hot=r.HasPoint(mouse),ok=!main||e.Problem=="";
            Panel(r,main?ok?hot?Ice:Mint:new("31525a"):hot?new("1d5260"):Fade(Ink,.88f),21); Say(r.GetCenter()+new Vector2(0,6),main&&e.ForShip?"Construire":Editor.Actions[i],17,main&&ok?Ink:Ice,1,true);
        }
        float mid=(e.Side.End.X+e.Right.Position.X)/2;
        string say=e.Message!=""?e.Message:e.Problem!=""?e.Problem+".":"";
        if(say!="") Pill(new(mid,Size.Y-88),say,16,Ink,Gold,e.Right.Position.X-e.Side.End.X-20);
        if(G.Heroes.Count>1) Say(new(mid,78),$"Joueur {e.Who.Index+1} façonne sa créature",15,Gold,1,true,true);
    }
    static string EditorSwatch(int i)=>Editor.Palette[i];
    string Hover(Editor e,List<PartInfo> list,Vector2 m)
    {
        for(int i=0;i<list.Count;i++) if(e.Slot(i).HasPoint(m) && e.Grid.HasPoint(m)) return $"{list[i].Name} : {list[i].Effect}."+(G.Known.Contains(list[i].Id)?"":$" Comment l’obtenir ? {Design.HowTo(list[i].Id)}.");
        if(e.Held!=null) return "Molette : taille. Flèches : rotation. Lâche hors du corps pour retirer la pièce.";
        if(e.Picked!=null) return $"{Design.Info(e.Picked.Id).Name} : {Design.Info(e.Picked.Id).Effect}. Flèches ou molette pour ajuster, Suppr pour retirer.";
        if(e.BoneAt(m)>=0) return "Tire pour plier ou allonger le corps. Molette : épaisseur.";
        return "Glisse une pièce sur le corps. Tire les points blancs pour le modeler. Fais glisser le vide pour tourner.";
    }
}
