using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Laboratoire : trois pages pour un même petit. Son héritage, l’arbre où l’on inscrit une mutation, son corps.
public partial class Hud
{
    static readonly string[] LabPages={"Héritage","Évolution","Corps"};
    // Clic traité par les zones dessinées à l’image précédente.
    internal bool Tap(Vector2 p) { pointer=p; for(int i=zones.Count-1;i>=0;i--) if(zones[i].R.HasPoint(p)) { G.Sound.Play("click"); zones[i].Do(); return true; } return false; }
    void DrawLab(Editor e)
    {
        if(!virtualCursor) pointer=e.Pointer; float W=Size.X,H=Size.Y;
        if(!e.ForShip)
        {
            var egg=e.Egg!; var h=e.Who; Panel(new(0,0,W,62),Fade(Ink,.9f),0);
            string title=egg.Draft?"Projet de descendance":egg.Water?"Division":egg.With!=null?$"Œuf de {h.Name} et {egg.With.Label}":$"Œuf de {h.Name} seul"; Say(new(20,27),title,19,Ice,0,true); Say(new(20,47),(G.Heroes.Count>1?$"Joueur {h.Index+1}  ·  ":"")+(egg.Draft?"Rien ne change aujourd’hui. Ce plan guidera la prochaine ponte.":$"Génération {egg.Gene.Generation}. {h.Name} ne change pas, son petit oui."),13,Soft);
            float tw=136,tx=W/2-tw*1.5f-6; for(int i=0;i<3;i++) { var r=new Rect2(tx+i*(tw+6),12,tw,38); bool on=e.Page==i; int k=i; Panel(r,on?Mint:Hot(r)?new("1d5260"):Slate,15); Say(r.GetCenter()+new Vector2(0,6),LabPages[i],16,on?Ink:Ice,1,on); zones.Add((r,()=>e.Show(k))); }
            // Éveils : une goutte par mutation que l’œuf peut encore recevoir.
            float dx=W-24; Say(new(dx,28),$"{e.Left} ADN",17,e.Left>=0?Mint:Coral,2,true); Say(new(dx,47),"pour les pièces",12,Soft,2); dx-=130; for(int i=0;i<3;i++) { Drop(new(dx-(2-i)*22,25),i<egg.Awake?Violet:Fade(Ice,.18f),7); } Say(new(dx-22,49),egg.Draft?"éveils en réserve":$"éveils, {egg.Chosen.Count}/{egg.Slots} dans l’œuf",12,Soft,1); if(h.Rare) { Drop(new(dx+24,25),new("ff6f91"),8); }
        }
        if(e.Page==0) Heredity(e); else if(e.Page==1) Evolution(e); else Sculpt(e);
        float mid=e.Page==2?(e.Side.End.X+e.Right.Position.X)/2:W/2,by=H-56; string say=e.Message!=""?e.Message:e.Page==2&&e.Problem!=""?e.Problem+".":""; if(say!="") Pill(new(mid,H-84),say,16,Ink,Gold,e.Page==2?e.Right.Position.X-e.Side.End.X-20:620);
        string go=e.ForShip?"Construire":e.Egg!.Draft?"Noter le projet":e.Egg.Water?"Se diviser":"Pondre"; bool ok=e.Problem=="";
        if(e.Page==2) { float x=mid-262; Button(new(x,by,54,42),"↶",e.Undo,false,e.Undos>0,20); Button(new(x+60,by,54,42),"↷",e.Redo,false,e.Redos>0,20); Button(new(x+120,by,104,42),"Hasard",e.Shuffle); Button(new(x+230,by,104,42),"Quitter",()=>e.Close(false)); Button(new(x+340,by,184,42),go,()=>e.Close(true),true,ok,17); }
        else { Button(new(W-318,by,104,42),"Quitter",()=>e.Close(false)); Button(new(W-206,by,188,42),go,()=>e.Close(true),true,ok,17); }
        Cross();
    }
    void Drop(Vector2 p,Color c,float r) { DrawCircle(p+new Vector2(0,r*.25f),r,c,true,-1,true); DrawColoredPolygon(new[]{p+new Vector2(-r*.88f,-r*.1f),p+new Vector2(0,-r*1.75f),p+new Vector2(r*.88f,-r*.1f)},c); }

