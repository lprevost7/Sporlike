using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Sac, équipement, coffre et fabrication sur un même écran.
public partial class Hud
{
    internal Handling? Hold; readonly List<(Rect2 R,Cell C)> cells=new(); readonly List<Cell> path=new(); Cell? lifted; Rect2 board; MouseButton pressed=MouseButton.None; double lastPress; Cell? lastCell; int filter; bool doable;
    static readonly string[] Shelves={"Tout","Camp","Outils","Vivres","Tenues","Matières"};
    static int Shelf(Item it)=>it.Kind switch { ItemKind.Build=>1,ItemKind.Tool=>2,ItemKind.Food=>3,ItemKind.Wear or ItemKind.Bag=>4,_=>5 };
    Cell? Under(Vector2 p) { foreach(var (r,c) in cells) if(r.HasPoint(p)) return c; return null; }

    void Slot(Rect2 r,Cell c,string ghost="",int key=0)
    {
        cells.Add((r,c)); var s=Hold!.Look(c); bool painted=path.Count>1&&path.Contains(c); Item(r,s,painted||Hold.H.Slot==c.Index&&c.Kit==Hold.H.Bag); if(s==null&&ghost!="") DrawTextureRect(Icon(ghost),new(r.Position+r.Size*.18f,r.Size*.64f),false,new(.6f,.75f,.8f,.22f)); if(key>0) Say(r.Position+new Vector2(6,13),key.ToString(),10,Fade(Ice,.45f));
    }
    void PageBag(Hero h,Rect2 a)
    {
        var hold=Hold??=new(G,h,Reachable(h)); cells.Clear(); const float s=46,g=4; const int per=Handling.Bar; float x=a.Position.X+20,wide=per*(s+g)-g; board=a; float y=a.Position.Y+18;
        // Le corps et ce qu’il porte
        Panel(new(x,y,150,132),Fade(Slate,.55f),14); DrawTextureRect(Portrait(h.Plan,h.Fig.Youth,h.Elder),new(x+4,y+6,142,118),false); string[] names={"Tenue","Dos","Lumière"},ghosts={"manteau","sac","torche"};
        for(int i=0;i<3;i++) { var r=new Rect2(x+164,y+i*(s-2),s-6,s-6); Slot(r,new(null,i),ghosts[i]); Say(new(r.End.X+8,r.Position.Y+17),names[i],12,Soft); var worn=hold.Look(new(null,i)); if(worn!=null) Say(new(r.End.X+8,r.Position.Y+33),Cut(Goods.Get(worn.Id).Name,13,112),13,Ice); }
        float ix=x+328; void Line(int i,string n,string v,Color c) { Say(new(ix,y+16+i*21),n,12,Soft); Say(new(x+wide,y+16+i*21),v,13,c,2,true); } Line(0,"Bras",h.Hands switch { 0=>"aucun",1=>"pinces",2=>"mains",_=>"habiles" },Ice); Line(1,"Protection",$"+{(h.Armor-1)*100:0} %",Ice); Line(2,"Froid",$"{h.ColdLimit:0}°",Sky); Line(3,"Chaleur",$"{h.HeatLimit:0}°",new("ff9a5a")); Line(4,"Cases",$"{h.Bag.Slots.Count(q=>q!=null)}/{h.Bag.Slots.Count}",Ice);
        y+=150; int n=h.Bag.Slots.Count;
        if(hold.Chest!=null) { Say(new(x,y+12),"Coffre",15,Ice,0,true); Button(new(x+wide-82,y-4,82,22),"Ranger",()=>hold.Sort(hold.Chest),false,true,12); y+=22; for(int i=0;i<hold.Chest.Slots.Count;i++) Slot(new(x+i%per*(s+g),y+i/per*(s+g),s,s),new(hold.Chest,i)); y+=(hold.Chest.Slots.Count+per-1)/per*(s+g)+12; }
        if(n>per) { Say(new(x,y+12),"Réserve",15,Ice,0,true); Button(new(x+wide-82,y-4,82,22),"Ranger",()=>hold.Sort(h.Bag),false,true,12); y+=22; for(int i=per;i<n;i++) Slot(new(x+(i-per)%per*(s+g),y+(i-per)/per*(s+g),s,s),new(h.Bag,i)); y+=(n-1)/per*(s+g)+12; }
        Say(new(x,y+12),"Barre rapide",15,Ice,0,true); if(n<=per) Say(new(x+wide,y+12),h.pouch==null?"Un sac ajoute une réserve":"",12,Soft,2); y+=22; Panel(new(x-5,y-5,wide+10,s+10),Fade(Mint,.07f),12,Fade(Mint,.3f),1); for(int i=0;i<Math.Min(per,n);i++) Slot(new(x+i*(s+g),y,s,s),new(h.Bag,i),"",i+1); for(int i=n;i<per;i++) Panel(new(x+i*(s+g),y,s,s),Fade(Ink,.35f),9,Fade(Ice,.06f),1); y+=s+18;
        // Aide courte, puis l’objet survolé
        var here=Under(pointer) is {} at?hold.Look(at):null; var show=hold.Hand??here; float room=a.End.Y-y-10;
        if(show!=null && room>50) { var it=Goods.Get(show.Id); Panel(new(x-5,y,wide+10,Math.Min(room,104)),Fade(Slate,.6f),12); Say(new(x+8,y+22),it.Name+(show.Q>1?$", {Goods.Quality[show.Q]}":"")+(show.N>1?$" ×{show.N}":""),16,Ice,0,true); var lines=Wrap(Describe(it),13,wide-14); for(int i=0;i<Math.Min((int)((room-28)/17),Math.Min(4,lines.Count));i++) Say(new(x+8,y+42+i*17),lines[i],13,Soft); }
        else if(room>30) foreach(var l in new[]{"Clic : prendre ou poser, glisser pour partager. Droit : la moitié, ou un seul.",$"Maj + clic : ranger ou équiper. 1 à 9 : barre rapide. {Pad.Cap(Key.F)} : utiliser. {Pad.Cap(Key.X)} : jeter."}) { y+=17; if(y<a.End.Y-6) Say(new(x,y),l,12,Soft); }
        Workshop(h,new(x+wide+30,a.Position.Y+14,a.End.X-x-wide-46,a.Size.Y-26));
        if(hold.Hand is {} held) Carried=held; else Carried=null;
    }
    Stack? Carried;
    void Carry() { if(Carried==null) return; bool outside=!board.HasPoint(pointer); var r=new Rect2(pointer-new Vector2(24,24),new(48,48)); DrawTextureRect(Icon(Carried.Id),r,false,new(1,1,1,.95f)); if(Carried.N>1) Say(r.End,Carried.N.ToString(),14,Ice,2,true,true); if(outside) Say(pointer+new Vector2(0,46),"Jeter ici",14,Gold,1,true,true); }
    Kit? Reachable(Hero h)=>(G.OpenChest??G.Sites.Where(q=>q.Store!=null&&q.P.DistanceTo(h.P)<9).OrderBy(q=>q.P.DistanceTo(h.P)).FirstOrDefault())?.Store;

