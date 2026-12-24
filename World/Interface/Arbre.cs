using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// L’arbre d’évolution : huit rameaux, leurs liens, l’état de chaque mutation et ce qu’elle engage.
public partial class Hud
{
    enum Twig { Hidden, Closed, Locked, Unlived, Ready, Silent, Alive, Chosen }
    static readonly Dictionary<string,string> emblems=new(){
        ["sangchaud"]="coeur",["sangfroid"]="givre",["fourrure"]="fourrure",["graisse"]="ragout",["sudation"]="cactus",["ignifuge"]="cuirasse",["feu"]="+glande",["braise"]="four",["foie"]="antidote",["venin"]="+dard",["mycophage"]="champignon",["spores"]="amanite",["peautoxique"]="belladone",
        ["broyeur"]="+broyeur",["lithophage"]="pierre",["carapace"]="+plaque",["epineux"]="+epine",["cristallin"]="+prisme",["nocturne"]="+oeilnuit",["echo"]="+oreille",["camouflage"]="cape",["lumiere"]="+lanterne",["flair"]="+antenne",["branchies"]="+ouies",["poumons"]="*poumons",["hydro"]="+voile",["electro"]="*eclair",
        ["coureur"]="+echasse",["bondisseur"]="+sauteuse",["grimpeur"]="+griffe",["fouisseur"]="+pelle",["planeur"]="+aile",["vol"]="+voilure",["geant"]="*geant",["nain"]="graine",["doigts"]="+main",["dexterite"]="+mainhabile",["cerveau"]="*cerveau",["transmission"]="corde",["chant"]="+crete",["alpha"]="totem",["solitaire"]="lance",
        ["regen"]="onguent",["immunite"]="tonique",["hibernation"]="nid",["fertile"]="oeuf",["carnassier"]="+crocs",["ruminant"]="fibre",["photosynthese"]="+feuilles",["soie"]="*soie" };
    internal Texture2D Emblem(string trait) { string e=emblems.GetValueOrDefault(trait,"os"); return e[0]=='+'?PartIcon(e[1..]):Icon(e); }

    // Chaque rameau se lit de haut en bas : une mutation, puis celles qu’elle rend possibles.
    static readonly List<(Trait T,int Column,int Row,int Depth)> boughs=Plant();
    static List<(Trait,int,int,int)> Plant()
    {
        var list=new List<(Trait,int,int,int)>();
        for(int b=0;b<8;b++) { int row=0; var mine=Tree.All.Where(t=>(int)t.Branch==b).ToList(); void Put(Trait t,int depth) { if(list.Any(x=>x.Item1==t)) return; list.Add((t,b,row++,depth)); foreach(var c in mine.Where(c=>c.Needs.Contains(t.Id)&&c.Needs.LastOrDefault(n=>(int)Tree.Get(n).Branch==b)==t.Id)) Put(c,depth+1); } foreach(var t in mine.Where(t=>!t.Needs.Any(n=>(int)Tree.Get(n).Branch==b))) Put(t,0); foreach(var t in mine) Put(t,1); }
        return list;
    }
    Twig State(Hero h,Embryo e,Trait t)
    {
        if(e.Chosen.Contains(t.Id)||e.Gift==t.Id) return Twig.Chosen; if(e.Gene.Has(t.Id)) return Twig.Alive;
        bool seen=!t.Hidden||e.Gene.Carries(t.Id)||h.Ripe.Contains(t.Id)||G.Codex.Traits.Contains(t.Id)||e.Giftable(t.Id); if(h.Closed.ContainsKey(t.Id)) return Twig.Closed; if(!seen) return Twig.Hidden;
        if(e.Gene.Carries(t.Id)) return Twig.Silent; if(e.Gene.Obstacle(t)!="") return Twig.Locked; return h.Ripe.Contains(t.Id)||e.Giftable(t.Id)?Twig.Ready:Twig.Unlived;
    }
    static (string Text,Color Tint) Legend(Twig s)=>s switch { Twig.Alive=>("Exprimée",Mint),Twig.Chosen=>("Inscrite dans l’œuf",Gold),Twig.Ready=>("Possible maintenant",new("9ff0c8")),Twig.Unlived=>("À vivre d’abord",Sky),Twig.Silent=>("Portée en silence",Violet),Twig.Locked=>("Demande une autre mutation",Soft),Twig.Closed=>("Fermée pour toujours",Coral),_=>("Cachée",new("6f8b94")) };
    string over=""; // mutation sous le pointeur