    // ---- Héritage : d’où vient ce petit, ce qu’il vaudra ---------------------------------
    void Heredity(Editor e)
    {
        var egg=e.Egg!; var h=e.Who; float H=Size.Y; var left=new Rect2(18,74,Size.X*.5f-226,H-92); Panel(left,Fade(Ink,.86f),18); float x=left.Position.X+16,w=left.Size.X-32,y=left.Position.Y+14;
        void Parent(string name,string note,Design d,Genes g,float old) { Panel(new(x,y,w,104),Fade(Slate,.7f),14); DrawTextureRect(Portrait(d,0,old),new(x+6,y+6,110,92),false); Say(new(x+124,y+26),name,16,Ice,0,true); Say(new(x+124,y+44),note,12,Soft); var list=g.Expressed.Where(id=>!Tree.Get(id).Flaw).ToList(); float ix=x+124,iy=y+54; foreach(var id in list.Take(14)) { if(ix>x+w-26) { ix=x+124; iy+=24; } Badge(new(ix+10,iy+10),id,10,Tones[(int)Tree.Get(id).Branch]); ix+=24; } if(list.Count==0) Say(new(x+124,y+68),"Aucune mutation exprimée",12,Soft); y+=112; }
        Parent(h.Name,$"Génération {h.Gene.Generation}, {(h.Elder>.4f?"âgé":"adulte")}",h.Plan,h.Gene,h.Elder); if(egg.With is {} b) Parent(b.Label,$"{b.Role}, confiance {b.Loyalty:0} %",b.Fig.Plan,b.Gene,0);
        else { Panel(new(x,y,w,egg.Water?40:58),Fade(Slate,.45f),14); var lines=Wrap(egg.Water?"Division : le petit reprend tous tes gènes.":egg.Draft?"Le second parent se choisira au nid. Il apportera la moitié des gènes.":"Sans partenaire, le petit est ta copie. Tes défauts cachés peuvent se réveiller.",13,w-24); for(int i=0;i<lines.Count;i++) Say(new(x+12,y+24+i*18),lines[i],13,Soft); y+=egg.Water?48:66; }
        // Transmission gène par gène.
        void Row(string title,IEnumerable<string> ids,Color c,string empty) { var list=ids.ToList(); if(list.Count==0 && empty=="") return; y+=16; if(y>left.End.Y-8) return; Say(new(x,y),title,13,c,0,true); if(list.Count==0) { Say(new(x+w,y),empty,12,Soft,2); y+=5; return; } y+=6; float ix=x; foreach(var id in list) { string n=Tree.Get(id).Name; float cw=Wide(n,12)+34; if(ix+cw>x+w) { ix=x; y+=26; } if(y+24>left.End.Y-4) return; var r=new Rect2(ix,y,cw,23); Panel(r,Hot(r)?new("1d5260"):Fade(c,.12f),11,Fade(c,.55f),1); Badge(new(ix+12,y+11.5f),id,9,c); Say(new(ix+25,y+16),n,12,Ice); string k=id; if(!Tree.Get(id).Flaw) zones.Add((r,()=>{ e.Focus=k; e.Show(1); })); ix+=cw+5; } y+=28; }
        var marks=egg.Chosen.Append(egg.Gift).Where(id=>id!=""); Row("Inscrites dans cet œuf",marks,Gold,egg.Draft?"":h.Awake>0||h.Rare?"aucune : page Évolution":"aucun éveil en réserve");
        Row("Reçues du partenaire",egg.Received.Where(id=>!Tree.Get(id).Flaw),Mint,""); Row("Perdues en route",egg.Lost.Where(id=>!Tree.Get(id).Flaw),Coral,""); Row("Portées en silence",egg.Gene.Copies.Keys.Where(id=>egg.Gene.Carries(id)&&!Tree.Get(id).Flaw),Violet,""); Row("Défauts exprimés",egg.Gene.Expressed.Where(id=>Tree.Get(id).Flaw),new("ff9a6b"),"");
        // Le petit face à son parent
        float rx=Size.X*.5f+208; var right=new Rect2(rx,74,Size.X-rx-18,H-150); Panel(right,Fade(Ink,.86f),18); float ry=right.Position.Y+28,rw=right.Size.X-32; rx+=16; Say(new(rx,ry),"Le petit, adulte",17,Ice,0,true); Say(new(rx+rw,ry),$"par rapport à {h.Name}",12,Soft,2);
        var mine=Hero.Forecast(h.Plan,h.Gene.Effect()); var his=Hero.Forecast(e.D,egg.Gene.Effect()); float step=Math.Min(30,(right.Size.Y-(e.CanProject?150:112))/mine.Length);
        for(int i=0;i<mine.Length;i++) { ry+=step; float gap=his[i].Value-mine[i].Value; bool same=Math.Abs(gap)<mine[i].Step*.5f,good=gap>0==mine[i].More; Say(new(rx,ry),mine[i].Name,14,same?Soft:Ice); Say(new(rx+rw,ry),his[i].Show(his[i].Value),14,same?Soft:good?Mint:Coral,2,true); if(!same) { Say(new(rx+rw-66,ry),mine[i].Show(mine[i].Value),12,Fade(Soft,.7f),2); Arrowlet(new(rx+rw-56,ry-5),gap>0,good?Mint:Coral); } }
        ry+=22; var loci=Genes.Loci.Select((n,i)=>(n,egg.Gene.Locus(i)-h.Gene.Locus(i))).Where(q=>Math.Abs(q.Item2)>.12f).Select(q=>$"{q.n} {(q.Item2>0?"+":"−")}").ToList(); foreach(var l in Wrap(loci.Count>0?"Tempérament : "+string.Join(", ",loci)+".":"Même tempérament que toi.",12,rw).Take(2)) { Say(new(rx,ry),l,12,Soft); ry+=16; }
        if(e.CanProject) { float bw=(rw-8)/2; Say(new(rx,right.End.Y-54),"Corps de départ",12,Soft); Choice(new(rx,right.End.Y-46,bw,32),"Hérité",!e.Projected,()=>e.Switch(false)); Choice(new(rx+bw+8,right.End.Y-46,bw,32),"Mon projet",e.Projected,()=>e.Switch(true)); }
        Say(new(Size.X/2,Size.Y-72),e.D.Name,20,Ice,1,true,true);
    }
    void Arrowlet(Vector2 p,bool up,Color c) { float k=up?-1:1; DrawColoredPolygon(new[]{p+new Vector2(-5,-3*k),p+new Vector2(5,-3*k),p+new Vector2(0,5*k)},c); }
    void Badge(Vector2 p,string trait,float r,Color c) { DrawCircle(p,r,Fade(c,.25f),true,-1,true); DrawTextureRect(Emblem(trait),new(p-Vector2.One*r*.95f,Vector2.One*r*1.9f),false); DrawArc(p,r,0,Mathf.Tau,24,c,1.4f,true); }
    void Choice(Rect2 r,string label,bool on,Action act) { Panel(r,on?new("15505a"):Hot(r)?new("1d5260"):Slate,12,on?Mint:null); Say(r.GetCenter()+new Vector2(0,5),label,14,on?Mint:Ice,1,on); if(!on) zones.Add((r,act)); }

