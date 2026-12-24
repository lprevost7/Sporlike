using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

internal sealed class Egg { public Vector3 P; public Genes Gene=null!; public Design Plan=null!; public float Time,Full,Hp=1; public Node3D Node=null!; }
internal sealed class Note { public string Title="",Text="",Icon=""; public Color Tint; public float Time,Full; public Hero? For; }

// L’œuf avant la ponte. Le laboratoire le façonne ; la créature vivante, elle, ne change jamais.
internal sealed class Embryo
{
    readonly Game G;
    public readonly Hero By; public readonly Beast? With; public readonly Site? Nest;
    public readonly bool Water,Draft;            // division dans l’eau, ou simple projet sans ponte
    public readonly Genes Origin; public Genes Gene=null!;
    public readonly Design Heritage;             // corps hérité, avant retouche
    public readonly List<string> Chosen=new();   // mutations inscrites dans cet œuf
    public string Gift="";                       // mutation enfouie offerte par un cœur de titan
    public int Slots=>Water||Draft||With==null?1:2;
    public Embryo(Game g,Hero h,Beast? with,Site? nest,bool draft)
    {
        G=g; By=h; With=with; Nest=nest; Draft=draft; Water=g.Phase<2&&!draft;
        // Même couple, même portée : rouvrir le laboratoire ne relance pas les dés.
        var r=new Random(HashCode.Combine(g.Land.Seed,h.Gene.Id,with?.Gene.Id??0,g.Children)); int id=g.GeneId+1;
        Origin=draft?h.Gene.Clone():with!=null?Genes.Cross(h.Gene,with.Gene,r,id,h.Lived):Genes.Alone(h.Gene,r,id,Water); if(draft) Origin.Mastery.Clear();
        Heritage=with!=null?g.Blend(h.Plan,with.Fig.Plan,Origin,r):h.Plan.Copy(); Heritage.Name=h.Plan.Name; Update(); Trim(Heritage);
        if(h.Aim!="" && !draft) Toggle(h.Aim); else if(draft && h.Aim!="") { Chosen.Add(h.Aim); Update(); }
    }
    void Update() { Gene=Origin.Clone(); if(Gift!="") { foreach(var n in Tree.Get(Gift).Needs) if(!Gene.Has(n)) Gene.Acquire(n); Gene.Acquire(Gift); } foreach(var id in Chosen) Gene.Acquire(id); }
    // Ce que l’œuf a reçu, ce qu’il porte en silence, ce qu’il a perdu en route.
    public IEnumerable<string> Received=>Origin.Expressed.Where(id=>!By.Gene.Has(id));
    public IEnumerable<string> Lost=>By.Gene.Expressed.Where(id=>!Gene.Has(id));
    // Une pièce pousse si la lignée la connaît, ou si le gène qui la donne s’exprime chez ce petit.
    public bool Grows(string part)=>G.Known.Contains(part) || Tree.PartSource.TryGetValue(part,out var t) && Gene.Has(t);
    public void Trim(Design d)
    {
        foreach(var p in d.Parts.Where(p=>!Grows(p.Id)).ToList()) { d.Parts.Remove(p); var g=Design.Info(p.Id).Group; if(g is Group.Mouth or Group.Eye or Group.Leg && !d.Parts.Any(q=>Design.Info(q.Id).Group==g)) { string plain=g==Group.Mouth?(G.Known.Contains("machoire")?"machoire":"trompe"):g==Group.Eye?"oeil":"patte"; if(G.Known.Contains(plain)) { var q=p.Copy(); q.Id=plain; d.Parts.Add(q); } } }
    }
    int Spent=>Chosen.Count;
    public int Awake=>By.Awake-(Draft?0:Spent);
    // Pourquoi cette mutation ne peut pas entrer dans l’œuf. Vide : elle le peut.
    public string Refusal(string id)
    {
        var t=Tree.Get(id); if(t.Flaw) return "Un défaut ne se choisit pas";
        if(By.Closed.TryGetValue(id,out var why)) return why==""?"Voie fermée pour cette lignée":$"Voie fermée par {why}";
        if(Gene.Has(id) && Gene.Copies[id]==3) return "Déjà inscrite en double";
        if(!Gene.Has(id) && Gene.Obstacle(t) is {Length:>0} no) return no;
        if(Draft) return "";
        if(!Gene.Has(id) && !Gene.Carries(id) && !By.Ripe.Contains(id)) return $"Pas encore vécue : {string.Join(" et ",t.From.Select(d=>Tree.Drives[(int)d]))}";
        if(Spent>=Slots) return Slots==1?"Cet œuf ne porte qu’une mutation":"Cet œuf porte déjà deux mutations";
        return Awake<=0?"Aucun éveil en réserve":"";
    }
    public bool Giftable(string id) { var t=Tree.Get(id); return By.Rare && !Draft && !t.Flaw && (t.Hidden||t.Recessive) && !Origin.Has(id) && !By.Closed.ContainsKey(id) && Origin.Bars(t)==""; }
    public bool Toggle(string id)
    {
        if(Gift==id) Gift="";
        else if(Chosen.Remove(id)) { Update(); foreach(var c in Chosen.ToArray()) if(Tree.Get(c).Needs.Any(n=>!Gene.Has(n))) Chosen.Remove(c); }
        else { if(Draft) Chosen.Clear(); Update(); if(Refusal(id)=="") Chosen.Add(id); else if(Gift=="" && Giftable(id)) Gift=id; else return false; }
        Update(); return true;
    }
}

