using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Continuum;

// Essais du plan 3.1 et 3.2 : premier hiver par trois voies, relève, vieillesse, sauvegardes, sac.
public partial class Probe
{
    static Snapshot Again(Snapshot s)=>JsonSerializer.Deserialize<Snapshot>(JsonSerializer.Serialize(s))!;
    void Empty() { for(int i=0;i<Me.Bag.Slots.Count;i++) Me.Bag.Slots[i]=null; }
    int Everything(Handling h)=>new[]{h.Hand,Me.cloth,Me.pouch,Me.light}.Concat(Me.Bag.Slots).Concat(h.Chest?.Slots??new()).Where(s=>s!=null).Sum(s=>s!.N)+G.Drops.Sum(d=>d.S.N);
    void Baggage()
    {
        Me.pouch=null; Me.cloth=null; Me.light=null; G.Drops.Clear(); Me.Refresh(); Empty(); var chest=Kit.Of(12); var h=new Handling(G,Me,chest); Cell B(int i)=>new(Me.Bag,i); Cell C(int i)=>new(chest,i);
        Me.Bag.Slots[0]=new(){Id="bois",N=7}; Me.Bag.Slots[1]=new(){Id="bois",N=4}; Me.Bag.Slots[2]=new(){Id="lance"}; int all=Everything(h);
        h.Take(B(0)); h.Take(C(0)); Check(h.Hand==null&&chest.Slots[0]?.N==7&&Me.Bag.Slots[0]==null,"sac : prendre et poser"); h.Split(C(0)); Check(h.Hand?.N==4&&chest.Slots[0]!.N==3,"sac : clic droit prend la moitié"); h.Split(B(0)); Check(Me.Bag.Slots[0]?.N==1&&h.Hand?.N==3,"sac : clic droit pose un seul objet"); h.Take(B(1)); Check(Me.Bag.Slots[1]!.N==7&&h.Hand==null,"sac : empiler");
        h.Take(B(1)); h.Take(B(2)); Check(h.Hand?.Id=="lance"&&Me.Bag.Slots[2]?.Id=="bois","sac : échanger"); h.Take(B(1)); h.Take(B(2)); h.Spread(new[]{C(4),C(5),C(6)},false); Check(chest.Slots[4]?.N==2&&chest.Slots[5]?.N==2&&chest.Slots[6]?.N==2&&h.Hand?.N==1,"sac : partager en glissant"); h.Take(B(3)); h.Gather(C(4)); Check(h.Hand?.N==8,"sac : double-clic rassemble"); h.Close();
        Check(h.Send(B(1))&&Me.Bag.Slots[1]==null&&chest.Count("lance")==1,"sac : Maj + clic vers le coffre"); Check(Everything(h)==all,$"sac : rien ne se crée ni ne se perd ({all} → {Everything(h)})");
        Me.Bag.Slots[1]??=new(){Id="sac"}; var solo=new Handling(G,Me,null); int at=Me.Bag.Slots.FindIndex(s=>s?.Id=="sac"); int room=Me.Bag.Slots.Count; Check(solo.Send(B(at))&&Me.pouch?.Id=="sac"&&Me.Bag.Slots.Count==room+7,"sac : enfiler un sac ouvre la réserve"); for(int i=0;i<Me.Bag.Slots.Count;i++) Me.Bag.Slots[i]??=new(){Id="os"}; Check(!solo.Take(new(null,1))&&Me.pouch!=null,"sac : impossible de retirer un sac plein"); Me.Bag.Slots[9]=new(){Id="torche"}; Check(solo.Swap(B(9),0)&&Me.Bag.Slots[0]?.Id=="torche","sac : chiffre vers la barre rapide"); int before=Me.Bag.Slots.Count(s=>s?.Id=="torche"); solo.Throw(B(0),true); Check(Me.Bag.Slots[0]==null&&G.Drops.Any(d=>d.S.Id=="torche")&&before==1,"sac : jeter"); solo.Sort(Me.Bag); Check(Me.Bag.Slots.Skip(9).TakeWhile(s=>s!=null).Count()==Me.Bag.Slots.Skip(9).Count(s=>s!=null),"sac : ranger la réserve");
        Me.pouch=null; Me.Refresh(); Empty(); G.Drops.ForEach(d=>d.Node.QueueFree()); G.Drops.Clear();
    }
    async Task<Beast> Heir(string name,float age,params string[] traits) { var g=Genes.Alone(Me.Gene,new(name.Length+7),++G.GeneId,true); foreach(var t in traits) g.Acquire(t); var plan=Me.Plan.Copy(); foreach(var t in traits) if(Tree.Get(t).Parts.Length>0&&!Tree.Get(t).Parts.Any(plan.Has)) Game.Graft(plan,Tree.Get(t).Parts[0]); var b=new Beast(G,G.Kin,1.6f,Me.P+new Vector3(G.F(-3,3),1,G.F(-3,3)),plan,g){Friend=Me,Own=true,Name=name,Age=age,Loyalty=90,Food=80}; G.Beasts.Add(b); await Wait(2); return b; }