    // ---- Évolution : l’arbre et sa fiche ----------------------------------------------------
    void Evolution(Editor e)
    {
        var egg=e.Egg!; float H=Size.Y; var area=new Rect2(14,70,Size.X-346,H-84); Panel(area,Fade(Ink,.94f),18); string look=DrawTree(new(area.Position+new Vector2(8,6),area.Size-new Vector2(16,12)),e.Who,egg,e.Focus,id=>e.Focus=id);
        var win=e.Window; Panel(win,new(0,0,0,0),18,Fade(Ice,.25f),2); Panel(new(win.Position.X,win.End.Y+4,win.Size.X,H-win.End.Y-72),Fade(Ink,.94f),18); DrawArc(win.GetCenter(),0,0,1,2,Ice); Say(new(win.GetCenter().X,win.End.Y-8),e.D.Name,14,Ice,1,true,true);
        var sheet=new Rect2(win.Position.X+16,win.End.Y+12,win.Size.X-32,H-win.End.Y-150); string shown=look!=""?look:egg.Chosen.FirstOrDefault()??""; TraitSheet(sheet,e.Who,egg,shown);
        if(e.Focus=="") return; var id=e.Focus; bool on=e.Marked(id); string no=on?"":egg.Refusal(id); bool gift=!on&&no!=""&&egg.Giftable(id)&&egg.Gift==""; var r=new Rect2(win.Position.X+14,H-122,win.Size.X-28,40);
        string label=on?egg.Draft?"Ne plus viser":"Retirer de l’œuf":gift?"Accorder le don du titan":egg.Draft?"Viser cette mutation":egg.Gene.Has(id)?"Renforcer (seconde copie)":"Inscrire dans l’œuf"; if(on||gift||no=="") Button(r,label,()=>e.Mutate(id),!on,true,16); else { Panel(r,Fade(Slate,.8f),14); var l=Wrap(no,13,r.Size.X-16); for(int i=0;i<Math.Min(2,l.Count);i++) Say(new(r.GetCenter().X,r.Position.Y+(l.Count>1?17:25)+i*15),l[i],13,Soft,1); }
    }