    // Renvoie la mutation à détailler. pick reçoit celle sur laquelle on clique.
    string DrawTree(Rect2 a,Hero h,Embryo e,string focus,Action<string> pick)
    {
        float w=(a.Size.X-12)/8,top=a.Position.Y+58,foot=30,rh=(a.End.Y-foot-top)/8,disc=Math.Clamp(rh*.29f,14,21); Vector2 At(int c,int r,int d)=>new(a.Position.X+24+c*w+Math.Min(d,2)*9,top+rh*(r+.42f));
        var place=boughs.ToDictionary(x=>x.T.Id,x=>At(x.Column,x.Row,x.Depth)); over=""; foreach(var (t,c,r,_) in boughs) if(new Rect2(a.Position.X+c*w+2,top+r*rh,w-4,rh-3).HasPoint(pointer)) over=t.Id;
        string look=over!=""?over:focus; var opens=look==""?new():Tree.Opens(look).Select(t=>t.Id).ToHashSet(); var shuts=look==""||e.Gene.Has(look)&&!e.Chosen.Contains(look)&&e.Gift!=look?new():Tree.Shuts(look); var kin=look==""?new HashSet<string>():Tree.Synergies.Where(s=>s.A==look||s.B==look).Select(s=>s.A==look?s.B:s.A).ToHashSet();
        // Tronc commun : tous les rameaux partent de la même souche.
        var root=new Vector2(a.GetCenter().X,a.Position.Y+4); for(int b=0;b<8;b++) { var head=new Vector2(a.Position.X+24+b*w,a.Position.Y+40); Curve(root,head,Fade(Tones[b],.45f),3); }
        for(int b=0;b<8;b++)
        {
            var list=boughs.Where(x=>x.Column==b).ToList(); float x=a.Position.X+10+b*w; int live=list.Count(q=>e.Gene.Has(q.T.Id)); var head=new Rect2(x-2,a.Position.Y+26,w-10,24); Panel(head,Fade(Tones[b],live>0?.28f:.13f),12,Fade(Tones[b],.6f),1); Say(new(head.GetCenter().X,head.Position.Y+17),Tree.Branches[b],w<112?12:13,Tones[b].Lightened(.25f),1,true);
            // Tige du rameau et brindilles vers chaque mutation sans prérequis local.
            float last=list.Where(q=>q.Depth==0).Max(q=>At(b,q.Row,0).Y); DrawLine(new(x,head.End.Y),new(x,last-disc*.6f),Fade(Tones[b],.35f),2.5f,true);
            foreach(var q in list) { var p=place[q.T.Id]; var s=State(h,e,q.T); bool lit=s is Twig.Alive or Twig.Chosen; var c=s==Twig.Closed?Fade(Coral,.25f):Fade(Tones[b],lit?.95f:.35f); if(q.Depth==0) DrawArc(new(x+7,p.Y-7),7,Mathf.Pi*.5f,Mathf.Pi,8,c,lit?3:2,true); else foreach(var n in q.T.Needs.Where(n=>(int)Tree.Get(n).Branch==b)) { var from=place[n]; DrawPolyline(new[]{from+new Vector2(0,disc),new(from.X,p.Y-6),new(from.X+4,p.Y),p-new Vector2(disc,0)},c,lit?3:2,true); } }
        }
        // Liens entre rameaux et conséquences, seulement pour la mutation regardée.
        if(look!="" && place.TryGetValue(look,out var here))
        {
            foreach(var id in opens.Concat(Tree.Get(look).Needs)) if(Tree.Get(id).Branch!=Tree.Get(look).Branch) Curve(here,place[id],Fade(Mint,.8f),2.5f);
            foreach(var id in shuts) Curve(here,place[id],Fade(Coral,.42f),1.8f); foreach(var id in kin) Curve(here,place[id],Fade(Gold,.6f),1.8f);
        }
        foreach(var (t,b,r,_) in boughs)
        {
            var p=place[t.Id]; var s=State(h,e,t); bool hot=over==t.Id,sel=focus==t.Id; var tone=Tones[b]; float beat=.5f+.5f*Mathf.Sin(Godot.Time.GetTicksMsec()*.004f); bool dying=shuts.Contains(t.Id)&&s!=Twig.Closed; float dim=s is Twig.Closed?.32f:s is Twig.Locked or Twig.Hidden?.5f:1;
            if(hot||sel) Panel(new(a.Position.X+b*w+3,p.Y-rh*.46f,w-7,rh*.94f),Fade(Ice,hot?.10f:.06f),10,Fade(Ice,.25f),1);
            var fill=s switch { Twig.Alive=>tone.Darkened(.35f),Twig.Chosen=>new("6b5518"),Twig.Silent=>new("33264d"),Twig.Ready=>new("14463f"),Twig.Closed=>new("2a1a1e"),_=>new Color("10303c") };
            if(s==Twig.Ready) DrawCircle(p,disc+4+2*beat,Fade(Mint,.16f+.14f*beat),true,-1,true); if(s==Twig.Chosen) DrawCircle(p,disc+4+2*beat,Fade(Gold,.3f),true,-1,true);
            DrawCircle(p,disc,fill,true,-1,true); if(s!=Twig.Hidden) DrawTextureRect(Emblem(t.Id),new(p-Vector2.One*disc*.92f,Vector2.One*disc*1.84f),false,new(1,1,1,dim)); else Say(p+new Vector2(0,disc*.4f),"?",(int)(disc*1.1f),new("6f8b94"),1,true);
            var rim=dying?Coral:opens.Contains(t.Id)?Mint:kin.Contains(t.Id)?Gold:s switch { Twig.Alive=>tone.Lightened(.2f),Twig.Chosen=>Gold,Twig.Ready=>Mint,Twig.Silent=>Violet,Twig.Closed=>Fade(Coral,.4f),_=>Fade(Ice,.22f) }; DrawArc(p,disc,0,Mathf.Tau,36,rim,s is Twig.Alive or Twig.Chosen||dying?2.6f:1.7f,true);
            if(s==Twig.Unlived) DrawArc(p,disc,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*Game.Ripeness(h,t),30,Sky,3,true);
            if(s==Twig.Closed||dying) { float k=disc*.62f; DrawLine(p-new Vector2(k,k),p+new Vector2(k,k),Fade(Coral,s==Twig.Closed?.8f:.95f),2.4f,true); DrawLine(p-new Vector2(k,-k),p+new Vector2(k,-k),Fade(Coral,s==Twig.Closed?.8f:.95f),2.4f,true); }
            if(s==Twig.Locked) Lock(p+new Vector2(disc*.75f,disc*.65f)); if(s==Twig.Chosen) { DrawCircle(p+new Vector2(disc*.75f,-disc*.7f),7,Gold,true,-1,true); Say(p+new Vector2(disc*.75f,-disc*.7f+4),"✓",11,Ink,1,true); }
            float tx=p.X+disc+5,room=a.Position.X+(b+1)*w-2-tx; bool bold2=s is Twig.Alive or Twig.Chosen; int fs=12; var lines=Wrap(s==Twig.Hidden?"? ? ?":t.Name,fs,room,bold2); while(fs>8 && (lines.Count>2 || lines.Any(l=>Wide(l,fs,bold2)>room))) lines=Wrap(t.Name,--fs,room,bold2); var ink=s==Twig.Closed?Fade(Soft,.4f):s is Twig.Locked or Twig.Hidden?Fade(Soft,.65f):s is Twig.Alive or Twig.Chosen or Twig.Ready?Ice:Soft; int n=Math.Min(2,lines.Count); for(int k=0;k<n;k++) Say(new(tx,p.Y+4+(k-(n-1)*.5f)*13-(s==Twig.Alive?4:0)),lines[k],fs,ink,0,bold2);
            if(s==Twig.Alive) { int level=h.Gene.Level(t.Id); for(int k=0;k<3;k++) DrawCircle(new(tx+4+k*9,p.Y+(n>1?18:12)),2.8f,k<Math.Max(1,level)?tone.Lightened(.2f):Fade(Ice,.2f),true,-1,true); }
            var id=t.Id; zones.Add((new(a.Position.X+b*w+2,p.Y-rh*.46f,w-4,rh*.94f),()=>pick(id)));
        }
        // Légende
        float lx=a.Position.X+10,ly=a.End.Y-9; foreach(var s in new[]{Twig.Alive,Twig.Ready,Twig.Unlived,Twig.Silent,Twig.Locked,Twig.Closed}) { var (text,c)=Legend(s); DrawCircle(new(lx+5,ly-4),5,Fade(c,.3f),true,-1,true); DrawArc(new(lx+5,ly-4),5,0,Mathf.Tau,16,c,1.6f,true); Say(new(lx+15,ly),text,12,Soft); lx+=Wide(text,12)+30; }
        return look;
    }
    void Curve(Vector2 a,Vector2 b,Color c,float width) { var pts=new Vector2[17]; var m=(a+b)*.5f; for(int i=0;i<17;i++) { float t=i/16f; var p=new Vector2(a.X,m.Y); var q=new Vector2(b.X,m.Y); pts[i]=a*(1-t)*(1-t)*(1-t)+p*3*t*(1-t)*(1-t)+q*3*t*t*(1-t)+b*t*t*t; } DrawPolyline(pts,c,width,true); }
    void Lock(Vector2 p) { DrawCircle(p,7,Fade(Ink,.9f),true,-1,true); DrawRect(new(p-new Vector2(3.5f,1),new(7,5)),Soft); DrawArc(p-new Vector2(0,1.5f),2.6f,Mathf.Pi,Mathf.Tau,8,Soft,1.4f,true); }

