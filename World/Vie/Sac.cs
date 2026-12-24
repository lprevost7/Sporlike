using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Une case : sac, coffre, ou équipement quand Kit est nul (0 tenue, 1 dos, 2 lumière).
internal readonly record struct Cell(Kit? Kit,int Index);

// Manipulation du sac à la façon d’un jeu de blocs : on prend, on pose, on partage, on échange. Aucun objet ne se crée ni ne se perd.
internal sealed class Handling
{
    readonly Game G; public readonly Hero H; public readonly Kit? Chest;
    public Stack? Hand; public string Refusal="";
    public const int Bar=9; // cases de la barre rapide
    public Handling(Game g,Hero h,Kit? chest) { G=g; H=h; Chest=chest; }

    public Stack? Look(Cell c)=>c.Kit!=null?(uint)c.Index<c.Kit.Slots.Count?c.Kit.Slots[c.Index]:null:c.Index switch { 0=>H.cloth,1=>H.pouch,_=>H.light };
    static bool Same(Stack a,Stack b)=>a.Id==b.Id && a.Q==b.Q && Goods.Get(a.Id).Stack>1;
    static int Max(Stack s)=>Goods.Get(s.Id).Stack;
    public bool Accepts(Cell c,Stack s)
    {
        if(c.Kit!=null) return (uint)c.Index<c.Kit.Slots.Count; var it=Goods.Get(s.Id);
        if(c.Index!=1 && H.Hands==0) { Refusal="Il faut des bras pour s’équiper."; return false; }
        if(s.N==1 && (c.Index==0?it.Kind==ItemKind.Wear:c.Index==1?it.Kind==ItemKind.Bag:it.Light>0)) return true; Refusal=c.Index switch { 0=>"Cette case attend une tenue.",1=>"Cette case attend un sac.",_=>"Cette case attend une lumière." }; return false;
    }
    bool Store(Cell c,Stack? s)
    {
        if(c.Kit!=null) { c.Kit.Slots[c.Index]=s; return true; }
        if(c.Index==1)
        {
            // Changer de sac change la place disponible : on refuse plutôt que de tout renverser.
            int room=H.Room-(H.pouch==null?0:Goods.Get(H.pouch.Id).Slots)+(s==null?0:Goods.Get(s.Id).Slots); if(H.Bag.Slots.Count(x=>x!=null)>Math.Clamp(room,2,20)) { Refusal="Vide d’abord le sac."; return false; }
            H.pouch=s; H.Refresh(); return true;
        }
        if(c.Index==0) H.cloth=s; else H.light=s; return true;
    }
    // Clic gauche : tout prendre, tout poser, compléter ou échanger.
    public bool Take(Cell c)
    {
        Refusal=""; var there=Look(c);
        if(Hand==null) { if(there==null) return false; if(!Store(c,null)) return false; Hand=there; return true; }
        if(there==null) { if(!Accepts(c,Hand)||!Store(c,Hand)) return false; Hand=null; return true; }
        if(Same(there,Hand)) { int k=Math.Min(Hand.N,Max(there)-there.N); if(k<=0) { (there.N,Hand.N)=(Hand.N,there.N); return true; } there.N+=k; if((Hand.N-=k)<=0) Hand=null; return true; }
        if(!Accepts(c,Hand)||!Store(c,Hand)) return false; Hand=there; return true;
    }
    // Clic droit : prendre la moitié, ou poser un seul objet.
    public bool Split(Cell c)
    {
        Refusal=""; var there=Look(c);
        if(Hand==null) { if(there==null) return false; if(there.N==1) return Take(c); int half=(there.N+1)/2; Hand=there.Copy(); Hand.N=half; there.N-=half; return true; }
        if(there==null) { var one=Hand.Copy(); one.N=1; if(!Accepts(c,one)||!Store(c,one)) return false; if(--Hand.N<=0) Hand=null; return true; }
        if(!Same(there,Hand)) return Take(c); if(there.N>=Max(there)) return false; there.N++; if(--Hand.N<=0) Hand=null; return true;
    }
    // Glisser sur plusieurs cases : la pile se partage, à parts égales ou une par une.
    public bool Spread(IReadOnlyList<Cell> path,bool one)
    {
        if(Hand==null) return false; var cells=path.Distinct().Where(c=>c.Kit!=null && (Look(c) is not {} s || Same(s,Hand!) && s.N<Max(s))).ToList(); if(cells.Count==0) return false; int part=one?1:Math.Max(1,Hand.N/cells.Count);
        foreach(var c in cells) { if(Hand==null) break; var s=Look(c); int k=Math.Min(part,Math.Min(Hand.N,Max(Hand)-(s?.N??0))); if(k<=0) continue; if(s!=null) s.N+=k; else { var n=Hand.Copy(); n.N=k; Store(c,n); } if((Hand.N-=k)<=0) Hand=null; } return true;
    }
    // Double-clic : rassembler tout ce qui se ressemble.
    public bool Gather(Cell c)
    {
        if(Hand==null) { var s=Look(c); if(s==null) return false; Take(c); } if(Hand==null || Max(Hand)<=1) return Hand!=null;
        foreach(var kit in Kits()) for(int i=0;i<kit.Slots.Count && Hand.N<Max(Hand);i++) if(kit.Slots[i] is {} s && Same(s,Hand)) { int k=Math.Min(s.N,Max(Hand)-Hand.N); Hand.N+=k; if((s.N-=k)<=0) kit.Slots[i]=null; } return true;
    }
    IEnumerable<Kit> Kits() { yield return H.Bag; if(Chest!=null) yield return Chest; }
    // Maj + clic : l’objet va là où il est utile.
    public bool Send(Cell c)
    {
        Refusal=""; if(Look(c) is not {} s) return false; var it=Goods.Get(s.Id);
        if(c.Kit==null) { int free=H.Bag.Slots.FindIndex(x=>x==null); if(free<0) { Refusal="Sac plein."; return false; } if(!Store(c,null)) return false; H.Bag.Put(s); return true; }
        if(Chest!=null) { var into=c.Kit==Chest?H.Bag:Chest; int left=into.Put(s); if(left==s.N) { Refusal=into==Chest?"Coffre plein.":"Sac plein."; return false; } if(left==0) c.Kit.Slots[c.Index]=null; else s.N=left; return true; }
        int worn=it.Kind==ItemKind.Wear?0:it.Kind==ItemKind.Bag?1:it.Light>0?2:-1; if(worn>=0) { var w=new Cell(null,worn); var old=Look(w); if(!Accepts(w,s)) return false; c.Kit.Slots[c.Index]=null; if(!Store(w,s)) { c.Kit.Slots[c.Index]=s; return false; } if(old!=null) { int i=c.Index<H.Bag.Slots.Count&&H.Bag.Slots[c.Index]==null?c.Index:H.Bag.Slots.FindIndex(x=>x==null); if(i>=0) H.Bag.Slots[i]=old; else G.Spill(old,H.P); } return true; }
        // Sans coffre, on passe de la barre rapide à la réserve, et inversement.
        bool bar=c.Index<Bar; for(int i=bar?Bar:0;i<(bar?H.Bag.Slots.Count:Math.Min(Bar,H.Bag.Slots.Count));i++) if(H.Bag.Slots[i]==null) { H.Bag.Slots[i]=s; H.Bag.Slots[c.Index]=null; return true; } return false;
    }
    // Chiffre au-dessus d’une case : échange avec la barre rapide.
    public bool Swap(Cell c,int bar)
    {
        if(bar>=Math.Min(Bar,H.Bag.Slots.Count) || c.Kit==H.Bag&&c.Index==bar) return false; var a=Look(c); var b=H.Bag.Slots[bar]; if(a==null&&b==null) return false;
        if(c.Kit!=null) { c.Kit.Slots[c.Index]=b; H.Bag.Slots[bar]=a; return true; }
        if(b!=null && !Accepts(c,b)) return false; H.Bag.Slots[bar]=null; if(!Store(c,b)) { H.Bag.Slots[bar]=b; return false; }
        if(a!=null) { if(bar<H.Bag.Slots.Count && H.Bag.Slots[bar]==null) H.Bag.Slots[bar]=a; else if(H.Bag.Put(a)>0) G.Spill(a,H.P); } return true;
    }
    public bool Throw(Cell c,bool all) { if(Look(c) is not {} s) return false; if(all||s.N==1) { if(!Store(c,null)) return false; Toss(s); } else { var one=s.Copy(); one.N=1; s.N--; Toss(one); } return true; }
    public void Release(bool all) { if(Hand==null) return; if(all||Hand.N==1) { Toss(Hand); Hand=null; } else { var one=Hand.Copy(); one.N=1; Hand.N--; Toss(one); } }
    void Toss(Stack s)=>G.Spill(s,H.P+H.Front*H.Size*.9f,H.Front*2.5f+Godot.Vector3.Up*1.5f,2.5f);
    // Ranger la réserve sans toucher à la barre rapide.
    public void Sort(Kit kit)
    {
        int from=kit==H.Bag?Math.Min(Bar,kit.Slots.Count):0; var rest=kit.Slots.Skip(from).Where(s=>s!=null).Select(s=>s!).OrderBy(s=>Goods.Get(s.Id).Kind).ThenBy(s=>s.Id).ThenByDescending(s=>s.Q).ToList(); for(int i=from;i<kit.Slots.Count;i++) kit.Slots[i]=null;
        foreach(var s in rest) { for(int i=from;i<kit.Slots.Count&&s.N>0;i++) if(kit.Slots[i] is {} t && Same(t,s)) { int k=Math.Min(s.N,Max(t)-t.N); t.N+=k; s.N-=k; } if(s.N>0) kit.Slots[kit.Slots.FindIndex(from,x=>x==null)]=s; }
    }
    // Fermer le sac ne perd jamais ce qu’on tient.
    public void Close() { if(Hand==null) return; int left=H.Bag.Put(Hand); if(left>0) { Hand.N=left; Toss(Hand); } Hand=null; }
}
