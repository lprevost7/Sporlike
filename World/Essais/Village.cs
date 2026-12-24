using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Continuum;

// Essai des métiers : chaque habitant doit produire quelque chose de visible sur l’île.
public partial class Probe
{
    async Task Trades()
    {
        G.Blind=true; G.Begin(1); auto=false; await Camp(2); G.Safe=true; var t=G.Home!; t.Focus=-1; int Down(int good)=>G.Land.Near(t.P,190).Count(p=>Town.Gives(p.Kind)==good); void Only(Job job,int n) { foreach(var f in t.People) f.Hire(Job.Gardien); foreach(var f in t.People.Take(n)) f.Hire(job); }
        void Bare() { foreach(var h in t.Houses.Where(h=>h.Kind is >=1 and <=5).ToList()) { h.Node.QueueFree(); t.Houses.Remove(h); } }
        // Sans atelier, tout vient de la nature.
        Bare(); for(int i=0;i<4;i++) t.Stock[i]=20;
        foreach(var (job,good) in new[]{(Job.Bucheron,1),(Job.Mineur,2),(Job.Cueilleur,0)})
        {
            Only(job,job==Job.Cueilleur?6:3); for(int i=0;i<4;i++) t.Stock[i]=20; if(job==Job.Mineur) t.Stock[3]=900; int had=t.Stock[good],left=Down(good); float start=G.Time; int least=left; for(int i=0;i<90;i++) { await Wait(60); least=Math.Min(least,Down(good)); if(job==Job.Cueilleur) had=Math.Min(had,t.Stock[0]); }
            Check(least<left && t.Stock[good]>had,$"{Folk.Jobs[(int)job]} : {left-least} ressources abattues en {G.Time-start:0} s, réserve {had} à {t.Stock[good]}");
        }
        t.Stock[3]=0; t.Stock[2]=20; Only(Job.Mineur,3); int ore=Down(3); int metal=0; for(int i=0;i<120&&t.Stock[3]==0;i++) await Wait(60); metal=t.Stock[3]; Check(metal>0||ore==0,$"Mineur : {metal} métal tiré des filons, {ore} filons à portée");
        // Bâtisseur
        t.Stock[1]=t.Stock[2]=400; Only(Job.Batisseur,2); House? site=null; for(int i=0;i<600&&site==null;i++) { var q=t.P+new Vector3(G.F(-30,30),0,G.F(-30,30)); if(t.Block(0,q)=="") site=t.Place(0,q,0); } for(int i=0;i<60&&site is {Ready:false};i++) await Wait(60); Check(site is {Ready:true},"Bâtisseur : une hutte montée sans aide"); int room=t.Room; Check(room>=4+t.Level+3,$"la hutte porte la place à {room} habitants");
        // Éclaireur
        Only(Job.Eclaireur,2); int Known()=>G.Explored.Count(x=>x); int seen=Known(),lore=t.Stock[4]; float away=0; for(int i=0;i<240;i++) { await Wait(60); away=Math.Max(away,t.People.Where(f=>f.Job==Job.Eclaireur).Select(f=>f.P.DistanceTo(t.P)).DefaultIfEmpty(0).Max()); }
        Check(Known()>seen+20,$"Éclaireur : {Known()-seen} cases de carte découvertes, jusqu’à {away:0} m du foyer"); Check(t.Stock[4]>lore,$"Éclaireur : retour au foyer, +{t.Stock[4]-lore} savoir, {G.Tips.Count} repères ({string.Join(", ",G.Tips.Select(x=>x.Text).Distinct().Take(6))})");
        // Gardien
        Only(Job.Gardien,6); await Wait(120); var k=G.Kinds.First(k=>k.Land&&k.Hunter&&!k.Titan); var b=new Beast(G,k,k.Base,G.Land.On(t.P.X+14,t.P.Z)+Vector3.Up); G.Beasts.Add(b); for(int i=0;i<60&&b.Alive;i++) await Wait(60); Check(!b.Alive||b.P.DistanceTo(t.P)>34,$"Gardien : {k.D.Name} repoussé, vie {b.Hp:0.0}"); Check(t.People.Count>=6,$"{t.People.Count} habitants encore debout");
        // Suivre et aider
        foreach(var f in t.People) f.Hire(Job.Libre); await Wait(10); var tree=G.Land.Near(t.P,120).Where(p=>p.Kind==PropKind.Tree&&!Terrain.Below(p.P)).OrderBy(p=>p.P.DistanceTo(t.P)).First(); Me.P=tree.P+new Vector3(0,1.5f,4); Me.V=Vector3.Zero; var team=t.People.Take(4).ToList(); foreach(var f in team) { f.P=Me.P+new Vector3(G.F(-3,3),0,G.F(1,3)); f.Order(Me); } int Round()=>G.Land.Near(tree.P,18).Count(p=>Town.Gives(p.Kind)==1); int wood=Round(); Me.Chop=PropKind.Tree; for(int i=0;i<25;i++) { Me.Chopped=G.Time; await Wait(60); } Check(Round()<wood,$"les habitants qui te suivent abattent avec toi : {wood-Round()} arbres sur {wood}"); foreach(var f in team) f.Order(null);
        // Libres : personne ne doit rester planté.
        Bare(); for(int i=0;i<4;i++) t.Stock[i]=20; int idle=0,all=0; for(int i=0;i<60;i++) { await Wait(60); idle+=t.People.Count(f=>f.Now==Folk.Task.Idle); all+=t.People.Count; } Check(idle<all*.2f,$"habitants libres : au repos {100f*idle/Math.Max(1,all):0} % du temps");
        // Sauvegarde
        foreach(var f in t.People) f.Hire(Job.Libre); t.Assign(Job.Bucheron,1); t.Assign(Job.Eclaireur,1); string names=string.Join(",",t.People.Select(f=>f.Name+f.Job)); var snap=System.Text.Json.JsonSerializer.Deserialize<Snapshot>(System.Text.Json.JsonSerializer.Serialize(G.Capture()))!; G.Restore(snap); await Wait(5); Check(string.Join(",",G.Home!.People.Select(f=>f.Name+f.Job))==names,"noms et métiers retrouvés après une reprise");
    }

