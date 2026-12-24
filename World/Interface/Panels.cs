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
    Vector2 pointer=new(640,360); float scroll,scrollMax; int players=1; string focus=""; Embryo? dossier; int member=-1; ImageTexture? chart; float chartAge;
    static readonly Color Violet=new("c79bff"),Rose=new("ff8fb6"),Deep=new("0b2531"),Slate=new("12333f");
    static readonly Color[] Tones={new("ff9a4d"),new("9fe05a"),new("c3ccd6"),new("a99bff"),new("5fc8f0"),new("ffd06b"),new("ff9fc4"),new("62f0be"),new("ff7d6b")};

    // Vignettes 3D : photographiées une fois, puis gardées comme de simples images.
    readonly List<(string Key,SubViewport Booth,int Age)> booths=new();
    Texture2D Shoot(string key,Mesh mesh,Material m,Vector2I size,Vector3 from,float fill,Color light)
    {
        var booth=new SubViewport{Size=size,TransparentBg=true,OwnWorld3D=true,Msaa3D=Viewport.Msaa.Msaa4X,RenderTargetUpdateMode=SubViewport.UpdateMode.Always}; var box=mesh.GetAabb();
        booth.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=m}); bool alive=key[0] is '+' or '@'; booth.AddChild(new DirectionalLight3D{RotationDegrees=new(-46,-38,0),LightEnergy=alive?2.3f:1.35f});
        var env=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(0,0,0,0),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=light,AmbientLightEnergy=alive?1.25f:.7f};
        float reach=Math.Max(.2f,box.Size.Length()); var c=box.GetCenter(); var cam=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=Math.Max(box.Size.Y*1.2f,reach*fill),Environment=env,Near=.01f}; booth.AddChild(cam); AddChild(booth); cam.LookAtFromPosition(c+from.Normalized()*reach*2,c,Vector3.Up);
        booths.Add((key,booth,0)); return icons[key]=booth.GetTexture();
    }
    internal void Develop()
    {
        for(int i=booths.Count-1;i>=0;i--)
        {
            var (key,booth,age)=booths[i]; if(age<3) { booths[i]=(key,booth,age+1); continue; }
            if(icons.ContainsKey(key) && booth.GetTexture().GetImage() is {} shot && !shot.IsEmpty()) icons[key]=ImageTexture.CreateFromImage(shot); booth.QueueFree(); booths.RemoveAt(i);
        }
    }
    internal Texture2D Icon(string id)
    {
        if(icons.TryGetValue(id,out var t)) return t; var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); m.SetShaderParameter("tint",new Color("e06b4f"));
        return Shoot(id,Models.Of(id),m,new(112,112),new(.8f,.6f,.9f),.92f,new("c8dcea"));
    }
    string livery="";
    internal Texture2D PartIcon(string id)
    {
        var d=G.Edit?.D??(G.Heroes.Count>0?G.Heroes[0].Plan:Design.Germ()); string now=d.Skin+d.Mark+d.Belly; if(now!=livery && G.Edit?.Page!=2) { foreach(var k in icons.Keys.Where(k=>k[0]=='+').ToList()) icons.Remove(k); livery=now; }
        if(icons.TryGetValue("+"+id,out var t)) return t; var m=Terrain.Material("creature"); m.SetShaderParameter("skin",new Color(d.Skin)); m.SetShaderParameter("mark",new Color(d.Mark)); m.SetShaderParameter("belly",new Color(d.Belly)); m.SetShaderParameter("swim",0f);
        return Shoot("+"+id,Sculptor.Sample(id),m,new(136,104),new(.75f,.4f,-.8f),.82f,new("bfd8e8"));
    }
    // Portrait d’un corps, pour les parents, la meute et les jeunes.
    readonly Dictionary<Design,string> faces=new(); int faceId;
    internal Texture2D Portrait(Design d,float youth=0,float old=0)
    {
        if(!faces.TryGetValue(d,out var key)) { if(faces.Count>24) { foreach(var k in faces.Values) icons.Remove(k); faces.Clear(); } faces[d]=key="@"+faceId++; }
        if(icons.TryGetValue(key,out var t)) return t; var f=new Figure(this,d) { Youth=youth,Old=old,Star=true }; f.Paint(); f.Animate(.3f,.4f,!d.HasLegs); var mesh=f.Shape.Mesh; var skin=f.Skin; f.Free(); return Shoot(key,mesh,skin,new(240,200),new(.9f,.35f,-.8f),.62f,new("bfd8e8"));
    }
    internal void Pointing(float dt)
    {
        if(G.Now is not (Game.State.Panel or Game.State.Over or Game.State.Origin or Game.State.Edit)) return;
        Vector2 stick=Vector2.Zero,turn=Vector2.Zero; foreach(int j in Godot.Input.GetConnectedJoypads()) { var v=new Vector2(Godot.Input.GetJoyAxis(j,JoyAxis.LeftX),Godot.Input.GetJoyAxis(j,JoyAxis.LeftY)); if(v.Length()>.2f) stick=v; v=new(Godot.Input.GetJoyAxis(j,JoyAxis.RightX),Godot.Input.GetJoyAxis(j,JoyAxis.RightY)); if(v.Length()>.25f) turn=v; }
        if(G.Now==Game.State.Edit) G.Edit!.Orbit(turn*dt*2.4f); else if(turn!=Vector2.Zero) scroll=Mathf.Clamp(scroll+turn.Y*dt*700,0,scrollMax);
        if(stick!=Vector2.Zero) { var old=pointer; pointer=(pointer+stick*dt*(300+420*stick.Length())).Clamp(Vector2.Zero,Size); virtualCursor=true; if(G.Now==Game.State.Edit) G.Edit!.Glide(pointer,pointer-old); }
    }
    // Manette au laboratoire : A saisit et lâche, B quitte, LB et RB changent de page, Start valide.
    internal void LabPad(InputEventJoypadButton j)
    {
        var e=G.Edit!; if(j.ButtonIndex==JoyButton.A) e.Touch(pointer,j.Pressed); if(!j.Pressed) return;
        switch(j.ButtonIndex) { case JoyButton.B: e.Close(false); break; case JoyButton.Start: e.Close(true); break; case JoyButton.LeftShoulder: if(!e.ForShip) e.Turn(-1); break; case JoyButton.RightShoulder: if(!e.ForShip) e.Turn(1); break; case JoyButton.X: e.Undo(); break; }
    }
    bool virtualCursor; internal void Real()=>virtualCursor=false;
    internal void Feed(InputEvent e,Key key)
    {
        if(e is InputEventMouseMotion m) { pointer=m.Position; virtualCursor=false; BagMove(); }
        if(e is InputEventMouseButton b)
        {
            pointer=b.Position; if(!b.Pressed) { BagRelease(b.ButtonIndex); return; }
            if(b.ButtonIndex==MouseButton.WheelDown) scroll=Math.Min(scrollMax,scroll+54); if(b.ButtonIndex==MouseButton.WheelUp) scroll=Math.Max(0,scroll-54);
            if(BagPress(b.ButtonIndex,b.ShiftPressed,b.DoubleClick)) return; if(b.ButtonIndex==MouseButton.Left) Tap(pointer);
        }
        if(e is InputEventPanGesture pan) scroll=Mathf.Clamp(scroll+pan.Delta.Y*22,0,scrollMax);
        if(e is InputEventJoypadButton j)
        {
            bool panel=G.Now==Game.State.Panel; var as1=j.ButtonIndex==JoyButton.A?MouseButton.Left:j.ButtonIndex==JoyButton.X?MouseButton.Right:MouseButton.None; if(!j.Pressed) { if(as1!=MouseButton.None) BagRelease(as1); return; }
            if(as1!=MouseButton.None && BagPress(as1,false,false)) return; if(j.ButtonIndex==JoyButton.Y && BagPress(MouseButton.Left,true,false)) return;
            if(j.ButtonIndex==JoyButton.A) Tap(pointer); else if(j.ButtonIndex is JoyButton.B or JoyButton.RightStick or JoyButton.Start && panel) G.ClosePanel(); else if(j.ButtonIndex is JoyButton.LeftShoulder or JoyButton.RightShoulder && panel) Turn(j.ButtonIndex==JoyButton.LeftShoulder?-1:1);
        }
        if(key==Key.None) return; var press=e as InputEventKey; if(press!=null && BagKey(press.PhysicalKeycode,press.ShiftPressed||press.CtrlPressed)) return; var phys=press?.PhysicalKeycode??key;
        switch(G.Now)
        {
            case Game.State.Panel:
                if(key is Key.Escape or Key.Tab or Key.Backspace) G.ClosePanel(); else if(key==Key.Right || phys==Key.D) Turn(1); else if(key==Key.Left || phys==Key.A) Turn(-1);
                else if(key==Key.Down || phys==Key.S) scroll=Math.Min(scrollMax,scroll+60); else if(key==Key.Up || phys==Key.W) scroll=Math.Max(0,scroll-60); break;
            case Game.State.Origin: if(key==Key.Escape) G.Now=Game.State.Title; else if(key==Key.Enter) { G.Begin(players); } break;
            case Game.State.Over: if(key is Key.Enter or Key.Space && Cursor==0) { Cursor=1; } break;
        }
    }
    void Turn(int d) { int n=G.Home!=null?5:4; G.Page=(G.Page+n+d)%n; scroll=0; Drop(); G.Sound.Play("click"); }
    // Changer de page ou fermer rend au sac ce que l’on tenait.
    internal void Drop() { Hold?.Close(); Hold=null; Carried=null; path.Clear(); lifted=null; pressed=MouseButton.None; cells.Clear(); }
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

    // ---- Carnet --------------------------------------------------------------------------
    static readonly string[] Pages={"Sac et fabrication","Évolution","Lignée et meute","Monde","Tribu"};
    void DrawPanel()
    {
        Shade(.74f); var h=G.Reader!; int n=G.Home!=null?5:4; float w=Math.Min(1240,Size.X-28),x=(Size.X-w)/2,y=18; for(int i=0;i<n;i++) { var r=new Rect2(x+i*190,y,182,38); bool on=G.Page==i; int k=i; Panel(r,on?Mint:Hot(r)?new("1d5260"):Fade(Slate,.95f),14); Say(r.GetCenter()+new Vector2(0,6),Pages[i],16,on?Ink:Ice,1,on); zones.Add((r,()=>{ Drop(); G.Page=k; scroll=0; })); }
        Button(new(x+w-110,y,110,38),"Fermer",G.ClosePanel);
        var area=new Rect2(x,y+50,w,Size.Y-y-66); Panel(area,Fade(Ink,.93f),20);
        switch(G.Page) { case 0: PageBag(h,area); break; case 1: PageTree(h,area); break; case 2: PagePack(h,area); break; case 3: PageWorld(h,area); break; case 4: PageTribe(area); break; }
        if(G.Page==0) Carry(); if(Godot.Time.GetTicksMsec()<noticeUntil && notice!="") Pill(new(Size.X/2,Size.Y-44),notice,16,Ink,Gold,600); Cross();
    }
    static string Describe(Item it)
    {
        var s=new List<string>{it.Text+"."}; if(it.Edible&&it.Kind==ItemKind.Food) { if(it.Food>0) s.Add($"Nourrit {it.Food:0}."); if(it.Tox>0) s.Add($"Toxicité {it.Tox:0}."); if(it.Tox<0) s.Add($"Purge {-it.Tox:0} de poison."); if(it.Heal>0) s.Add($"Soigne {it.Heal:0}."); if(it.Warm!=0) s.Add(it.Warm>0?"Réchauffe.":"Rafraîchit."); }
        else if(it.Diet==Diet.Mineral) s.Add("Mangeable avec la digestion minérale. Sinon, ton corps souffre mais s’habitue."); else if(it.Diet==Diet.Wood) s.Add("Mangeable par un ruminant.");
        if(it.Damage>0) s.Add($"Dégâts +{it.Damage:0}."); if(it.Pick>0) s.Add($"Pioche niveau {it.Pick}."); if(it.Axe>0) s.Add($"Hache niveau {it.Axe}."); if(it.Cold!=0) s.Add($"Froid +{it.Cold:0}°."); if(it.Heat!=0) s.Add($"Chaleur {it.Heat:+0;-0}°."); if(it.Armor>0) s.Add($"Armure {it.Armor:0.#}."); if(it.Filter>0) s.Add("Arrête les gaz."); return string.Join(" ",s);
    }
    string Cut(string s,int size,float width) { if(Wide(s,size)<=width) return s; while(s.Length>1&&Wide(s+"…",size)>width) s=s[..^1]; return s.TrimEnd()+"…"; }
    // Le même arbre qu’au laboratoire, pour viser une mutation et voir ce qu’il reste à vivre.
    void PageTree(Hero h,Rect2 a)
    {
        if(dossier?.By!=h || dossier.Origin.Id!=h.Gene.Id) dossier=new(G,h,null,null,true); float side=304; if(focus=="") focus=h.Aim; string look=DrawTree(new(a.Position+new Vector2(8,6),new(a.Size.X-side-16,a.Size.Y-12)),h,dossier,focus,id=>focus=id); float x=a.End.X-side+4,w=side-20;
        Say(new(x,a.Position.Y+26),$"Génération {h.Gene.Generation}",15,Ice,0,true); for(int i=0;i<3;i++) Drop(new(a.End.X-70+i*20,a.Position.Y+22),i<h.Awake?Violet:Fade(Ice,.18f),6); Bar(new(x,a.Position.Y+38,w,6),h.Stir,Violet); Say(new(x,a.Position.Y+58),h.Awake>=3?"Réserve d’éveils pleine":$"Prochain éveil : {h.Stir*100:0} %",12,Soft);
        TraitSheet(new(x,a.Position.Y+60,w,a.Size.Y-170),h,dossier,look); var flaws=h.Gene.Copies.Keys.Where(id=>Tree.Get(id).Flaw).Select(id=>Tree.Get(id).Name+(h.Gene.Has(id)?"":" (caché)")).ToList(); if(flaws.Count>0) Say(new(x,a.End.Y-62),Cut("Défauts : "+string.Join(", ",flaws),12,w),12,Coral);
        if(focus=="") return; bool on=h.Aim==focus; string no=on?"":dossier.Refusal(focus); if(no==""&&!on&&h.Gene.Has(focus)) no="Déjà exprimée"; var r=new Rect2(x,a.End.Y-52,w,38);
        if(no=="") Button(r,on?"Ne plus viser":"Viser cette mutation",()=>{ h.Aim=on?"":focus; dossier=null; },!on); else { Panel(r,Fade(Slate,.8f),14); Say(r.GetCenter()+new Vector2(0,5),Cut(no,13,w-14),13,Soft,1); }
    }
    void PagePack(Hero h,Rect2 a)
    {
        var pack=G.Pack.OrderByDescending(b=>b.Own).ThenByDescending(b=>b.Gene.Id==h.HeirId).ToList(); float side=290,x=a.Position.X+20,y=a.Position.Y+34,w=a.Size.X-side-44; Say(new(x,y),$"Autour de toi  {pack.Count}/{G.PackLimit}",18,Ice,0,true); Say(new(x+w,y),"Charme, esprit, abri et naissances agrandissent la meute",13,Soft,2);
        // Colonne de droite : les trois étapes, la décision de bâtir une tribu, la chronique.
        float rx=a.End.X-side,ry=a.Position.Y+34,rw=side-20; Say(new(rx,ry),"Ta lignée",18,Ice,0,true); ry+=10; foreach(var (text,done) in G.LineSteps()) { ry+=26; DrawCircle(new(rx+9,ry-5),8,done?Mint:Fade(Ice,.14f),true,-1,true); if(done) Say(new(rx+9,ry),"✓",12,Ink,1,true); Say(new(rx+26,ry),text,15,done?Ice:Soft); }
        ry+=18; if(G.Phase==2) { var r=new Rect2(rx,ry,rw,36); Choice(r,G.Tribal?"Préparation de la tribu : oui":"Préparer une tribu",G.Tribal,()=>{ G.Tribal=true; h.Say("Tes petits s’essaieront plus tôt aux outils. Le guide indique la suite.",4); }); if(G.Tribal) zones.Add((r,()=>G.Tribal=false)); ry+=52; foreach(var l in Wrap(G.Tribal?"Le cortex et les doigts s’éveilleront tôt. Tu peux y renoncer à tout moment.":"Rien n’oblige à quitter la vie animale. Cette décision t’appartient.",12,rw)) { Say(new(rx,ry),l,12,Soft); ry+=15; } }
        ry+=14; Say(new(rx,ry),"Chronique",15,Ice,0,true); var log=G.Chronicle.AsEnumerable().Reverse().SelectMany(c=>Wrap(c,12,rw)).ToList(); for(int i=0;i<log.Count&&ry+18<a.End.Y-10;i++) { ry+=17; Say(new(rx,ry),log[i],12,i==0?Ice:Soft); }
        if(pack.Count==0) { Say(new(x+w/2,a.GetCenter().Y-10),"Tu es seul.",26,Ice,1,true); Say(new(x+w/2,a.GetCenter().Y+20),"Offre à manger à une espèce paisible, puis chante avec elle.",16,Soft,1); return; }
        if(member>=pack.Count) member=-1; const float rh=66; scrollMax=Math.Max(0,pack.Count*rh-(a.Size.Y-190));
        for(int i=0;i<pack.Count;i++)
        {
            var b=pack[i]; float top=y+14+i*rh-scroll; if(top<y || top+rh>a.End.Y-128) continue; var r=new Rect2(x,top,w,rh-6); bool on=member==i,heir=b.Gene.Id==h.HeirId; int k=i; Panel(r,on?new("15505a"):Hot(r)?new("174451"):Fade(Slate,.8f),12,on?Mint:heir?Gold:null,on?2:1); zones.Add((r,()=>member=member==k?-1:k));
            DrawTextureRect(Portrait(b.Fig.Plan,b.Fig.Youth,b.Fig.Old),new(x+4,top+3,66,54),false); Say(new(x+76,top+24),b.Label+(b.Stars>0?"  "+new string('★',b.Stars):""),16,heir?Gold:Ice,0,true); Say(new(x+76,top+43),b.Own?$"Gén. {b.Gene.Generation}, {(b.Child?$"petit {b.Age/Beast.Youth*100:0} %":b.Fading?"très vieux":$"adulte, {b.Role.ToLowerInvariant()}")}":$"{b.Role}, {b.Kind.D.Name}",12,Soft);
            (string,float,Color)[] bars={("Vie",b.Hp,Coral),("Faim",b.Food/100,new("ffb27a")),("Lien",b.Loyalty/100,Rose)}; for(int q=0;q<3;q++) { float bx=x+232+q*78; Say(new(bx,top+22),bars[q].Item1,12,Soft); Bar(new(bx,top+30,66,8),bars[q].Item2,bars[q].Item3); }
            float gx=x+474; foreach(var id in b.Gene.Copies.Keys.Where(id=>!Tree.Get(id).Flaw).Take((int)Math.Max(1,(w-474-150)/24))) { Badge(new(gx+10,top+30),id,10,b.Gene.Has(id)?Tones[(int)Tree.Get(id).Branch]:Fade(Violet,.5f)); gx+=24; }
            if(b.Own) { var hr=new Rect2(r.End.X-134,top+8,124,24); Choice(hr,heir?"Héritier choisi":"Choisir héritier",heir,()=>G.Designate(h,b)); if(heir) zones.Add((hr,()=>G.Designate(h,b))); Say(new(r.End.X-72,top+50),Beast.Orders[(int)b.Order],12,Mint,1); } else Say(new(r.End.X-14,top+34),Beast.Orders[(int)b.Order],13,Mint,2,true);
        }
        float oy=a.End.Y-112; string who=member<0?"toute la meute":pack[member].Label; Say(new(x,oy),$"Ordre pour {who}",15,Ice,0,true); float ow=(w-16)/9; for(int i=0;i<9;i++) { int o=i; Button(new(x+i*(ow+2),oy+12,ow,38),Cut(Beast.Orders[i],11,ow-6),()=>{ if(member<0) { foreach(var b in pack) { b.Order=(Order)o; b.Post=b.P; } } else { pack[member].Order=(Order)o; pack[member].Post=pack[member].P; } },false,true,11); }
        if(member>=0) { var b=pack[member]; string no=b.Child?"trop jeune":G.Barrier(h,b); Say(new(x,oy+76),no==""?$"{b.Label} peut fonder une descendance avec toi. Amène-le au nid.":$"Reproduction : {no}.",14,no==""?Mint:Soft); var both=b.Gene.Copies.Keys.Where(id=>h.Gene.Copies.ContainsKey(id)&&Tree.Get(id).Recessive).Select(id=>Tree.Get(id).Name).ToList(); if(both.Count>0) Say(new(x,oy+96),"Vos petits pourraient exprimer : "+string.Join(", ",both),14,Gold); }
    }
    void PageWorld(Hero h,Rect2 a)
    {
        float s=Math.Min(a.Size.Y-60,a.Size.X*.5f),x=a.Position.X+22,y=a.Position.Y+30; chartAge-=1/60f; if(chart==null||chartAge<=0) { chartAge=1.5f; chart=G.Chart(chart); }
        Panel(new(x-4,y-4,s+8,s+8),Deep,10); DrawTextureRect(chart,new(x,y,s,s),false); Vector2 At(Vector3 p)=>new(x+(p.X/Game.MapSpan+.5f)*s,y+((p.Z-Terrain.Core.Z)/Game.MapSpan+.5f)*s); bool Known(Vector3 p) { int c=Game.MapCell(p); return c>=0&&G.Explored[c]; }
        foreach(var g in G.Land.Gates) if(Known(g.Top)||G.Tips.Any(t=>t.P.DistanceTo(g.Top)<5)) { DrawCircle(At(g.Top),5,Ink,true,-1,true); DrawArc(At(g.Top),5,0,Mathf.Tau,16,Ice,1.5f,true); }
        foreach(var road in G.Roads.All) if(road.Drawn>1 && (road.Home.Mine||Known(road.Home.P))) { var line=road.Line.Take(road.Drawn+1).Where((_,i)=>i%4==0||i==road.Drawn).Select(At).ToArray(); if(line.Length>1) DrawPolyline(line,road.Ally!=null?Gold:new("d9c19a"),road.Ally!=null?2.2f:1.6f,true); }
        foreach(var t in G.Towns) if(Known(t.P)) { DrawRect(new(At(t.P)-Vector2.One*5,Vector2.One*10),t.Mine?Mint:t.Rallied?Sky:Gold); Say(At(t.P)+new Vector2(0,-9),t.Name,12,Ice,1,true,true); }
        foreach(var k in G.Kinds) if(k.Titan&&k.Pop>=1&&!Terrain.Below(k.Nest)&&(Known(k.Nest)||G.Tips.Any(t=>t.Text==k.Title))) { DrawCircle(At(k.Nest),6,Coral,true,-1,true); Say(At(k.Nest)+new Vector2(0,-9),k.Title,12,Coral,1,true,true); }
        if(G.CampAt is {} c&&G.Home==null) DrawColoredPolygon(new[]{At(c)+new Vector2(0,-8),At(c)+new Vector2(7,5),At(c)+new Vector2(-7,5)},Mint); foreach(var t in G.Tips) if(t.Text=="Ta dépouille") DrawCircle(At(t.P),5,Violet,true,-1,true);
        foreach(var q in G.Heroes) { var p=At(q.P); var f=new Vector2(q.Front.X,q.Front.Z); DrawColoredPolygon(new[]{p+f*10,p+f.Orthogonal()*6-f*5,p-f.Orthogonal()*6-f*5},new Color(q.Plan.Emblem)); }
        foreach(var k in G.Kinds) if(k.Herd&&k.Pop>1&&(Known(k.Den)||G.Tips.Any(t=>t.Text=="Quartiers d’hiver"))) { DrawArc(At(k.Den),7,0,Mathf.Tau,18,new Color(k.D.Skin),2.5f,true); if(G.Trek>0) { DrawLine(At(k.Nest),At(k.Winter),Fade(Sky,.5f),1.5f,true); DrawCircle(At(k.Winter),4,Sky,true,-1,true); Say(At(k.Winter)+new Vector2(0,-8),"Quartiers d’hiver",12,Sky,1,true,true); } }
        float rx=x+s+30,ry=a.Position.Y+36; Say(new(rx,ry),$"Jour {G.Day}, {Game.SeasonNames[G.Season].ToLowerInvariant()}",20,Ice,0,true); Say(new(rx,ry+22),new[]{"Tout repousse vite. Bonne saison pour pondre.","Chaleur partout. Gare au désert et au volcan.","Fais des réserves avant l’hiver.","Presque rien ne pousse. Le froid gagne toute l’île."}[G.Season],14,Soft);
        ry+=54; Say(new(rx,ry),"Espèces observées",16,Ice,0,true); ry+=8; var seen=G.Kinds.Where(k=>k.Land&&!k.Titan&&(k.Known||k.Bond!=0||G.Visited.Contains(k.Home))).ToList(); float cw=(a.End.X-rx-20)/2; int i=0;
        foreach(var k in seen.Take(20)) { float kx=rx+i%2*cw,ky=ry+16+i/2*30; i++; DrawCircle(new(kx+8,ky-4),7,new Color(k.D.Skin),true,-1,true); Say(new(kx+22,ky),k.D.Name,14,k.Hunter?new("ffb3a4"):Ice,0,true); Say(new(kx+22,ky+13),Biomes.Of(k.Home).Name,11,Soft); float full=k.Pop/k.Cap; Bar(new(kx+cw-86,ky-6,60,6),full,full<.3f?Coral:Mint); }
        ry+=Math.Max(1,(i+1)/2)*30+26; if(ry<a.End.Y-110) { Say(new(rx,ry),"Encyclopédie permanente",16,Ice,0,true); Say(new(rx,ry+22),$"{G.Codex.Traits.Count}/{Tree.All.Length} mutations   {G.Codex.Recipes.Count}/{Goods.Recipes.Length} recettes   {G.Codex.Synergies.Count}/{Tree.Synergies.Length} synergies   {G.Codex.Titans.Count}/{Bestiary.TitanNames.Length} titans",14,Soft); var next=Codex.Origins.FirstOrDefault(o=>o.Lore>G.Codex.Lore); if(next.Name!=null) { Say(new(rx,ry+44),$"Savoir ancestral {G.Codex.Lore}/{next.Lore} : prochaine origine « {next.Name} »",14,Violet); } }
    }
    void PageTribe(Rect2 a)
    {
        var t=G.Home; if(t==null) return; float x=a.Position.X+22,y=a.Position.Y+36; Say(new(x,y),$"{t.Name}, {Town.Ages[t.Level].ToLowerInvariant()}",22,Ice,0,true); Say(new(x,y+24),$"{t.People.Count} habitants pour {t.Room} places",15,Soft);
        for(int i=0;i<Town.Goods;i++) { DrawCircle(new(x+6+i*84,y+52),5,Town.GoodColors[i],true,-1,true); Say(new(x+16+i*84,y+57),$"{t.Stock[i]}",16,t.Full(i)?Gold:Ice,0,true); if(i<4) Say(new(x+19+i*84+Wide($"{t.Stock[i]}",16,true),y+57),$"/{t.Cap(i)}",12,Soft); Say(new(x+16+i*84,y+73),Town.GoodNames[i],12,Soft); }
        // Métiers : on répartit les bras, chacun fait le reste.
        float my=y+104; int free=t.People.Count(f=>f.Job==Job.Libre); Say(new(x,my),"Métiers",17,Ice,0,true); Say(new(x+408,my),$"{free} libre{(free>1?"s":"")}, au plus utile",13,Soft,2); string tell=""; for(int i=1;i<9;i++)
        {
            var job=(Job)i; int n=t.People.Count(f=>f.Job==job),busy=t.People.Count(f=>f.Job==Job.Libre&&f.Craft==Folk.Jobs[i]); float ry=my+14+(i-1)*30; var line=new Rect2(x-6,ry,420,28); if(Hot(line)) { tell=Folk.Duties[i]+"."; var who=t.People.Where(f=>f.Craft==Folk.Jobs[i]).Take(3).Select(f=>$"{f.Name} {f.Doing}").ToList(); if(who.Count>0) tell+=" "+string.Join(", ",who)+"."; Panel(line,Fade(Ice,.06f),9); }
            Say(new(x,ry+19),Folk.Jobs[i],15,n>0?Ice:Soft,0,n>0); if(busy>0) Say(new(x+214,ry+19),$"+{busy} de lui-même",12,Soft,2); Button(new(x+238,ry+2,32,24),"−",()=>t.Assign(job,-1),false,n>0,17); Say(new(x+296,ry+20),n.ToString(),17,n>0?Mint:Soft,1,true); Button(new(x+322,ry+2,32,24),"+",()=>t.Assign(job,1),false,free>0,17);
        }
        my+=14+8*30+16; if(tell!="") { foreach(var l in Wrap(tell,12,410).Take(2)) { Say(new(x,my),l,12,Mint); my+=15; } my+=1; } else { Say(new(x,my),"Survole un métier pour voir qui fait quoi, ou parle à un habitant.",12,Soft); my+=31; }
        my+=10; Say(new(x,my),"Priorité des habitants libres",15,Ice,0,true); string[] f={"Équilibrée","Vivres","Bois","Pierre","Métal","Savoir"}; for(int i=0;i<6;i++) { int k=i-1; bool on=t.Focus==k; Button(new(x+i%3*136,my+10+i/3*38,130,33),f[i],()=>t.Focus=k,on); }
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
