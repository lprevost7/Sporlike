using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Continuum;

// Pilote automatique. --probe=vues capture des scènes, --probe=partie joue toute la campagne avec les mêmes entrées qu’un joueur.
public partial class Probe : Node
{
    readonly Game G=null!;
    string mode="",folder="/tmp/shots"; int failures;
    public Probe() { }
    internal Probe(Game g)=>G=g;
    public override void _Ready()
    {
        foreach(var a in OS.GetCmdlineUserArgs()) { if(a.StartsWith("--probe=")) mode=a[8..]; if(a.StartsWith("--out=")) folder=a[6..]; }
        DirAccess.MakeDirRecursiveAbsolute(folder);
        Run();
    }
    async void Run()
    {
        try { await Wait(3); if(mode=="vues") await Views(); else if(mode=="essais") await Trials(); else if(mode=="cite") await City(); else if(mode=="metiers") await Trades(); else if(mode=="depot") await Depots(); else if(mode=="duo") await Duo(); else if(mode=="hiver") await Winter(); else if(mode=="mesure") await Measure(); else if(mode=="lignee") await Lineage(); else { await Campaign(); if(failures==0) await Duo(); } }
        catch(Exception e) { GD.PrintErr("ÉCHEC "+e); failures++; }
        GD.Print(failures==0?"PROBE OK":$"PROBE ÉCHECS {failures}");
        GetTree().Quit(failures==0?0:1);
    }
    async Task Wait(int frames) { for(int i=0;i<frames;i++) { await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame); if(auto && G.Phase>=2 && Bot.Hp<was-.04f) GD.Print($"          coup {was:0.00}→{Bot.Hp:0.00} {Bot.Death} par {string.Join(", ",G.Beasts.Where(b=>b.P.DistanceTo(Bot.P)<8+b.Size&&(b.Anger>0||b.Prey==Bot)).Select(b=>$"{b.Label} {b.Size:0.0}m/{Bot.Size:0.0}"))} nuit {!G.IsDay}"); was=Bot?.Hp??1; if(auto && Over && !mourned) { mourned=true; Clock($"MORT : {G.Epitaph.Cause} en {Bot?.P} {G.Land.Where(Bot!.P)} pendant {doing}"); } if(auto && G.Now==Game.State.Panel && G.Phase>=3) { GD.Print("      carnet ouvert par mégarde"); G.ClosePanel(); } if(auto && Bot is {Menu:"nid"}) { if(++muddle>90) { GD.Print("      menu du nid ouvert par mégarde"); Bot.Menu=null; muddle=0; } } else muddle=0; if(auto && !handling && G.Now==Game.State.Edit && G.Edit is {ForShip:false}) Breed(); if(auto && G.Time>beat && Bot!=null && G.Phase>=2 && G.Phase<5) { beat=G.Time+60; Clock("… "+doing+" sac "+string.Join(" ",Bot.Bag.Slots.Select(s=>s==null?"-":s.Id+s.N))+$" en {Bot.P.X:0},{Bot.P.Z:0}"+(caring?" soin":"")+(G.Now!=Game.State.Play?" "+G.Now:"")); if(G.Home!=null) GD.Print($"          {Town.Ages[G.Home.Level]} : {G.Home.Missing()} habitants {G.Home.People.Count}/{G.Home.Room} stock {string.Join("/",G.Home.Stock)} maisons {string.Join("",G.Home.Houses.Select(h=>h.Kind+(h.Ready?"":"!")))}"); if(Bot.Food<30) GD.Print($"          disette : {string.Join(" ",new[]{40,80,160}.Select(r=>r+" m "+G.Land.Near(Bot.P,r).Count(p=>p.Kind is PropKind.Bush or PropKind.Root or PropKind.Shroom)+"/"+G.Land.Near(Bot.P,r).Count(p=>p.Kind is PropKind.Bush or PropKind.Root or PropKind.Shroom&&Mild(p.P))))} saison {G.Season} brûle {(.20f+.055f*Bot.Size)*(1+Bot.M.Hunger)*G.Hardship:0.00}/s plante {Bot.Body.Plant} viande {Bot.Body.Meat} invite {Bot.Prompt} {Bot.Hint}"); } } }
    async Task Shot(string name) { G.Blind=false; await Wait(3); await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw); GetTree().Root.GetTexture().GetImage().SavePng($"{folder}/{name}.png"); GD.Print($"vue {name}   {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} appels, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)/1000} k triangles, logique {Performance.GetMonitor(Performance.Monitor.TimeProcess)*1000:0.0} ms"); G.Blind=true; }
    void Check(bool ok,string what) { GD.Print((ok?"ok    ":"ÉCHEC ")+what); if(!ok) failures++; }
    Hero Me=>G.Heroes[0];

    // Banc d’essai : chaque système de survie, isolément, avec ses effets mesurés.
    async Task Trials()
    {
        G.Blind=true; G.Begin(1); await Land(Biome.Forest); Bot=Me; auto=true; G.Card=default;
        void Wipe() { foreach(var b in G.Beasts) b.Fig.Free(); G.Beasts.Clear(); }
        Beast Dummy(float d,bool hunter=false) { var k=G.Kinds.First(k=>k.Land&&k.Hunter==hunter&&!k.Titan); var b=new Beast(G,k,k.Base,Me.P+Me.Front*d+Vector3.Up*.4f); G.Beasts.Add(b); return b; }
        async Task Power(string trait,string power,float d,Func<Beast,bool> ok) { Wipe(); Me.Gene.Copies.Clear(); foreach(var n in Tree.Get(trait).Needs) Me.Gene.Acquire(n); Me.Gene.Acquire(trait); Me.Refresh(); Me.PowerRest=0; Me.Stamina=1; Me.Food=80; { float best=9; for(int i=0;i<24;i++) { float a=Mathf.Tau*i/24; var f=new Vector3(-Mathf.Sin(a),0,-Mathf.Cos(a)); float up=Math.Abs(G.Land.Ground(Me.P+f*d)-G.Land.Ground(Me.P))+Math.Abs(G.Land.Ground(Me.P+f*d*.5f)-G.Land.Ground(Me.P)); if(up<best) { best=up; Me.Heading=Me.Yaw=a; } } } var b=Dummy(d); await Wait(2); bool has=Me.Power==power; await Tap(Act.Power); bool done=false; for(int i=0;i<50&&!done;i++) { await Wait(1); done=ok(b); } if(!done) GD.Print($"      {power} : bête à {b.P-Me.P}, face {Me.Front}, projectiles {G.Bolts.Count}, pouvoir {has} repos {Me.PowerRest}"); Check(has&&done&&Me.PowerRest>0,$"pouvoir {Hero.PowerNames[power]}"); }
        await Power("feu","feu",2.4f,b=>b.Hp<1&&b.Ailing(Ill.Burn)); await Power("venin","venin",6,b=>b.Ailing(Ill.Poison)); await Power("spores","spores",3,b=>b.Ailing(Ill.Doze)); await Power("electro","choc",2.4f,b=>b.Hp<1&&b.Ailing(Ill.Stun)); await Power("echo","echo",8,b=>Me.Reveal>0);
        // Tous les gènes s’expriment, greffent leurs pièces et se dessinent
        Wipe(); Me.Gene.Copies.Clear(); int grown=0; foreach(var t in Tree.All) { Me.Gene.Copies.Clear(); foreach(var n in t.Needs) Me.Gene.Acquire(n); Me.Gene.Acquire(t.Id); Me.Refresh(); var d=Design.Wild(new(4),true,4,false); foreach(var q in t.Parts) { G.Known.Add(q); if(!d.Has(q)) Game.Graft(d,q); if(!d.Has(q)) Check(false,$"greffe {q}"); } Me.Wear(d); await Wait(2); Me.Hp=1; if(Me.Gene.Has(t.Id)||t.Flaw) grown++; else GD.Print("      muet : "+t.Id); } Check(grown==Tree.All.Length,$"{grown}/{Tree.All.Length} mutations s’expriment");
        foreach(var q in Tree.Synergies) { Me.Gene.Copies.Clear(); Me.Gene.Acquire(q.A); Me.Gene.Acquire(q.B); if(!Me.Gene.Synergies.Contains(q)) Check(false,"synergie "+q.Name); }
        foreach(var part in Design.Catalog) if(part.Group is not (Group.Hull or Group.Drive or Group.Tool) && Design.HowTo(part.Id)=="") Check(false,"pièce sans mode d’emploi "+part.Id);
        // Hérédité : un gène récessif porté par les deux parents apparaît chez un petit sur quatre
        { var a=Genes.Founder(new(1),1); a.Copies.Clear(); var b=a.Clone(); string rec=Tree.All.First(t=>t.Recessive&&!t.Flaw&&t.Needs.Length==0).Id; a.Copies[rec]=1; b.Copies[rec]=2; int shown=0; var r=new Random(5); for(int i=0;i<2000;i++) if(Genes.Cross(a,b,r,10+i,new float[20]).Has(rec)) shown++; Check(!a.Has(rec)&&shown is >400 and <680,$"récessif : {shown/20f:0} % des petits l’expriment"); }
        // Adresse et caractère : la pratique ne se lègue pas, sauf Transmission ; vivre au froid favorise le pelage sans le garantir
        { var a=Genes.Founder(new(1),1); a.Copies.Clear(); var b=a.Clone(); b.Id=2; a.Copies["coureur"]=3; a.Mastery["coureur"]=1; var r=new Random(9); Check(Genes.Cross(a,b,r,3,new float[20]).Mastery.Count==0,"l’adresse acquise ne passe pas aux petits"); a.Copies["cerveau"]=a.Copies["transmission"]=3; Check(Genes.Cross(a,b,r,4,new float[20]).Mastery.GetValueOrDefault("coureur") is >.5f and <.7f,"la Transmission en lègue une part");
            a.Copies.Clear(); a.Copies["fourrure"]=1; float Share(float cold) { var lived=new float[20]; lived[(int)Drive.Cold]=cold; var q=new Random(3); int n=0; for(int i=0;i<3000;i++) if(Genes.Cross(a,b,q,10+i,lived).Copies.ContainsKey("fourrure")) n++; return n/30f; } float soft=Share(0),harsh=Share(40); Check(soft is >46 and <56&&harsh is >78 and <92,$"pelage transmis : {soft:0} % sans froid vécu, {harsh:0} % après l’avoir vécu"); }
        foreach(var t in Tree.All.Where(t=>!t.Flaw)) if(Tree.Without(t.Id)=="") Check(false,"solution sans "+t.Name);
        Baggage();
        // Toutes les recettes
        Me.Gene.Copies.Clear(); foreach(var id in new[]{"doigts","dexterite","cerveau"}) Me.Gene.Acquire(id); var hand=Design.Wild(new(4),true,4,false); Game.Graft(hand,"mainhabile"); Me.Wear(hand); Me.pouch=new(){Id="hotte"}; Me.Refresh(); Check(Me.Hands==3,"main habile");
        foreach(var id in new[]{"table","feu","four","mortier"}) { float a=Array.IndexOf(new[]{"table","feu","four","mortier"},id)*1.57f; G.Raise(id,Me.P+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*3.2f,0); } int made=0;
        foreach(var r in Goods.Recipes) { for(int i=0;i<Me.Bag.Slots.Count;i++) Me.Bag.Slots[i]=null; G.Drops.Clear(); foreach(var (id,n) in r.In) Me.Give(id,n,1,true); G.Recipes.Add(r.Out); string no=G.Blocked(Me,r); if(no==""&&G.Craft(Me,r)&&Me.Bag.Count(r.Out)>=r.Count) made++; else GD.Print($"      {r.Out} : {no}"); } Check(made==Goods.Recipes.Length,$"{made}/{Goods.Recipes.Length} recettes réalisables");
        // Chaque objet s’utilise
        foreach(var it in Goods.All) { for(int i=0;i<Me.Bag.Slots.Count;i++) Me.Bag.Slots[i]=null; Me.light=null; Me.cloth=null; Me.Food=40; Me.Hp=1; Me.Tox=0; Me.Give(it.Id,1,1,true); int slot=Me.Bag.Slots.FindIndex(q=>q?.Id==it.Id); if(slot<0) { Check(false,"ramasser "+it.Id); continue; } Me.UseSlot(slot); Me.Stow(); await Wait(1); if(it.Kind==ItemKind.Wear&&Me.cloth?.Id!=it.Id||it.Kind==ItemKind.Food&&Me.Food<=40&&it.Food>5&&Me.Body.Plant>0&&it.Diet==Diet.Plant) Check(false,"utiliser "+it.Id); }
        Check(true,$"{Goods.All.Length} objets utilisés"); Me.cloth=null; Me.light=null; Me.Hp=1; Me.Tox=0; Me.Warm=0; Me.Sick="";
        // La meute obéit
        Wipe(); for(int i=0;i<Me.Bag.Slots.Count;i++) Me.Bag.Slots[i]=null; var chest=G.Raise("coffre",Me.P+new Vector3(4,0,-4),0); foreach(var k in G.Kinds.Where(k=>k.Land&&!k.Titan).Take(4)) { var b=new Beast(G,k,k.Base,Me.P+new Vector3(G.F(-3,3),1,G.F(-3,3))); G.Beasts.Add(b); G.Welcome(b,Me); b.Food=100; b.Loyalty=90; } G.Safe=true; int before=0; await Wait(60);
        async Task Obey(Order o,float seconds) { Me.Menu=null; Me.Food=95; Me.Hp=1; Me.Fatigue=0; Me.Stir=0; Me.Asleep=false; foreach(var b in G.Pack) b.Food=95; await Tap(Act.Whistle); for(int i=0;i<12&&Me.Menu!=null&&Me.Choice!=(int)o;i++) { Me.Pad.BotMove=new(1,0); await Wait(2); Me.Pad.BotMove=Vector2.Zero; await Wait(2); } await Tap(Act.Use); if(G.Pack.Any(b=>b.Order!=o&&o!=Order.Regroup)) Check(false,$"ordre {o} reçu ({string.Join(" ",G.Pack.Select(b=>b.Order))}) menu {Me.Menu} état {G.Now} dort {Me.Asleep} pose {Me.Placing} nage {Me.Swimming} chant {Me.Song!=null}"); await Wait((int)(seconds*60)); }
        await Obey(Order.Harvest,70); before=chest.Store!.Slots.Where(q=>q!=null).Sum(q=>q!.N); Check(before>0,$"récolter : {before} objets au coffre ({string.Join(" ",chest.Store.Slots.Where(q=>q!=null).Select(q=>q!.Id+q.N))})");
        await Obey(Order.Forage,60); int after=chest.Store.Slots.Where(q=>q!=null&&Goods.Get(q.Id).Edible).Sum(q=>q!.N); Check(after>0,$"chercher à manger : {after} vivres");
        int seen=G.Explored.Count(x=>x); await Obey(Order.Explore,60); Check(G.Explored.Count(x=>x)>seen,$"explorer : {G.Explored.Count(x=>x)-seen} parcelles découvertes");
        await Obey(Order.Home,40); Check(G.Pack.Count(b=>b.P.DistanceTo(G.CampAt??Me.P)<9)>=G.Pack.Count-1,"rentrer au camp"); await Obey(Order.Follow,20); Check(G.Pack.All(b=>b.P.DistanceTo(Me.P)<14),"suivre");
        { var w=Dummy(9,true); w.Prey=Me; w.Anger=30; float hp=w.Hp; await Obey(Order.Defend,10); Check(!w.Alive||w.Hp<hp||w.Prey==null,"défendre"); } Wipe();
        // Creuser, remonter, garder les galeries
        { var q=G.Land.Rooms.Where(r=>!r.Deep).OrderByDescending(r=>r.R).First(); Me.P=new(q.P.X,G.Land.Floor(q.P.X,q.P.Y)+1.2f,q.P.Y); Me.Snap(); Me.Give("piochef",1,2,true); int dug=G.Land.Dug.Count; var from=Me.P; Me.Food=90; for(int i=0;i<900&&G.Land.Dug.Count<dug+2;i++) { Me.Pad.BotMove=new(0,-1); Me.Pad.Bot.Add(Act.Attack); await Wait(2); Me.Pad.Bot.Clear(); await Wait(2); } Me.Pad.BotMove=Vector2.Zero; if(G.Land.Dug.Count<dug+2) GD.Print($"      creusé {G.Land.Dug.Count-dug} de {from} à {Me.P}, mains {Me.Hands}, sac {string.Join(" ",Me.Bag.Slots.Select(s=>s?.Id))}, invite {Me.Prompt} {Me.Hint} menu {Me.Menu} état {G.Now} étourdi {Me.Stunned} chant {Me.Song!=null}"); Check(G.Land.Dug.Count>=dug+2,"creuser une galerie"); var at=Me.P+Me.Front*1.5f; bool open=G.Land.Open(at.X,at.Z); var snap=System.Text.Json.JsonSerializer.Serialize(G.Capture()); G.Restore(System.Text.Json.JsonSerializer.Deserialize<Snapshot>(snap)!); Bot=Me; await Wait(2); Check(G.Land.Open(at.X,at.Z)==open&&open,"galerie conservée après reprise"); var g=G.Land.Gates.OrderBy(g=>g.Down.DistanceTo(Me.P)).First(); Me.P=g.Down+Vector3.Up; Me.Snap(); await Wait(20); await Tap(Act.Use); await Wait(10); Check(!Terrain.Below(Me.P),"remonter à la surface"); await Tap(Act.Use); await Wait(10); Check(Terrain.Below(Me.P),"redescendre"); Me.P=G.Land.Lay(new(Me.P.X,0,Me.P.Z))+Vector3.Up; }
        // Titans
        foreach(var k in G.Kinds.Where(k=>k.Titan&&!Terrain.Below(k.Nest)).ToList()) { Wipe(); Me.Hp=1; G.Safe=false; Me.P=G.Land.Lay(k.Nest+new Vector3(10,0,0))+Vector3.Up; Me.Snap(); await Wait(6); var b=G.Beasts.Find(b=>b.Kind==k); if(b==null) { b=new Beast(G,k,k.Base,k.Nest+Vector3.Up*3); G.Beasts.Add(b); } b.Roused=true; float low=1; for(int i=0;i<900;i++) { await Wait(1); low=Math.Min(low,Me.Hp); if(Me.Hp<.5f) Me.Hp=1; } int hearts=G.Drops.Count(d=>d.S.Id=="coeur"); b.Hurt(1e6f,Me.P,Me); await Wait(2); Check(low<1&&(G.Drops.Any(d=>d.S.Id=="coeur")||Me.Bag.Count("coeur")>0),$"{k.Title} se bat et livre son cœur"); G.Drops.Clear(); }
        G.Safe=true; Wipe(); Me.Hp=1; await Land(Biome.Forest); Me.Give("coeur",1,1,true); int had=Me.Gene.Copies.Count; Me.UseSlot(Me.Bag.Slots.FindIndex(q=>q?.Id=="coeur")); Check(Me.Rare&&Me.Gene.Copies.Count==had,"le cœur offre un don sans changer celui qui le mange"); { var e=new Embryo(G,Me,null,G.Raise("nid",Me.P+Me.Front*2,0),false); var gift=Tree.All.First(t=>e.Giftable(t.Id)&&!Me.Ripe.Contains(t.Id)); Check(e.Toggle(gift.Id)&&e.Gift==gift.Id&&e.Gene.Has(gift.Id)&&!Me.Gene.Has(gift.Id),$"don du titan inscrit dans l’œuf : {gift.Name}"); }
        // Événements et saisons
        foreach(var e in new[]{"lune","secheresse","eruption","meteores","migration","mutant","meute","epidemie"}) { Me.Hp=1; Me.Food=80; G.Start(e); await Wait(400); } Check(!Over,"huit événements traversés"); Wipe();
        Me.Sick=""; G.Weather=""; G.Skip(.25f); await Wait(2); float mild=G.Ambient(Me.P,Me); for(int i=0;i<16&&G.Season!=3;i++) G.Pass(); G.Weather=""; await Wait(2); Check(G.Season==3&&G.Ambient(Me.P,Me)<mild-6,$"hiver : {mild:0}° → {G.Ambient(Me.P,Me):0}°");
        // La vraie dureté : l’hiver tue sans feu, et le jeu s’arrête net
        G.Safe=false; Me.cloth=null; Me.light=null; Me.Hp=.4f; Me.Warm=-99; Me.Gene.Copies.Clear(); Me.Refresh(); var peak=G.Kinds.First(k=>k.Home==Biome.Snow&&!k.Titan).Nest; Me.P=G.Land.Lay(peak)+Vector3.Up; Me.Snap(); foreach(var b in G.Beasts.Where(b=>b.Own).ToList()) { b.Fig.Free(); G.Beasts.Remove(b); } G.Eggs.Clear(); for(int i=0;i<40&&!Over;i++) await Wait(60); Check(Over&&G.Epitaph.Cause!="",$"fin de lignée : {G.Epitaph.Cause}"); Check(G.Codex.Lore>0,$"l’encyclopédie garde {G.Codex.Lore} de savoir");
        for(int o=0;o<Codex.Origins.Length;o++) { G.Origin=o; G.Begin(1); await Wait(20); if(Codex.Origins[o].Traits.Any(t=>!Me.Gene.Copies.ContainsKey(t))) Check(false,"origine "+Codex.Origins[o].Name); } G.Origin=0; Check(true,"six origines jouables");
    }
    async Task City() { G.Blind=true; G.Begin(1); auto=false; await Camp(3); Bot=Me; auto=true; Bot.Zoom=1; await Finale(); }
    async Task Land(Biome b)
    {
        Me.Pad.BotMove=Vector2.Zero; if(G.Phase<2) { Jump(); var d=Design.Wild(new(4),true,4,false); d.Name="Mboru"; d.Emblem="7ff5ff"; Game.Graft(d,"pince"); Me.Wear(d); G.Growth=.6f; G.Size=1.7f; }
        Me.Food=90; Me.Warm=0; Me.Hp=1; Me.Stir=.2f;
        if(b is Biome.Cave or Biome.Deep) { var q=G.Land.Rooms.Where(r=>r.Deep==(b==Biome.Deep)).OrderByDescending(r=>r.R).First(); Me.P=new(q.P.X,G.Land.Floor(q.P.X,q.P.Y)+1.5f,q.P.Y); }
        else { var k=G.Kinds.First(k=>k.Home==b&&!k.Titan); for(int i=0;i<400;i++) { var q=G.Land.On(k.Nest.X+G.F(-34,34),k.Nest.Z+G.F(-34,34)); if(G.Land.Where(q)==b&&G.Land.Normal(q).Y>.8f&&q.Y>Terrain.Sea(q)+.4f&&q.DistanceTo(k.Nest)>13) { Me.P=q+Vector3.Up*2; break; } } var d=k.Nest-Me.P; Me.Yaw=Me.Heading=Mathf.Atan2(-d.X,-d.Z); }
        Me.Snap(); await Wait(70);
    }
    async Task Camp(int level)
    {
        await Land(Biome.Forest); Vector3 at=default;
        for(int i=0;i<6000;i++) { var q=G.Land.On(G.F(-150,150),G.F(-160,120)); if(G.Hearth(q)=="" && G.Land.Normal(q.X+9,q.Z).Y>.9f && G.Land.Normal(q.X-9,q.Z).Y>.9f && G.Land.Normal(q.X,q.Z+9).Y>.9f) { at=q; break; } }
        G.Found(at,Me); var t=G.Home!; for(int i=0;i<5;i++) t.Stock[i]=400;
        for(int n=0,i=0;i<400 && n<6+level*2;i++) { var q=at+new Vector3(G.F(-30,30),0,G.F(-30,30)); int kind=n<7?new[]{0,1,2,3,4,0,0}[n]:n%4==0?5:n%5==0?6:0; if(level<2&&kind>4) kind=0; t.Level=Math.Max(2,level); if(t.Block(kind,q)=="") { t.Place(kind,q,Mathf.Atan2(at.X-q.X,at.Z-q.Z),1); n++; } }
        t.SetLevel(level); for(int i=0;i<4+level*2;i++) t.Join(at+new Vector3(G.F(-8,8),0,5));
        if(level>=3) G.Cross(4);
        Me.P=at+new Vector3(4,2,9); Me.Zoom=2.6f; float clear=0; for(int i=0;i<24;i++) { float a=Mathf.Tau*i/24; var back=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)); var stand=at+back*11; float room=G.Land.Near(stand+back*9,60).Where(p=>p.Kind is PropKind.Tree or PropKind.Kapok or PropKind.Pine or PropKind.Palm).Select(p=>p.P.DistanceTo(stand+back*9)).DefaultIfEmpty(60).Min()+(stand.Y-at.Y); if(room>clear) { clear=room; Me.P=G.Land.Lay(stand)+Vector3.Up*2; Me.Yaw=Me.Heading=a; } } Me.Snap(); Me.Pad.BotMove=Vector2.Zero;
    }
    async Task Views()
    {
        string only=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--only="))?[7..]??"";
        bool On(string n)=>only=="" || only.Split(',').Contains(n);
        G.Blind=true;
        if(On("titre")) { await Wait(30); await Shot("titre"); G.Now=Game.State.Origin; await Shot("origines"); }
        G.Begin(1); Me.Pad.BotMove=new(.4f,-1); G.Safe=true;
        if(On("corps")) await Gallery();
        if(On("goutte")) { await Wait(60); await Shot("goutte"); }
        if(On("editeur")) { G.Dna=200; foreach(var p in Design.Catalog) if(p.Id is "patte" or "pince" or "machoire" or "bec" or "nageoire") G.Known.Add(p.Id); Me.Fed=20; G.Conceive(Me); await Wait(20); await Shot("editeur"); G.CloseEditor(false); }
        if(On("lagon")) { G.Cross(1); G.labs.Clear(); await Wait(160); await Shot("lagon"); }
        var names=new Dictionary<string,Biome>{["foret"]=Biome.Forest,["jungle"]=Biome.Jungle,["marais"]=Biome.Swamp,["desert"]=Biome.Desert,["volcan"]=Biome.Volcano,["neige"]=Biome.Snow,["cristal"]=Biome.Crystal,["grotte"]=Biome.Cave,["abysse"]=Biome.Deep};
        foreach(var (n,b) in names) if(On(n) || On("biomes")) { await Land(b); if(b==Biome.Cave) { Me.light=new(){Id="torche"}; await Wait(40); } await Shot(n); Me.light=null; }
        if(On("labo"))
        {
            await Land(Biome.Forest); foreach(var id in new[]{"broyeur","sudation","coureur"}) Me.Gene.Acquire(id); Me.Refresh(); for(int i=0;i<20;i++) Me.Lived[i]=G.F(0,16); foreach(var id in new[]{"fourrure","graisse","carapace","doigts","foie","flair"}) Me.Ripe.Add(id); Me.Closed["sangfroid"]="Sang chaud"; Me.Awake=2; G.Dna=260; Me.Aim="fourrure";
            var nest=G.Raise("nid",Me.P+Me.Front*2.4f,0); var k=G.Kinds.First(k=>k.Land&&!k.Hunter&&k.Home==Biome.Forest); var b=new Beast(G,k,k.Base,Me.P+new Vector3(2,1,1)); G.Beasts.Add(b); G.Welcome(b,Me); b.Loyalty=90; Me.Food=95; G.Affine.Add(k.Clan); Me.Menu="nid"; Me.Lair=nest; await Wait(5); G.Card=default; await Shot("nid"); Me.Menu=null;
            G.OpenLab(Me,new(G,Me,b,nest,false)); await Wait(24); await Shot("labo_heritage"); G.Edit!.Show(1); G.Edit.Focus="fourrure"; await Wait(40); await Shot("labo_arbre"); G.Edit.Focus="carapace"; await Wait(3); await Shot("labo_arbre2"); G.Edit.Show(2); G.Edit.Tab=4; await Wait(30); await Shot("labo_corps"); G.CloseEditor(false);
        }
        if(On("camp") || On("carnet"))
        {
            await Land(Biome.Forest); foreach(var it in new[]{("bois",8),("pierre",8),("fibre",8),("silex",4),("viande",3),("baie",6),("hache",1),("lance",1),("cuir",3)}) Me.Give(it.Item1,it.Item2,it.Item1=="hache"?3:1,true); Me.pouch=new(){Id="sac"}; Me.Refresh(); foreach(var it in new[]{("bois",8),("os",5),("champignon",4),("amanite",2),("manteau",1),("torche",1),("feu",1)}) Me.Give(it.Item1,it.Item2,2,true);
            Vector3 c=Me.P; string[] ids={"feu","table","abri","nid","coffre","mortier","four","semis","mur"}; for(int i=0;i<ids.Length;i++) { float a=Mathf.Tau*i/ids.Length; G.Raise(ids[i],c+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*5.6f,-a+Mathf.Pi/2); }
            var nest=G.Sites.Find(s=>s.Id=="nid")!; G.Clutchling(nest.P+Vector3.Up*.25f,Me.Gene.Clone(),Me.Plan,70); foreach(var k in G.Kinds.Where(k=>k.Land&&!k.Titan).Take(4)) { var b=new Beast(G,k,k.Base,c+new Vector3(G.F(-4,4),1,G.F(-4,4))); G.Beasts.Add(b); G.Welcome(b,Me); b.Order=Order.Defend; }
            Me.Zoom=1.5f; await Wait(120); G.Card=default; await Shot("camp"); System.IO.File.WriteAllText($"{folder}/lignee3.json",System.Text.Json.JsonSerializer.Serialize(G.Capture())); Me.Menu="ordres"; await Shot("ordres"); Me.Menu=null; G.Beasts.First(b=>b.Friend!=null).Age=30; { var kid=new Beast(G,G.Kin,1.6f,c+new Vector3(3,1,3),Me.Plan.Copy(),Genes.Alone(Me.Gene,new(3),++G.GeneId)){Friend=Me,Own=true,Name="Lou",Age=80}; G.Beasts.Add(kid); Me.HeirId=kid.Gene.Id; }
            for(int p=0;p<4;p++) { G.OpenPanel(Me,p); await Wait(3); await Shot("carnet"+p); G.ClosePanel(); }
        }
        if(On("titan")) { await Land(Biome.Jungle); var k=G.Kinds.First(k=>k.Titan); var b=new Beast(G,k,k.Base,Me.P+Me.Front*11+Vector3.Up*3){Roused=true}; G.Beasts.Add(b); Me.Give("lance",1,2,true); await Wait(75); await Shot("titan"); }
        if(On("gestes"))
        {
            await Land(Biome.Forest); G.Beasts.Clear(); var h=Me; h.Wear(Design.Wild(new(4),true,4,false)); Game.Graft(h.Plan,"main"); h.Wear(h.Plan); h.Zoom=.62f; void Side() { h.Yaw=h.Heading+1.9f; h.Pitch=.12f; h.Snap(); } G.Card=default;
            async Task Do(string n,Vector2 move,int frames,params Act[] acts) { h.Hint=""; h.Yaw=h.Heading; h.Pad.BotMove=move; foreach(var a in acts) h.Pad.Bot.Add(a); await Wait(frames); Side(); h.Pad.BotMove=Vector2.Zero; await Wait(1); await Shot("g_"+n); h.Pad.Bot.Clear(); await Wait(12); }
            await Do("repos",Vector2.Zero,30); await Do("marche",new(0,-1),26); await Do("course",new(0,-1),26,Act.Dash); await Do("saut",new(0,-1),9,Act.Jump); h.Give("lance",1,1,true); await Do("attaque",Vector2.Zero,3,Act.Attack);
            var bush=G.Land.Near(h.P,80).Where(p=>p.Kind==PropKind.Bush&&!p.Gone).OrderBy(p=>p.P.DistanceTo(h.P)).First(); h.P=bush.P+new Vector3(0,1.4f,1.9f); h.Heading=h.Yaw=0; h.Snap(); await Wait(14); await Do("recolte",Vector2.Zero,4,Act.Attack); h.Give("manteau",1,1,true); h.cloth=h.Bag.One(h.Bag.Slots.FindIndex(s=>s?.Id=="manteau")); h.pouch=new(){Id="sac"}; h.Refresh(); h.light=new(){Id="torche"}; await Do("tenue",Vector2.Zero,16); h.light=null; h.cloth=new(){Id="cuirasse"}; h.pouch=new(){Id="hotte"}; await Do("tenue2",Vector2.Zero,16); h.cloth=new(){Id="cape"}; h.pouch=new(){Id="sacoche"}; await Do("tenue3",new(0,-1),16); h.cloth=null; h.Fatigue=80; h.LastHurt=99; h.Sleep(); await Wait(40); Side(); await Shot("g_sommeil"); h.Asleep=false; h.Warm=-90; await Do("gel",Vector2.Zero,30); h.Warm=0; h.Burning=3; await Do("feu",Vector2.Zero,6); h.Burning=0;
        }
        if(On("saisons")) { await Land(Biome.Forest); G.Card=default; while(G.Season!=2) G.Pass(); await Wait(500); G.Card=default; await Shot("automne"); while(G.Season!=3) G.Pass(); await Wait(700); G.Card=default; await Shot("hiver"); while(G.Season!=0) G.Pass(); await Wait(300); }
        if(On("nuit")) { await Land(Biome.Forest); G.Skip(.62f); Me.light=new(){Id="torche"}; await Wait(40); await Shot("nuit"); Me.light=null; }
        if(On("cite")) { await Camp(3); await Wait(260); await Shot("cite"); G.OpenPanel(Me,4); await Wait(3); await Shot("carnet4"); G.ClosePanel(); }
        if(On("routes"))
        {
            await Camp(1); var t=G.Home!; t.Stock[1]=t.Stock[2]=60; G.Reveal(t.P,12); for(int i=0;i<600;i++) { var q=t.P+new Vector3(G.F(-60,60),0,G.F(-60,60)); if(q.DistanceTo(t.P)>32&&t.Block(Town.Depot,q)=="") { var h=t.Place(Town.Depot,q,Mathf.Atan2(t.P.X-q.X,t.P.Z-q.Z),1); break; } }
            var spot=Me.P; for(int level=1;level<=4;level++) { t.SetLevel(level); if(level==3) for(int i=0;i<4;i++) t.Stock[i]=130; await Wait(level==1?700:240); Me.P=spot; Me.Zoom=2.6f; Me.Pitch=.75f; Me.V=Vector3.Zero; Me.Snap(); await Wait(6); G.Card=default; await Shot("route"+level); if(level is 1 or 3) { var d=t.Houses.First(h=>h.Kind==Town.Depot); var r=G.Roads.All.Find(r=>r.Site==d); var line=r?.Line??new(); if(line.Count>12) { var a=line[Math.Min(12,line.Count-1)]; var b=line[2]; Me.P=a+Vector3.Up*2; Me.Yaw=Me.Heading=Mathf.Atan2(-(b.X-a.X),-(b.Z-a.Z)); Me.Zoom=1.3f; Me.Pitch=.3f; Me.Snap(); await Wait(10); await Shot("piste"+level); } } } G.OpenPanel(Me,3); await Wait(4); await Shot("carte"); G.ClosePanel(); G.Home!.SetLevel(2); Me.P=spot; Me.Building=Town.Depot; await Wait(8); await Shot("plans"); Me.Building=-1; G.EndPlan();
        }
        if(On("metiers"))
        {
            await Camp(2); var t=G.Home!; G.Card=default; int n=0; foreach(var f in t.People) f.Hire(n++<5?Job.Bucheron:n<8?Job.Mineur:n<10?Job.Eclaireur:Job.Cueilleur); foreach(var (job,name) in new[]{(Job.Bucheron,"bucheron"),(Job.Mineur,"mineur"),(Job.Cueilleur,"cueilleur")}) { Folk? f=null; for(int i=0;i<4000;i++) { await Wait(1); f=t.People.Find(f=>f.Job==job&&f.Now==Folk.Task.Work&&f.Doing!="travaille"&&f.Fig.Reach>.6f); if(f!=null) break; } if(f==null) continue; G.Card=default; var side=new Vector3(Mathf.Cos(f.Heading),0,-Mathf.Sin(f.Heading)); Me.P=f.P+side*2.6f+Vector3.Up; Me.V=Vector3.Zero; Me.Yaw=Me.Heading=Mathf.Atan2(side.X,side.Z); Me.Zoom=1.1f; Me.Snap(); await Wait(8); G.Card=default; await Shot(name); }
        }
        if(On("vol")) { if(G.Home==null) await Camp(5); else G.Home.SetLevel(5); G.Launch(Me); await Wait(110); await Shot("decollage"); }
        if(On("duo")) { G.Begin(2); Jump(); foreach(var h in G.Heroes) { h.Wear(Design.Wild(new(4+h.Index*5),true,h.Index==0?0:1,false)); h.P=G.Land.On(h.Index*3,-108)+Vector3.Up*2; h.Snap(); h.Pad.BotMove=new(0,-.3f); h.Give("bois",4,1,true); } await Wait(120); await Shot("duo"); G.Now=Game.State.Pause; await Shot("pause"); G.Now=Game.State.Play; }
        if(On("fin")) { G.Now=Game.State.Play; Me.Gene.Acquire("carapace"); G.Beasts.RemoveAll(b=>{ if(b.Own) b.Fig.Free(); return b.Own; }); G.Eggs.Clear(); if(G.Heroes.Count>1) G.Partner(); if(G.Phase<2) Jump(); G.Perish(Me,"Mort de froid"); await Wait(3); await Shot("fin"); }
    }

    // Planche de modèles : les silhouettes sauvages, un petit, un vieillard, les états du corps.
    async Task Gallery()
    {
        async Task Plate(string name,int cols,Vector2 cell,List<(Design D,Action<Figure> Set,float Yaw)> list,float zoom=1)
        {
            int rows=(list.Count+cols-1)/cols; var booth=new SubViewport{Size=new(1280,720),OwnWorld3D=true,Msaa3D=Viewport.Msaa.Msaa4X,RenderTargetUpdateMode=SubViewport.UpdateMode.Always}; AddChild(booth);
            booth.AddChild(new DirectionalLight3D{RotationDegrees=new(-48,-32,0),LightEnergy=1.25f,LightColor=new("fff1d6"),ShadowEnabled=true});
            var env=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new("7fa9a0"),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("9fc4dd"),AmbientLightEnergy=.55f,TonemapMode=Godot.Environment.ToneMapper.Filmic,TonemapWhite=2.2f};
            var cam=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=rows*cell.Y/zoom,Environment=env}; booth.AddChild(cam); cam.LookAtFromPosition(new(0,1.2f,10),new(0,-.1f,0),Vector3.Up); ulong t0=Time.GetTicksMsec(); int tris=0;
            var figs=new List<Figure>(); for(int i=0;i<list.Count;i++) { var f=new Figure(booth,list[i].D); figs.Add(f); f.Extent(3); tris+=((ArrayMesh)f.Shape.Mesh).SurfaceGetArrayIndexLen(0)/3; list[i].Set(f); f.Root.Position=new((i%cols-(cols-1)/2f)*cell.X,((rows-1)/2f-i/cols)*cell.Y,0); f.Root.Rotation=new(0,list[i].Yaw,0); }
            GD.Print($"      {name} : {figs.Count} corps en {Time.GetTicksMsec()-t0} ms, {tris/figs.Count} triangles chacun"); for(int i=0;i<40;i++) { foreach(var f in figs) f.Animate(1/30f,f.Reach>5?0:f.Phase<0?0:.8f,!f.Plan.HasLegs); await Wait(1); } await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw); booth.GetTexture().GetImage().SavePng($"{folder}/{name}.png"); booth.QueueFree();
        }
        G.Blind=true; var land=Enumerable.Range(0,6).Select(i=>(Design.Wild(new(40+i),true,i,i%2==1),(Action<Figure>)(_=>{}),-2.1f)).ToList(); await Plate("corps_terre",3,new(3.4f,2.3f),land);
        var sea=Enumerable.Range(0,5).Select(i=>(Design.Wild(new(60+i),false,i,i%2==0),(Action<Figure>)(_=>{}),-2f)).ToList(); sea.Add((Design.Germ(),_=>{},-2f)); await Plate("corps_eau",3,new(3.4f,1.9f),sea);
        var d=Design.Wild(new(4),true,4,false); d.Name="Mboru"; Design G2(string id) { var c=d.Copy(); Game.Graft(c,id); return c; }
        await Plate("corps_etats",4,new(2.2f,2.1f),new(){ (d,f=>f.Youth=1,-2.2f),(d,f=>f.Star=true,-2.2f),(d,f=>f.Old=1,-2.2f),(G2("toison"),f=>f.Frost=1,-2.2f),(d,f=>f.Sweat=1,-2.2f),(G2("griffe"),f=>f.Bloom=.5f,-2.2f),(G2("crocs"),f=>f.Jaw=4,-2.2f),(G2("voilure"),f=>{},-2.2f) });
        await Plate("corps_face",3,new(1.5f,1.5f),new(){ (land[0].Item1,_=>{},Mathf.Pi+.5f),(land[1].Item1,_=>{},Mathf.Pi+.4f),(d,_=>{},Mathf.Pi+.45f) },1);
    }

    // ---- Partie complète jouée par les entrées -------------------------
    float beat,was=1; bool watch;  bool mourned;  string doing=""; Hero Bot=null!; bool auto; int lineages; readonly HashSet<string> keep=new();
    void Clock(string what) { if(Me==null) return; GD.Print($"--- {G.Time,6:0} s  {what}   jour {G.Day} vie {Me.Hp:0.0} faim {Me.Food:0} chaud {Me.Warm:0} poison {Me.Tox:0} fatigue {Me.Fatigue:0}  gènes {string.Join("+",Me.Gene.Expressed)}"); }
    // Le pilote choisit au laboratoire comme un joueur pressé : une mutation utile, un corps viable, puis la ponte.
    int muddle; bool handling; readonly List<string> wishes=new(){"doigts","cerveau","dexterite","fourrure","graisse","sangchaud","coureur","chant","alpha","poumons","foie","regen"};
    void Breed()
    {
        var e=G.Edit!; var egg=e.Egg!; if(egg.Draft) { e.Close(false); return; }
        for(int i=0;i<egg.Slots;i++) { var id=wishes.Concat(Tree.All.Where(t=>!t.Flaw&&t.Id is not ("nain" or "solitaire" or "sangfroid" or "carnassier" or "ruminant" or "branchies")).Select(t=>t.Id)).FirstOrDefault(id=>!egg.Gene.Has(id)&&egg.Refusal(id)==""); if(id==null) break; e.Mutate(id); }
        if(G.Phase>=2 && e.D.Hands==0 && e.Can("pince") && e.Left>=Design.Info("pince").Cost) Game.Graft(e.D,"pince"); if(G.Phase>=2 && !e.D.HasLegs) Game.Graft(e.D,"patte");
        GD.Print($"      {G.Time,5:0} s  ponte, génération {egg.Gene.Generation} : {string.Join(" + ",egg.Chosen.Select(id=>Tree.Get(id).Name).DefaultIfEmpty("rien"))}, bras {e.D.Hands}, {e.Left} ADN de reste"); e.Close(true); if(G.Now==Game.State.Edit) { Check(false,"ponte refusée : "+e.Problem); G.CloseEditor(false); }
    }
    void Jump() { G.Cross(1); G.labs.Clear(); G.Cross(2); foreach(var h in G.Heroes) h.Awake=0; }
    void Go(Vector3 to,float close=0)
    {
        var d=to-Bot.P; d.Y=0;
        if(d.Length()<=close) { Bot.Pad.BotMove=Vector2.Zero; return; }
        d=d.Normalized();
        Vector3 right=new(Mathf.Cos(Bot.Yaw),0,-Mathf.Sin(Bot.Yaw)),ahead=new(-Mathf.Sin(Bot.Yaw),0,-Mathf.Cos(Bot.Yaw));
        Bot.Pad.BotMove=new(d.Dot(right),-d.Dot(ahead));
    }
    async Task Tap(Act a) { Bot.Pad.Bot.Clear(); await Wait(1); Bot.Pad.Bot.Add(a); await Wait(1); Bot.Pad.Bot.Remove(a); await Wait(1); }
    float Flat(Vector3 a)=>new Vector2(a.X-Bot.P.X,a.Z-Bot.P.Z).Length();
    async Task<bool> Reach(Vector3 to,float close,float limit=90)
    {
        float t=G.Time; int side=1; var last=Bot.P; float check=G.Time+2;
        while(Flat(to)>close && !Over&&G.Time-t<limit)
        {
            if(G.Time>check) { if(Bot.P.DistanceTo(last)<Bot.Size*.6f) { side=-side; var d=(to-Bot.P).Normalized(); Go(Bot.P+new Vector3(-d.Z,0,d.X)*side*20); await Tap(Act.Jump); await Wait(45); } last=Bot.P; check=G.Time+2; }
            Go(to); await Wait(1);
        }
        Bot.Pad.BotMove=Vector2.Zero;
        return Flat(to)<=close+1;
    }
    async Task Sing()
    {
        int guard=0;
        while(Bot.Song is {} s && guard++<6000)
        {
            if(s.Listening || s.At>=s.Notes.Count) { Bot.Pad.BotMove=Vector2.Zero; await Wait(1); continue; }
            Bot.Pad.BotMove=new[]{new Vector2(0,-1),new(1,0),new(0,1),new(-1,0)}[s.Notes[s.At]]; await Wait(2); Bot.Pad.BotMove=Vector2.Zero; await Wait(6);
        }
    }
    async Task Feed(Func<bool> until,float limit)
    {
        float t=G.Time;
        while(!until() && !Over&&G.Time-t<limit)
        {
            var danger=G.Beasts.FirstOrDefault(b=>b.Kind.Hunter && b.Friend==null && b.Size>Bot.Size && !b.Backdrop && b.P.DistanceTo(Bot.P)<b.Size*3.2f);
            Bot.Pad.Bot.Remove(Act.Dash);
            if(danger!=null) { Go(Bot.P+(Bot.P-danger.P)*4); if(Bot.Stamina>.5f) Bot.Pad.Bot.Add(Act.Dash); await Wait(8); continue; }
            var shard=G.Shards.Where(s=>s.Water && (G.Phase==0 || s.P.DistanceTo(Bot.P)<25)).OrderBy(s=>s.P.DistanceTo(Bot.P)).FirstOrDefault();
            if(shard!=null)
            {
                Go(shard.P); Bot.Pad.Bot.Remove(Act.Down); Bot.Pad.Bot.Remove(Act.Jump); if(G.Phase==1) { if(shard.P.Y<Bot.P.Y-.3f) Bot.Pad.Bot.Add(Act.Down); else if(shard.P.Y>Bot.P.Y+.3f) Bot.Pad.Bot.Add(Act.Jump); }
                if(Bot.P.DistanceTo(shard.P)<Bot.Size*2.6f+2) { await Wait(1); continue; }
            }
            else
            {
                Bot.Pad.Bot.Remove(Act.Down); Bot.Pad.Bot.Remove(Act.Jump);
                var m=G.Food.Where(m=>m.Plant?Bot.Body.Plant>0:Bot.Body.Meat>0).OrderBy(m=>m.P.DistanceTo(Bot.P)).FirstOrDefault(); if(m!=null) Go(m.P);
            }
            await Wait(1);
        }
        Bot.Pad.Bot.Clear(); Bot.Pad.BotMove=Vector2.Zero;
    }
    // Réflexes de survie, comme un joueur attentif.
    bool Over=>G.Now==Game.State.Over; bool caring;
    async Task Dine()
    {
        for(int t=0;t<8 && Bot.Food<72 && !Over;t++)
        {
            int i=Bot.Bag.Slots.FindIndex(s=>s!=null&&Goods.Get(s.Id) is {Edible:true} it&&it.Tox<=8&&it.Food>4&&(it.Diet==Diet.Plant&&Bot.Body.Plant>0||it.Diet==Diet.Meat&&Bot.Body.Meat>0||it.Diet==Diet.Fungus)&&(s.Id!="viande"||Bot.Food<30)); if(i<0) break;
            Bot.Slot=i; await Tap(Act.Item); await Wait(6);
        }
    }
    async Task Care()
    {
        if(caring || Over || G.Phase<2 || Bot.Craft!=null) return; caring=true;
        for(int guard=0;guard<40 && !Over && G.Threat(Bot) is {} foe && foe.P.DistanceTo(Bot.P)<18;guard++)
        {
            Bot.Pad.Bot.Clear(); bool fight=Bot.Hp>.35f&&foe.Size<Bot.Size*(Bot.Bag.Count("lance")>0?2.4f:1.5f)&&!foe.Kind.Titan;
            if(fight) { Go(foe.P,Bot.Size*.8f); if(Flat(foe.P)<Bot.Size*1.6f+foe.Size) { Bot.Pad.Bot.Add(Act.Attack); await Wait(2); Bot.Pad.Bot.Remove(Act.Attack); await Wait(8); } else await Wait(6); }
            else { var away=Bot.P+(Bot.P-foe.P).Normalized()*30; if(G.Sites.Find(s=>s.Id=="feu"&&s.Fuel>0) is {} safe&&safe.P.DistanceTo(Bot.P)<60) away=safe.P; Go(away); if(Bot.Stamina>.3f) Bot.Pad.Bot.Add(Act.Dash); await Wait(20); Bot.Pad.Bot.Clear(); }
        }
        Bot.Pad.Bot.Clear(); Bot.Pad.BotMove=Vector2.Zero;
        await Dine();
        if(Bot.Food<50 && !Over && G.Home is {} hearth && hearth.Stock[0]>30) { await Reach(hearth.P,hearth.Radius+2.4f,150); for(int i=0;i<40&&Bot.Food<85&&!Over;i++) await Wait(20); }
        if(Bot.Food<45 && !Over) for(int t=0;t<4&&Bot.Food<60&&!Over;t++) { if(!await Fetch(new[]{"baie","racine","champignon"},3,60)) break; await Dine(); }
        var fire=G.Sites.Where(s=>s.Id=="feu").OrderBy(s=>s.P.DistanceTo(Bot.P)).FirstOrDefault();
        if(Bot.Warm<-50 && fire!=null && !Over) { await Reach(fire.P,2.2f,60); if(fire.Fuel<60) { await Tap(Act.Use); if(fire.Fuel<=0) { await Fetch(new[]{"bois"},1,30); await Reach(fire.P,2.2f,40); await Tap(Act.Use); } } for(int i=0;i<60&&Bot.Warm<-10&&!Over;i++) await Wait(20); }
        if(Bot.Warm>60 && !Over) { float t=G.Time; while(!Bot.Swimming&&!Over&&G.Time-t<40&&!Over) { Go(new(0,0,0)); await Wait(4); } for(int i=0;i<40&&Bot.Warm>15;i++) { Bot.Pad.BotMove=Vector2.Zero; await Wait(20); } }
        var bed=G.Sites.FirstOrDefault(s=>s.Id=="abri")??G.Sites.FirstOrDefault(s=>s.Id=="nid");
        if(Bot.Fatigue>78 && bed!=null && !Over) { await Reach(bed.P,2.2f,80); if(bed.Id=="nid") await AtNest("Dormir"); else if(Bot.Prompt.Contains("Dormir")) await Tap(Act.Use); float t=G.Time; while(Bot.Asleep&&!Over&&G.Time-t<90&&!Over) await Wait(20); }
        caring=false;
    }
    async Task Loot(float range) { for(int i=0;i<12 && !Over;i++) { var d=G.Drops.Where(d=>d.P.DistanceTo(Bot.P)<range&&Bot.Bag.Slots.Any(s=>s==null||s.Id==d.S.Id&&s.N<Goods.Get(s.Id).Stack)).OrderBy(d=>d.P.DistanceTo(Bot.P)).FirstOrDefault(); if(d==null) return; float t=G.Time; while(G.Drops.Contains(d)&&!Over&&G.Time-t<2) { Go(d.P); await Wait(1); } Bot.Pad.BotMove=Vector2.Zero; } }
    bool bold;
    bool Mild(Vector3 p)=>(G.Land.Where(p) is Biome.Forest or Biome.Shore || (bold||exile) && G.Land.Where(p) is Biome.Jungle) && G.Kinds.All(k=>!k.Hunter||!k.Land||k.Nest.DistanceTo(p)>26);
    async Task<bool> Fetch(string[] ids,int n,float limit)
    {
        doing="chercher "+string.Join("/",ids)+n;         float t=G.Time; int Have()=>ids.Sum(Bot.Bag.Count); foreach(var id in ids) keep.Add(id);
        bold=ids.Contains("ambre");
        while(Have()<n && !Over&&G.Time-t<limit && !Over)
        {
            await Care(); bold=ids.Contains("ambre"); await Space1(ids);
            Prop? Seek(bool dare)=>G.Land.Near(Bot.P,220).Where(p=>!p.Gone&&!Terrain.Below(p.P)&&Harvests.Of(p.Kind) is {} y&&y.Drops.Any(d=>ids.Contains(d.Id)&&d.Chance>.12f)&&(y.Pick==0||Bot.Best(true).Tier>=y.Pick)&&(y.Axe==0||Bot.Best(false).Tier>=y.Axe)&&Terrain.Sea(p.P)-p.P.Y<.4f&&(dare?G.Land.Where(p.P) is not (Biome.Volcano or Biome.Snow):Mild(p.P))).OrderBy(p=>p.P.DistanceTo(Bot.P)-15*Harvests.Of(p.Kind)!.Drops.Where(d=>ids.Contains(d.Id)).Max(d=>d.Chance)).FirstOrDefault(); var p=Seek(false)??(Bot.Hp>.7f?Seek(true):null);
            if(p==null) { var all=G.Land.Near(Bot.P,220).Where(p=>Harvests.Of(p.Kind) is {} y&&y.Drops.Any(d=>ids.Contains(d.Id))).ToList(); GD.Print($"      rien pour {string.Join("/",ids)} à portée de {Bot.P} : {all.Count} connus, {all.Count(p=>p.Gone)} épuisés, {all.Count(p=>!Mild(p.P))} rudes, {string.Join(" ",all.GroupBy(p=>p.Kind).Select(g=>g.Key+""+g.Count()))} air {G.Ambient(Bot.P,Bot)} supporte {Bot.ColdLimit} {Bot.HeatLimit}"); return false; }
            if(!await Reach(p.P,1.5f+Bot.Size*.4f,30)) { p.Hits=0; Go(Bot.P+new Vector3(G.F(-20,20),0,G.F(-20,20))); await Wait(50); continue; }
            for(int i=0;i<14 && !p.Gone && !Over;i++) { Go(p.P); await Wait(2); Bot.Pad.BotMove=Vector2.Zero; Bot.Pad.Bot.Add(Act.Attack); await Wait(2); Bot.Pad.Bot.Remove(Act.Attack); await Wait(24); if(G.Threat(Bot)!=null) await Care(); }
            await Loot(5);
        }
        return Have()>=n;
    }
    async Task<bool> Make(string id)
    {
        doing="fabriquer "+id; keep.Clear(); void Need(string x) { keep.Add(x); foreach(var q in Goods.Recipes.Where(q=>q.Out==x)) foreach(var (y,_) in q.In) if(keep.Add(y)) Need(y); } Need(id);
        if(Coffer is {} && r0(id)) return await Haul(id);
                if(Bot.Bag.Count(id)>0) return true; var r=Goods.Recipes.First(r=>r.Out==id);
        for(int round=0;round<8 && !Over;round++)
        {
            foreach(var (x,_) in r.In) keep.Add(x);
            foreach(var (x,n) in r.In.OrderBy(q=>Goods.Recipes.Any(z=>z.Out==q.Id)?0:1).ThenByDescending(q=>q.N)) if(G.Stocked(Bot,x)<n) { if(Goods.Recipes.FirstOrDefault(q=>q.Out==x) is {} sub&&x is not "viande") { while(Bot.Bag.Count(x)<n&&!Over) if(!await Make1(x)) return false; } else if(!await Fetch(new[]{x},n,240)) { GD.Print($"      {id} : manque {x}"); return false; } }
            if(r.At!=Bench.None && !G.Nearby(Bot,r.At)) { var b=G.Sites.FirstOrDefault(s=>r.At==Bench.Table?s.Id=="table":r.At==Bench.Fire?s.Id=="feu":s.Id is "four" or "mortier"); if(b==null) return false; await Reach(b.P,3.4f,120); }
            if(G.Blocked(Bot,r)=="" && G.Craft(Bot,r)) { await Wait(10); for(int k=0;k<3&&Bot.Bag.Count(id)==0;k++) { await Space1(id); float t=G.Time; await Wait(20); while(Bot.Bag.Count(id)==0&&!Over&&G.Time-t<5&&G.Drops.Find(d=>d.S.Id==id) is {} d) { Go(d.P); await Wait(1); } Bot.Pad.BotMove=Vector2.Zero; } return Bot.Bag.Count(id)>0||G.Drops.Any(d=>d.S.Id==id); }
        }
        GD.Print($"      {id} raté : {G.Blocked(Bot,r)} connue {G.Recipes.Contains(id)}"); return false;
    }
    Site? Coffer=>G.Sites.Find(s=>s.Id=="coffre"&&(camp==default||s.P.DistanceTo(camp)<24));
    bool r0(string id)=>Goods.Recipes.First(r=>r.Out==id).In.Sum(q=>q.N)>2;
    // Une fois le coffre posé, on rapporte tout au camp avant de fabriquer.
    async Task Stash(Func<string,bool> what)
    {
        if(Coffer is not {} c || !Bot.Bag.Slots.Any(s=>s!=null&&what(s.Id))) return; await Reach(c.P,2.2f,150); { var wood=c.Store!.Slots.Select((q,i)=>(q,i)).Where(x=>x.q?.Id is "bois" or "charbon").Skip(2).ToList(); foreach(var (_,i) in wood) c.Store.Slots[i]=null; if(c.Store.Count("bois")>=12) for(int k=0;k<Bot.Bag.Slots.Count;k++) if(Bot.Bag.Slots[k]?.Id=="bois") Bot.Bag.Slots[k]=null; }
        for(int k=0;k<Bot.Bag.Slots.Count;k++) if(Bot.Bag.Slots[k] is {} q&&what(q.Id)) { int left=c.Store!.Put(q); if(left==0) Bot.Bag.Slots[k]=null; else q.N=left; }
        if(c.Store!.Slots.All(s=>s!=null)) { int j=c.Store.Slots.FindIndex(s=>!keep.Contains(s!.Id)&&Goods.Get(s.Id).Kind==ItemKind.Raw); if(j<0) { var food=c.Store.Slots.Select((q,i)=>(q,i)).Where(x=>x.q!=null&&Goods.Get(x.q.Id).Edible).ToList(); j=food.Count>3?food[^1].i:c.Store.Slots.Select((q,i)=>(q,i)).Where(x=>x.q?.Id=="bois").Skip(2).Select(x=>x.i).DefaultIfEmpty(-1).First(); } if(j>=0) c.Store.Slots[j]=null; }
    }
    async Task<bool> Haul(string id)
    {
        var raw=new Dictionary<string,int>(); void Add(string x,int n) { var q=Goods.Recipes.FirstOrDefault(q=>q.Out==x); int have=x==id?0:Coffer!.Store!.Count(x); if(have>=n) return; if(q==null) { raw[x]=raw.GetValueOrDefault(x)+n; return; } foreach(var (y,m) in q.In) Add(y,m*(n-have)); } Add(id,1);
        foreach(var (x,n) in raw) for(int trip=0;trip<8&&Coffer!.Store!.Count(x)+Bot.Bag.Count(x)<n&&!Over;trip++) { await Fetch(new[]{x},Math.Min(n-Coffer.Store.Count(x),x is "ambre"?1:8),x=="ambre"?400:150); await Stash(y=>Goods.Get(y).Kind is ItemKind.Raw or ItemKind.Made||y==x); }
        async Task<bool> Do(string x) { var q=Goods.Recipes.First(q=>q.Out==x); foreach(var (y,m) in q.In) while(G.Stocked(Bot,y)<m&&!Over) if(!Goods.Recipes.Any(z=>z.Out==y)||!await Do(y)) return false; string no=G.Blocked(Bot,q); if(no!="") { GD.Print($"      {x} : {no}"); return false; } await Space1(q.In.Select(z=>z.Id).Append(x).Append("corde").Append("ambre").Append("os").ToArray()); if(G.Blocked(Bot,q)!="") { await Loot(5); if(G.Blocked(Bot,q)!="") return false; } int had=Bot.Bag.Count(x); G.Craft(Bot,q); await Wait(3); if(Bot.Bag.Count(x)<=had) GD.Print($"      {x} tombé, sac {string.Join(" ",Bot.Bag.Slots.Select(s=>s?.Id+s?.N))}"); return Bot.Bag.Count(x)>had; }
        for(int i=0;i<2;i++) await Stash(y=>Goods.Get(y).Kind is ItemKind.Raw or ItemKind.Made);
        var bench=G.Sites.FirstOrDefault(s=>s.Id=="table"); if(bench!=null) await Reach(bench.P,2.6f,120); await Care(); bool ok=!Over&&await Do(id); if(!ok) GD.Print($"      {id} raté, coffre {string.Join(" ",Coffer!.Store!.Slots.Select(s=>s?.Id+s?.N))}"); return ok;
    }
    // Libère une case en posant ce qui sert le moins.
    async Task Space1(params string[] want) { if(Bot.Bag.Slots.Any(s=>s==null)) return; int Worth(Stack s)=>want.Contains(s.Id)?9:Goods.Get(s.Id).Kind is ItemKind.Tool or ItemKind.Build?8:keep.Contains(s.Id)?5:Goods.Get(s.Id).Edible?3:1; int i=Enumerable.Range(0,Bot.Bag.Slots.Count).OrderBy(i=>Worth(Bot.Bag.Slots[i]!)).ThenBy(i=>Bot.Bag.Slots[i]!.N).First(); Bot.DropSlot(i); await Wait(2); }
    async Task<bool> Make1(string x) { int had=Bot.Bag.Count(x); var r=Goods.Recipes.First(r=>r.Out==x); foreach(var (y,n) in r.In) if(Bot.Bag.Count(y)<n&&!await Fetch(new[]{y},n,200)) return false; for(int i=0;i<2;i++) { await Space1(r.In.Select(q=>q.Id).Append(x).ToArray()); if(G.Blocked(Bot,r)!="") { GD.Print($"      {x} : {G.Blocked(Bot,r)}"); return false; } G.Craft(Bot,r); await Wait(3); if(Bot.Bag.Count(x)>had) return true; await Loot(4); } return Bot.Bag.Count(x)>had; }
    async Task<bool> Put(string id)
    {
        if(G.Sites.Any(s=>s.Id==id&&(camp==default||s.P.DistanceTo(camp)<24))) return true; bool made=false; for(int t=0;t<3&&!made&&!Over;t++) made=await Make(id); if(!made) { Check(false,"fabriquer "+id); return false; }
        if(camp!=default && camp.DistanceTo(Bot.P)>14) await Reach(camp,9,150); int n=G.Sites.Count;
        for(int i=0;i<80 && G.Sites.Count==n && !Over;i++) { if(Bot.Placing<0) { Bot.Slot=Bot.Bag.Slots.FindIndex(s=>s?.Id==id); if(Bot.Slot<0) { Bot.Slot=0; break; } await Tap(Act.Item); } if(Bot.Prompt.Contains("Poser")&&!Bot.Prompt.Contains("au camp")) await Tap(Act.Attack); else { Go((camp==default?Bot.P:camp)+new Vector3(G.F(-9,9),0,G.F(-9,9))); await Wait(14); } }
        Bot.Pad.BotMove=Vector2.Zero; if(G.Sites.Count==n) GD.Print($"      sac {string.Join(" ",Bot.Bag.Slots.Select(s=>s?.Id+s?.N))} pose {Bot.Placing} invite {Bot.Prompt} indice {Bot.Hint} état {G.Now} distance {Flat(camp)}"); Check(G.Sites.Count>n,"poser "+Goods.Get(id).Name); await Wait(4); return G.Sites.Count>n;
    }
    Vector3 camp;
    async Task Campaign()
    {
        G.Blind=true; auto=true; G.Begin(1); Bot=Me; Bot.Pad.BotMove=Vector2.Zero; await Wait(60);
        await Feed(()=>G.Phase>=1||Over,600); Check(G.Phase==1,"la goutte mène au lagon"); Clock("lagon"); await Wait(120);
        await Feed(()=>G.Growth>=1 && G.Dna>70||Over,900); Check(G.Growth>=1,"croissance complète dans le lagon"); Clock("adulte aquatique"); if(Over) return;
        Known3(); handling=true; for(int i=0;i<60 && G.Now==Game.State.Play;i++) { await Feed(()=>Bot.LastHurt>2.2f&&Bot.Grown>=1&&Bot.Fed>=9,60); await Tap(Act.Evolve); } Check(G.Now==Game.State.Edit,"l’éditeur s’ouvre");
        if(G.Edit is {} e)
        {
            await Wait(3); e.TestView(1.45f,-.1f,3); await Wait(2); int had=e.D.Parts.Count(p=>p.Id=="patte");
            var c=e.TestCenter; int before=e.D.Cost; bool a=e.TestPlace("patte",c+new Vector2(-34,26)),b=e.TestPlace("patte",c+new Vector2(40,22)); await Wait(3);
            Check(a&&b&&e.D.HasLegs,"deux paires de pattes posées à la souris"); Check(e.D.Cost>before && e.Left>=0,$"coût en ADN débité ({e.D.Cost} sur {G.Dna})");
            e.Input(new InputEventKey{Keycode=Key.Z,CtrlPressed=true,Pressed=true},Key.Z); int undone=e.D.Parts.Count(p=>p.Id=="patte"); e.Input(new InputEventKey{Keycode=Key.Z,CtrlPressed=true,ShiftPressed=true,Pressed=true},Key.Z);
            Check(undone==had+1 && e.D.Parts.Count(p=>p.Id=="patte")==had+2,"annuler puis rétablir");
            if(e.Left>=18) Check(e.TestPlace("pince",e.TestCenter+new Vector2(-70,6)),"une pince posée à la souris"); int gen0=Bot.Gene.Generation; var old=Bot.Plan; e.Input(new InputEventKey{Keycode=Key.Enter,Pressed=true},Key.Enter); GD.Print($"      état {G.Now}, pattes {Bot.Plan.HasLegs}, avant {old.HasLegs}, génération {gen0} → {Bot.Gene.Generation}, brouillon {e.Egg!.Draft}"); Check(G.Now==Game.State.Play && Bot.Plan.HasLegs && !old.HasLegs && Bot.Gene.Generation==gen0+1,"la génération à pattes éclot, l’ancienne n’a pas changé");
        }
        handling=false; for(int i=0;i<6 && G.Phase<2 && !Over;i++) await Reach(G.Shore(Bot.P),1,40);
        await Wait(90); Check(G.Phase==2 && !Bot.Swimming,"sortie de l’eau à pied"); Clock("rivage"); if(G.Phase<2) return;
        var beach=Bot.P; float t0=G.Time; while(!Bot.Swimming && !Over&&G.Time-t0<60) { Go(new(0,0,0)); await Wait(1); } await Wait(60); Check(Bot.Swimming,"retour dans l’eau"); await Reach(beach,1,60); await Wait(20); Check(!Bot.Swimming,"nouvelle sortie sur la plage"); if(failures>0) return;
        if(Bot.Hands==0) { Check(await FirstArms(),"un petit né avec des bras prend la suite"); if(failures>0||Over) return; } Clock("bras");
        await Survive(); if(failures>0 || Over) { if(Over) GD.Print($"FIN : {G.Epitaph.Cause}, jour {G.Epitaph.Day}, génération {G.Epitaph.Generation}"); Check(!Over,"survivre jusqu’à la tribu"); return; }
        await Finale();
    }
    async Task Finale()
    {
        await Settle(); Check(G.Home!.Level==5,"port stellaire atteint"); if(G.Home.Level<5) return; Clock("port stellaire");
        var snap=System.Text.Json.JsonSerializer.Serialize(G.Capture()); string genes=string.Join(",",Me.Gene.Copies.Keys); G.Restore(System.Text.Json.JsonSerializer.Deserialize<Snapshot>(snap)!); Bot=Me; Bot.Pad.BotMove=Vector2.Zero; await Wait(5);
        Check(G.Home!.Level==5 && G.Home.Rocket!=null && G.Towns.Count(t=>t.Rallied)==2 && string.Join(",",Me.Gene.Copies.Keys)==genes,"sauvegarde et reprise");
        await Reach(G.Home.Pad,6,90); await Tap(Act.Use); Check(G.Edit is {ForShip:true},"éditeur de vaisseau"); G.CloseEditor(true); await Wait(5);
        await Reach(G.Home.Pad,6,30); await Tap(Act.Use); Check(Bot.Craft!=null && G.Phase==5,"décollage"); if(Bot.Craft==null) return;
        await Stars();
    }
    async Task Survive()
    {
        await Fetch(new[]{"fibre"},8,200); await Fetch(new[]{"bois"},4,200);
        for(int i=0;i<5000;i++) { var q=G.Land.On(Bot.P.X+G.F(-60-i*.01f,60+i*.01f),Bot.P.Z+G.F(-60-i*.01f,60+i*.01f)); if(G.Kinds.All(k=>!k.Hunter||!k.Land||k.Nest.DistanceTo(q)>75-i*.01f) && G.Hearth(q)=="" && G.Land.Where(q) is Biome.Forest or Biome.Shore && G.Land.Normal(q.X+10,q.Z).Y>.9f && G.Land.Normal(q.X-10,q.Z).Y>.9f && G.Land.Normal(q.X,q.Z-10).Y>.9f) { camp=q; break; } }
        if(camp==default) camp=Bot.P; watch=true; GD.Print($"      camp {camp} {G.Land.Where(camp)}");
        await Reach(camp,4,150); GD.Print("      chasseurs : "+string.Join(" ",G.Kinds.Where(k=>k.Land&&k.Hunter&&!Terrain.Below(k.Nest)).Select(k=>$"{k.D.Name} {k.Nest.DistanceTo(camp):0} m ×{k.Pop:0}"))); foreach(var id in new[]{"feu","table"}) { if(!await Put(id)) return; Clock(id); }
        await Make("hache"); await Make("lance"); Clock("outils"); Check(Bot.Bag.Count("hache")>0,"une hache");
        foreach(var id in new[]{"nid","coffre","abri"}) { if(Over || !await Put(id)) return; Clock(id); }
        // Reprise au milieu de la survie
        var snap=System.Text.Json.JsonSerializer.Serialize(G.Capture()); int bag=Bot.Bag.Slots.Where(s=>s!=null).Sum(s=>s!.N),sites=G.Sites.Count; G.Restore(System.Text.Json.JsonSerializer.Deserialize<Snapshot>(snap)!); Bot=Me; Bot.Pad.BotMove=Vector2.Zero; await Wait(3); Check(G.Sites.Count==sites&&Bot.Bag.Slots.Where(s=>s!=null).Sum(s=>s!.N)==bag,"reprise au camp : objets et bâtiments intacts");
        await Friends(1); Check(G.Pack.Count>0,"un compagnon"); Clock("compagnon"); if(Over||failures>0) return;
        // Descendance : pondre au nid, élever, puis transmettre. La vie animale d’abord, la tribu sur décision.
        int kids=G.Children; Check(await Brood(),"un œuf au nid"); if(Over||failures>0) return; Clock("œuf"); float t=G.Time; while(G.Children==kids&&!Over&&G.Time-t<400) { await Care(); if(Bot.P.DistanceTo(camp)>10) await Reach(camp,6,60); await Wait(30); }
        Check(G.Children>kids,"un petit naît"); if(Over||failures>0) return; int gen=Bot.Gene.Generation; Clock("naissance");
        await Wait(200); { var heir=G.Successor(Bot)!; G.Designate(Bot,heir); string name=heir.Name; G.Perish(Bot,"Épreuve du pilote"); await Wait(5); Check(!Over&&Bot.Gene.Generation>gen&&Bot.Name==name,"la mort passe la main à l’héritier désigné"); } if(Over) return; await Loot(30); await Wait(20);
        G.Tribal=true; Check(await Ascend(),"une lignée aux vraies mains et au cortex développé"); Clock("esprit"); if(Over||failures>0) return;
        await Friends(4); Check(G.Pack.Count>=4,$"une meute de quatre ({G.Pack.Count}/{G.PackLimit})"); if(Over||failures>0) return; Clock("meute");
        // Réserves au coffre
        await Stock();
        foreach(var n in G.TribeNeeds(camp,Bot)) GD.Print($"      {(n.Ok?"oui":"NON")}  {n.Text}");
        await Make("hache"); if(G.Stocked(Bot,"ambre")==0) { bool got=await Fetch(new[]{"ambre"},1,500); GD.Print($"      ambre trouvé : {got}"); }
        keep.Add("ambre"); bool raised=false; for(int i=0;i<6&&!raised&&!Over;i++) raised=await Make("totem"); Check(raised,"le totem tribal"); if(Over||failures>0) return;
        await Friends(4); await Reach(camp,6,150); for(int i=0;i<120&&G.Home==null&&!Over;i++) { if(Bot.Placing<0) { Bot.Slot=Bot.Bag.Slots.FindIndex(s=>s?.Id=="totem"); if(Bot.Slot<0) { Bot.Slot=0; break; } await Tap(Act.Item); } if(Bot.Prompt.Contains("Poser")) await Tap(Act.Attack); else { if(Bot.Prompt.Contains("Vivres")) { Bot.Stow(); await Stock(); await Reach(camp,6,100); } if(i%30==0) GD.Print("      totem : "+Bot.Prompt); Go(camp+new Vector3(G.F(-14,14),0,G.F(-14,14))); await Wait(16); } }
        Check(G.Home!=null&&G.Phase==3,"le totem fonde la tribu"); Clock("tribu");
    }
    void Known3() { G.Known.Add("patte"); G.Known.Add("pince"); }
    Site? Bed=>G.Sites.Where(s=>s.Id=="nid").OrderBy(s=>s.P.DistanceTo(Bot.P)).FirstOrDefault();
    // Ouvre le menu du nid et choisit une ligne, avec les touches d’un joueur.
    async Task<bool> AtNest(string label)
    {
        if(Bed is not {} nest) return false; for(int k=0;k<4&&Bot.Menu!="nid"&&!Over;k++) { await Reach(nest.P,1.7f,60); await Wait(20); if(Bot.Prompt.Contains("Nid")) await Tap(Act.Use); await Wait(2); } if(Bot.Menu!="nid") { GD.Print($"      nid muet : {Bot.Prompt} {Flat(nest.P):0.0} m"); return false; }
        for(int i=0;i<10;i++) { var list=G.Choices(Bot); int want=list.FindIndex(c=>c.Label.StartsWith(label)); if(want<0||!list[want].On) { await Tap(Act.Dash); return false; } if(Bot.Choice==want) { Bot.Pad.BotMove=Vector2.Zero; await Tap(Act.Use); await Wait(3); return true; } Bot.Pad.BotMove=new(1,0); await Wait(2); Bot.Pad.BotMove=Vector2.Zero; await Wait(2); } return false;
    }
    // Une ponte à deux si un compagnon s’y prête, seul sinon.
    async Task<bool> Brood(bool alone=false,float limit=900)
    {
        float t=G.Time; int had=G.Eggs.Count,kids=G.Children; doing="pondre";
        while(G.Eggs.Count<=had && G.Children==kids && !Over&&G.Time-t<limit)
        {
            await Care(); var mate=alone?null:G.Pack.Where(b=>!b.Child).OrderByDescending(b=>(G.Barrier(Bot,b).StartsWith("espèce")||G.Barrier(Bot,b)=="stérile"?0:100)+b.Loyalty).FirstOrDefault(); if(mate==null&&!alone) { if(G.Pack.Count>=G.PackLimit) alone=true; else { await Friends(G.Pack.Count+1); if(!G.Pack.Any(b=>!b.Child)) alone=true; } continue; }
            string no=G.Barrier(Bot,mate); if(no=="stérile"&&mate==null) return false;
            if(no.StartsWith("espèce")||no=="stérile") { GD.Print($"      {mate!.Label} : {no}"); if(G.Pack.Count>=G.PackLimit) G.Desert(mate); else await Friends(G.Pack.Count+1); if(G.Time-t>limit*.6f) alone=true; continue; }
            if(no.Contains("faim")) { await Dine(); if(Bot.Food<70) await Fetch(new[]{"baie","racine","champignon"},4,60); await Dine(); if(mate!=null) await Feast(mate); await Wait(20); continue; }
            if(no!="") { if(mate!=null&&no.Contains("confiance")) await Feast(mate); await Wait(80); if(G.R.Next(6)==0) GD.Print($"      ponte : {no}"); continue; }
            if(mate!=null) { mate.Order=Order.Follow; } await AtNest(mate!=null?"Pondre avec":"Pondre seul"); await Wait(20);
        }
        return G.Eggs.Count>had||G.Children>kids;
    }
    async Task<Beast?> Raise(float limit=520) { float t=G.Time; doing="élever"; while(!Over&&G.Time-t<limit) { if(G.Offspring.Where(b=>!b.Child).OrderByDescending(b=>b.Gene.Generation).ThenByDescending(b=>b.Gene.Id).FirstOrDefault() is {} grown && grown.Gene.Generation>Bot.Gene.Generation) return grown; if(G.Eggs.Count==0&&!G.Offspring.Any(b=>b.Child)) return null; await Care(); foreach(var b in G.Offspring.Where(b=>b.Food<45).ToList()) await Feast(b); if(Bed is {} n&&Flat(n.P)>10) await Reach(n.P,6,60); await Wait(40); } return null; }
    async Task<bool> FirstArms()
    {
        for(int i=0;i<3&&!Over;i++) { if(Bed==null) { await Fetch(new[]{"fibre"},7,200); G.Craft(Bot,Goods.Recipes.First(r=>r.Out=="nid")); await Wait(3); Bot.Slot=Bot.Bag.Slots.FindIndex(s=>s?.Id=="nid"); if(Bot.Slot<0) { Bot.Slot=0; continue; } await Tap(Act.Item); for(int k=0;k<40&&Bed==null;k++) { if(Bot.Prompt.Contains("Poser")) await Tap(Act.Attack); else { Go(Bot.P+new Vector3(G.F(-9,9),0,G.F(-9,9))); await Wait(14); } } } if(!await Brood(true)) continue; var kid=await Raise(); if(kid==null) continue; Bot.Food=Math.Max(Bot.Food,40); if(await AtNest("Passer le relais")&&Bot.Hands>0) return true; } return false;
    }
    // De génération en génération, jusqu’au cortex et aux doigts. Chaque œuf porte ce que la vie a rendu possible.
    async Task<bool> Ascend()
    {
        float t=G.Time; for(int gen=0;gen<9&&!Over&&G.Time-t<5200;gen++)
        {
            if(Bot.Gene.Has("cerveau")&&Bot.Hands>=2) return true; if(Bot.Grown<1) { await Care(); await Wait(60); gen--; continue; }
            // Vivre assez pour qu’un éveil et une mutation utile soient prêts.
            float w=G.Time; bool Ready()=>Bot.Awake>0&&(new[]{"doigts","cerveau"}.Any(id=>!Bot.Gene.Has(id)&&Bot.Ripe.Contains(id))); while(!Ready()&&!Over&&G.Time-w<700) { await Care(); await Fetch(new[]{"bois","baie","racine","champignon"},Bot.Bag.Slots.Where(s=>s!=null).Sum(s=>s!.N)+2,30); if(G.R.Next(3)==0&&G.Stocked(Bot,"fibre")>=3) G.Craft(Bot,Goods.Recipes[0]); }
            if(!await Brood()) { GD.Print("      pas d’œuf cette fois"); continue; } var kid=await Raise(); if(kid==null) { GD.Print("      le petit n’a pas survécu"); continue; }
            Clock($"{kid.Name} adulte, porte {string.Join("+",kid.Gene.Expressed)}"); int Score(Genes g,Design d)=>(g.Has("cerveau")?2:0)+(d.Hands>=2?2:d.Hands); if(Score(kid.Gene,kid.Fig.Plan)<=Score(Bot.Gene,Bot.Plan)) { if(G.Pack.Count>=G.PackLimit) G.Desert(kid); continue; }
            string old=Bot.Name; int items=Bot.Bag.Slots.Where(s=>s!=null).Sum(s=>s!.N)+G.Drops.Sum(d=>d.S.N); kid.Order=Order.Follow; await Wait(60); bool done=await AtNest("Passer le relais"); int now=Bot.Bag.Slots.Where(s=>s!=null).Sum(s=>s!.N)+G.Drops.Sum(d=>d.S.N); Check(done&&Bot.Name==kid.Name&&G.Pack.Any(b=>b.Name==old),$"relais volontaire de {old} à {Bot.Name}"); Check(now>=items-1,$"le sac suit ({items} → {now})"); if(!done) return false; if(G.Pack.Count>=4) { var elder=G.Pack.First(b=>b.Name==old); if(!G.Pack.Any(b=>b!=elder&&G.Barrier(Bot,b)=="")) { } }
        }
        return Bot.Gene.Has("cerveau")&&Bot.Hands>=2;
    }
    // Deux compagnons ravitaillent le coffre pendant que le joueur s’occupe du reste.
    async Task Stock()
    {
        int n=0; foreach(var b in G.Pack.Where(b=>!b.Child)) if(n++<2) { b.Order=Order.Forage; b.Post=b.P; }
        var chest=G.Sites.First(s=>s.Id=="coffre"); for(int i=0;i<20&&!G.TribeNeeds(camp,Bot)[3].Ok&&!Over;i++) { await Fetch(new[]{"baie","racine"},8,120); await Reach(chest.P,2,120); for(int k=0;k<Bot.Bag.Slots.Count;k++) if(Bot.Bag.Slots[k] is {} q&&q.Id is "baie" or "racine") { int left=chest.Store!.Put(Bot.Bag.Slots[k]!); if(left==0) Bot.Bag.Slots[k]=null; else Bot.Bag.Slots[k]!.N=left; } }
    }
    async Task Feast(Beast b) { if(!Bot.Bag.Slots.Any(s=>s?.Id is "baie" or "racine")) await Fetch(new[]{"baie","racine"},3,60); await Reach(b.P,Bot.Size*1.4f+.5f,30); if(Bot.Prompt.Contains("Nourrir")) await Tap(Act.Use); await Wait(4); }
    async Task Friends(int want)
    {
        float t=G.Time; while(G.Pack.Count<want&&!Over&&G.Time-t<1500&&!Over)
        {
            await Care(); if(G.Pack.Count>=G.PackLimit) { GD.Print($"      meute limitée à {G.PackLimit}"); foreach(var id in new[]{"abri"}) if(!G.Sites.Any(s=>s.Id==id)) await Put(id); break; }
            var k=G.Kinds.Where(k=>k.Land&&!k.Hunter&&!k.Titan&&k.Pop>=1&&Mild(k.Nest)&&!Terrain.Below(k.Nest)).OrderBy(k=>k.Nest.DistanceTo(Bot.P)*(G.Affine.Contains(k.Clan)?.5f:1)).FirstOrDefault(); k??=G.Kinds.Where(k=>k.Land&&!k.Hunter&&!k.Titan&&k.Pop>=1&&(k.Home is Biome.Jungle or Biome.Crystal or Biome.Forest or Biome.Desert)).OrderBy(k=>k.Nest.DistanceTo(Bot.P)).FirstOrDefault(); if(k==null) break;
            if(!Bot.Bag.Slots.Any(s=>s?.Id is "baie" or "racine")&&k.Bond<60) await Fetch(new[]{"baie","racine"},4,80);
            var b=G.Beasts.Where(b=>b.Kind==k&&b.Friend==null&&!b.Child).OrderBy(b=>b.P.DistanceTo(Bot.P)).FirstOrDefault(); await Reach(b?.P??k.Nest,b==null?8:Bot.Size*1.6f,120); if(b==null) { await Wait(30); continue; }
            Bot.Pad.Bot.Add(Act.Down); for(int i=0;i<60&&!Over&&b.Friend==null&&!Bot.Prompt.Contains("confiance");i++) { Go(b.P,Bot.Size); await Wait(6); } Bot.Pad.Bot.Clear(); Bot.Pad.BotMove=Vector2.Zero;
            if(Bot.Prompt.Contains("confiance")) { await Tap(Act.Use); await Wait(3); if(Bot.Song!=null) await Sing(); await Wait(10); } if(G.R.Next(5)==0) GD.Print($"      {k.D.Name} lien {k.Bond} : {Bot.Prompt}");
        }
    }
    async Task Settle()
    {
        var t=G.Home!; float start=G.Time; int level=t.Level;
        while(t.Level<5 && !Over&&G.Time-start<4200 && G.Now!=Game.State.Over)
        {
            await Care(); if(G.Now==Game.State.Over) break; int cheap=t.Level>=2?Array.FindIndex(Town.Arts,a=>t.Study(a.Id)==""&&t.Stock[4]>a.Cost+30):-1; if(cheap>=0) t.Learn(Town.Arts[cheap].Id);
            if(t.Level!=level) { level=t.Level; Clock("âge "+Town.Ages[level]+$"  habitants {t.People.Count}"); }
            if(t.Missing()=="") { await Reach(t.P,t.Radius+1.5f,40); await Wait(2); if(Bot.Prompt.Contains("Faire grandir")||Bot.Prompt.Contains("Verser")) await Tap(Act.Use); else { Go(t.P+new Vector3(G.F(-9,9),0,G.F(-9,9))); await Wait(25); } continue; }
            var raider=G.Raiders.FirstOrDefault(r=>r.P.DistanceTo(t.P)<45);
            if(raider!=null) { Go(raider.P); if(Flat(raider.P)<4) Bot.Pad.Bot.Add(Act.Attack); await Wait(4); Bot.Pad.Bot.Clear(); continue; }
            var site=t.Houses.Find(h=>!h.Ready);
            if(site!=null) { await Reach(site.P,Town.Plans[site.Kind].Radius+.6f,25); for(int i=0;i<20 && !site.Ready;i++) { Go(site.P); await Wait(1); Bot.Pad.BotMove=Vector2.Zero; Bot.Pad.Bot.Add(Act.Attack); await Wait(26); Bot.Pad.Bot.Clear(); } continue; }
            int want=-1; int Count(int k)=>t.Houses.Count(h=>h.Kind==k);
            if(Count(0)<1) want=0; else if(Count(1)<1) want=1; else if(Count(4)<1) want=4; else if(Count(2)<1) want=2; else if(Count(3)<1) want=3; else if(Count(8)<1) want=8; else if(t.Level>=2&&Count(5)<1) want=5; else if(t.Level>=2&&Count(6)<1) want=6; else if(t.People.Count>=t.Room-1) want=0; else if(Count(1)<2) want=1; else if(Count(4)<2) want=4;
            if(want>=0 && t.Stock[1]>=Town.Plans[want].Wood && t.Stock[2]>=Town.Plans[want].Stone && t.Stock[3]>=Town.Plans[want].Metal && t.Level>=Town.Plans[want].Level)
            {
                Vector3 at=default; for(int i=0;i<900;i++) { float a=G.F(0,Mathf.Tau),d=G.F(8,38); var q=G.Land.On(t.P.X+Mathf.Cos(a)*d,t.P.Z+Mathf.Sin(a)*d); if(t.Block(want,q)=="") { at=q; break; } }
                if(at!=default)
                {
                    await Reach(at,3,40); await Tap(Act.Build); for(int i=0;i<9 && Bot.Building>=0 && Bot.Building!=want;i++) await Tap(Act.Focus);
                    int had=t.Houses.Count;
                    for(int i=0;i<60 && Bot.Building>=0;i++) { if(Bot.Prompt.Contains("Poser")) await Tap(Act.Attack); else { Go(at+new Vector3(G.F(-6,6),0,G.F(-6,6))); await Wait(10); } }
                    Bot.Pad.BotMove=Vector2.Zero; if(Bot.Building>=0) await Tap(Act.Build); if(t.Houses.Count==had) GD.Print("      pose manquée "+want); continue;
                }
            }
            int allies=G.Towns.Count(x=>x.Rallied);
            if(t.Level>=3 && allies<Town.Steps[t.Level][6])
            {
                var o=G.Towns.Where(x=>!x.Mine&&!x.Rallied).OrderBy(x=>x.P.DistanceTo(Bot.P)).First();
                await Reach(o.P,o.Radius+4,150); for(int i=0;i<12 && !o.Rallied;i++) { GD.Print($"      {o.Name} humeur {o.Mood} distance {Flat(o.P):0} vie {Bot.Hp:0.0} invite {Bot.Prompt}"); if(Flat(o.P)>o.Radius+6) await Reach(o.P,o.Radius+4,60); await Tap(Act.Use); await Sing(); await Wait(8); }
                Check(o.Rallied,$"{o.Name} rallié par le chant"); if(!o.Rallied) return; continue;
            }
            // Récolte personnelle
            if(Bot.Bag.Slots.All(x=>x!=null)||Bot.Bag.Slots.Where(x=>x!=null).Sum(x=>x!.N)>14) { await Reach(t.P,t.Radius+2.5f,60); await Wait(3); if(Bot.Prompt.Contains("Verser")) await Tap(Act.Use); continue; }
            int good=t.Stock[1]<40?1:t.Stock[2]<40?2:0;
            var p=G.Land.Props.Where(p=>!p.Gone&&Town.Gives(p.Kind)==good&&!Terrain.Below(p.P)&&G.Land.Where(p.P) is Biome.Forest or Biome.Jungle or Biome.Shore&&Harvests.Of(p.Kind) is {} y&&(y.Pick==0||Bot.Best(true).Tier>=y.Pick)&&(y.Axe==0||Bot.Best(false).Tier>=y.Axe)).OrderBy(p=>p.P.DistanceTo(Bot.P)).FirstOrDefault(); if(p==null) { await Wait(60); continue; }
            await Reach(p.P,2.3f,40); for(int i=0;i<9 && !p.Gone && Bot.Bag.Slots.Any(x=>x==null);i++) { Go(p.P); await Wait(1); Bot.Pad.BotMove=Vector2.Zero; Bot.Pad.Bot.Add(Act.Attack); await Wait(26); Bot.Pad.Bot.Clear(); }
            await Loot(6);
        }
    }
    async Task Duo()
    {
        auto=true; G.Begin(2); Check(G.Heroes.Count==2 && G.Heroes[0].Plan.Skin!=G.Heroes[1].Plan.Skin,"deux créatures distinctes"); float t=G.Time;
        while(G.Phase==0 && !Over&&G.Time-t<400) foreach(var h in G.Heroes) { Bot=h; await Feed(()=>false,.4f); }
        Check(G.Phase==1,"croissance commune à deux"); await Wait(90); G.Growth=1; G.Dna=300; G.Known.Add("patte");
        handling=true; foreach(var h in G.Heroes.ToList()) { Bot=h; h.LastHurt=9; h.Grown=1; h.Fed=20; G.Conceive(h); await Wait(3); G.Edit!.D.Parts.Add(new(){Id="patte",U=.4f,Angle=2}); G.Edit.D.Parts.Add(new(){Id="patte",U=.7f,Angle=2}); G.CloseEditor(true); await Wait(5); } handling=false;
        foreach(var h in G.Heroes) { h.P=G.Shore(h.P)+Vector3.Up; h.Snap(); } await Wait(150); Check(G.Phase==2 && G.Heroes.All(h=>!h.Swimming),"les deux joueurs marchent");
        Bot=G.Heroes[1]; await Reach(new(0,0,0),70,30); t=G.Time; while(!Bot.Swimming && !Over&&G.Time-t<40) { Go(Vector3.Zero); await Wait(1); }
        Check(Bot.Swimming && !G.Heroes[0].Swimming,"un joueur dans l’eau, l’autre à terre"); await Wait(120);
        G.Perish(G.Heroes[1],"Épreuve du pilote"); await Wait(20); Check(G.Heroes[1].Gone&&!Over,"la mort d’un joueur laisse l’autre continuer"); G.Clutchling(G.Heroes[0].P,G.Heroes[0].Gene.Clone(),G.Heroes[0].Plan,1); for(int i=0;i<60&&G.Heroes[1].Gone;i++) await Wait(60); Check(!G.Heroes[1].Gone,"un petit ramène le second joueur");
        var snap=System.Text.Json.JsonSerializer.Serialize(G.Capture()); G.Restore(System.Text.Json.JsonSerializer.Deserialize<Snapshot>(snap)!); await Wait(5); Check(G.Heroes.Count==2,"reprise à deux");
        G.Beasts.RemoveAll(b=>{ if(b.Own) b.Fig.Free(); return b.Own; }); G.Eggs.Clear(); G.Perish(G.Heroes[1],"Épreuve"); G.Perish(G.Heroes[0],"Épreuve"); await Wait(5); Check(Over,"sans descendant, la lignée s’éteint"); Clock("duo");
    }
    async Task<bool> Fly(Vector3 to,float close,float limit=120)
    {
        float t=G.Time; var c=Bot.Craft!;
        while(Bot.Craft==c && c.P.DistanceTo(to)>close && !Over&&G.Time-t<limit)
        {
            var d=(to-c.P).Normalized();
            // Contourne le monde le plus proche plutôt que de le traverser.
            if(c.Near is {} w && c.Altitude<w.R*.5f) { var o=(c.P-w.P).Normalized(); if(d.Dot(o)<.05f && c.P.DistanceTo(to)>w.R*.3f) d=(d-o*d.Dot(o)+o*(c.Altitude<w.R*.2f?.5f:.05f)).Normalized(); }
            float yaw=Mathf.Atan2(-d.X,-d.Z),pitch=Mathf.Asin(Mathf.Clamp(d.Y,-1,1));
            c.Yaw=Mathf.LerpAngle(c.Yaw,yaw,.12f); c.Pitch=Mathf.Lerp(c.Pitch,pitch,.12f);
            Bot.Pad.BotMove=new(0,c.P.DistanceTo(to)<c.Speed*.9f?1:-1); await Wait(1);
        }
        Bot.Pad.BotMove=new(0,1);
        return Bot.Craft==c && c.P.DistanceTo(to)<=close*1.2f;
    }
    async Task Stars()
    {
        await Wait(200);
        foreach(var w in G.Space.Worlds.Where(w=>!w.Home).OrderBy(w=>w.P.Length()).ToList())
        {
            bool there=await Fly(w.P,w.R*2.1f,150); Check(there,$"trajet vers {w.Name}"); if(!there) continue; await Wait(20);
            if(w.People!=null) { await Fly(w.P,w.R*1.9f,30); for(int i=0;i<4&&!w.Allied;i++) { await Tap(Act.Use); await Sing(); await Wait(5); } Check(w.Allied,$"{w.Name} alliée"); continue; }
            float t=G.Time;
            while(!w.Alive && !Over&&G.Time-t<500)
            {
                var foe=G.Space.Drones.FirstOrDefault(d=>d.Alive&&d.P.DistanceTo(Bot.P)<1500);
                if(foe!=null) { var d=(foe.P-Bot.Craft!.P).Normalized(); Bot.Craft.Yaw=Mathf.LerpAngle(Bot.Craft.Yaw,Mathf.Atan2(-d.X,-d.Z),.15f); Bot.Craft.Pitch=Mathf.Lerp(Bot.Craft.Pitch,Mathf.Asin(d.Y),.15f); Bot.Pad.BotMove=new(0,foe.P.DistanceTo(Bot.P)>500?-1:1); Bot.Pad.Bot.Add(Act.Attack); await Wait(1); Bot.Pad.Bot.Remove(Act.Attack); if(Bot.Craft==null) { Check(false,"vaisseau perdu"); return; } continue; }
                if(w.Wells.Count==0) { await Wait(5); continue; }
                var well=w.Wells.OrderBy(x=>(w.P+x.Dir*w.R).DistanceTo(Bot.P)).First(); var at=w.P+well.Dir*w.R*1.35f;
                await Fly(at,w.R*.45f,60); int n=w.Wells.Count; Bot.Pad.Bot.Add(Act.Attack); for(int i=0;i<500&&w.Wells.Count==n&&!w.Alive;i++) await Wait(1); Bot.Pad.Bot.Clear();
            }
            Check(w.Alive,$"{w.Name} éveillée"); Clock($"{G.Space.Living} mondes vivants");
        }
        await Wait(10); Check(G.Space.Gate!=null,"la porte s’ouvre"); if(G.Space.Gate==null) return;
        await Fly(G.Space.GateAt,200,200); await Wait(5); Check(G.Space.Won,"fin de l’odyssée");
        await Fly(Terrain.Core+Vector3.Up*(Terrain.Planet+2600),500,200); { float t=G.Time; while(Bot.Craft is {} c && c.P.DistanceTo(G.Home!.Pad)>60 && !Over&&G.Time-t<120) { var d=(G.Home.Pad+Vector3.Up*12-c.P).Normalized(); c.Yaw=Mathf.LerpAngle(c.Yaw,Mathf.Atan2(-d.X,-d.Z),.2f); c.Pitch=Mathf.Lerp(c.Pitch,Mathf.Asin(d.Y),.2f); Bot.Pad.BotMove=new(0,-1); await Wait(1); } } await Tap(Act.Use); await Wait(5); Check(Bot.Craft==null,"retour à la cité"); Clock("fin");
        handling=true; await Tap(Act.Evolve); Check(G.Now==Game.State.Edit,"le laboratoire reste ouvert à la fin"); if(G.Edit!=null) G.CloseEditor(false); handling=false;
        G.Partner(); await Wait(30); Check(G.Heroes.Count==2,"un second joueur rejoint la partie"); G.Partner(); await Wait(5); Check(G.Heroes.Count==1,"et la quitte");
    }
}