// Reproduction, hérédité, succession : une créature ne change pas, sa descendance si.
public partial class Game
{
    internal Species Kin=null!; internal int GeneId=1,Clutch=3; const int Feast=9;
    float brood;
    internal bool Raised,Wintered,Passed;   // les trois étapes de la première lignée
    internal bool Tribal;                   // le joueur a décidé de préparer une tribu
    internal readonly List<Note> Notes=new(); internal readonly List<string> Chronicle=new();
    internal IEnumerable<Beast> Offspring=>Beasts.Where(b=>b.Own&&b.Alive&&b.Friend!=null);
    internal void Notify(string title,string text,string icon,Color tint,Hero? who=null,float time=7) { if(Notes.Count>3) Notes.RemoveAt(0); Notes.Add(new(){Title=title,Text=text,Icon=icon,Tint=tint,For=who,Time=time,Full=time}); }
    void Log(string text) { Chronicle.Add($"Jour {Day} · {text}"); if(Chronicle.Count>60) Chronicle.RemoveAt(0); }

    // ---- Éveils : la vie rend des mutations possibles ------------------------------
    internal static float Ripeness(Hero h,Trait t)=>t.From.Length==0?0:h.Ripe.Contains(t.Id)?1:Math.Min(1,t.From.Average(d=>h.Lived[(int)d])/t.Need);
    // « du froid », « des prédateurs », « de la course ».
    internal static string Of(Drive d) { string s=Tree.Drives[(int)d]; return s.StartsWith("le ")?"du "+s[3..]:s.StartsWith("les ")?"des "+s[4..]:"de "+s; }
    float sprout;
    void Ripen(float dt)
    {
        sprout-=dt; if(sprout>0 || Phase>=5) return; sprout=1.5f;
        foreach(var h in Heroes)
        {
            if(h.Gone) continue;
            if(h.Stir>=1 && h.Awake<3) { h.Stir=0; h.Awake++; Sound.Play("grow",.8f,2); Notify("Un éveil de mutation",h.Awake>=3?"Réserve pleine : ta prochaine ponte peut en porter.":$"{h.Awake} en réserve. Il servira à ta prochaine ponte.","oeuf",new("c79bff"),h); }
            // Une découverte à la fois, la plus vécue d’abord.
            var t=Tree.All.Where(t=>!t.Flaw&&!h.Ripe.Contains(t.Id)&&!h.Closed.ContainsKey(t.Id)&&!h.Gene.Has(t.Id)&&h.Gene.Obstacle(t)==""&&(Ripeness(h,t)>=1||Tribal&&(t.Id=="doigts"&&Day>=3||t.Id=="cerveau"&&Day>=4))).OrderByDescending(t=>t.From.Average(d=>h.Lived[(int)d])/t.Need).FirstOrDefault();
            if(t!=null) { Sprout(h,t); sprout=9; }
        }
    }
    internal void Sprout(Hero h,Trait t,bool quiet=false)
    {
        if(!h.Ripe.Add(t.Id) || quiet) return; Sound.Play("found",1.2f,-3);
        Notify($"Évolution possible : {t.Name}",$"Née {string.Join(" et ",t.From.Select(Of))}. À inscrire dans un œuf ({h.Pad.Name(Act.Evolve)}).",t.Id,new("9ff0c8"),h);
        if(h.Aim==t.Id) Announce($"{t.Name} est à ta portée","La mutation que tu visais peut entrer dans le prochain œuf.",3.6f);
    }

