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
}