    // ---- Succession (plan 3.2) ----------------------------------------------------------------------
    async Task Lineage()
    {
        G.Blind=true; handling=true; G.Begin(1); await Land(Biome.Forest); Bot=Me; G.Safe=true; G.Card=default; var nest=G.Raise("nid",Me.P+Me.Front*2,0); Me.Food=95; await Wait(5);
        // La créature vivante ne change jamais : tout passe par l’œuf
        Me.Ripe.Add("fourrure"); Me.Awake=1; var gene=JsonSerializer.Serialize(Me.Gene.Copies); var body=Me.Plan; await AtNest("Pondre seul"); Check(G.Now==Game.State.Edit&&G.Edit!.Egg is {Draft:false,With:null,Slots:1},"pondre ouvre le laboratoire");
        if(G.Edit is {} e) { Check(e.Egg!.Refusal("carapace")!="","une mutation jamais vécue reste fermée"); Check(e.Mutate("fourrure")&&e.D.Has("toison")&&!body.Has("toison"),"inscrire la fourrure fait pousser la toison du petit"); Check(!e.Egg.Toggle("sangchaud"),"un œuf solitaire ne porte qu’une mutation"); e.Mutate("fourrure"); Check(!e.D.Has("toison"),"la retirer emporte sa pièce"); e.Mutate("fourrure"); e.Close(true); }
        Check(G.Eggs.Count==1&&JsonSerializer.Serialize(Me.Gene.Copies)==gene&&Me.Plan==body&&!Me.Gene.Has("fourrure"),"celui qui pond n’a pas changé"); Check(Me.Awake==0&&Me.Closed.ContainsKey("sangfroid")&&Me.Closed.ContainsKey("photosynthese"),"le choix ferme ses contraires pour toute la lignée");
        G.Eggs[0].Time=1; for(int i=0;i<20&&!G.Offspring.Any();i++) await Wait(20); var kid=G.Offspring.First(); Check(kid.Gene.Has("fourrure")&&kid.M.Cold>10&&kid.Child,"le petit exprime la fourrure"); int id=kid.Gene.Id; G.Designate(Me,kid);
        Check(G.Successor(Me,true)==null,"un petit ne peut pas encore prendre le relais"); Me.Food=95; kid.Food=95; kid.Age=Beast.Youth-1; await Wait(120); Check(!kid.Child&&G.Raised&&G.Notes.Any(n=>n.Title.Contains("adulte")),"devenu adulte, un avis le signale");
        // Relais volontaire, puis reprise
        Me.Give("bois",5,1,true); Me.Give("lance",1,2,true); Me.Gene.Mastery["coureur"]=1; Me.Age=900; string old=Me.Name; int oldId=Me.Gene.Id; var bag=string.Join(" ",Me.Bag.Slots.Select(s=>s?.Id+s?.N)); kid.P=nest.P+new Vector3(1.5f,1,0); await AtNest("Passer le relais"); await Wait(10);
        Check(Me.Gene.Id==id&&Me.Gene.Has("fourrure")&&Me.Name==kid.Name,"relais : on devient l’héritier"); var elder=G.Pack.Find(b=>b.Gene.Id==oldId); Check(elder is {Own:true}&&elder.Name==old&&Math.Abs(elder.Age-900-Beast.Youth)<5,"relais : l’ancien rejoint la meute avec son âge"); Check(string.Join(" ",Me.Bag.Slots.Select(s=>s?.Id+s?.N))==bag,"relais : le sac passe de main en main"); Check(G.Passed&&G.Beasts.Count(b=>b.Gene.Id==id)==0,"relais : aucun double");
        var s=G.Capture(); G.Restore(Again(s)); Bot=Me; await Wait(3); Check(Me.Gene.Id==id&&G.Pack.Count(b=>b.Gene.Id==oldId)==1&&Me.Closed.ContainsKey("sangfroid")&&G.Passed&&string.Join(" ",Me.Bag.Slots.Select(s=>s?.Id+s?.N))==bag,"reprise : identifiants, gènes, voies et sac intacts");
        // Mort soudaine : l’héritier désigné d’abord, puis les autres, puis le dernier œuf
        foreach(var b in G.Beasts.ToList()) { b.Fig.Free(); G.Beasts.Remove(b); } var first=await Heir("Prime",400); var wanted=await Heir("Voulu",60); G.Designate(Me,wanted); G.Perish(Me,"Épreuve"); await Wait(3); Check(Me.Name=="Voulu","mort soudaine : l’héritier choisi passe avant un adulte"); G.Designate(Me,first); first.Hp=-1; await Wait(3); var spare=await Heir("Relève",300); G.Perish(Me,"Épreuve"); await Wait(3); Check(Me.Name=="Relève","héritier disparu : un autre descendant prend la suite");
        foreach(var b in G.Beasts.ToList()) { b.Fig.Free(); G.Beasts.Remove(b); } G.Clutchling(Me.P,Genes.Alone(Me.Gene,new(2),++G.GeneId),Me.Plan,60); G.Perish(Me,"Épreuve"); await Wait(3); Check(!Over&&G.Eggs.Count==0,"dernier œuf : il éclot et sauve la lignée");
        // Vieillir : la santé maximale baisse, le repos n’y change rien, et l’avis vient tôt
        G.Notes.Clear(); Me.Grown=1; Me.Hp=1; Me.Food=95; Me.Age=Me.Lifespan*.76f; await Wait(5); Check(G.Notes.Any(n=>n.Title.Contains("poils gris")),"vieillesse annoncée au trois quarts de la vie"); Me.Age=Me.Lifespan*1.15f; for(int i=0;i<10;i++) { Me.Food=95; await Wait(30); } Check(Me.Hp is >.4f and <.56f,$"vieillard bien nourri : santé plafonnée à {Me.Hp*100:0} %"); var after=await Heir("Suite",300); Me.Age=Me.Lifespan*1.3f; await Wait(10); Check(Me.Name=="Suite","mort de vieillesse, la suite est assurée");
        // Partie 3.0 : même contenu, sans héritier, sans étapes, version 3
        await Heir("Ancien",300); G.Tribal=false; var v3=Again(G.Capture()); v3.Version=3; v3.Raised=v3.Wintered=v3.Passed=v3.Tribal=false; v3.Heroes[0].Ripe=new(); v3.Heroes[0].Closed=new(); v3.Heroes[0].Refused=new(){"venin"}; v3.Heroes[0].Name=""; v3.Heroes[0].HeirId=0; string text=JsonSerializer.Serialize(v3); System.IO.File.WriteAllText(Game.SavePath+".essai3",text); Check(Game.Good(JsonSerializer.Deserialize<Snapshot>(text)),"une partie 3.0 est reconnue"); G.Restore(JsonSerializer.Deserialize<Snapshot>(text)!); Bot=Me; await Wait(5); Check(Me.HeirId==0&&G.Raised&&Me.Closed.ContainsKey("venin")&&G.Successor(Me)?.Name=="Ancien","partie 3.0 reprise : descendance trouvée, cartes refusées restées fermées");
        // Extinction
        foreach(var b in G.Beasts.ToList()) { b.Fig.Free(); G.Beasts.Remove(b); } G.Eggs.Clear(); G.Perish(Me,"Épreuve"); await Wait(3); Check(Over,"sans descendant ni œuf, la lignée s’éteint");
        // À deux : pas deux fois le même héritier
        G.Begin(2); Jump(); foreach(var h in G.Heroes) { h.Wear(Design.Wild(new(4),true,4,false)); h.P=G.Land.On(h.Index*4,-108)+Vector3.Up*2; h.Snap(); h.Hp=1; h.Food=90; } G.Safe=true; await Wait(10); var a=await Heir("Aîné",300); var c=await Heir("Cadet",300); G.Designate(G.Heroes[0],a); G.Designate(G.Heroes[1],a); Check(G.Heroes[1].HeirId==0,"à deux : un héritier déjà choisi est refusé"); G.Perish(G.Heroes[1],"Épreuve"); await Wait(3); Check(G.Heroes[1].Name=="Cadet","à deux : le second prend l’autre descendant"); G.Perish(G.Heroes[0],"Épreuve"); await Wait(3); Check(G.Heroes[0].Name=="Aîné"&&!Over,"à deux : le premier garde le sien");
    }