    // ---- Ponte ------------------------------------------------------------------------
    Beast? Mate(Hero h,Site nest)=>Beasts.Where(b=>b.Friend!=null&&!b.Child&&b.P.DistanceTo(nest.P)<9&&b.Hp>.3f).OrderByDescending(b=>(Barrier(h,b)==""?200:0)+b.Loyalty).FirstOrDefault();
    internal string Barrier(Hero h,Beast? b)
    {
        if(h.Gene.Has("sterile")||b?.Gene.Has("sterile")==true) return "stérile";
        if(b!=null && !b.Own && !Affine.Contains(b.Kind.Clan)) return "espèce trop éloignée, il faut un croisement intermédiaire";
        if(b!=null && b.Loyalty<60) return $"pas assez de confiance ({b.Loyalty:0}/60)";
        if(h.Grown<1) return "tu es trop jeune"; if(brood>0) return $"ton corps se repose encore {brood:0} s"; int need=b==null?65:45; if(h.Food<need) return $"tu as trop faim ({h.Food:0}/{need})"; if(b?.Food<30) return "a trop faim";
        if(Offspring.Count(x=>x.Child)+Eggs.Count>=4) return "trop de petits à nourrir déjà";
        return "";
    }
    // Le menu du nid : tout ce qui touche à la lignée se décide ici.
    internal List<(string Label,string Note,bool On,Action Do)> NestChoices(Hero h)
    {
        var list=new List<(string,string,bool,Action)>(); var nest=h.Lair!; var mate=Mate(h,nest);
        if(mate!=null) { string no=Barrier(h,mate); list.Add(($"Pondre avec {mate.Label}",no==""?"Sang neuf, deux mutations":no,no=="",()=>OpenLab(h,new(this,h,mate,nest,false)))); } else list.Add(("Pondre à deux","Amène un compagnon de confiance au nid",false,()=>{}));
        { string no=Barrier(h,null); list.Add(("Pondre seul",no==""?"Copie fragile, une mutation":no,no=="",()=>OpenLab(h,new(this,h,null,nest,false)))); }
        var heir=Successor(h,true); { string no=heir==null?"Il faut un descendant adulte près du nid":h.LastHurt<4||Threat(h)!=null?"Trop dangereux":""; list.Add((heir!=null?$"Passer le relais à {heir.Name}":"Passer le relais",no==""?"Tu deviens lui, et restes à ses côtés":no,no=="",()=>Handover(h,heir!))); }
        list.Add(("Dormir",$"Fatigue {h.Fatigue:0} %",true,h.Sleep)); return list;
    }
    // Hors du nid, le laboratoire sert à préparer un projet. Dans l’eau, il suffit d’avoir assez mangé.
    internal void Conceive(Hero h)
    {
        if(h.LastHurt<2 || Phase>=2&&Threat(h)!=null) { h.Say("Trop dangereux pour l’instant. Éloigne-toi.",2); return; }
        if(Phase<2 && h.Grown<1) { h.Say("Tu viens de naître. Grandis un peu.",2); return; }
        OpenLab(h,new(this,h,null,null,Phase>=2||h.Fed<Feast));
    }
    void Deliver(Embryo e,Design body)
    {
        var h=e.By; if(e.Draft) { h.Project=body.Copy(); h.Aim=e.Chosen.FirstOrDefault()??""; h.Say(Phase<2?$"Projet noté. Mange encore ({h.Fed}/{Feast}) pour pouvoir pondre.":"Projet noté. Il servira à ta prochaine ponte, au nid.",4); return; }
        GeneId=Math.Max(GeneId+1,e.Gene.Id); var marks=e.Chosen.Append(e.Gift).Where(id=>id!="").ToList(); h.Awake-=e.Chosen.Count; if(e.Gift!="") h.Rare=false;
        foreach(var id in marks)
        {
            // Un choix délibéré engage la lignée : ses contraires se ferment pour toujours.
            var t=Tree.Get(id); foreach(var x in Tree.Shuts(id)) if(!h.Closed.ContainsKey(x)) h.Closed[x]=t.Name; foreach(var d in t.From) h.Lived[(int)d]*=.5f; Codex.Traits.Add(id); if(h.Aim==id) h.Aim=""; Log($"{h.Name} inscrit « {t.Name} » dans un œuf");
        }
        foreach(var s in e.Gene.Synergies.Where(s=>marks.Contains(s.A)||marks.Contains(s.B))) Codex.Synergies.Add(s.Name); h.Project=null; Codex.Save();
        if(e.Water) { Divide(h,e.Gene,body); return; }
        var nest=e.Nest!.P; h.Food-=e.With!=null?26:45; if(e.With is {} mate) { mate.Food-=20; mate.Loyalty=Math.Min(100,mate.Loyalty+8); if(!mate.Own) { int c=mate.Kind.Clan; Affine.Add(c); Affine.Add(c%4+1); } } else h.Fatigue=Math.Min(100,h.Fatigue+25);
        brood=Season==0?75:120; h.Live(Drive.Social,e.With!=null?8:1); bool kin=e.With!=null&&Genes.Kin(h.Gene,e.With.Gene);
        Clutchling(nest+new Vector3(F(-.4f,.4f),.25f,F(-.4f,.4f)),e.Gene,body,75);
        if(h.Gene.Has("fertile")||e.With?.Gene.Has("fertile")==true) { var twin=e.With!=null?Genes.Cross(h.Gene,e.With.Gene,R,++GeneId,h.Lived):Genes.Alone(h.Gene,R,++GeneId); foreach(var id in marks) if(!twin.Has(id)&&twin.Obstacle(Tree.Get(id))=="") twin.Acquire(id); Clutchling(nest+new Vector3(F(-.4f,.4f),.25f,F(-.4f,.4f)),twin,e.With!=null?Blend(h.Plan,e.With.Fig.Plan,twin,R):body.Copy(),82); }
        Fx.Burst(nest+Vector3.Up,new("ffb0cf"),24,.12f,3,1.4f,1); Sound.Play("found",.9f,2); Legacy[1]+=2;
        h.Say(kin?"Un œuf… mais vos sangs sont trop proches, gare aux défauts.":"Un œuf ! Garde-le au chaud et protège-le.",4);
    }
    // Dans l’eau, pondre et éclore ne prennent qu’un instant : le parent s’éloigne, on devient le petit.
    void Divide(Hero h,Genes gene,Design body)
    {
        var past=new Species{Id=901,D=h.Plan,Base=h.Size,Gene=h.Gene,Clan=9}; Beasts.Add(new(this,past,h.Size,h.P,h.Plan,h.Gene){Backdrop=true,Heading=h.Heading+2.4f});
        Children++; h.Fed=0; h.Reborn(body,gene,h.P+h.Front*h.Size*.9f,.55f,true); Nest=h.P; Grace=Math.Max(Grace,5); Kin.D=Heroes[0].Plan; Codex.BestGeneration=Math.Max(Codex.BestGeneration,gene.Generation);
        Fx.Burst(h.P,new("fff4d8"),30,Size*.08f,Size*3.5f,1.2f); Sound.Play("found",.9f); Announce($"Génération {gene.Generation}",$"Un nouveau {body.Name} prend le large. Son parent s’éloigne.",3);
    }
    internal Egg Clutchling(Vector3 p,Genes g,Design d,float time)
    {
        Figure.Prepare(d); var draft=new Draft{Tint=Draft.Flat(d.Skin)}; draft.Ball(Vector3.Up*.36f,new(.3f,.4f,.3f),18); draft.Tint=Draft.Flat(d.Mark); for(int i=0;i<9;i++) { float a=i*2.4f,y=.14f+.055f*i,r=.3f*Mathf.Sqrt(Math.Max(0,1-(y-.36f)*(y-.36f)/.16f)); draft.Ball(new(Mathf.Cos(a)*r*.93f,y,Mathf.Sin(a)*r*.93f),Vector3.One*(.045f+.02f*(i%3)),8); }
        var m=Terrain.Material("solid"); m.SetShaderParameter("top",1000f); var e=new Egg{P=p,Gene=g,Plan=d,Time=time,Full=time,Node=new MeshInstance3D{Mesh=draft.Mesh(),MaterialOverride=m,Position=p}}; AddChild(e.Node); Eggs.Add(e); return e;
    }
    void Incubate(float dt)
    {
        brood-=dt;
        for(int i=Eggs.Count-1;i>=0;i--)
        {
            var e=Eggs[i]; float t=Ambient(e.P,null); bool warm=t is >8 and <38 || FireNear(e.P,7) || Heroes.Any(h=>!h.Gone&&h.P.DistanceTo(e.P)<3.5f) || Beasts.Any(b=>b.Friend!=null&&!b.Child&&b.P.DistanceTo(e.P)<3.5f);
            if(warm) e.Time-=dt; else { e.Hp-=dt*.007f; if(R.Next(300)==0) Whisper("Un œuf prend froid."); }
            e.Node.Rotation=new(0,0,e.Time<9?.12f*Mathf.Sin(Time*16):0);
            if(e.Hp<=0) { Whisper("Un œuf est perdu."); Fx.Burst(e.P,new("fff0d0"),12,.08f,2); e.Node.QueueFree(); Eggs.RemoveAt(i); continue; }
            if(e.Time>0) continue;
            e.Node.QueueFree(); Eggs.RemoveAt(i); Hatchling(e);
        }
    }
    Beast Hatchling(Egg e)
    {
        var b=new Beast(this,Kin,Stages[2].To*.94f*Math.Clamp(1+e.Gene.Effect().Size,.6f,1.6f),e.P+Vector3.Up*.4f,e.Plan,e.Gene){Friend=Heroes.Find(h=>!h.Gone)??Heroes[0],Own=true,Age=0,Loyalty=82,Food=70,Name=Christen(),Post=e.P}; b.Fig.Bloom=0;
        Beasts.Add(b); Children++; Codex.BestGeneration=Math.Max(Codex.BestGeneration,e.Gene.Generation); Fx.Burst(e.P+Vector3.Up*.4f,new("fff4d8"),26,.09f,2.6f,1.2f); Sound.Play("found",1.3f,2); Log($"Naissance de {b.Name}, génération {e.Gene.Generation}");
        var news=e.Gene.Expressed.Where(id=>!Tree.Get(id).Flaw&&!Heroes.Any(h=>h.Gene.Has(id))).Select(id=>Tree.Get(id).Name).ToList(); var bad=e.Gene.Expressed.Where(id=>Tree.Get(id).Flaw).Select(id=>Tree.Get(id).Name).ToList();
        Announce($"{b.Name} est né",news.Count>0?$"Il exprime {string.Join(", ",news)}, que tu n’as pas.":bad.Count>0?$"Un défaut est apparu : {string.Join(", ",bad)}.":$"Génération {e.Gene.Generation}. Il deviendra adulte s’il survit.",4); foreach(var id in e.Gene.Expressed) Codex.Traits.Add(id);
        return b;
    }
    internal string Christen() { string[] a={"Ari","Bo","Cen","Dru","Eska","Fen","Gru","Hal","Ivo","Jor","Kel","Lou","Mir","Nok","Osk","Pim","Rha","Sol","Tek","Uma","Vey","Yun","Zed"},b={"","a","in","o","ek","is","ou","ar"}; for(int i=0;i<20;i++) { string n=a[R.Next(a.Length)]+b[R.Next(b.Length)]; if(!Beasts.Any(x=>x.Name==n)&&!Heroes.Any(h=>h.Name==n)) return n; } return "Petit"; }
    // Le corps de l’enfant mélange réellement ceux des parents.
    internal Design Blend(Design a,Design b,Genes g,Random r)
    {
        float F(float x,float y)=>x+(y-x)*r.NextSingle(); if(r.Next(2)==0) (a,b)=(b,a);
        var d=a.Copy(); d.Name=Heroes[0].Plan.Name; if(r.Next(2)==0) d.Skin=b.Skin; if(r.Next(2)==0) d.Mark=b.Mark; if(r.Next(2)==0) d.Belly=b.Belly; if(r.Next(2)==0) d.Pattern=b.Pattern; d.Emblem=Heroes[0].Plan.Emblem;
        if(b.Spine.Count==d.Spine.Count) for(int i=0;i<d.Spine.Count;i++) { float k=F(.1f,.6f); d.Spine[i].R=Mathf.Lerp(d.Spine[i].R,b.Spine[i].R,k); d.Spine[i].Y=Mathf.Lerp(d.Spine[i].Y,b.Spine[i].Y,k); d.Spine[i].Z=Mathf.Lerp(d.Spine[i].Z,b.Spine[i].Z,k); }
        foreach(var group in new[]{Group.Arm,Group.Guard,Group.Charm,Group.Eye})
        {
            var theirs=b.Parts.Where(p=>Design.Info(p.Id).Group==group).Select(p=>p.Copy()).ToList(); var ours=d.Parts.Where(p=>Design.Info(p.Id).Group==group).ToList();
            if(theirs.Count==0) continue;
            if(ours.Count==0) { if(r.Next(3)>0) d.Parts.AddRange(theirs.Take(Design.MaxParts-d.Parts.Count)); } else if(r.Next(5)<2) { foreach(var p in ours) d.Parts.Remove(p); d.Parts.AddRange(theirs); }
        }
        foreach(var id in g.Expressed) if(Tree.Get(id).Parts.Length>0 && !Tree.Get(id).Parts.Any(d.Has) && d.Parts.Count<Design.MaxParts) Graft(d,Tree.Get(id).Parts[0]);
        foreach(var p in d.Parts) p.Scale=Mathf.Clamp(p.Scale*F(.9f,1.1f),.5f,2);
        if(!d.HasLegs) Graft(d,"patte"); while(d.Parts.Count>Design.MaxParts) d.Parts.RemoveAt(d.Parts.Count-1);
        return d;
    }
    // Greffe une pièce à sa place naturelle quand une mutation la fait pousser.
    internal static void Graft(Design d,string id)
    {
        var g=Design.Info(id).Group; var (u,a,k)=id switch { "toison"=>(.4f,0,1.4f),"glande"=>(.3f,Mathf.Pi,1.1f),"dard" or "balancier" or "massue" or "caudale"=>(1f,0f,1f),"plaque"=>(.5f,0f,1.1f),"epine"=>(.45f,.5f,1.2f),"corne"=>(.17f,.5f,.9f),"prisme"=>(.45f,0f,1.2f),"oreille"=>(.18f,.55f,1f),"antenne"=>(.13f,.4f,1f),"lanterne"=>(.15f,0f,.9f),"ouies"=>(.33f,1.6f,1f),"nageoire"=>(.5f,1.9f,1f),"voile"=>(.5f,0f,1f),"aile" or "voilure"=>(.42f,.75f,1f),"plume"=>(.2f,0f,1f),"crete"=>(.36f,0f,.9f),"feuilles"=>(.55f,0f,1.2f),"patte"=>(.4f,2.1f,1f),_=>g==Group.Arm?(.36f,2f,.85f):g==Group.Leg?(.6f,2.1f,1f):(.4f,1.2f,1f) };
        if(g==Group.Mouth) { var m=d.Parts.Find(p=>Design.Info(p.Id).Group==g); if(m!=null) { m.Id=id; return; } u=0; a=0; }
        if(g==Group.Eye && id is "oeilnuit" or "felin") { var e=d.Parts.Find(p=>p.Id is "oeil" or "felin" or "pedoncule"); if(e!=null) { e.Id=id; return; } u=.24f; a=.95f; }
        if(g==Group.Leg) { var legs=d.Parts.Where(p=>Design.Info(p.Id).Group==g).ToList(); if(legs.Count>0) { foreach(var l in legs) l.Id=id; return; } }
        if(g==Group.Arm && id is not ("aile" or "voilure")) { var old=d.Parts.Find(p=>p.Id is "pince" or "main" or "griffe" or "pelle" or "mainhabile"); if(old!=null) { old.Id=id; return; } }
        if(id=="voilure") { var old=d.Parts.Find(p=>p.Id=="aile"); if(old!=null) { old.Id=id; return; } }
        if(u>=1) d.Parts.RemoveAll(p=>p.U>.96f);
        if(d.Parts.Count<Design.MaxParts) d.Parts.Add(new(){Id=id,U=u,Angle=a,Scale=k});
        if(id=="patte") d.Parts.Add(new(){Id=id,U=.7f,Angle=a,Scale=k});
    }