    // ---- Corps : palette, gabarit, couleurs -----------------------------------------------------
    void Sculpt(Editor e)
    {
        var mouse=pointer; Panel(e.Side,Fade(Ink,.86f),18);
        var pages=e.ForShip?new[]{"Coque","Vol","Outils"}:new[]{"Bouche","Sens","Nage","Pattes","Bras","Défense","Charme"};
        for(int i=0;i<pages.Length;i++) { var r=e.TabBox(i); bool on=e.Tab==i; Panel(r,on?Mint:r.HasPoint(mouse)?new("1c4a57"):new("12333f"),9); Say(r.GetCenter()+new Vector2(0,5),pages[i],14,on?Ink:Ice,1,on); }
        var list=e.Shown;
        for(int i=0;i<list.Count;i++)
        {
            var p=list[i]; var r=e.Slot(i); if(r.Position.Y>e.Side.End.Y-100 || r.Position.Y<e.Grid.Position.Y-30) continue;
            bool known=e.Can(p.Id),pay=p.Cost<=e.Left,hot=r.HasPoint(mouse)&&e.Grid.HasPoint(mouse)&&e.Held==null; int worn=e.D.Parts.Count(q=>q.Id==p.Id);
            Panel(r,hot?new("1d5260"):new("0f2f3b"),12,hot?Mint:worn>0?Fade(Mint,.35f):null,worn>0&&!hot?1:2);
            DrawTextureRect(PartIcon(p.Id),new(r.Position.X+8,r.Position.Y+2,115,76),false,known?pay?Colors.White:new(1,1,1,.5f):new(.62f,.66f,.72f,.5f)); if(worn>0) { DrawCircle(r.Position+new Vector2(15,15),9,Mint,true,-1,true); Say(r.Position+new Vector2(15,20),worn.ToString(),13,Ink,1,true); }
            Say(new(r.GetCenter().X,r.Position.Y+91),p.Name,13,known?Ice:Soft,1,true);
            if(known) Say(new(r.GetCenter().X,r.Position.Y+108),$"{p.Cost} ADN",12,pay?Mint:Coral,1,true); else { bool gene=Tree.PartSource.TryGetValue(p.Id,out var from); Say(new(r.GetCenter().X,r.Position.Y+108),gene?Tree.Get(from!).Name:"à trouver",Wide(gene?Tree.Get(from!).Name:"",12,true)>124?10:12,gene?Violet:Gold,1,true); Lock(r.Position+new Vector2(r.Size.X-14,14)); }
        }
        Panel(e.Right,Fade(Ink,.86f),18); var o=e.Right.Position; var s=e.D.Totals; var was=e.Parent.Totals; if(e.ForShip) { Say(o+new Vector2(16,32),$"{e.Left} ADN",24,e.Left>=0?Mint:Coral,0,true); Say(o+new Vector2(254,30),"disponibles",14,Soft,2); } else { Say(o+new Vector2(16,32),"Aptitudes",17,Ice,0,true); Say(o+new Vector2(254,31),"│ parent",12,Soft,2); }
        (string,float,float,float)[] rows=e.ForShip?new[]{("Poussée",s.Thrust,8f,-1f),("Maniabilité",s.Turn,8,-1),("Tir",s.Attack,8,-1),("Terraformation",s.Beam,8,-1),("Énergie",s.Tank,8,-1),("Blindage",s.Guard,8,-1),("Charme",s.Charm,8,-1)}
            :new[]{("Nage",s.Swim,9f,was.Swim),("Marche",s.Walk,9,was.Walk),("Attaque",s.Attack,9,was.Attack),("Défense",s.Guard,9,was.Guard),("Charme",s.Charm,9,was.Charm),("Perception",s.Sense,9,was.Sense),("Travail",s.Work,9,was.Work)};
        for(int i=0;i<rows.Length;i++) { float y=o.Y+62+i*22; var (n,v,max,old)=rows[i]; Say(new(o.X+16,y),n,14,Ice); Bar(new(o.X+128,y-9,96,8),v/max,old>=0&&v<old-.05f?Coral:old>=0&&v>old+.05f?Mint:new("7fc9c0")); if(old>=0) DrawRect(new(o.X+128+96*Math.Min(1,old/max)-1,y-12,2,14),Ice); Say(new(o.X+254,y),v.ToString("0.#"),14,Soft,2); }
        if(!e.ForShip) { string diet=s.Plant>0&&s.Meat>0?"Omnivore":s.Meat>0?"Carnivore":s.Plant>0?"Herbivore":"Sans bouche"; Say(new(o.X+16,o.Y+224),$"{diet}  ·  masse {e.D.Mass:0.0}  ·  {e.D.Parts.Count}/{Design.MaxParts} pièces",13,Soft); }
        string[] tints=e.ForShip?new[]{"Peau","Ventre","Motif"}:new[]{"Peau","Ventre","Motif","Signe"}; string[] now={e.D.Skin,e.D.Belly,e.D.Mark,e.D.Emblem};
        for(int i=0;i<tints.Length;i++) { var r=e.TintTab(i); bool on=e.Tint==i; Panel(r,on?new("1d5260"):new("12333f"),9,on?Mint:null); DrawCircle(r.Position+new Vector2(11,14),5,new Color(now[i]),true,-1,true); Say(r.Position+new Vector2(19,19),tints[i],e.ForShip?14:12,Ice,0,on); }
        for(int i=0;i<Editor.Palette.Length;i++) { var r=e.Swatch(i); string hex=Editor.Palette[i]; Panel(r,new Color(hex),9,now[e.Tint]==hex?Ice:r.HasPoint(mouse)?Mint:null,3); }
        for(int i=0;i<Design.Patterns.Length;i++) { var r=e.PatternBox(i); bool on=e.D.Pattern==i; Panel(r,on?Mint:r.HasPoint(mouse)?new("1c4a57"):new("12333f"),9); Say(r.GetCenter()+new Vector2(0,5),Design.Patterns[i],14,on?Ink:Ice,1,on); }
        if(o.Y+540<Size.Y) { var lines=Wrap(Advice(e,list,mouse),14,238); for(int i=0;i<Math.Min((int)((Size.Y-o.Y-510)/20),lines.Count);i++) Say(new(o.X+16,o.Y+494+i*20),lines[i],14,Soft); }
        Panel(e.NameBox,Fade(Ink,.84f),17,e.Typing?Mint:null); Say(e.NameBox.GetCenter()+new Vector2(0,6),e.Typing?e.Naming+(Godot.Time.GetTicksMsec()%800<400?"|":" "):e.D.Name,18,Ice,1,true);
        // Poignées de la colonne
        if(e.ShowBones) foreach(var (p,hot) in e.Bones()) { DrawCircle(p,hot?10:6.5f,Fade(Ink,.7f),true,-1,true); DrawCircle(p,hot?7:4.2f,hot?Gold:Ice,true,-1,true); }
        if(e.PickedAt is {} q) DrawArc(q,20,0,Mathf.Tau,40,Gold,2.5f,true);
        if(e.Floating) DrawTextureRect(PartIcon(e.Held!.Id),new(mouse-new Vector2(58,42),new(115,84)),false,new(1,1,1,.9f));
    }
    string Advice(Editor e,List<PartInfo> list,Vector2 m)
    {
        for(int i=0;i<list.Count;i++) if(e.Slot(i).HasPoint(m) && e.Grid.HasPoint(m)) return $"{list[i].Name} : {list[i].Effect}."+(e.Can(list[i].Id)?"":$" Comment l’obtenir ? {Design.HowTo(list[i].Id)}.");
        if(e.Held!=null) return "Molette : taille. Flèches : rotation. Lâche hors du corps pour retirer la pièce.";
        if(e.Picked!=null) return $"{Design.Info(e.Picked.Id).Name} : {Design.Info(e.Picked.Id).Effect}. Flèches ou molette pour ajuster, Suppr pour retirer.";
        if(e.BoneAt(m)>=0) return "Tire pour plier ou allonger le corps. Molette : épaisseur.";
        return "Glisse une pièce sur le corps. Tire les points blancs pour le modeler. Fais glisser le vide pour tourner.";
    }
}
