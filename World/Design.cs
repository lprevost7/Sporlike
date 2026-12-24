using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Continuum;

public enum Group { Mouth, Eye, Fin, Leg, Arm, Guard, Charm, Hull, Drive, Tool }

public struct Stats
{
    public float Swim,Walk,Attack,Guard,Charm,Sense,Jump,Glide,Work,Plant,Meat,Dig,Cold,Night,Balance;
    // Vaisseau
    public float Thrust,Turn,Beam,Tank;
    public static Stats operator*(Stats a,float k)=>new() {
        Swim=a.Swim*k,Walk=a.Walk*k,Attack=a.Attack*k,Guard=a.Guard*k,Charm=a.Charm*k,Sense=a.Sense*k,Jump=a.Jump*k,Glide=a.Glide*k,
        Work=a.Work*k,Plant=a.Plant,Meat=a.Meat,Dig=a.Dig*k,Cold=a.Cold*k,Night=a.Night*k,Balance=a.Balance*k,Thrust=a.Thrust*k,Turn=a.Turn*k,Beam=a.Beam*k,Tank=a.Tank*k };
    public static Stats operator+(Stats a,Stats b)=>new() {
        Swim=a.Swim+b.Swim,Walk=a.Walk+b.Walk,Attack=a.Attack+b.Attack,Guard=a.Guard+b.Guard,Charm=a.Charm+b.Charm,
        Sense=a.Sense+b.Sense,Jump=a.Jump+b.Jump,Glide=a.Glide+b.Glide,Work=a.Work+b.Work,Plant=a.Plant+b.Plant,Meat=a.Meat+b.Meat,Dig=a.Dig+b.Dig,Cold=a.Cold+b.Cold,Night=a.Night+b.Night,Balance=a.Balance+b.Balance,
        Thrust=a.Thrust+b.Thrust,Turn=a.Turn+b.Turn,Beam=a.Beam+b.Beam,Tank=a.Tank+b.Tank };
}

public sealed record PartInfo(string Id,string Name,Group Group,int Cost,string Effect,Stats Gives);

public sealed class Part
{
    public string Id { get; set; }="";
    // U suit la colonne du museau à la queue. Angle vaut 0 sur le dos et π sous le ventre.
    public float U { get; set; }
    public float Angle { get; set; }
    public float Scale { get; set; }=1;
    public float Roll { get; set; }
    public Part Copy()=>new(){Id=Id,U=U,Angle=Angle,Scale=Scale,Roll=Roll};
    public bool Single=>Mathf.Abs(Mathf.Sin(Angle))<.2f || U<.02f || U>.98f;
}
public sealed class Bone
{
    public float Z { get; set; }
    public float Y { get; set; }
    public float R { get; set; }
}

public sealed class Design
{
    public string Name { get; set; }="Germe";
    public List<Bone> Spine { get; set; }=new();
    public List<Part> Parts { get; set; }=new();
    public string Skin { get; set; }="ffc24d";
    public string Belly { get; set; }="fff3d0";
    public string Mark { get; set; }="e2673a";
    public int Pattern { get; set; }=2;
    // Couleur de l’emblème lumineux qui distingue le héros de loin.
    public string Emblem { get; set; }="fff3b0";
    public bool Ship { get; set; }

    public static readonly string[] Patterns={"Uni","Rayures","Taches","Selle","Anneaux","Marbré"};
    public const int MaxParts=20;