    // ---- Relève ----------------------------------------------------------------------------------
    // L’héritier désigné passe avant tous les autres. À deux joueurs, on ne prend pas celui de l’autre tant qu’il reste un choix.
    internal Beast? Successor(Hero h,bool near=false)
    {
        var claimed=Heroes.Where(x=>x!=h&&x.HeirId!=0).Select(x=>x.HeirId).ToHashSet();
        return Offspring.Where(b=>!near||!b.Child&&b.P.DistanceTo(h.P)<13).OrderByDescending(b=>(b.Gene.Id==h.HeirId?1000:0)-(claimed.Contains(b.Gene.Id)?500:0)+(b.Child?0:150)-(b.Fading?120:0)+b.Loyalty).FirstOrDefault();
    }
    internal void Designate(Hero h,Beast b)
    {
        if(Heroes.Any(x=>x!=h&&x.HeirId==b.Gene.Id)) { h.Say($"{b.Name} est déjà l’héritier de l’autre joueur.",3); Sound.Play("bad"); return; }
        h.HeirId=h.HeirId==b.Gene.Id?0:b.Gene.Id; Sound.Play("found",1.4f,-4); if(h.HeirId!=0) { Log($"{b.Name} est désigné héritier"); h.Say($"{b.Name} prendra ta suite.",3); }
    }
    void Become(Hero h,Beast heir,bool keep)
    {
        Beasts.Remove(heir); float grown=heir.Child?Math.Clamp(heir.Size/Math.Max(.1f,heir.Adult),.45f,1):1; var plan=heir.Fig.Plan.Copy(); plan.Emblem=h.Plan.Emblem; float hp=heir.Hp,food=heir.Food,age=heir.Age; foreach(var s in heir.Bag.Slots) if(s!=null) Spill(s,heir.P); heir.Fig.Free(); foreach(var b in Beasts) if(b.Prey==(ITarget)heir) b.Prey=null;
        h.Reborn(plan,heir.Gene,heir.P,grown,keep); h.Heading=heir.Heading; h.Name=heir.Name; h.Hp=Math.Max(.35f,hp); h.Food=Math.Max(30,food); h.Age=Math.Max(0,age-Beast.Youth); h.HeirId=0; h.Fig.Bloom=0; Children=Math.Max(1,Children); if(h.Index==0) { Kin.D=plan; if(Home!=null) Home.Plan=plan.Copy(); }
    }
    // Transmission choisie : l’ancien garde son âge, ses blessures, ses gènes, et rejoint la meute.
    internal void Handover(Hero h,Beast heir)
    {
        var elder=new Beast(this,Kin,h.Size/h.Grown,h.P,h.Plan,h.Gene){Friend=h,Own=true,Name=h.Name,Hp=h.Hp,Food=h.Food,Loyalty=96,Age=h.Age+Beast.Youth,Heading=h.Heading,Post=h.P,Order=Order.Follow}; string old=h.Name;
        Become(h,heir,true); Beasts.Add(elder); elder.Fig.Bloom=0; Passed=true; Passage=2.6f; Grace=Math.Max(Grace,5); Legacy[1]+=3; Log($"{old} passe le relais à {h.Name}"); Sound.Play("grow",1.1f,3); Fx.Burst(h.P,new("c9ffe9"),40,h.Size*.09f,h.Size*4,1.5f,1);
        Announce($"Tu es {h.Name}",$"Génération {h.Gene.Generation}. {old} reste auprès de toi. Son adresse, il faudra la réapprendre.",5);
    }
    internal void Perish(Hero h,string cause)
    {
        if(h.Gone || Now==State.Over) return;
        Fx.Burst(h.P,new("ffd9a0"),30,h.Size*.12f,h.Size*4,1.2f); Sound.Play("bad",.8f,3); Shudder(h.P,1); h.Death=cause; h.Deaths++; h.Song=null; h.Menu=null;
        if(Phase<2)
        {
            if(--Clutch<0) { Finish(h); return; }
            h.Hp=1; h.Hatch=0; h.LastHurt=99; Growth=Growth>=1?1:Math.Max(MathF.Floor(Growth*4)/4,Growth-.05f); Grace=7; h.P=Nest+new Vector3((h.Index*2-1)*h.Size,0,0); h.V=Vector3.Zero; h.Snap(); foreach(var b in Beasts) b.Forget(h);
            h.Say(Clutch>0?$"Ton frère d’œuf prend la suite. Il en reste {Clutch}.":"Dernier œuf de la couvée. Prudence.",5); return;
        }
        // Le sac reste sur place, il faudra aller le rechercher.
        foreach(var s in h.Bag.Slots.Append(h.cloth).Append(h.pouch).Append(h.light)) if(s!=null) { Spill(s,h.P+Vector3.Up*.5f); Drops[^1].Life=900; }
        Tips.Add((h.P,"Ta dépouille",420)); for(int i=0;i<h.Bag.Slots.Count;i++) h.Bag.Slots[i]=null; Log($"Mort de {h.Name} : {cause.ToLowerInvariant()}");
        var heir=Successor(h);
        if(heir==null && Eggs.Count>0) { var e=Eggs.OrderBy(e=>e.Time).First(); Eggs.Remove(e); e.Node.QueueFree(); heir=Hatchling(e); }
        if(heir!=null) { string name=heir.Name; bool wanted=heir.Gene.Id==h.HeirId; Become(h,heir,false); foreach(var b in Pack) { b.Friend=Heroes.Find(x=>!x.Gone)??h; b.Loyalty-=wanted?3:8; } Announce($"{name} prend la relève",$"{cause}. {(wanted?"L’héritier que tu avais choisi continue":"La lignée continue")} à la génération {h.Gene.Generation}.",5); Grace=6; return; }
        if(Home is {} t && t.People.Count(f=>f.Alive)>1)
        {
            var f=t.People.First(f=>f.Alive); t.People.Remove(f); f.Fig.Free(); var g=Genes.Cross(h.Gene,Kinds.First(k=>k.Land).Gene,R,++GeneId,h.Lived); foreach(var id in h.Gene.Expressed.Where(id=>Tree.Get(id).Branch==Branch.Esprit)) g.Copies[id]=3;
            h.Reborn(t.Plan.Copy(),g,t.P+new Vector3(3,1,t.Radius+2),1,false); h.Name=Christen(); Announce("Un villageois prend ta place",$"{cause}. La tribu a perdu l’un des siens.",5); Grace=6; return;
        }
        if(Heroes.Any(x=>x!=h&&!x.Gone&&x.Hp>0)) { h.Gone=true; h.Hp=1; h.P=Heroes.First(x=>!x.Gone).P; Announce("Sans descendance","L’autre joueur doit faire naître un petit pour te ramener."); return; }
        Finish(h);
    }
    internal (string Cause,int Day,int Generation,string[] Traits,int Lore,string Name) Epitaph;
    void Finish(Hero h)
    {
        int before=Codex.Lore; Codex.Runs++; Codex.BestAge=Math.Max(Codex.BestAge,Phase<2?0:Day); Codex.BestGeneration=Math.Max(Codex.BestGeneration,h.Gene.Generation);
        Epitaph=(h.Death,Day,h.Gene.Generation,h.Gene.Expressed.Where(id=>!Tree.Get(id).Flaw).Select(id=>Tree.Get(id).Name).ToArray(),before,h.Plan.Name);
        Codex.Graves.Add($"{h.Plan.Name}, jour {Day}, génération {h.Gene.Generation} : {h.Death.ToLowerInvariant()}"); if(Codex.Graves.Count>12) Codex.Graves.RemoveAt(0); Codex.Save();
        if(!Lab) try { System.IO.File.Delete(SavePath); } catch(Exception e) when(e is System.IO.IOException or UnauthorizedAccessException) { GD.PushWarning(e.Message); }
        Now=State.Over; Hud.Cursor=0; h.Fig.Root.Visible=false; Sound.Play("boom",.45f,2);
    }
    internal void Grew(Beast b)
    {
        Float(b.P+Vector3.Up*b.Size,$"{b.Label} est adulte",new("c9ffe9")); if(!b.Own) return;
        if(!Raised) Raised=true; Log($"{b.Name} atteint l’âge adulte"); Notify($"{b.Name} est adulte","Il peut devenir ton héritier : au nid, passe-lui le relais quand tu le voudras.","nid",new("9ff0c8"));
    }
    // Un ancien s’éteint sans violence, la meute n’en perd pas confiance.
    internal void Faded(Beast b) { b.Hp=0; Announce($"{b.Label} s’est éteint","Il a vécu tout son temps. Sa lignée continue.",4); Log($"{b.Label} s’éteint de vieillesse"); Fx.Burst(b.P+Vector3.Up,new("fff4d8"),20,.1f,2,1.6f,1); }
    void Orphan() { foreach(var h in Heroes) if(h.Gone) { var kid=Offspring.Where(b=>b.Age>25).OrderBy(b=>Heroes.Any(x=>x.HeirId==b.Gene.Id)?1:0).FirstOrDefault(); if(kid==null) continue; string name=kid.Name; Become(h,kid,false); Announce($"{name} ramène le joueur {h.Index+1}","La lignée compte à nouveau deux héros."); } }

