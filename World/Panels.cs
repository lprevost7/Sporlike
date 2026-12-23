using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Survie à l’écran, bifurcations, carnet et bilan de fin. Tout se clique, à la souris ou au stick.
public partial class Hud
{
    readonly List<(Rect2 R,Action Do)> zones=new();
    readonly Dictionary<string,Texture2D> icons=new();
    Vector2 pointer=new(640,360); float scroll,scrollMax; int players=1,bag=-1; bool fromChest; string focus="feu",recipe=""; int member=-1; ImageTexture? chart; float chartAge;
    static readonly Color Violet=new("c79bff"),Rose=new("ff8fb6"),Deep=new("0b2531"),Slate=new("12333f");
    static readonly Color[] Tones={new("ff9a4d"),new("9fe05a"),new("c3ccd6"),new("a99bff"),new("5fc8f0"),new("ffd06b"),new("ff9fc4"),new("62f0be"),new("ff7d6b")};

    internal Texture2D Icon(string id)
    {
        if(icons.TryGetValue(id,out var t)) return t;
        var booth=new SubViewport{Size=new(112,112),TransparentBg=true,OwnWorld3D=true,Msaa3D=Viewport.Msaa.Msaa4X,RenderTargetUpdateMode=SubViewport.UpdateMode.Once};
        var mesh=Models.Of(id); var box=mesh.GetAabb(); var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); m.SetShaderParameter("tint",new Color("e06b4f"));
        booth.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=m}); booth.AddChild(new DirectionalLight3D{RotationDegrees=new(-46,-38,0),LightEnergy=1.35f});
        var env=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(0,0,0,0),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("c8dcea"),AmbientLightEnergy=.65f};
        float reach=Math.Max(.2f,box.Size.Length()); var c=box.GetCenter(); var cam=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=reach*.92f,Environment=env,Near=.01f}; booth.AddChild(cam); AddChild(booth);
        cam.LookAtFromPosition(c+new Vector3(.8f,.6f,.9f)*reach*1.5f,c,Vector3.Up);
        return icons[id]=booth.GetTexture();
    }
    internal void Pointing(float dt)
    {
        if(G.Now is not (Game.State.Panel or Game.State.Fork or Game.State.Over or Game.State.Origin)) return;
        var stick=Vector2.Zero; foreach(int j in Godot.Input.GetConnectedJoypads()) { var v=new Vector2(Godot.Input.GetJoyAxis(j,JoyAxis.LeftX),Godot.Input.GetJoyAxis(j,JoyAxis.LeftY)); if(v.Length()>.2f) stick=v; float w=Godot.Input.GetJoyAxis(j,JoyAxis.RightY); if(Math.Abs(w)>.3f) scroll=Mathf.Clamp(scroll+w*dt*700,0,scrollMax); }
        if(stick!=Vector2.Zero) { pointer=(pointer+stick*dt*720).Clamp(Vector2.Zero,Size); virtualCursor=true; }
    }
    bool virtualCursor;
    internal void Feed(InputEvent e,Key key)
    {
        if(e is InputEventMouseMotion m) { pointer=m.Position; virtualCursor=false; }
        if(e is InputEventMouseButton {Pressed:true} b)
        {
            pointer=b.Position;
            if(b.ButtonIndex==MouseButton.WheelDown) scroll=Math.Min(scrollMax,scroll+54); if(b.ButtonIndex==MouseButton.WheelUp) scroll=Math.Max(0,scroll-54);
            if(b.ButtonIndex==MouseButton.Left) Click();
        }
        if(e is InputEventPanGesture pan) scroll=Mathf.Clamp(scroll+pan.Delta.Y*22,0,scrollMax);
        if(e is InputEventJoypadButton {Pressed:true} j) { if(j.ButtonIndex==JoyButton.A) Click(); else if(j.ButtonIndex is JoyButton.B or JoyButton.RightStick or JoyButton.Start && G.Now==Game.State.Panel) G.ClosePanel(); else if(j.ButtonIndex is JoyButton.LeftShoulder or JoyButton.RightShoulder && G.Now==Game.State.Panel) Turn(j.ButtonIndex==JoyButton.LeftShoulder?-1:1); }
        if(key==Key.None) return;
        switch(G.Now)
        {
            case Game.State.Fork: int n=key switch { Key.Key1 or Key.Kp1=>0,Key.Key2 or Key.Kp2=>1,Key.Key3 or Key.Kp3=>2,_=>-1 }; if(e is InputEventKey k && k.PhysicalKeycode is >=Key.Key1 and <=Key.Key3) n=(int)(k.PhysicalKeycode-Key.Key1); if(n>=0 && G.ForkTime>.6f) G.Choose(n); break;
            case Game.State.Panel:
                if(key is Key.Escape or Key.Tab or Key.Backspace) G.ClosePanel(); else if(key is Key.Right or Key.D) Turn(1); else if(key is Key.Left or Key.A or Key.Q) Turn(-1);
                else if(key is Key.Down or Key.S) scroll=Math.Min(scrollMax,scroll+60); else if(key is Key.Up or Key.W or Key.Z) scroll=Math.Max(0,scroll-60); break;
            case Game.State.Origin: if(key==Key.Escape) G.Now=Game.State.Title; else if(key==Key.Enter) { G.Begin(players); } break;
            case Game.State.Over: if(key is Key.Enter or Key.Space && Cursor==0) { Cursor=1; } break;
        }
    }
    void Turn(int d) { int n=G.Home!=null?5:4; G.Page=(G.Page+n+d)%n; scroll=0; bag=-1; G.Sound.Play("click"); }
    void Click() { for(int i=zones.Count-1;i>=0;i--) if(zones[i].R.HasPoint(pointer)) { G.Sound.Play("click"); zones[i].Do(); return; } }
    bool Hot(Rect2 r)=>r.HasPoint(pointer);
    void Button(Rect2 r,string label,Action act,bool main=false,bool on=true,int size=15) { bool hot=Hot(r)&&on; Panel(r,main?on?hot?Ice:Mint:new("2b4a53"):hot?new("1d5260"):Slate,Math.Min(16,r.Size.Y/2)); Say(r.GetCenter()+new Vector2(0,size*.36f),label,size,main&&on?Ink:on?Ice:Soft,1,main); if(on) zones.Add((r,act)); }
    void Shade(float a=.62f)=>DrawRect(new(0,0,Size.X,Size.Y),Fade(Ink,a));
    void Cross() { if(virtualCursor) { DrawCircle(pointer,7,Ink,true,-1,true); DrawCircle(pointer,5,Gold,true,-1,true); } }
    void Item(Rect2 r,Stack? s,bool on)
    {
        bool hot=Hot(r); Panel(r,on?new("15505a"):hot?new("1a4552"):Fade(Deep,.92f),9,on?Mint:null);
        if(s==null) return; var it=Goods.Get(s.Id); float k=r.Size.X;
        DrawTextureRect(Icon(s.Id),new(r.Position+Vector2.One*k*.09f,Vector2.One*k*.82f),false);
        if(s.N>1) Say(r.End-new Vector2(5,5),s.N.ToString(),(int)(k*.26f),Ice,2,true,true);
        if(s.Q>1) for(int i=0;i<s.Q-1;i++) DrawCircle(r.Position+new Vector2(8+i*8,8),3,i==2?Gold:Violet,true,-1,true);
        if(it.Wear>0) Bar(new(r.Position.X+6,r.End.Y-7,k-12,4),s.Wear,s.Wear<.25f?Coral:Mint);
    }

    // ---- Pendant l’action --------------------------------------------------------
    void Body(Hero h,float x,float y)
    {
        Panel(new(x,y,236,154),Fade(Ink,.66f),16);
        DrawCircle(new(x+22,y+23),9,new Color(h.Plan.Skin),true,-1,true); DrawCircle(new(x+22,y+23),4,new Color(h.Plan.Emblem),true,-1,true);
        Say(new(x+38,y+29),h.Plan.Name,17,Ice,0,true); Say(new(x+222,y+28),$"gén. {h.Gene.Generation}",13,Soft,2);
        bool blink=G.Time%.5f<.25f;
        void Row(int i,string name,float v,Color c,bool alarm=false) { float ry=y+47+i*19; Say(new(x+14,ry+5),name,12,alarm&&blink?Ice:Soft); Bar(new(x+74,ry-4,148,9),v,alarm&&blink?Ice:c); }
        Row(0,"Vie",h.Hp,Coral,h.Hp<.3f); Row(1,"Faim",h.Food/100,new("ffb27a"),h.Food<20); Row(2,"Souffle",h.Stamina,Gold);
        // Température : le trait central est l’équilibre.
        float ty=y+104; Say(new(x+14,ty+5),"Corps",12,Math.Abs(h.Warm)>55&&blink?Ice:Soft); Panel(new(x+74,ty-4,148,9),Fade(Ink,.8f),4); float w=h.Warm/100*74; if(Math.Abs(w)>1) DrawRect(new(w<0?x+148+w:x+148,ty-3,Math.Abs(w),7),w<0?Sky:new("ff7a3d")); DrawRect(new(x+147,ty-6,2,13),Ice);
        Row(4-0,"Mutation",h.Fork,Violet,h.Fork>=1);
        float cy=y+166; var chips=new List<(string,Color)>();
        if(h.Tox>12) chips.Add(($"Poison {h.Tox:0}",new("a6f04a"))); if(h.Fatigue>55) chips.Add(($"Fatigue {h.Fatigue:0}",Soft)); if(h.Breath<.98f) chips.Add(($"Air {h.Breath*100:0}",Sky)); if(h.Bleed>0) chips.Add(("Saigne",Coral)); if(h.Fracture>0) chips.Add(($"Fracture {h.Fracture:0} s",Coral));
        if(h.Burning>0) chips.Add(("Brûle",new("ff8a3d"))); if(h.Sick!="") chips.Add((h.Sick switch { "fievre"=>"Fièvre","vers"=>"Vers",_=>"Infection" },new("c8e05a"))); if(h.Grown<1) chips.Add(($"Jeune {h.Grown*100:0} %",Mint)); if(h.Visible<.4f) chips.Add(("Caché",Violet)); if(h.Age>h.Lifespan*.85f) chips.Add(("Vieux",Soft));
        float cx=x; foreach(var (text,c) in chips) { float cw=Wide(text,13,true)+18; if(cx+cw>x+250) { cx=x; cy+=26; } Panel(new(cx,cy,cw,22),Fade(Ink,.75f),11,Fade(c,.8f),1); Say(new(cx+cw/2,cy+16),text,13,c,1,true); cx+=cw+5; }
    }
    void Dial(Hero h,Rect2 r)
    {
        float x=r.End.X-232,y=18; Panel(new(x,y,214,78),Fade(Ink,.62f),16); var c=new Vector2(x+34,y+39);
        DrawCircle(c,20,G.IsDay?new("2f7fb0"):new Color("16203f"),true,-1,true); float a=G.DayTurn*Mathf.Tau-Mathf.Pi/2; DrawCircle(c+new Vector2(-Mathf.Cos(a+Mathf.Pi/2),-Mathf.Sin(a+Mathf.Pi/2))*13,5,G.RedMoon?Coral:G.IsDay?Gold:Ice,true,-1,true); DrawLine(c+new Vector2(-20,0),c+new Vector2(20,0),Fade(Ice,.4f),1.5f,true);
        var b=Biomes.Of(G.Land.Where(h.P)); float t=G.Ambient(h.P,h); bool bad=t<h.ColdLimit||t>h.HeatLimit;
        Say(new(x+64,y+31),b.Name,16,Ice,0,true); Say(new(x+64,y+51),$"{t:0}°",16,bad?t<h.ColdLimit?Sky:new("ff8a4d"):Mint,0,true); Say(new(x+104,y+51),$"supporte {h.ColdLimit:0} à {h.HeatLimit:0}",12,Soft);
        string sky=G.Event switch { "lune"=>"Lune rouge","eruption"=>"Éruption","meteores"=>"Pluie d’étoiles","secheresse"=>"Sécheresse",_=>G.Weather switch { ""=>"","pluie"=>"Pluie","orage"=>"Orage","blizzard"=>"Blizzard","canicule"=>"Canicule","sable"=>"Tempête de sable",_=>"Brume toxique" } }; if(sky!="") Say(new(x+64,y+68),sky,13,Gold,0,true);
    }
    float Hotbar(Hero h,Rect2 r)
    {
        int n=h.Bag.Slots.Count; bool split=G.Heroes.Count>1; float s=split?40:n>12?44:50; int per=split?8:Math.Min(n,12); int rows=(n+per-1)/per; float top=r.End.Y-14-rows*(s+5);
        for(int i=0;i<n;i++) { int row=i/per,count=Math.Min(per,n-row*per); float x=r.GetCenter().X-count*(s+5)/2+i%per*(s+5); var box=new Rect2(x,top+row*(s+5),s,s); Item(box,h.Bag.Slots[i],i==h.Slot); if(i<9&&!split&&h.Index==0) Say(box.Position+new Vector2(s-5,13),(i+1).ToString(),11,Fade(Ice,.5f),2); }
        if(h.Selected is {} sel && h.Prompt=="" && h.Hint=="") Say(new(r.GetCenter().X,top-9),Goods.Get(sel.Id).Name+(sel.Q>1?$" ({Goods.Quality[sel.Q]})":""),14,Ice,1,true,true);
        return rows*(s+5)-6;
    }
    void OrderStrip(Hero h,Rect2 r,float bottom)
    {
        int n=Beast.Orders.Length; bool narrow=r.Size.X<900; float w=narrow?(r.Size.X-16)/n:128; float x=r.GetCenter().X-w*n/2,y=bottom-104;
        Say(new(r.GetCenter().X,y-12),$"Ordre pour {(G.Heroes.Count>1?"tes compagnons":"la meute")}  ·  {G.Pack.Count}/{G.PackLimit} membres",15,Ice,1,true,true);
        for(int i=0;i<n;i++) { var b=new Rect2(x+i*w+3,y,w-6,62); bool on=i==h.Choice; Panel(b,on?new("15505a"):Fade(Ink,.86f),10,on?Mint:null); if(!narrow) Say(b.Position+new Vector2(9,17),(i+1).ToString(),12,Soft); var lines=Wrap(Beast.Orders[i],narrow?10:14,w-12,true); for(int k=0;k<Math.Min(2,lines.Count);k++) Say(new(b.GetCenter().X,y+(lines.Count>1?30:38)+k*17),lines[k],narrow?10:14,on?Mint:Ice,1,true); }
    }
    // Repères dans le monde : objets, écho, flair, dangers signalés.
    void World3(Hero h,Rect2 r,Func<Vector3,Vector2> project,Func<Vector3,bool> ahead)
    {
        float sense=2.6f+h.Body.Sense*.55f+h.M.Sense*.8f; int shown=0;
        foreach(var d in G.Drops) { float gap=d.P.DistanceTo(h.P); if(gap>sense+3 || !ahead(d.P) || shown>7) continue; var p=project(d.P+Vector3.Up*.7f); if(!r.HasPoint(p)) continue; shown++; Say(p,Goods.Get(d.S.Id).Name+(d.S.N>1?$" ×{d.S.N}":""),13,new Color(Goods.Get(d.S.Id).Color).Lightened(.35f),1,true,true); }
        // La ressource visée, avec ce qu’elle donne et ce qu’elle exige
        var aim=G.Land.Near(h.P,h.Size+2.4f).Where(p=>Harvests.Of(p.Kind)!=null&&(p.P-h.P).Normalized().Dot(h.Front)>.2f).OrderBy(p=>p.P.DistanceTo(h.P)).FirstOrDefault();
        if(aim!=null && h.Prompt=="" && ahead(aim.P)) { var y=Harvests.Of(aim.Kind)!; var p=project(aim.P+Vector3.Up*Math.Min(2.4f,1.5f*aim.Scale)); if(r.HasPoint(p)) { var it=Goods.Get(y.Drops[0].Id); int need=Math.Max(y.Pick,y.Axe); bool ok=need==0||h.Best(y.Pick>0).Tier>=need; DrawTextureRect(Icon(it.Id),new(p-new Vector2(15,30),new(30,30)),false,ok?Colors.White:new(1,1,1,.5f)); Say(p+new Vector2(0,13),ok?it.Name:y.Pick>0?$"Pioche niveau {need}":"Hache ou griffes",13,ok?Ice:Coral,1,true,true); if(aim.Hits>0) Bar(new(p.X-20,p.Y+18,40,5),1-aim.Hits/(float)y.Hits,Gold); } }
        if(h.Reveal>0)
        {
            float far=(h.Plan.Has("oreille")?70:38)+8*h.Gene.Level("echo");
            foreach(var b in G.Beasts) if(b.Friend==null&&b.P.DistanceTo(h.P)<far&&ahead(b.P)) { var p=project(b.P); if(r.HasPoint(p)) DrawArc(p,7+b.Size*4,0,Mathf.Tau,20,b.Kind.Hunter?Coral:Sky,2,true); }
            foreach(var q in G.Land.Near(h.P,far*.8f)) if(q.Kind is PropKind.Ore or PropKind.Iron or PropKind.Shard or PropKind.Obsidian or PropKind.Glowcap&&ahead(q.P)) { var p=project(q.P+Vector3.Up*.6f); if(r.HasPoint(p)) DrawTextureRect(Icon(Harvests.Of(q.Kind)!.Drops[0].Id),new(p-Vector2.One*11,Vector2.One*22),false,new(1,1,1,Math.Min(1,h.Reveal*.4f))); }
        }
        else if(h.Gene.Has("flair")||h.Plan.Has("antenne")) { int n=0; foreach(var q in G.Land.Near(h.P,h.Gene.Has("flair")?34:20).Where(q=>q.Kind is PropKind.Bush or PropKind.Root or PropKind.Shroom or PropKind.Flint or PropKind.Ore or PropKind.Kapok or PropKind.Bones).OrderBy(q=>q.P.DistanceTo(h.P)).Take(7)) { if(q.P.DistanceTo(h.P)<6 || !ahead(q.P)) continue; var p=project(q.P+Vector3.Up*1.2f); if(r.HasPoint(p)&&n++<5) DrawTextureRect(Icon(Harvests.Of(q.Kind)!.Drops[0].Id),new(p-Vector2.One*10,Vector2.One*20),false,new(1,1,1,.55f)); } }
        foreach(var t in G.Tips) { if(!ahead(t.P)||t.P.DistanceTo(h.P)<5||Terrain.Below(t.P)!=Terrain.Below(h.P)) continue; var p=project(t.P+Vector3.Up*4); if(r.Grow(-20).HasPoint(p)) { DrawCircle(p,4,Violet,true,-1,true); Say(p+new Vector2(0,-9),$"{t.Text}  {t.P.DistanceTo(h.P):0} m",13,Violet,1,true,true); } }
        foreach(var e in G.Eggs) if(e.P.DistanceTo(h.P)<24&&ahead(e.P)) { var p=project(e.P+Vector3.Up*1.1f); if(r.HasPoint(p)) { Bar(new(p.X-24,p.Y,48,6),1-e.Time/e.Full,Rose); Say(p+new Vector2(0,-6),e.Hp<.99f?$"Œuf, froid ! {e.Hp*100:0} %":"Œuf",13,e.Hp<.99f?Sky:Rose,1,true,true); } }
        var titan=G.Beasts.Find(b=>b.Kind.Titan&&b.Roused&&b.P.DistanceTo(h.P)<70);
        if(titan!=null) { float w=Math.Min(440,r.Size.X-60),x=r.GetCenter().X-w/2,y=r.Position.Y+(G.Heroes.Count>1?150:128); Say(new(r.GetCenter().X,y),titan.Label,19,Coral,1,true,true); Bar(new(x,y+9,w,11),titan.Hp,Coral); }
    }

    // ---- Bifurcation ------------------------------------------------------------------
    // Chaque carte montre ta créature telle qu’elle deviendra.
    readonly List<(SubViewport Booth,Figure Fig)> visions=new(); List<Trait>? dreamed;
    internal void Dream(float dt)
    {
        if(G.Now!=Game.State.Fork) { if(visions.Count>0) { foreach(var v in visions) v.Booth.QueueFree(); visions.Clear(); dreamed=null; } return; }
        if(dreamed!=G.Cards)
        {
            foreach(var v in visions) v.Booth.QueueFree(); visions.Clear(); dreamed=G.Cards;
            foreach(var t in G.Cards)
            {
                var plan=G.Forker!.Plan.Copy(); if(t.Parts.Length>0&&!t.Parts.Any(plan.Has)) Game.Graft(plan,t.Parts[0]);
                var booth=new SubViewport{Size=new(440,280),TransparentBg=true,OwnWorld3D=true,Msaa3D=Viewport.Msaa.Msaa2X,RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
                var fig=new Figure(booth,plan){Star=true}; fig.Paint(); if(t.Id=="camouflage") fig.Hide=.75f; if(t.Id=="gigantisme") fig.Root.Scale=Vector3.One*1.25f; if(t.Id=="petitesse") fig.Root.Scale=Vector3.One*.7f;
                booth.AddChild(new DirectionalLight3D{RotationDegrees=new(-42,-35,0),LightEnergy=1.4f}); var box=fig.Shape.Mesh.GetAabb(); var c=box.GetCenter(); float reach=box.Size.Length();
                var env=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(0,0,0,0),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("bfd8e8"),AmbientLightEnergy=.7f};
                var cam=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=Math.Max(box.Size.Y*1.2f,reach*.66f),Environment=env,Near=.01f}; booth.AddChild(cam); AddChild(booth); cam.LookAtFromPosition(c+new Vector3(.9f,.42f,-.75f)*reach*1.6f,c,Vector3.Up); visions.Add((booth,fig));
            }
        }
        foreach(var v in visions) { v.Fig.Animate(dt,v.Fig.Plan.HasLegs?.9f:.6f,!v.Fig.Plan.HasLegs); v.Fig.Root.RotateY(dt*.35f); }
    }
    void DrawFork()
    {
        var h=G.Forker!; Shade(.7f); float cx=Size.X/2; float grow=Math.Min(1,G.ForkTime*2.4f);
        Say(new(cx,Size.Y/2-248),G.Special?"Le cœur réveille un gène enfoui":"Bifurcation",44,Ice,1,true); Say(new(cx,Size.Y/2-216),(G.Heroes.Count>1?$"Joueur {h.Index+1} : une":"Une")+" seule direction. Ce choix ne se reprend pas.",18,Soft,1);
        int n=G.Cards.Count; float w=Math.Min(330,(Size.X-60)/n-16),x0=cx-(n*(w+18)-18)/2,y=Size.Y/2-188+30*(1-grow);
        for(int i=0;i<n;i++)
        {
            var t=G.Cards[i]; var r=new Rect2(x0+i*(w+18),y,w,440); bool hot=Hot(r); var tone=Tones[(int)t.Branch]; int pick=i;
            Panel(r,hot?new("143f4c"):Deep,18,hot?tone:Fade(tone,.35f)); if(G.ForkTime>.6f) zones.Add((r,()=>G.Choose(pick)));
            Say(new(r.Position.X+18,y+30),Tree.Branches[(int)t.Branch].ToUpperInvariant(),12,tone,0,true); Say(new(r.End.X-16,y+30),(i+1).ToString(),14,Soft,2,true);
            Say(new(r.Position.X+18,y+62),t.Name,w<280?20:25,Ice,0,true); float ty=y+90;
            void Text(string s,Color c,int size=15,int max=4) { var lines=Wrap(s,size,w-36); for(int k=0;k<Math.Min(max,lines.Count);k++) { Say(new(r.Position.X+18,ty),lines[k],size,c); ty+=size+5; } ty+=5; }
            Text("+  "+t.Plus,Mint); Text("−  "+t.Minus,Coral);
            var why=t.From.OrderByDescending(d=>h.Lived[(int)d]).Take(2).Where(d=>h.Lived[(int)d]>2).Select(d=>Tree.Drives[(int)d]).ToList(); Text(h.Gene.Carries(t.Id)?"Tu portais déjà ce gène en silence.":why.Count>0?"Né de ton vécu : "+string.Join(" et ",why)+".":"Une mutation inattendue.",Soft,14,2);
            if(t.Recessive) Text("Récessif : tes petits devront le recevoir des deux parents.",Violet,14,2);
            if(t.Power!="") Text($"Pouvoir : {Hero.PowerNames[t.Power]}",Gold,14,1);
            var syn=Tree.Synergies.Where(s=>s.A==t.Id&&h.Gene.Has(s.B)||s.B==t.Id&&h.Gene.Has(s.A)).ToList(); if(syn.Count>0) Text($"Synergie : {syn[0].Name}",Gold,14,1);
            var bars=t.Bars.Concat(Tree.All.Where(o=>o.Bars.Contains(t.Id)).Select(o=>o.Id)).Distinct().Select(id=>Tree.Get(id).Name).ToList(); if(bars.Count>0) Text("Ferme : "+string.Join(", ",bars),new("ffb3a4"),14,2);
            if(i<visions.Count) { float vw=w-24,vh=vw*280/440,room=r.End.Y-(G.OnlyOnce==i?66:36)-ty; if(vh>room) { vw*=room/vh; vh=room; } if(vh>50) DrawTextureRect(visions[i].Booth.GetTexture(),new(r.GetCenter().X-vw/2,r.End.Y-(G.OnlyOnce==i?66:36)-vh,vw,vh),false); }
            if(t.Parts.Length>0) Say(new(r.Position.X+18,r.End.Y-(G.OnlyOnce==i?52:18)),"Pièce : "+string.Join(", ",t.Parts.Select(p=>Design.Info(p).Name)),14,Ice,0,true);
            if(G.OnlyOnce==i) { Panel(new(r.Position.X+14,r.End.Y-40,w-28,27),Fade(Gold,.16f),13,Gold,1); Say(new(r.GetCenter().X,r.End.Y-21),"Occasion unique : maintenant ou jamais",13,Gold,1,true); }
        }
        Cross();
    }

    // ---- Carnet --------------------------------------------------------------------------
    static readonly string[] Pages={"Sac et fabrication","Évolution","Meute","Monde","Tribu"};
    void DrawPanel()
    {
        Shade(.74f); var h=G.Reader!; int n=G.Home!=null?5:4; float w=Math.Min(1240,Size.X-28),x=(Size.X-w)/2,y=18; for(int i=0;i<n;i++) { var r=new Rect2(x+i*190,y,182,38); bool on=G.Page==i; int k=i; Panel(r,on?Mint:Hot(r)?new("1d5260"):Fade(Slate,.95f),14); Say(r.GetCenter()+new Vector2(0,6),Pages[i],16,on?Ink:Ice,1,on); zones.Add((r,()=>{ G.Page=k; scroll=0; bag=-1; })); }
        Button(new(x+w-110,y,110,38),"Fermer",G.ClosePanel);
        var area=new Rect2(x,y+50,w,Size.Y-y-66); Panel(area,Fade(Ink,.93f),20);
        switch(G.Page) { case 0: PageBag(h,area); break; case 1: PageTree(h,area); break; case 2: PagePack(h,area); break; case 3: PageWorld(h,area); break; case 4: PageTribe(area); break; }
        Cross();
    }
    void PageBag(Hero h,Rect2 a)
    {
        float x=a.Position.X+22,y=a.Position.Y+34; const float s=62; Say(new(x,y),$"Sac  {h.Bag.Slots.Count(q=>q!=null)}/{h.Bag.Slots.Count}",18,Ice,0,true); Say(new(x+385,y),h.Hands switch { 0=>"Sans bras : 2 emplacements",1=>"Pinces ou griffes",2=>"Mains",_=>"Mains habiles" },14,Soft,2);
        for(int i=0;i<h.Bag.Slots.Count;i++) { var r=new Rect2(x+i%6*(s+3),y+12+i/6*(s+3),s,s); int k=i; Item(r,h.Bag.Slots[i],bag==i&&!fromChest); zones.Add((r,()=>{ bag=k; fromChest=false; h.Slot=k; })); }
        float ey=y+22+((h.Bag.Slots.Count+5)/6)*(s+3)+18; string[] names={"Tenue","Dos","Lumière"}; Stack?[] worn={h.cloth,h.pouch,h.light};
        for(int i=0;i<3;i++) { var r=new Rect2(x+i*130,ey,s,s); int k=i; Item(r,worn[i],false); Say(r.Position+new Vector2(s+7,26),names[i],13,Soft); if(worn[i]!=null) { Say(r.Position+new Vector2(s+7,44),"retirer",12,Hot(r)?Mint:Soft); zones.Add((r,()=>{ var q=worn[k]!; if(k==1) { if(h.Bag.Slots.Count(z=>z!=null)>h.Room-Goods.Get(q.Id).Slots-1) { h.Say("Vide d’abord le sac."); return; } h.pouch=null; h.Refresh(); } else if(k==0) h.cloth=null; else h.light=null; if(h.Bag.Put(q)>0) G.Spill(q,h.P); })); } }
        float dy=ey+s+24; var chest=G.OpenChest??G.Sites.Where(q=>q.Store!=null&&q.P.DistanceTo(h.P)<9).OrderBy(q=>q.P.DistanceTo(h.P)).FirstOrDefault();
        if(chest!=null) { Say(new(x,dy),"Coffre",16,Ice,0,true); for(int i=0;i<12;i++) { var r=new Rect2(x+i%6*(s+3),dy+10+i/6*(s+3),s,s); int k=i; Item(r,chest.Store!.Slots[i],bag==i&&fromChest); zones.Add((r,()=>{ bag=k; fromChest=true; })); } dy+=2*(s+3)+34; }
        var kit=fromChest?chest?.Store:h.Bag; var sel=kit!=null&&(uint)bag<kit.Slots.Count?kit.Slots[bag]:null;
        if(sel!=null)
        {
            var it=Goods.Get(sel.Id); Say(new(x,dy+6),it.Name+(sel.Q>1||it.Wear>0?$", {Goods.Quality[sel.Q]}":""),17,Ice,0,true); var lines=Wrap(Describe(it),14,380); for(int i=0;i<Math.Min(3,lines.Count);i++) Say(new(x,dy+28+i*19),lines[i],14,Soft); float by=Math.Min(a.End.Y-46,dy+34+Math.Min(3,lines.Count)*19);
            if(!fromChest) { Button(new(x,by,118,34),it.Edible?"Manger":it.Kind switch { ItemKind.Build=>"Poser",ItemKind.Wear=>"Enfiler",ItemKind.Bag=>"Porter",ItemKind.Relic=>"Dévorer",ItemKind.Tool when it.Light>0=>"Allumer",_=>"Utiliser" },()=>{ int k=bag; if(it.Kind is ItemKind.Build or ItemKind.Relic) G.ClosePanel(); h.UseSlot(k); },true); Button(new(x+126,by,100,34),"Jeter",()=>h.DropSlot(bag)); if(chest!=null) Button(new(x+234,by,150,34),"Vers le coffre",()=>{ var q=h.Bag.Slots[bag]; if(q==null) return; int left=chest.Store!.Put(q); if(left==0) h.Bag.Slots[bag]=null; else q.N=left; }); }
            else Button(new(x,by,170,34),"Vers le sac",()=>{ var q=chest!.Store!.Slots[bag]; if(q==null) return; int left=h.Bag.Put(q); if(left==0) chest.Store.Slots[bag]=null; else q.N=left; },true);
        }
        // Recettes
        float rx=a.Position.X+440,rw=a.End.X-rx-20,ry=a.Position.Y+34; var all=Goods.Recipes.OrderBy(r=>!G.Recipes.Contains(r.Out)).ThenBy(r=>G.Recipes.Contains(r.Out)&&G.Blocked(h,r)!="").ToList(); Say(new(rx,ry),$"Fabrication  {G.Recipes.Count}/{Goods.Recipes.Length}",18,Ice,0,true);
        string near=string.Join(", ",new[]{Bench.Table,Bench.Fire,Bench.Furnace,Bench.Mortar}.Where(b=>G.Nearby(h,b)).Select(b=>Goods.Benches[(int)b])); Say(new(a.End.X-22,ry),near==""?"Aucun atelier à portée":"À portée : "+near,14,Soft,2);
        var view=new Rect2(rx,ry+14,rw,a.End.Y-ry-26); const float rh=66; scrollMax=Math.Max(0,all.Count*rh-view.Size.Y); scroll=Math.Min(scroll,scrollMax);
        for(int i=0;i<all.Count;i++)
        {
            var r=all[i]; float top=view.Position.Y+i*rh-scroll; if(top<view.Position.Y-2 || top+rh>view.End.Y+6) continue; var box=new Rect2(rx,top,rw,rh-6); bool known=G.Recipes.Contains(r.Out),old=G.Codex.Recipes.Contains(r.Out); string no=known?G.Blocked(h,r):"x"; bool ok=no==""; bool hot=Hot(box);
            Panel(box,ok?hot?new("1a5a58"):new("113f42"):Fade(Slate,.75f),12,ok&&hot?Mint:null);
            if(known||old) DrawTextureRect(Icon(r.Out),new(rx+8,top+5,50,50),false,known?Colors.White:new(.5f,.55f,.6f,.55f)); else Say(new(rx+33,top+40),"?",28,Soft,1,true);
            Say(new(rx+70,top+25),known||old?Goods.Get(r.Out).Name+(r.Count>1?$" ×{r.Count}":""):"Recette inconnue",16,known?Ice:Soft,0,true); Say(new(rx+70,top+45),!known?r.Hint:ok?Goods.Get(r.Out).Text:no,13,!known?Soft:ok?Mint:new("ffb3a4"));
            if(known) { float ix=box.End.X-10; foreach(var (id,need) in r.In.Reverse()) { int have=G.Stocked(h,id); ix-=62; DrawTextureRect(Icon(id),new(ix,top+7,34,34),false,have>=need?Colors.White:new(1,1,1,.45f)); Say(new(ix+17,top+53),$"{Math.Min(have,99)}/{need}",12,have>=need?Ice:Coral,1,true); } if(ok) zones.Add((box,()=>G.Craft(h,r))); }
        }
        if(scrollMax>0) { float k=view.Size.Y/(all.Count*rh); Panel(new(a.End.X-12,view.Position.Y+scroll*k,5,view.Size.Y*k),Fade(Ice,.4f),2); }
    }
    static string Describe(Item it)
    {
        var s=new List<string>{it.Text+"."}; if(it.Edible&&it.Kind==ItemKind.Food) { if(it.Food>0) s.Add($"Nourrit {it.Food:0}."); if(it.Tox>0) s.Add($"Toxicité {it.Tox:0}."); if(it.Tox<0) s.Add($"Purge {-it.Tox:0} de poison."); if(it.Heal>0) s.Add($"Soigne {it.Heal:0}."); if(it.Warm!=0) s.Add(it.Warm>0?"Réchauffe.":"Rafraîchit."); }
        else if(it.Diet==Diet.Mineral) s.Add("Mangeable avec la digestion minérale. Sinon, ton corps souffre mais s’habitue."); else if(it.Diet==Diet.Wood) s.Add("Mangeable par un ruminant.");
        if(it.Damage>0) s.Add($"Dégâts +{it.Damage:0}."); if(it.Pick>0) s.Add($"Pioche niveau {it.Pick}."); if(it.Axe>0) s.Add($"Hache niveau {it.Axe}."); if(it.Cold!=0) s.Add($"Froid +{it.Cold:0}°."); if(it.Heat!=0) s.Add($"Chaleur {it.Heat:+0;-0}°."); if(it.Armor>0) s.Add($"Armure {it.Armor:0.#}."); if(it.Filter>0) s.Add("Arrête les gaz."); return string.Join(" ",s);
    }
    void PageTree(Hero h,Rect2 a)
    {
        var g=h.Gene; float right=300; float w=(a.Size.X-right-34)/8,nh=Math.Clamp((a.Size.Y-100)/8-6,36,62),mid=nh/2; string hover="";
        for(int b=0;b<8;b++)
        {
            float x=a.Position.X+16+b*w; Say(new(x+w/2-3,a.Position.Y+30),Tree.Branches[b],14,Tones[b],1,true); int i=0;
            foreach(var t in Tree.All.Where(t=>(int)t.Branch==b))
            {
                float y=a.Position.Y+44+i*(nh+6); i++; var r=new Rect2(x,y,w-7,nh); int level=g.Level(t.Id); bool known=level>0||g.Carries(t.Id)||!t.Hidden||G.Codex.Traits.Contains(t.Id); string no=g.Obstacle(t); bool shut=no.StartsWith("Incomp")||h.Refused.Contains(t.Id);
                bool hot=Hot(r); if(hot) hover=t.Id; var c=Tones[b]; Panel(r,level>0?Fade(c,.26f):Fade(Slate,shut?.35f:.8f),8,level>0?c:hot?Ice:g.Carries(t.Id)?Violet:no==""?Fade(c,.55f):null,level>0?2:1);
                string label=known?t.Name:"? ? ?"; int size=Wide(label,13,true)>w-16?11:13; Say(new(x+7,y+mid-2),label,size,shut?Fade(Soft,.55f):level>0?Ice:Soft,0,true);
                if(level>0) { for(int k=0;k<3;k++) DrawCircle(new(x+13+k*11,y+mid+11),3.6f,k<level?c:Fade(Ice,.18f),true,-1,true); if(level<3) Bar(new(x+46,y+mid+9,w-64,4),g.Mastery.GetValueOrDefault(t.Id),Gold); }
                else Say(new(x+7,y+mid+14),Cut(shut?"fermée":g.Carries(t.Id)?"porté, silencieux":no!=""?no.Replace("Demande ","après "):Affinity(h,t),11,w-16),11,shut?Fade(Coral,.6f):g.Carries(t.Id)?Violet:no!=""?Fade(Soft,.7f):Mint);
                zones.Add((r,()=>focus=t.Id));
            }
        }
        var s=Tree.Get(hover!=""?hover:focus); float rx=a.End.X-right,ty=a.Position.Y+32,rw=right-20; bool seen=!s.Hidden||g.Copies.ContainsKey(s.Id)||G.Codex.Traits.Contains(s.Id);
        void Text(string v,Color c,int size=14,bool strong=false) { foreach(var l in Wrap(v,size,rw,strong)) { Say(new(rx,ty),l,size,c,0,strong); ty+=size+5; } ty+=4; }
        Text(seen?s.Name:"Mutation cachée",Ice,20,true);
        if(seen) { Text("+  "+s.Plus,Mint); if(s.Minus!="") Text("−  "+s.Minus,Coral); if(s.From.Length>0) Text("Naît de : "+string.Join(", ",s.From.Select(d=>Tree.Drives[(int)d])),Soft); if(s.Needs.Length>0) Text("Demande : "+string.Join(", ",s.Needs.Select(n=>Tree.Get(n).Name)),Gold); if(s.Bars.Length>0) Text("Exclut : "+string.Join(", ",s.Bars.Select(n=>Tree.Get(n).Name)),new("ffb3a4")); if(s.Recessive) Text("Gène récessif : deux copies nécessaires.",Violet); if(s.Parts.Length>0) Text("Pièces : "+string.Join(", ",s.Parts.Select(p=>Design.Info(p).Name)),Ice); }
        else Text("Certaines voies ne se montrent qu’à ceux qui les vivent, ou à ceux qui dévorent un cœur de titan.",Soft);
        ty=Math.Max(ty+6,a.Position.Y+300); Text("Vécu récent",Ice,15,true); foreach(var (v,d) in h.Lived.Select((v,i)=>(v,i)).OrderByDescending(q=>q.v).Take(6)) { if(v<1) continue; string n=Tree.Drives[d]; Say(new(rx,ty),char.ToUpper(n[0])+n[1..],13,Soft); Bar(new(rx+128,ty-8,rw-134,7),v/40,Violet); ty+=18; }
        ty+=8; var syn=g.Synergies.ToList(); if(syn.Count>0) Text("Synergies : "+string.Join(", ",syn.Select(q=>q.Name)),Gold); var flaws=g.Copies.Keys.Where(id=>Tree.Get(id).Flaw).Select(id=>Tree.Get(id).Name+(g.Has(id)?"":" (caché)")).ToList(); if(flaws.Count>0) Text("Défauts : "+string.Join(", ",flaws),Coral);
        float gy=a.End.Y-26; float gx=a.Position.X+18; Say(new(gx,gy),$"Génération {g.Generation}   ·   mutation dans {(1-h.Fork)*250:0} s environ   ·   "+string.Join("   ",Genes.Loci.Select((n,i)=>$"{n} {g.Locus(i):+0.0;−0.0;0}")),13,Soft);
    }
    string Cut(string s,int size,float width) { if(Wide(s,size)<=width) return s; while(s.Length>1&&Wide(s+"…",size)>width) s=s[..^1]; return s.TrimEnd()+"…"; }
    static string Affinity(Hero h,Trait t) { float v=t.From.Sum(d=>h.Lived[(int)d])/Math.Max(1,t.From.Length); return v>14?"très proche":v>6?"se dessine":v>2?"possible":"lointaine"; }
    void PagePack(Hero h,Rect2 a)
    {
        var pack=G.Pack; float x=a.Position.X+20,y=a.Position.Y+34; Say(new(x,y),$"Meute  {pack.Count}/{G.PackLimit}",18,Ice,0,true); Say(new(a.End.X-22,y),"La limite grandit avec le charme, l’esprit, un abri et une première naissance.",14,Soft,2);
        if(pack.Count==0) { Say(new(a.GetCenter().X,a.GetCenter().Y-10),"Tu es seul.",26,Ice,1,true); Say(new(a.GetCenter().X,a.GetCenter().Y+20),"Offre à manger à une espèce paisible, puis chante avec elle.",16,Soft,1); return; }
        if(member>=pack.Count) member=-1; const float rh=62; float w=a.Size.X-40; scrollMax=Math.Max(0,pack.Count*rh-(a.Size.Y-190));
        for(int i=0;i<pack.Count;i++)
        {
            var b=pack[i]; float top=y+14+i*rh-scroll; if(top<y || top+rh>a.End.Y-128) continue; var r=new Rect2(x,top,w,rh-6); bool on=member==i; int k=i; Panel(r,on?new("15505a"):Hot(r)?new("174451"):Fade(Slate,.8f),12,on?Mint:null); zones.Add((r,()=>member=member==k?-1:k));
            DrawCircle(new(x+28,top+28),14,new Color(b.Fig.Plan.Skin),true,-1,true); DrawCircle(new(x+28,top+28),6,new Color(b.Fig.Plan.Mark),true,-1,true); Say(new(x+54,top+25),b.Label+(b.Stars>0?"  "+new string('★',b.Stars):""),16,Ice,0,true); Say(new(x+54,top+44),$"{b.Role}, {(b.Own?$"ta lignée, gén. {b.Gene.Generation}":b.Kind.D.Name)}",13,Soft);
            (string,float,Color)[] bars={("Vie",b.Hp,Coral),("Faim",b.Food/100,new("ffb27a")),("Loyauté",b.Loyalty/100,Rose)}; for(int q=0;q<3;q++) { float bx=x+250+q*112; Say(new(bx,top+21),bars[q].Item1,12,Soft); Bar(new(bx,top+30,96,8),bars[q].Item2,bars[q].Item3); }
            string genes=string.Join(", ",b.Gene.Copies.Keys.Select(id=>Tree.Get(id).Name+(b.Gene.Has(id)?"":" (porté)"))); var lines=Wrap(genes==""?"Aucune mutation connue":genes,12,w-790); for(int q=0;q<Math.Min(2,lines.Count);q++) Say(new(x+600,top+(lines.Count>1?23:32)+q*17),lines[q],12,Violet); Say(new(r.End.X-14,top+33),Beast.Orders[(int)b.Order],14,Mint,2,true);
        }
        float oy=a.End.Y-112; string who=member<0?"toute la meute":pack[member].Label; Say(new(x,oy),$"Ordre pour {who}",15,Ice,0,true); float ow=(w-16)/9; for(int i=0;i<9;i++) { int o=i; Button(new(x+i*(ow+2),oy+12,ow,38),Beast.Orders[i],()=>{ if(member<0) { foreach(var b in pack) { b.Order=(Order)o; b.Post=b.P; } } else { pack[member].Order=(Order)o; pack[member].Post=pack[member].P; } },false,true,ow<118?11:13); }
        if(member>=0) { var b=pack[member]; string no=b.Child?"trop jeune":G.Barrier(h,b); Say(new(x,oy+76),no==""?$"{b.Label} peut fonder une descendance avec toi. Amène-le au nid.":$"Reproduction : {no}.",14,no==""?Mint:Soft); var both=b.Gene.Copies.Keys.Where(id=>h.Gene.Copies.ContainsKey(id)&&Tree.Get(id).Recessive).Select(id=>Tree.Get(id).Name).ToList(); if(both.Count>0) Say(new(x,oy+96),"Vos petits pourraient exprimer : "+string.Join(", ",both),14,Gold); }
    }
    void PageWorld(Hero h,Rect2 a)
    {
        float s=Math.Min(a.Size.Y-60,a.Size.X*.5f),x=a.Position.X+22,y=a.Position.Y+30; chartAge-=1/60f; if(chart==null||chartAge<=0) { chartAge=1.5f; chart=G.Chart(chart); }
        Panel(new(x-4,y-4,s+8,s+8),Deep,10); DrawTextureRect(chart,new(x,y,s,s),false); Vector2 At(Vector3 p)=>new(x+(p.X/Game.MapSpan+.5f)*s,y+((p.Z-Terrain.Core.Z)/Game.MapSpan+.5f)*s); bool Known(Vector3 p) { int c=Game.MapCell(p); return c>=0&&G.Explored[c]; }
        foreach(var g in G.Land.Gates) if(Known(g.Top)||G.Tips.Any(t=>t.P.DistanceTo(g.Top)<5)) { DrawCircle(At(g.Top),5,Ink,true,-1,true); DrawArc(At(g.Top),5,0,Mathf.Tau,16,Ice,1.5f,true); }
        foreach(var t in G.Towns) if(Known(t.P)) { DrawRect(new(At(t.P)-Vector2.One*5,Vector2.One*10),t.Mine?Mint:t.Rallied?Sky:Gold); Say(At(t.P)+new Vector2(0,-9),t.Name,12,Ice,1,true,true); }
        foreach(var k in G.Kinds) if(k.Titan&&k.Pop>=1&&!Terrain.Below(k.Nest)&&(Known(k.Nest)||G.Tips.Any(t=>t.Text==k.Title))) { DrawCircle(At(k.Nest),6,Coral,true,-1,true); Say(At(k.Nest)+new Vector2(0,-9),k.Title,12,Coral,1,true,true); }
        if(G.CampAt is {} c&&G.Home==null) DrawColoredPolygon(new[]{At(c)+new Vector2(0,-8),At(c)+new Vector2(7,5),At(c)+new Vector2(-7,5)},Mint); foreach(var t in G.Tips) if(t.Text=="Ta dépouille") DrawCircle(At(t.P),5,Violet,true,-1,true);
        foreach(var q in G.Heroes) { var p=At(q.P); var f=new Vector2(q.Front.X,q.Front.Z); DrawColoredPolygon(new[]{p+f*10,p+f.Orthogonal()*6-f*5,p-f.Orthogonal()*6-f*5},new Color(q.Plan.Emblem)); }
        float rx=x+s+30,ry=a.Position.Y+36; Say(new(rx,ry),$"Jour {G.Day}, {Game.SeasonNames[G.Season].ToLowerInvariant()}",20,Ice,0,true); Say(new(rx,ry+22),new[]{"Tout repousse vite. Bonne saison pour pondre.","Chaleur partout. Gare au désert et au volcan.","Fais des réserves avant l’hiver.","Presque rien ne pousse. Le froid gagne toute l’île."}[G.Season],14,Soft);
        ry+=54; Say(new(rx,ry),"Espèces observées",16,Ice,0,true); ry+=8; var seen=G.Kinds.Where(k=>k.Land&&!k.Titan&&(k.Known||k.Bond!=0||G.Visited.Contains(k.Home))).ToList(); float cw=(a.End.X-rx-20)/2; int i=0;
        foreach(var k in seen.Take(20)) { float kx=rx+i%2*cw,ky=ry+16+i/2*30; i++; DrawCircle(new(kx+8,ky-4),7,new Color(k.D.Skin),true,-1,true); Say(new(kx+22,ky),k.D.Name,14,k.Hunter?new("ffb3a4"):Ice,0,true); Say(new(kx+22,ky+13),Biomes.Of(k.Home).Name,11,Soft); float full=k.Pop/k.Cap; Bar(new(kx+cw-86,ky-6,60,6),full,full<.3f?Coral:Mint); }
        ry+=Math.Max(1,(i+1)/2)*30+26; if(ry<a.End.Y-110) { Say(new(rx,ry),"Encyclopédie permanente",16,Ice,0,true); Say(new(rx,ry+22),$"{G.Codex.Traits.Count}/{Tree.All.Length} mutations   {G.Codex.Recipes.Count}/{Goods.Recipes.Length} recettes   {G.Codex.Synergies.Count}/{Tree.Synergies.Length} synergies   {G.Codex.Titans.Count}/{Bestiary.TitanNames.Length} titans",14,Soft); var next=Codex.Origins.FirstOrDefault(o=>o.Lore>G.Codex.Lore); if(next.Name!=null) { Say(new(rx,ry+44),$"Savoir ancestral {G.Codex.Lore}/{next.Lore} : prochaine origine « {next.Name} »",14,Violet); } }
    }
    void PageTribe(Rect2 a)
    {
        var t=G.Home; if(t==null) return; float x=a.Position.X+22,y=a.Position.Y+36; Say(new(x,y),$"{t.Name}, {Town.Ages[t.Level].ToLowerInvariant()}",22,Ice,0,true); Say(new(x,y+24),$"{t.People.Count} habitants pour {t.Room} places",15,Soft);
        for(int i=0;i<Town.Goods;i++) { DrawCircle(new(x+6+i*84,y+52),5,Town.GoodColors[i],true,-1,true); Say(new(x+16+i*84,y+57),$"{t.Stock[i]}",16,Ice,0,true); Say(new(x+16+i*84,y+73),Town.GoodNames[i],12,Soft); }
        float my=y+112; Say(new(x,my),"Métiers",17,Ice,0,true); foreach(var g in t.People.GroupBy(p=>p.Craft).OrderByDescending(g=>g.Count())) { my+=25; Say(new(x,my),g.Key,15,Soft); Bar(new(x+110,my-9,170,9),g.Count()/(float)t.People.Count,Mint); Say(new(x+292,my),g.Count().ToString(),15,Ice,0,true); }
        my+=36; Say(new(x,my),"Priorité commune",15,Ice,0,true); string[] f={"Équilibrée","Vivres","Bois","Pierre","Métal","Savoir"}; for(int i=0;i<6;i++) { int k=i-1; bool on=t.Focus==k; Button(new(x+i%3*136,my+10+i/3*38,130,33),f[i],()=>t.Focus=k,on); }
        float tx=a.Position.X+a.Size.X*.38f,tw=a.Size.X*.33f,ty=a.Position.Y+36; Say(new(tx,ty),"Techniques",17,Ice,0,true); for(int i=0;i<Town.Arts.Length;i++) { var art=Town.Arts[i]; string no=t.Study(art.Id); var r=new Rect2(tx,ty+14+i*62,tw,56); bool have=t.Techs.Contains(art.Id); Panel(r,have?Fade(Mint,.2f):no==""?Hot(r)?new("1a5a58"):new("113f42"):Fade(Slate,.7f),12,have?Mint:null,1); Say(r.Position+new Vector2(14,24),art.Name,16,Ice,0,true); Say(r.Position+new Vector2(14,43),art.Text,13,Soft); Say(new(r.End.X-14,r.Position.Y+24),have?"Acquis":no==""?$"{art.Cost} savoir":no,13,have?Mint:no==""?Violet:Coral,2,true); if(no=="") zones.Add((r,()=>t.Learn(art.Id))); }
        float px=tx+tw+30,py=a.Position.Y+36; Say(new(px,py),"Peuples voisins",17,Ice,0,true); foreach(var o in G.Towns.Where(o=>!o.Mine)) { py+=48; Say(new(px,py),o.Name,16,Ice,0,true); Say(new(a.End.X-22,py),o.Conquered?"Soumis":o.Rallied?"Allié":o.Mood<0?"Hostile":"Méfiant",14,o.Rallied?Mint:o.Mood<0?Coral:Gold,2,true); Bar(new(px,py+9,a.End.X-px-24,7),(o.Mood+100)/200,o.Mood<0?Coral:Mint); }
        py+=56; if(t.Level<5) { Say(new(px,py),$"Vers : {Town.Ages[t.Level+1]}",16,Ice,0,true); string need=t.Missing(); foreach(var l in Wrap(need==""?"Tout est prêt. Va au foyer.":need.Replace("  ·  ",", "),14,a.End.X-px-24)) { py+=20; Say(new(px,py),l,14,need==""?Mint:Soft); } }
    }

    // ---- Début et fin de partie --------------------------------------------------------------
    void DrawOrigin()
    {
        Shade(.6f); float w=Math.Min(1120,Size.X-40),x=(Size.X-w)/2,y=Size.Y/2-250; Say(new(x,y),"Qui étaient tes ancêtres ?",36,Ice,0,true); Say(new(x+w,y),$"Savoir ancestral : {G.Codex.Lore}",17,Violet,2,true);
        for(int i=0;i<Codex.Origins.Length;i++) { var o=Codex.Origins[i]; bool open=G.Codex.Lore>=o.Lore,on=G.Origin==i; float cw=(w-28)/3; var r=new Rect2(x+i%3*(cw+14),y+26+i/3*118,cw,106); Panel(r,on?new("15505a"):open&&Hot(r)?new("1a4552"):Fade(Deep,.92f),16,on?Mint:null); Say(r.Position+new Vector2(18,34),open?o.Name:"Origine scellée",19,open?Ice:Soft,0,true); var lines=Wrap(open?o.Text:$"Atteins {o.Lore} de savoir ancestral.",15,cw-36); for(int k=0;k<lines.Count;k++) Say(r.Position+new Vector2(18,60+k*20),lines[k],15,Soft); int q=i; if(open) zones.Add((r,()=>G.Origin=q)); }
        float by=y+290; Say(new(x,by),"Rigueur du monde",18,Ice,0,true); Button(new(x,by+12,250,44),"Exigeant (conseillé)",()=>G.Gentle=false,!G.Gentle); Button(new(x+262,by+12,250,44),"Clément",()=>G.Gentle=true,G.Gentle); Say(new(x+530,by+40),G.Gentle?"Faim, froid et morsures adoucis d’un tiers.":"Le monde ne pardonne pas, mais il prévient toujours.",15,Soft);
        by+=92; Say(new(x,by),"La mort est définitive. Sans descendant, la lignée s’éteint et seule l’encyclopédie demeure.",16,new("ffb3a4")); Button(new(x,by+24,300,52),players>1?"Naître à deux":"Naître",()=>G.Begin(players),true,true,20); Button(new(x+314,by+24,150,52),"Retour",()=>G.Now=Game.State.Title); Cross();
    }
    void DrawOver()
    {
        Shade(.78f); var e=G.Epitaph; float cx=Size.X/2,y=Size.Y/2-210; Say(new(cx,y),"La lignée s’éteint",52,Ice,1,true); Say(new(cx,y+38),$"{e.Cause}. Jour {e.Day}, génération {e.Generation}.",20,Coral,1);
        Say(new(cx,y+84),e.Traits.Length>0?"Ce qu’elle était devenue":"Elle n’a pas eu le temps de changer",17,Soft,1); var lines=Wrap(string.Join("   ·   ",e.Traits),19,Math.Min(860,Size.X-60),true); for(int i=0;i<Math.Min(3,lines.Count);i++) Say(new(cx,y+114+i*27),lines[i],19,Mint,1,true);
        float by=y+216; Say(new(cx,by),$"L’encyclopédie, elle, reste : savoir ancestral {e.Lore} → {G.Codex.Lore}",18,Violet,1,true); var next=Codex.Origins.FirstOrDefault(o=>o.Lore>G.Codex.Lore); if(next.Name!=null) Say(new(cx,by+26),$"Encore {next.Lore-G.Codex.Lore} pour l’origine « {next.Name} »",15,Soft,1);
        Button(new(cx-310,by+62,300,54),"Nouvelle lignée",()=>{ players=G.Heroes.Count; G.Fresh(1); G.Now=Game.State.Origin; },true,true,20); Button(new(cx+10,by+62,300,54),"Menu principal",()=>{ G.Fresh(1); G.Now=Game.State.Title; Cursor=0; },false,true,18); Cross();
    }
}