    // Fiche : effet immédiat chez le petit, ce que cela prépare, ce que cela ferme.
    float TraitSheet(Rect2 a,Hero h,Embryo e,string id)
    {
        float x=a.Position.X,y=a.Position.Y,w=a.Size.X; void Text(string v,Color c,int size=14,bool strong=false,float gap=4) { foreach(var l in Wrap(v,size,w,strong)) { y+=size+3; if(y>a.End.Y) return; Say(new(x,y),l,size,c,0,strong); } y+=gap; }
        void Head(string v,Color c) { y+=5; if(y>a.End.Y-16) return; Say(new(x,y+12),v.ToUpperInvariant(),11,c,0,true); DrawLine(new(x+Wide(v.ToUpperInvariant(),11,true)+8,y+8),new(x+w,y+8),Fade(c,.3f),1); y+=16; }
        if(id=="") { Text("Survole une mutation pour voir où elle mène, clique pour la garder sous les yeux.",Soft); return y; }
        var t=Tree.Get(id); var s=State(h,e,t); var (name,tint)=Legend(s); if(s==Twig.Hidden) { Text("Mutation cachée",Ice,20,true); Text("Certaines voies ne se montrent qu’à ceux qui les vivent, ou à ceux qui dévorent un cœur de titan.",Soft); return y; }
        Text(t.Name,Ice,21,true,1); Text(name+(s==Twig.Closed&&h.Closed.GetValueOrDefault(id,"") is {Length:>0} why?$" par {why}":""),tint,13,true);
        // Tout de suite, chiffré : le même petit avec et sans.
        var with=e.Origin.Clone(); foreach(var c in e.Chosen) if(c!=id) with.Acquire(c); var before=with.Effect(); foreach(var n in t.Needs) if(!with.Has(n)) with.Acquire(n); if(!with.Has(id)) with.Acquire(id); var plan=G.Edit?.D??h.Plan; var d0=Hero.Forecast(plan,before); var d1=Hero.Forecast(plan,with.Effect());
        Head("Tout de suite, chez le petit",Mint); Text(t.Plus+".",Ice); if(t.Minus!="") Text(t.Minus+".",new("ffb3a4")); if(!e.Origin.Has(id)) { int shown=0; for(int i=0;i<d0.Length&&shown<4;i++) { float gap=d1[i].Value-d0[i].Value; if(Math.Abs(gap)<d0[i].Step*.5f) continue; shown++; bool good=gap>0==d0[i].More; y+=17; if(y>a.End.Y) break; Say(new(x+4,y),d0[i].Name,13,Soft); Say(new(x+w,y),$"{d0[i].Show(d0[i].Value)} → {d1[i].Show(d1[i].Value)}",13,good?Mint:Coral,2,true); } y+=shown>0?5:0; }
        if(t.Recessive) Text("Récessive : tes petits devront la recevoir des deux parents pour l’exprimer.",Violet,13); if(t.Parts.Length>0) Text("Pièce offerte : "+Design.Info(t.Parts[0]).Name.ToLowerInvariant()+".",Soft,13); if(t.Power!="") Text($"Pouvoir : {Hero.PowerNames[t.Power]}.",Gold,13);
        var opens=Tree.Opens(id).ToList(); var syn=Tree.Synergies.Where(q=>(q.A==id||q.B==id)).ToList();
        if(opens.Count+syn.Count>0) { Head("Plus tard, dans la lignée",Gold); if(opens.Count>0) Text("Ouvre "+string.Join(", ",opens.Select(o=>o.Hidden&&!G.Codex.Traits.Contains(o.Id)?"une voie cachée":o.Name))+".",Ice,13); foreach(var q in syn.Take(3)) { string other=q.A==id?q.B:q.A; Text($"Avec {Tree.Get(other).Name} : {q.Name}. {q.Text}.",e.Gene.Has(other)?Gold:Soft,13); } }
        var shuts=Tree.Shuts(id).Where(q=>!h.Closed.ContainsKey(q)).Select(q=>Tree.Get(q)).ToList(); if(s is not Twig.Alive) { Head("Pour toujours",Coral); Text(shuts.Count==0?"Ne ferme aucune voie.":"Ferme "+string.Join(", ",shuts.Select(q=>q.Name))+".",shuts.Count==0?Soft:new("ffb3a4"),13); }
        if(Tree.Without(id)!="") Text("Sans elle : "+Tree.Without(id)+".",Soft,13);
        if(s is Twig.Unlived or Twig.Locked && t.From.Length>0) { Head("Ce qu’il faut vivre",Sky); foreach(var d in t.From) { y+=16; if(y>a.End.Y) break; string v=Tree.Drives[(int)d]; Say(new(x+4,y),char.ToUpper(v[0])+v[1..],13,Soft); Bar(new(x+w-96,y-8,96,8),h.Lived[(int)d]/t.Need,Sky); } y+=6; }
        return y;
    }
}