    // Chaque pièce ouvre une action ou change une règle, en plus de ses points.
    public static readonly PartInfo[] Catalog={
        new("trompe","Trompe filtreuse",Group.Mouth,8,"Mange plancton, fruits et champignons",new(){Plant=1}),
        new("machoire","Mâchoires",Group.Mouth,14,"Mange la viande, +1 attaque",new(){Meat=1,Attack=1}),
        new("bec","Bec",Group.Mouth,22,"Mange de tout et casse les noix, +1 attaque",new(){Plant=1,Meat=1,Attack=1}),
        new("crocs","Gueule à crocs",Group.Mouth,38,"+3 attaque, les morsures font saigner",new(){Meat=1,Attack=3}),
        new("broyeur","Mâchoire broyeuse",Group.Mouth,34,"Croque os et coquilles, abat la pierre à la bouche, +2 attaque",new(){Plant=1,Meat=1,Attack=2,Dig=1}),
        new("oeil","Œil rond",Group.Eye,4,"+1 perception",new(){Sense=1}),
        new("pedoncule","Œil sur tige",Group.Eye,8,"+2 perception, voit venir les embuscades",new(){Sense=2}),
        new("felin","Œil de félin",Group.Eye,12,"+1 perception, +1 attaque",new(){Sense=1,Attack=1}),
        new("oeilnuit","Œil nocturne",Group.Eye,18,"+2 perception, éclaircit la nuit et les grottes",new(){Sense=2,Night=1}),
        new("oreille","Grandes oreilles",Group.Eye,14,"+2 perception, double la portée du cri d’écholocalisation",new(){Sense=2,Night=.3f}),
        new("antenne","Antenne",Group.Eye,7,"+1 charme, +1 perception, flaire les ressources",new(){Charm=1,Sense=1}),
        new("flagelle","Flagelle",Group.Fin,4,"+1 nage",new(){Swim=1}),
        new("nageoire","Nageoire",Group.Fin,8,"+1 nage",new(){Swim=1}),
        new("caudale","Caudale",Group.Fin,16,"+3 nage",new(){Swim=3}),
        new("voile","Voile dorsale",Group.Fin,12,"+1 nage, +1 charme, évacue la chaleur",new(){Swim=1,Charm=1,Cold=-3}),
        new("ouies","Ouïes",Group.Fin,16,"+1 nage, apnée triplée même sans branchies",new(){Swim=1}),
        new("patte","Patte courte",Group.Leg,14,"+2 marche",new(){Walk=2}),
        new("echasse","Échasse",Group.Leg,22,"+3 marche, sprint moins fatigant",new(){Walk=3}),
        new("sauteuse","Patte sauteuse",Group.Leg,26,"+2 marche, +2 saut",new(){Walk=2,Jump=2}),
        new("insecte","Patte d’insecte",Group.Leg,18,"+2 marche, +1 défense, grimpe mieux",new(){Walk=2,Guard=1}),
        new("pince","Pince",Group.Arm,18,"Premiers objets, +2 attaque, +1 travail",new(){Attack=2,Work=1}),
        new("main","Main",Group.Arm,24,"Outils complets, +2 travail, +1 charme",new(){Work=2,Charm=1}),
        new("mainhabile","Main habile",Group.Arm,38,"Travaille le métal, +4 travail",new(){Work=4,Charm=1}),
        new("griffe","Griffes",Group.Arm,24,"+3 attaque, récolte sans hache, grimpe",new(){Attack=3,Work=.5f}),
        new("pelle","Griffes fouisseuses",Group.Arm,28,"Creuse la roche et descend sous terre",new(){Attack=1,Dig=3,Work=.5f}),
        new("aile","Membrane",Group.Arm,36,"Plane en maintenant le saut",new(){Glide=1,Jump=1}),
        new("voilure","Grande voilure",Group.Arm,58,"Vole en battant des ailes, tant qu’il reste du souffle",new(){Glide=2,Jump=1}),
        new("epine","Épine",Group.Guard,6,"+1 défense, blesse qui mord",new(){Guard=1}),
        new("plaque","Plaque dorsale",Group.Guard,14,"+2 défense",new(){Guard=2}),
        new("corne","Corne",Group.Guard,14,"+2 attaque en ruée, +1 défense",new(){Attack=2,Guard=1}),
        new("massue","Massue caudale",Group.Guard,20,"+2 attaque, +2 défense, brise la pierre",new(){Attack=2,Guard=2,Dig=.6f}),
        new("toison","Toison",Group.Guard,16,"Isole du froid (+7°), gêne dans la chaleur",new(){Cold=7,Guard=.5f}),
        new("prisme","Prismes",Group.Guard,26,"+3 défense, renvoie la lumière",new(){Guard=3,Charm=1}),
        new("dard","Dard",Group.Guard,22,"+2 attaque, injecte le venin",new(){Attack=2}),
        new("balancier","Queue balancier",Group.Charm,12,"Équilibre : virages serrés, chutes amorties",new(){Balance=2,Walk=.5f}),
        new("plume","Plumet",Group.Charm,12,"+2 charme",new(){Charm=2}),
        new("crete","Crête",Group.Charm,16,"+3 charme",new(){Charm=3}),
        new("lanterne","Lanterne",Group.Charm,12,"+1 charme, éclaire autour de toi",new(){Charm=1,Sense=1,Night=.3f}),
        new("glande","Glande de feu",Group.Charm,30,"Allonge le souffle de feu et réchauffe (+5°)",new(){Cold=5,Attack=1}),
        new("feuilles","Feuillage",Group.Charm,20,"Nourrit au soleil, +1 charme",new(){Charm=1}),
        new("cockpit","Cockpit",Group.Hull,10,"+1 énergie",new(){Tank=1}),
        new("hublot","Hublot",Group.Hull,4,"Pour la vue",new()),
        new("bouclier","Blindage",Group.Hull,18,"+3 défense",new(){Guard=3}),
        new("soute","Soute",Group.Hull,18,"+3 énergie",new(){Tank=3}),
        new("tuyere","Tuyère",Group.Drive,14,"+2 poussée",new(){Thrust=2}),
        new("nacelle","Nacelle",Group.Drive,22,"+3 poussée",new(){Thrust=3}),
        new("ailev","Aile delta",Group.Drive,14,"+2 maniabilité",new(){Turn=2}),
        new("aileron","Aileron",Group.Drive,8,"+1 maniabilité",new(){Turn=1}),
        new("canon","Canon à photons",Group.Tool,20,"+2 attaque",new(){Attack=2}),
        new("semeur","Semeur",Group.Tool,24,"+2 terraformation",new(){Beam=2}),
        new("parabole","Parabole",Group.Tool,16,"+2 charme",new(){Charm=2}),
        new("anneau","Anneau",Group.Tool,28,"+1 terraformation, +2 énergie",new(){Beam=1,Tank=2}),
    };
    static readonly Dictionary<string,PartInfo> byId=Catalog.ToDictionary(p=>p.Id);
    public static PartInfo Info(string id)=>byId[id];
    public static bool IsPart(string id)=>byId.ContainsKey(id);