    // ---- Gestes --------------------------------------------------------------------------
    // Vrai si la page du sac a pris l’événement.
    bool BagPress(MouseButton button,bool shift,bool twice)
    {
        if(G.Now!=Game.State.Panel || G.Page!=0 || Hold is not {} h || button is not (MouseButton.Left or MouseButton.Right)) return false;
        if(Under(pointer) is not {} c) { if(h.Hand==null || board.HasPoint(pointer)) return false; h.Release(button==MouseButton.Left); G.Sound.Play("swing",1.2f,-6); return true; }
        double now=Godot.Time.GetTicksMsec(); if(twice || lastCell==c && now-lastPress<260 && button==MouseButton.Left && !shift) { if(h.Hand!=null&&h.Look(c)==null) { h.Gather(c); lastPress=0; Tell(h,true); return true; } } lastPress=now; lastCell=c;
        if(shift) { Tell(h,h.Send(c)); return true; }
        pressed=button; path.Clear(); path.Add(c); lifted=null; if(h.Hand==null) { bool ok=button==MouseButton.Left?h.Take(c):h.Split(c); lifted=c; path.Clear(); Tell(h,ok); } return true;
    }
    void BagMove() { if(pressed!=MouseButton.None && Hold?.Hand!=null && lifted==null && Under(pointer) is {} c && !path.Contains(c)) path.Add(c); }
    void BagRelease(MouseButton button)
    {
        if(button!=pressed || Hold is not {} h) return; pressed=MouseButton.None; bool left=button==MouseButton.Left; var here=Under(pointer);
        if(lifted is {} from) { lifted=null; if(here is {} to && to!=from) Tell(h,left?h.Take(to):h.Split(to)); else if(here==null && !board.HasPoint(pointer) && h.Hand!=null) { h.Release(true); G.Sound.Play("swing",1.2f,-6); } }
        else if(path.Count>1) Tell(h,h.Spread(path,!left)); else if(path.Count==1) Tell(h,left?h.Take(path[0]):h.Split(path[0])); path.Clear();
    }
    void Tell(Handling h,bool ok) { if(h.Refusal!="") { h.H.Say(h.Refusal,2.5f); notice=h.Refusal; noticeUntil=Godot.Time.GetTicksMsec()+2200; } G.Sound.Play(ok?"click":"bad",ok?1.3f:1.4f,-7); h.Refusal=""; }
    string notice=""; double noticeUntil;
    bool BagKey(Key phys,bool all)
    {
        if(G.Now!=Game.State.Panel || G.Page!=0 || Hold is not {} h) return false; var c=Under(pointer);
        if(phys is >=Key.Key1 and <=Key.Key9) { if(c is {} at) Tell(h,h.Swap(at,(int)(phys-Key.Key1))); return true; }
        if(phys==Key.X) { if(h.Hand!=null) h.Release(all); else if(c is {} at) Tell(h,h.Throw(at,all)); return true; }
        if(phys==Key.F && c is {Kit:{} kit} use && kit==h.H.Bag && h.Look(use) is {} s) { var it=Goods.Get(s.Id); if(it.Kind is ItemKind.Build or ItemKind.Relic) G.ClosePanel(); h.H.UseSlot(use.Index); notice=h.H.Hint; noticeUntil=Godot.Time.GetTicksMsec()+1800; return true; }
        return false;
    }