    // ---- Premier hiver (plan 3.1) ---------------------------------------------------------------------
    // Même île, fin d’automne, un nid, deux jeunes différents, peu de provisions. On reste près du feu, ou on suit les troupeaux.
    async Task Winter()
    {
        // Une île peut mal tourner : les prédateurs suivent aussi les troupeaux. Chaque voie doit réussir au moins une fois sur deux.
        int[] wins=new int[2],tries=new int[2];
        foreach(bool leave in new[]{false,true}) for(int seed=20;seed<=(OS.GetCmdlineUserArgs().Contains("--long")?22:20);seed++)
        {
            if(!leave && OS.GetCmdlineUserArgs().Contains("--partir")) continue; string way=(leave?"partir":"rester")+$", île {seed}"; mourned=false; G.Blind=true; handling=false; auto=true; exile=false; camp=default; keep.Clear(); G.Fresh(1,seed); G.Now=Game.State.Play; Bot=Me; await Land(Biome.Forest); Bot=Me; G.Card=default; G.Gentle=false;
            while(G.Season!=2||G.UntilWinter>Game.DayLength*.95f) G.Later(20); for(int i=0;i<5000;i++) { var q=G.Land.On(Bot.P.X+G.F(-90,90),Bot.P.Z+G.F(-90,90)); if(G.Hearth(q)==""&&Mild(q)&&G.Land.Where(q)==Biome.Forest) { camp=q; break; } } if(camp==default) camp=Me.P;
            Me.P=camp+Vector3.Up*2; Me.Snap(); G.Raise("nid",camp,0); G.Raise("feu",camp+new Vector3(6,0,2),0); var box=G.Raise("coffre",camp+new Vector3(-5,0,2),0); box.Store!.Put("baie",6); box.Store.Put("bois",6); Me.Give("hache",1,2,true); var one=await Heir("Pelage",90,"fourrure"); var two=await Heir("Coureur",90,"coureur"); G.Raised=false; Me.Food=80; await Wait(60);
            Check(G.Season==2,$"[{way}] fin d’automne, hiver dans {G.UntilWinter:0} s"); bool warned=false; float t=G.Time; var herd=G.Kinds.Where(k=>k.Herd&&k.Pop>1&&k.Home==Biome.Forest).First(); GD.Print($"      les {herd.D.Name} vont de {G.Land.Where(herd.Nest)} à {G.Land.Where(herd.Winter)}, {herd.Nest.DistanceTo(herd.Winter):0} m");
            if(!leave)
            {
                while(!G.Wintered&&!Over&&G.Time-t<2400) { warned|=G.Tips.Any(x=>x.Text=="Quartiers d’hiver"); await Care(); var fire=G.Sites.First(s=>s.Id=="feu"); if(G.Stocked(Bot,"bois")<6||Bot.Bag.Count("bois")<3) await Fetch(new[]{"bois"},6,60); if(fire.Fuel<150&&!Over) { await Reach(fire.P,2.2f,60); for(int i=0;i<3&&fire.Fuel<200&&Bot.Bag.Count("bois")>0;i++) await Tap(Act.Use); } if(G.Provisions<200&&!Over) { await Fetch(new[]{"baie","racine","champignon"},6,70); await Reach(box.P,2.2f,60); for(int k=0;k<Bot.Bag.Slots.Count;k++) if(Bot.Bag.Slots[k] is {} q&&Goods.Get(q.Id).Edible&&Goods.Get(q.Id).Food>6&&Bot.Food>55) { int left=box.Store!.Put(q); if(left==0) Bot.Bag.Slots[k]=null; else q.N=left; } } if(Bot.Food<50) foreach(var id in new[]{"baie","racine","champignon"}) if(box.Store!.Count(id)>0&&Flat(box.P)<9) { int n=Math.Min(3,box.Store.Count(id)); box.Store.Take(id,n); Bot.Give(id,n,1,true); } foreach(var b in G.Offspring.Where(b=>b.Food<40).ToList()) await Feast(b); if(Flat(camp)>14) await Reach(camp,5,80); await Wait(20); }
            }
            else
            {
                while(!G.Tips.Any(x=>x.Text=="Quartiers d’hiver")&&!Over&&G.Time-t<500) { await Care(); await Fetch(new[]{"baie","racine"},5,40); await Wait(10); } warned=G.Tips.Any(x=>x.Text=="Quartiers d’hiver"); exile=true; int prey=0,looks=0; var goal=G.Tips.Where(x=>x.Text=="Quartiers d’hiver").Select(x=>x.P).FirstOrDefault(herd.Winter); GD.Print($"      départ vers {G.Land.Where(goal)}, {Flat(goal):0} m");
                for(int leg=0;leg<90&&Flat(goal)>22&&!Over;leg++) { await Care(); await Reach(goal,18,12); looks++; if(G.Beasts.Any(b=>b.Friend==null&&!b.Kind.Hunter&&b.Kind.Land&&b.P.DistanceTo(Bot.P)<70)) prey++; } Check(Flat(goal)<40,$"[{way}] quartiers d’hiver atteints, proies visibles à {prey}/{Math.Max(1,looks)} étapes"); camp=G.Land.Lay(Bot.P); while(G.Season!=3&&!Over) { await Care(); if(Bot.Food<70) await Fetch(new[]{"baie","racine"},4,60); await Wait(60); } await Wait(300); foreach(var k in G.Kinds.Where(k=>k.Herd)) GD.Print($"      {k.D.Name} effectif {k.Pop:0.0}/{k.Cap:0.0}, territoire à {k.Den.DistanceTo(Bot.P):0} m en {G.Land.Where(k.Den)}, présents {string.Join(" ",G.Beasts.Where(b=>b.Kind==k&&b.Friend==null).Select(b=>$"{b.P.DistanceTo(Bot.P):0}m"))}, {G.Beasts.Count} bêtes en tout"); int herdNear=G.Beasts.Count(b=>b.Kind.Herd&&b.P.DistanceTo(Bot.P)<90); Check(herdNear>0,$"[{way}] {herdNear} bêtes du troupeau sur place, quartier à {G.Kinds.Where(k=>k.Herd).Min(k=>k.Den.DistanceTo(Bot.P)):0} m"); float mildest=G.Ambient(Bot.P,Bot);
                while(!G.Wintered&&!Over&&G.Time-t<2600) { await Care(); if(Bot.Food<75) await Fetch(new[]{"baie","racine","champignon"},4,60); foreach(var b in G.Offspring.Where(b=>b.Food<40).ToList()) await Feast(b); await Wait(60); }
            }
            Check(warned,$"[{way}] le départ des troupeaux a été annoncé"); bool held=!Over&&G.Wintered; tries[leave?1:0]++; if(held) wins[leave?1:0]++; GD.Print($"      [{way}] {(held?"l’hiver est passé":"la lignée n’a pas tenu l’hiver")}, vie {Bot.Hp:0.0}, faim {Bot.Food:0}, relèves {Me.Deaths}"); GD.Print($"      [{way}] descendance vivante : {string.Join(", ",G.Offspring.Select(b=>b.Name+(b.Child?" (petit)":"")))}"); foreach(var c in G.Chronicle.TakeLast(9)) GD.Print("          "+c); Clock(way);
        }
        for(int w=0;w<2;w++) if(tries[w]>0) Check(wins[w]*2>=tries[w],$"{(w==0?"rester":"partir")} : {wins[w]} hivers passés sur {tries[w]}");
    }
    bool exile;
}