    // Contrairement à Spore, chaque pièce compte et sa taille aussi : une grande nageoire pousse plus et coûte plus.
    public static int Price(Part p)=>Mathf.RoundToInt(byId[p.Id].Cost*(.4f+.6f*p.Scale));
    public int Cost=>Parts.Sum(Price);
    public float Mass=>Spine.Zip(Spine.Skip(1),(a,b)=>Mathf.Abs(b.Z-a.Z)*(a.R+b.R)*(a.R+b.R)).Sum()/.2f;
    public Stats Totals
    {
        get
        {
            Stats s=default;
            foreach(var p in Parts) s+=byId[p.Id].Gives*p.Scale;
            return s;
        }
    }
    public bool Has(string id)=>Parts.Any(p=>p.Id==id);
    // Ce que les bras permettent de fabriquer : 0 gueule seule, 1 pince ou griffes, 2 main, 3 main habile.
    public int Hands=>Has("mainhabile")?3:Has("main")?2:Has("pince")||Has("griffe")||Has("pelle")?1:0;
    public static string HowTo(string id)=>Tree.PartSource.TryGetValue(id,out var t) ? $"Mutation : {Tree.Get(t).Name}" : id switch {
        "machoire" or "nageoire" or "antenne"=>"Fragment doré dans la goutte","caudale" or "pedoncule" or "lanterne" or "voile"=>"Fragment doré au fond du lagon",
        "patte" or "pince"=>"S’ouvre en quittant le lagon","bec"=>"Fragment doré en forêt ou en jungle","balancier"=>"Fragment doré en montagne ou au désert","insecte"=>"Fragment doré en jungle ou au marais",
        "epine" or "trompe" or "oeil" or "flagelle"=>"Connue dès l’origine",_=>"Fragment doré ou observation d’une autre espèce" };
    public int Legs=>Parts.Where(p=>Info(p.Id).Group==Group.Leg).Sum(p=>p.Single?1:2);
    public bool HasLegs=>Parts.Any(p=>byId[p.Id].Group==Group.Leg);
    public Design Copy()=>JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(this))!;

    public bool Valid()=>Spine is {Count:>=3 and <=8} && Parts!=null && Parts.Count<=MaxParts+8 && Pattern>=0 && Pattern<Patterns.Length
        && Spine.All(b=>b!=null && float.IsFinite(b.Z+b.Y+b.R) && b.R>0) && Parts.All(p=>p!=null && byId.ContainsKey(p.Id) && float.IsFinite(p.U+p.Angle+p.Scale+p.Roll))
        && new[]{Skin,Belly,Mark,Emblem}.All(c=>c!=null && Color.HtmlIsValid(c));

    static Bone B(float z,float y,float r)=>new(){Z=z,Y=y,R=r};
    static Part P(string id,float u,float angle,float scale=1,float roll=0)=>new(){Id=id,U=u,Angle=angle,Scale=scale,Roll=roll};
    public static Design Germ()=>new() {
        Spine={B(-.42f,0,.2f),B(-.2f,.02f,.27f),B(.05f,.02f,.27f),B(.28f,0,.18f),B(.48f,0,.08f)},
        Parts={P("trompe",0,0),P("oeil",.27f,.95f,1.15f),P("flagelle",1,0)}
    };
    public static Design Skiff()=>new() { Name="Première étoile",Ship=true,Skin="f2f0e6",Belly="c9d3da",Mark="ff7a59",Pattern=3,
        Spine={B(-.75f,0,.12f),B(-.4f,.02f,.24f),B(0,.04f,.3f),B(.4f,.02f,.28f),B(.7f,0,.2f)},
        Parts={P("cockpit",.24f,0,1.1f),P("ailev",.62f,1.6f),P("tuyere",1,0,1.2f),P("semeur",.5f,Mathf.Pi),P("canon",.4f,1.9f,.8f)}
    };

    // Silhouettes possibles pour les espèces sauvages.
    public static Design Wild(Random r,bool land,int shape,bool hunter)
    {
        float F(float a,float b)=>a+(b-a)*r.NextSingle();
        string[][] schemes={
            new[]{"ff8a5c","ffe3b0","a8334b"},new[]{"6c8cff","e2ecff","2a3f9e"},new[]{"ffd257","fff5cf","c2632a"},
            new[]{"c77dff","f6dcff","5a2a9c"},new[]{"58c7e8","eafbff","15607e"},new[]{"f2749a","ffe1e8","8c2457"},
            new[]{"9bd45f","f4f9d0","37762f"},new[]{"e4d7c3","fffaf0","6b5a48"},new[]{"ff6b57","ffd8c2","5b1a2c"},new[]{"3fbfa3","d6fff0","0f5d63"}};
        var c=schemes[r.Next(schemes.Length)];
        var d=new Design { Skin=c[0],Belly=c[1],Mark=c[2],Pattern=r.Next(Patterns.Length) };
        if(!land) switch(shape%5)
        {
            case 0: // Poisson rond
                d.Spine=new(){B(-.4f,0,F(.13f,.2f)),B(-.15f,.02f,F(.24f,.33f)),B(.12f,.02f,F(.22f,.3f)),B(.35f,0,.13f),B(.52f,.01f,.06f)};
                d.Parts=new(){P(hunter?"machoire":"trompe",0,0),P("oeil",.26f,1.05f,F(.9f,1.4f)),P("caudale",1,0,F(.8f,1.2f)),P("nageoire",.48f,1.8f),P("voile",.5f,0,F(.6f,1))};
                break;
            case 1: // Anguille
                d.Spine=new(){B(-.8f,0,.1f),B(-.55f,.02f,.14f),B(-.15f,0,.13f),B(.25f,0,.11f),B(.65f,0,.07f),B(.95f,0,.03f)};
                d.Parts=new(){P(hunter?"crocs":"trompe",0,0,.8f),P("oeil",.17f,.9f,.7f),P("voile",.45f,0,.7f),P("voile",.65f,0,.6f),P("nageoire",.3f,1.8f,.6f),P("lanterne",.14f,0,.7f)};
                break;
            case 2: // Requin
                d.Spine=new(){B(-.7f,0,.1f),B(-.35f,.02f,.22f),B(0,.03f,.25f),B(.4f,.01f,.14f),B(.72f,.03f,.05f)};
                d.Parts=new(){P("crocs",.03f,2.6f,1.2f),P("felin",.2f,1.2f),P("caudale",1,0,1.4f),P("nageoire",.42f,2,1.4f),P("voile",.48f,0,1.2f),P("epine",.62f,0)};
                break;
            case 3: // Têtard cuirassé
                d.Spine=new(){B(-.35f,0,.2f),B(-.12f,.03f,.3f),B(.1f,.02f,.26f),B(.3f,0,.12f),B(.55f,0,.04f)};
                d.Parts=new(){P(hunter?"machoire":"trompe",0,0),P("pedoncule",.24f,.6f),P("flagelle",1,0,1.3f),P("plaque",.4f,0),P("plaque",.53f,0,.8f),P("epine",.45f,1.4f,1.2f),P("nageoire",.56f,2)};
                break;
            default: // Rampant du fond
                d.Spine=new(){B(-.4f,0,.16f),B(-.15f,.04f,.23f),B(.1f,.04f,.24f),B(.35f,0,.17f)};
                d.Parts=new(){P("bec",0,0),P("pedoncule",.18f,.45f,1.2f),P("pince",.25f,1.9f,1.1f),P("insecte",.42f,2,.7f),P("insecte",.56f,2,.7f),P("insecte",.7f,2,.7f),P("flagelle",1,0,.7f)};
                break;
        }
        else switch(shape%6)
        {
            case 0: // Quadrupède trapu
                d.Spine=new(){B(-.55f,.1f,.17f),B(-.32f,.08f,.2f),B(0,0,.3f),B(.3f,0,.27f),B(.6f,.04f,.08f)};
                d.Parts=new(){P(hunter?"machoire":"trompe",0,0),P("oeil",.22f,.9f),P("patte",.42f,2.2f,1.1f),P("patte",.72f,2.2f,1.1f),P("corne",.17f,.5f,.9f),P("plaque",.52f,0),P("plaque",.64f,0,.8f),P("flagelle",1,0,.7f)};
                break;
            case 1: // Coureur bipède
                d.Spine=new(){B(-.52f,.42f,.13f),B(-.36f,.34f,.12f),B(-.1f,.08f,.2f),B(.18f,0,.21f),B(.5f,.05f,.1f),B(.85f,.1f,.03f)};
                d.Parts=new(){P(hunter?"crocs":"bec",0,0),P("felin",.16f,.95f,.9f),P("echasse",.56f,1.9f,1.25f),P("griffe",.4f,2,.7f),P("plume",.2f,0,.9f),P("epine",.45f,0),P("epine",.55f,0)};
                break;
            case 2: // Long cou
                d.Spine=new(){B(-.72f,.95f,.1f),B(-.6f,.78f,.08f),B(-.42f,.36f,.1f),B(-.05f,.02f,.27f),B(.32f,0,.25f),B(.7f,.04f,.06f)};
                d.Parts=new(){P("trompe",0,0,.8f),P("pedoncule",.12f,.7f,.8f),P("echasse",.56f,2.1f,1.2f),P("echasse",.75f,2.1f,1.2f),P("crete",.36f,0,.8f),P("flagelle",1,0,.6f)};
                break;
            case 3: // Insecte
                d.Spine=new(){B(-.5f,.05f,.15f),B(-.28f,.04f,.13f),B(-.05f,.05f,.18f),B(.15f,.04f,.12f),B(.45f,.08f,.25f),B(.7f,.05f,.1f)};
                d.Parts=new(){P(hunter?"machoire":"bec",0,0),P("oeil",.2f,1,1.5f),P("antenne",.13f,.5f,1.2f),P("insecte",.34f,1.9f,1.2f),P("insecte",.44f,1.9f,1.2f),P("insecte",.55f,1.9f,1.2f),P("aile",.46f,.6f,.8f)};
                break;
            case 4: // Sauteur
                d.Spine=new(){B(-.35f,.3f,.18f),B(-.15f,.2f,.2f),B(.1f,.04f,.26f),B(.35f,0,.2f),B(.6f,.1f,.07f)};
                d.Parts=new(){P(hunter?"machoire":"trompe",0,0),P("oeil",.2f,.7f,1.4f),P("sauteuse",.7f,1.9f,1.2f),P("main",.4f,2.1f,.7f),P("plume",1,0,.9f),P("antenne",.12f,.4f)};
                break;
            default: // Bête cuirassée
                d.Spine=new(){B(-.65f,.02f,.13f),B(-.4f,.06f,.18f),B(-.05f,.08f,.33f),B(.3f,.04f,.3f),B(.68f,0,.12f),B(.95f,0,.05f)};
                d.Parts=new(){P(hunter?"crocs":"bec",0,0),P("felin",.17f,.9f),P("patte",.36f,2.2f,1.2f),P("patte",.68f,2.2f,1.2f),P("epine",.4f,.6f,1.3f),P("epine",.52f,.6f,1.4f),P("epine",.64f,.6f,1.2f),P("massue",1,0),P("plaque",.5f,0,1.1f)};
                break;
        }
        foreach(var b in d.Spine) b.R*=F(.9f,1.12f);
        string[] a1={"Lu","Bra","Zo","Mi","Ka","Tor","Pli","Oru","Fé","Gnou","Va","Ski","No"};
        string[] a2={"mba","rrin","lou","dax","pi","vok","nelle","gor","shi","mou","ra","quet","zel"};
        d.Name=a1[r.Next(a1.Length)]+a2[r.Next(a2.Length)];
        return d;
    }

    // Variation aléatoire utilisée par le bouton Hasard de l’éditeur. Ne prend que des pièces connues et payables.
    public static Design Dream(Random r,ICollection<string> known,int budget,bool land,Design keep)
    {
        for(int attempt=0;attempt<30;attempt++)
        {
            var d=Wild(r,land,r.Next(30),r.Next(2)==0);
            d.Name=keep.Name;
            d.Parts.RemoveAll(p=>!known.Contains(p.Id));
            if(!d.Parts.Any(p=>Info(p.Id).Group==Group.Mouth))
                d.Parts.Insert(0,keep.Parts.FirstOrDefault(p=>Info(p.Id).Group==Group.Mouth)?.Copy() ?? P("trompe",0,0));
            while(d.Cost>budget && d.Parts.Count>1) d.Parts.RemoveAt(d.Parts.Count-1);
            if(d.Cost<=budget && d.Totals.Sense>0 && (!land || d.HasLegs)) return d;
        }
        return keep.Copy();
    }
}