    // ---- Fabrication -------------------------------------------------------------------------
    void Workshop(Hero h,Rect2 a)
    {
        float x=a.Position.X,w=a.Size.X,y=a.Position.Y+18; Say(new(x,y),$"Fabrication  {G.Recipes.Count}/{Goods.Recipes.Length}",18,Ice,0,true); string near=string.Join(", ",new[]{Bench.Table,Bench.Fire,Bench.Furnace,Bench.Mortar}.Where(b=>G.Nearby(h,b)).Select(b=>Goods.Benches[(int)b])); Say(new(a.End.X,y),near==""?"Aucun atelier à portée":"À portée : "+near,13,near==""?Soft:Mint,2);
        y+=12; float fx=x; for(int i=0;i<Shelves.Length;i++) { float fw=Wide(Shelves[i],13)+22; int k=i; var r=new Rect2(fx,y,fw,26); bool on=filter==i; Panel(r,on?Mint:Hot(r)?new("1d5260"):Slate,13); Say(r.GetCenter()+new Vector2(0,5),Shelves[i],13,on?Ink:Ice,1,on); zones.Add((r,()=>{ filter=k; scroll=0; })); fx+=fw+5; }
        { var r=new Rect2(a.End.X-128,y,128,26); if(fx<r.Position.X) { Panel(r,doable?new("15505a"):Slate,13,doable?Mint:null); Say(r.GetCenter()+new Vector2(0,5),"Réalisables",13,doable?Mint:Ice,1,doable); zones.Add((r,()=>{ doable=!doable; scroll=0; })); } }
        y+=34; var all=Goods.Recipes.Where(r=>filter==0||Shelf(Goods.Get(r.Out))==filter).Where(r=>!doable||G.Recipes.Contains(r.Out)&&G.Blocked(h,r)=="").OrderBy(r=>!G.Recipes.Contains(r.Out)).ThenBy(r=>G.Recipes.Contains(r.Out)&&G.Blocked(h,r)!="").ToList();
        var view=new Rect2(x,y,w,a.End.Y-y); const float rh=62; scrollMax=Math.Max(0,all.Count*rh-view.Size.Y); scroll=Math.Min(scroll,scrollMax); if(all.Count==0) Say(new(x+w/2,y+60),doable?"Rien de réalisable avec ce que tu portes.":"Rien dans ce rayon.",15,Soft,1);
        for(int i=0;i<all.Count;i++)
        {
            var r=all[i]; float top=y+i*rh-scroll; if(top<y-2 || top+rh>view.End.Y+6) continue; var box=new Rect2(x,top,w-10,rh-6); bool known=G.Recipes.Contains(r.Out),old=G.Codex.Recipes.Contains(r.Out); string no=known?G.Blocked(h,r):"x"; bool ok=no=="",hot=Hot(box);
            Panel(box,ok?hot?new("1a5a58"):new("113f42"):Fade(Slate,.75f),12,ok&&hot?Mint:null); if(known||old) DrawTextureRect(Icon(r.Out),new(x+8,top+4,48,48),false,known?Colors.White:new(.5f,.55f,.6f,.55f)); else Say(new(x+32,top+38),"?",26,Soft,1,true);
            float ix=box.End.X-8; if(known) foreach(var (id,need) in r.In.Reverse()) { int have=G.Stocked(h,id); ix-=50; DrawTextureRect(Icon(id),new(ix+4,top+5,32,32),false,have>=need?Colors.White:new(1,1,1,.45f)); Say(new(ix+20,top+50),$"{Math.Min(have,99)}/{need}",12,have>=need?Ice:Coral,1,true); }
            float tx=x+66; Say(new(tx,top+24),Cut(known||old?Goods.Get(r.Out).Name+(r.Count>1?$" ×{r.Count}":""):"Recette inconnue",16,ix-tx-6),16,known?Ice:Soft,0,true); Say(new(tx,top+43),Cut(!known?r.Hint:ok?Goods.Get(r.Out).Text:no,13,ix-tx-6),13,!known?Soft:ok?Mint:new("ffb3a4")); if(ok) zones.Add((box,()=>G.Craft(h,r)));
        }
        if(scrollMax>0) { float k=view.Size.Y/(all.Count*rh); Panel(new(a.End.X-5,y+scroll*k,5,view.Size.Y*k),Fade(Ice,.4f),2); }
    }
}