    // Entrepôt et routes : l’effet se mesure en charges rendues, pas en texte.
    async Task Depots()
    {
        G.Blind=true; G.Begin(1); auto=false; await Camp(2); G.Safe=true; Bot=Me; var t=G.Home!; await Wait(600);
        Check(G.Roads.All.Count(r=>r.Home==t)>=t.Houses.Count-1,$"{G.Roads.All.Count(r=>r.Home==t)} routes pour {t.Houses.Count} bâtiments, {G.Roads.All.Count} avec les voisins"); int wet=0,all=0; foreach(var r in G.Roads.All) foreach(var p in r.Line) { all++; if(Terrain.Sea(p)>p.Y) wet++; } Check(wet<all*.03f,$"{wet} points sur {all} dans l’eau");
        foreach(var h in t.Houses.Where(h=>h.Kind is >=1 and <=5).ToList()) { h.Node.QueueFree(); t.Houses.Remove(h); } for(int i=0;i<4;i++) t.Stock[i]=20;
        int cap=t.Cap(1); t.Stock[1]=cap-2; Check(t.Store(1,9)==2&&t.Full(1),$"sans entrepôt, le bois plafonne à {cap}");
        // Un coin de forêt éloigné, avec puis sans avant-poste.
        G.Reveal(t.P,12); foreach(var f in t.People) f.Hire(Job.Gardien); Vector3 at=default; int most=0; for(int i=0;i<900;i++) { float a=G.F(0,Mathf.Tau),d=G.F(60,110); var q=G.Land.On(t.P.X+Mathf.Cos(a)*d,t.P.Z+Mathf.Sin(a)*d); t.Stock[1]=t.Stock[2]=60; if(t.Block(Town.Depot,q)!="") continue; int n=G.Land.Near(q,40).Count(p=>Town.Gives(p.Kind)==1); if(n>most) { most=n; at=q; } }
        Check(most>4,$"avant-poste possible à {at.DistanceTo(t.P):0} m, {most} arbres autour"); foreach(var p in G.Land.Near(t.P,58).Where(p=>Town.Gives(p.Kind)==1).ToList()) G.Land.Fell(p,float.MaxValue);
        async Task<float> Rate() { foreach(var f in t.People) f.Hire(Job.Gardien); foreach(var f in t.People.Take(4)) f.Hire(Job.Bucheron); int sum=0; t.Stock[1]=0; for(int i=0;i<150;i++) { await Wait(60); t.Stock[0]=40; sum+=t.Stock[1]; t.Stock[1]=0; } return sum/2.5f; }
        float before=await Rate(); var depot=t.Place(Town.Depot,at,0,1); await Wait(1800); var road=G.Roads.All.Find(r=>r.Site==depot); Check(road is {Ready:true},$"route de {road?.Length:0} m jusqu’à l’entrepôt, {road?.Length/Math.Max(1,at.DistanceTo(t.P)):0.00} fois la ligne droite"); float after=await Rate(); Check(after>before*1.3f,$"bois par minute : {before:0.0} sans entrepôt, {after:0.0} avec"); Check(t.Cap(1)==cap+60,$"réserve portée à {t.Cap(1)}");
        for(int i=0;i<4;i++) t.Stock[i]=100; await Wait(240); Check(depot.Fill>=2,$"étagères remplies au niveau {depot.Fill} sur 4");
        // Vitesse sur route
        var f0=t.People[0]; var mid=road!.Line[road.Line.Count/2]; Check(G.Roads.On(mid)>.3f && G.Roads.On(mid+new Vector3(30,0,30))<=.45f,$"marche plus rapide de {G.Roads.On(mid)*100:0} % sur la route"); var watch=System.Diagnostics.Stopwatch.StartNew(); int found=0; for(int i=0;i<20;i++) if(G.Roads.Find(t.P,G.Land.On(t.P.X+G.F(-200,200),t.P.Z+G.F(-200,200)),false)!=null) found++; Check(watch.Elapsed.TotalMilliseconds/20<12,$"chemin calculé en {watch.Elapsed.TotalMilliseconds/20:0.0} ms, {found}/20 trouvés");
        // Joueur
        Me.pouch=null; Empty(); Me.Bag.Slots[0]=new(){Id="bois",N=8}; t.Stock[1]=0; Me.P=at+new Vector3(0,1.5f,3.6f); Me.V=Vector3.Zero; await Wait(20); Check(Me.Prompt.Contains("entrepôt"),"à l’entrepôt : "+Me.Prompt); await Tap(Act.Use); await Wait(3); Check(t.Stock[1]>=8 && Me.Bag.Slots[0]==null,"bois du joueur déposé à l’entrepôt"); t.Stock[1]=t.Cap(1)-3; Me.Bag.Slots[0]=new(){Id="bois",N=8}; await Wait(3); await Tap(Act.Use); await Wait(3); Check(Me.Bag.Slots[0]?.N==5,$"le surplus reste dans le sac : {Me.Bag.Slots[0]?.N}");
        // Route marchande
        var ally=G.Towns.Where(x=>!x.Mine).OrderBy(x=>x.P.DistanceTo(t.P)).First(); ally.Rally(Me); await Wait(60); var trade=G.Roads.All.Find(r=>r.Ally==ally); Check(trade!=null,$"route marchande vers {ally.Name}, {trade?.Length:0} m"); for(int i=0;i<200&&trade is {Ready:false};i++) await Wait(60); int load=0; for(int i=0;i<4;i++) t.Stock[i]=20; for(int i=0;i<240&&load<7;i++) { await Wait(60); load=ally.People.Where(f=>f.Now==Folk.Task.Trade).Select(f=>f.Load).DefaultIfEmpty(0).Max(); } Check(load==7,$"caravane chargée de {load}");
        int roads=G.Roads.All.Count(r=>r.Site==null||r.Home.Houses.Contains(r.Site)); G.Restore(System.Text.Json.JsonSerializer.Deserialize<Snapshot>(System.Text.Json.JsonSerializer.Serialize(G.Capture()))!); await Wait(400); Check(G.Home!.Stores==1&&G.Roads.All.Count>=roads-1&&G.Roads.All.All(r=>r.Ready||r.Ally!=null),$"reprise : {G.Home.Stores} entrepôt, {G.Roads.All.Count} routes sur {roads}");
    }
}