    // ---- Objectifs de lignée ------------------------------------------------------------------------
    // Trois étapes, dans l’ordre où la vie les impose. Si le jeune meurt, on repart de la première.
    internal int LineStage=>!Offspring.Any(b=>!b.Child) && !(Raised&&Passed) ? 0 : !Wintered ? 1 : !Passed ? 2 : 3;
    internal (string Text,bool Done)[] LineSteps() { int s=LineStage; return new[]{("Élever un jeune",s>0),("Passer l’hiver ensemble",Wintered),("Transmettre la lignée",Passed)}; }
    internal float UntilWinter=>Season==3?0:(3-Season)*DayLength*2-clock%(DayLength*2);
    internal float Provisions=>Sites.Where(s=>s.Store!=null).SelectMany(s=>s.Store!.Slots).Concat(Heroes.SelectMany(h=>h.Bag.Slots)).Where(x=>x!=null&&Goods.Get(x.Id).Edible&&Goods.Get(x.Id).Food>4&&Goods.Get(x.Id).Tox<15).Sum(x=>x!.N*Goods.Get(x.Id).Food);
    // Conseils pour survivre, jamais obligatoires. Le premier qui manque s’affiche.
    void Guide(Hero h)
    {
        string bag=h.Pad.Name(Act.Panel),hit=h.Pad.Name(Act.Attack),lab=h.Pad.Name(Act.Evolve); bool Has(string id)=>Sites.Any(s=>s.Id==id);
        Vector3? Near(float r,params PropKind[] kinds)=>Land.Near(h.P,r).Where(p=>kinds.Contains(p.Kind)).OrderBy(p=>p.P.DistanceTo(h.P)).FirstOrDefault()?.P+Vector3.Up; Vector3? At(string id)=>Sites.Where(s=>s.Id==id).OrderBy(s=>s.P.DistanceTo(h.P)).FirstOrDefault()?.P+Vector3.Up*2;
        var threat=Threat(h);
        if(threat!=null) { Goal=threat.Kind.Titan?"Regarde le sol : les zones rouges annoncent ses coups.":"On te chasse ! Cours, plonge, grimpe ou allume une torche."; return; }
        if(h.Food<30) { Goal="Trouve à manger : buissons, racines, champignons, proies."; Mark=Near(70,PropKind.Bush); return; }
        if(h.Warm<-45) { Goal="Le froid te gagne. Rejoins un feu, un abri ou une région plus douce."; Mark=At("feu")??At("abri"); return; }
        if(h.Fatigue>80) { Goal=Has("nid")||Has("abri")?"Va dormir au camp.":"Fabrique un nid pour dormir (fibres et bois)."; Mark=At("abri")??At("nid"); return; }
        int stage=LineStage; var egg=Eggs.OrderBy(e=>e.P.DistanceTo(h.P)).FirstOrDefault(); var young=Offspring.Where(b=>b.Child).OrderByDescending(b=>b.Age).FirstOrDefault(); var adult=Successor(h); bool spare=h.Age>h.Lifespan*.75f;
        if(stage==0)
        {
            if(young!=null) { Goal=young.Food<45?$"{young.Name} a faim. Nourris-le.":$"Veille sur {young.Name} : adulte à {young.Age/Beast.Youth*100:0} %."; Mark=young.P+Vector3.Up*2; return; }
            if(egg!=null) { Goal=Ambient(egg.P,null)<9&&!FireNear(egg.P,7)?"L’œuf a froid. Couve-le ou allume un feu tout près.":$"Protège l’œuf : éclosion dans {egg.Time:0} s."; Mark=egg.P+Vector3.Up*2; return; }
            if(!Has("nid"))
            {
                if(h.Bag.Slots.Any(s=>s?.Id=="nid")) { Goal=$"Pose le nid ({h.Pad.Name(Act.Build)}) à l’abri des chasseurs."; return; }
                if(Stocked(h,"fibre")<7) { Goal=$"Un nid pour ta lignée : coupe des roseaux ({hit}), {Stocked(h,"fibre")}/7 fibres."; Mark=Near(90,PropKind.Reed); return; }
                Goal=$"Tresse le nid ({bag})."; return;
            }
            if(!Offspring.Any()&&Pack.Count==0 && h.Awake+h.Ripe.Count>=0) { Goal="Offre à manger à une espèce paisible, chante, puis amène-la au nid. Seul, tu ne ferais qu’une copie fragile."; var nest=Kinds.Where(k=>k.Land&&!k.Hunter&&!Terrain.Below(k.Nest)&&Affine.Contains(k.Clan)).OrderBy(k=>k.Nest.DistanceTo(h.P)).FirstOrDefault()??Kinds.Where(k=>k.Land&&!k.Hunter&&!Terrain.Below(k.Nest)).OrderBy(k=>k.Nest.DistanceTo(h.P)).FirstOrDefault(); if(nest!=null) Mark=NestOf(nest)+Vector3.Up*2; return; }
            Goal=brood>0?$"Ton corps récupère : prochaine ponte dans {brood:0} s.":$"Amène un compagnon de confiance au nid et ponds. {lab} prépare le petit."; Mark=At("nid"); return;
        }
        if(spare && adult is {Child:false}) { Goal=$"Tu vieillis. Passe le relais à {adult.Name}, au nid."; Mark=At("nid"); return; }
        if(stage==1)
        {
            if(Season==3) { Goal=$"L’hiver : encore {(DayLength*2-clock%(DayLength*2))/60:0} min. Reste près du feu, ou suis les troupeaux au chaud."; if(Discomfort(h.P,h.M)>4) Mark=At("feu"); return; }
            float left=UntilWinter; if(left<DayLength*2.2f) { Goal=Provisions<220?$"L’hiver vient dans {left/60:0} min. Réserves {Provisions:0}/220, ou repère les quartiers d’hiver.":Has("feu")?"Réserves prêtes. Garde du bois pour le feu.":$"Il te faut un feu pour l’hiver : 4 bois, 1 silex ({bag})."; return; }
            if(!Has("feu")) { Goal=h.Hands==0?$"Sans bras, pas de feu. Le prochain petit pourrait avoir une pince ({lab}).":$"Pose un feu de camp : 4 bois, 1 silex ({bag})."; return; }
            Goal=$"Prépare l’hiver ensemble : coffre, bois, vivres ({Provisions:0}/220)."; return;
        }
        if(stage==2) { Goal=adult!=null?$"Passe le relais à {adult.Name}, au nid.":"Élève un nouvel héritier."; Mark=At("nid"); return; }
        if(!Tribal) { Goal=Titanless(h); return; }
        var needs=TribeNeeds(CampAt??h.P,h);
        if(needs.All(n=>n.Ok) && !Seen.Contains("ambre")) { Goal="Le totem demande une goutte d’ambre. Les kapoks de la jungle en cachent parfois."; Mark=Near(260,PropKind.Kapok)+Vector3.Up*3; return; }
        var next=needs.Find(n=>!n.Ok); Goal=next.Text!=null?$"Vers la tribu : {next.Text}.":Seen.Contains("totem")?"Pose le totem au cœur du camp.":$"Fabrique le totem tribal à l’établi ({bag}).";
    }
    // La vie animale n’a pas de fin imposée : on propose, sans pousser vers la tribu.
    string Titanless(Hero h)
    {
        if(h.Aim!="" && !h.Gene.Has(h.Aim)) { var t=Tree.Get(h.Aim); return h.Ripe.Contains(t.Id)?$"{t.Name} est possible : ponds un œuf qui la porte.":$"Vers {t.Name} : vis {string.Join(" et ",t.From.Select(d=>Tree.Drives[(int)d]))} ({Ripeness(h,t)*100:0} %)."; }
        int left=9-Visited.Count(b=>b is not (Biome.Lagoon or Biome.Ocean or Biome.Shore)); return left>0?$"Ta lignée tient. {left} régions restent à découvrir. La tribu peut attendre, ou se préparer depuis le carnet.":"Ta lignée tient. Vise une mutation dans l’arbre, chasse un titan, ou prépare la tribu depuis le carnet.";
    }
}
