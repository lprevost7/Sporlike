using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Ce que vit une créature. Chaque expérience oriente les mutations proposées à la bifurcation suivante.
public enum Drive { Heat, Cold, Toxic, Dark, Night, Water, Hunted, Mineral, Meat, Plant, Fungus, Fight, Wound, Run, Climb, Craft, Social, Hunger, Dig, Crystal }
public enum Branch { Thermie, Toxine, Mineral, Ombre, Eau, Mouvement, Esprit, Metabolisme, Defaut }

public struct Mods
{
    public float Heat,Cold,Armor,Speed,Swim,Hunger,Stealth,Night,Regen,Tox,Immune,Dig,Carry,Craft,Social,Damage,Jump,Stamina,Fertility,Life,Sense,Size,Spikes,Pack;
    public static Mods operator+(Mods a,Mods b)=>new(){Heat=a.Heat+b.Heat,Cold=a.Cold+b.Cold,Armor=a.Armor+b.Armor,Speed=a.Speed+b.Speed,Swim=a.Swim+b.Swim,Hunger=a.Hunger+b.Hunger,Stealth=a.Stealth+b.Stealth,Night=a.Night+b.Night,
        Regen=a.Regen+b.Regen,Tox=a.Tox+b.Tox,Immune=a.Immune+b.Immune,Dig=a.Dig+b.Dig,Carry=a.Carry+b.Carry,Craft=a.Craft+b.Craft,Social=a.Social+b.Social,Damage=a.Damage+b.Damage,Jump=a.Jump+b.Jump,Stamina=a.Stamina+b.Stamina,
        Fertility=a.Fertility+b.Fertility,Life=a.Life+b.Life,Sense=a.Sense+b.Sense,Size=a.Size+b.Size,Spikes=a.Spikes+b.Spikes,Pack=a.Pack+b.Pack};
    public static Mods operator*(Mods a,float k)=>new(){Heat=a.Heat*k,Cold=a.Cold*k,Armor=a.Armor*k,Speed=a.Speed*k,Swim=a.Swim*k,Hunger=a.Hunger*k,Stealth=a.Stealth*k,Night=a.Night*k,Regen=a.Regen*k,Tox=a.Tox*k,Immune=a.Immune*k,
        Dig=a.Dig*k,Carry=a.Carry*k,Craft=a.Craft*k,Social=a.Social*k,Damage=a.Damage*k,Jump=a.Jump*k,Stamina=a.Stamina*k,Fertility=a.Fertility*k,Life=a.Life*k,Sense=a.Sense*k,Size=a.Size*k,Spikes=a.Spikes*k,Pack=a.Pack*k};
}

public sealed record Trait(string Id,string Name,Branch Branch,string Plus,string Minus,Drive[] From,Mods M)
{
    public string[] Needs=Array.Empty<string>(),Bars=Array.Empty<string>(),Parts=Array.Empty<string>();
    public bool Recessive,Hidden; public string Power="";
    public bool Flaw=>Branch==Branch.Defaut;
    // Combien il faut vivre une situation avant que la mutation devienne possible.
    public float Need=>Hidden?20:Recessive?14:Needs.Length>0?11:8;
}
public sealed record Synergy(string A,string B,string Name,string Text,Mods M);

public static class Tree
{
    static Drive[] D(params Drive[] d)=>d;
    static string[] S(params string[] s)=>s;
    public static readonly string[] Branches={"Thermie","Toxine","Minéral","Ombre","Eau","Mouvement","Esprit","Métabolisme","Défauts"};
    public static readonly string[] Drives={"la chaleur","le froid","le poison","l’obscurité","la nuit","l’eau","les prédateurs","les minéraux","la viande","les plantes","les champignons","le combat","les blessures","la course","l’escalade","l’artisanat","les liens","la faim","le creusage","les cristaux"};
    public static readonly Trait[] All={
        new("sangchaud","Sang chaud",Branch.Thermie,"Résiste au froid, récupère vite son souffle","Faim plus rapide",D(Drive.Cold,Drive.Run),new(){Cold=9,Stamina=.15f,Hunger=.15f}){Bars=S("sangfroid")},
        new("sangfroid","Sang froid",Branch.Thermie,"Faim bien plus lente","Lent la nuit et sensible au froid",D(Drive.Hunger,Drive.Heat),new(){Hunger=-.3f,Cold=-7,Heat=5,Speed=-.04f}){Bars=S("sangchaud","fourrure")},
        new("fourrure","Fourrure",Branch.Thermie,"Protège du grand froid","Étouffe dans les régions chaudes",D(Drive.Cold),new(){Cold=20,Heat=-9}){Bars=S("sangfroid","photosynthese"),Parts=S("toison")},
        new("graisse","Réserve de graisse",Branch.Thermie,"Jeûne plus longtemps, isole du froid","Corps plus lourd",D(Drive.Cold,Drive.Hunger),new(){Cold=9,Life=.2f,Speed=-.09f,Hunger=-.12f}){Bars=S("vol")},
        new("sudation","Sudation",Branch.Thermie,"Supporte le désert","Se refroidit trop vite en hiver",D(Drive.Heat,Drive.Run),new(){Heat=16,Cold=-5}),
        new("ignifuge","Peau ignifugée",Branch.Thermie,"Marche près de la lave, brûle moins","Peau rigide, un peu plus lent",D(Drive.Heat),new(){Heat=24,Armor=.8f,Speed=-.04f}){Needs=S("sudation")},
        new("feu","Souffle de feu",Branch.Thermie,"Crache des flammes, allume et cuit sans combustible","Chaque souffle coûte de la nourriture",D(Drive.Heat),new(){Heat=6,Cold=4,Hunger=.1f}){Needs=S("ignifuge"),Recessive=true,Parts=S("glande"),Power="feu"},
        new("braise","Cœur de braise",Branch.Thermie,"Réchauffe le groupe et sert de fourneau vivant","Faim nettement accrue",D(Drive.Heat,Drive.Mineral),new(){Cold=26,Hunger=.25f,Damage=.1f}){Needs=S("feu","lithophage"),Hidden=true},

        new("foie","Foie filtrant",Branch.Toxine,"Élimine les poisons deux fois plus vite","Digestion coûteuse",D(Drive.Toxic,Drive.Fungus),new(){Tox=.5f,Hunger=.06f}),
        new("venin","Venin",Branch.Toxine,"Les morsures empoisonnent, crachat à distance","Viande des proies moins nourrissante",D(Drive.Toxic),new(){Damage=.05f,Tox=.1f}){Needs=S("foie"),Parts=S("dard"),Power="venin"},
        new("mycophage","Mycophage",Branch.Toxine,"Tous les champignons nourrissent","Viande mal digérée",D(Drive.Fungus,Drive.Dark),new(){Tox=.15f}),
        new("spores","Nuage de spores",Branch.Toxine,"Endort tout ce qui approche","Ta meute y est sensible aussi",D(Drive.Fungus),new(){Social=-.5f}){Needs=S("mycophage","foie"),Hidden=true,Power="spores"},
        new("peautoxique","Peau toxique",Branch.Toxine,"Empoisonne qui te mord","Les autres espèces se méfient",D(Drive.Toxic,Drive.Hunted),new(){Spikes=.5f,Social=-1.5f}){Needs=S("foie"),Bars=S("chant")},

        new("broyeur","Mâchoire broyeuse",Branch.Mineral,"Croque os, coquilles et noix, brise la pierre","Morsure plus lente",D(Drive.Mineral,Drive.Meat),new(){Damage=.12f,Dig=.6f}){Parts=S("broyeur")},
        new("lithophage","Digestion minérale",Branch.Mineral,"Pierres et minerais deviennent des repas","Les fruits nourrissent moins",D(Drive.Mineral),new(){Armor=1,Speed=-.05f}){Needs=S("broyeur"),Recessive=true},
        new("carapace","Carapace",Branch.Mineral,"Encaisse les coups","Ralentit, chauffe au soleil, interdit le vol",D(Drive.Mineral,Drive.Wound),new(){Armor=4,Speed=-.13f,Heat=-4}){Bars=S("planeur","camouflage"),Parts=S("plaque","massue")},
        new("epineux","Épiderme épineux",Branch.Mineral,"Blesse qui te mord","Difficile à approcher pour ta propre meute",D(Drive.Hunted,Drive.Wound),new(){Spikes=1,Armor=.8f,Social=-.7f}){Parts=S("epine","corne")},
        new("cristallin","Peau cristalline",Branch.Mineral,"Dévie une partie des coups et brille au soleil","Se fissure par grand froid",D(Drive.Crystal,Drive.Mineral),new(){Armor=3.4f,Cold=-6,Stealth=-.2f}){Needs=S("lithophage"),Hidden=true,Parts=S("prisme")},

        new("nocturne","Vision nocturne",Branch.Ombre,"Voit dans les grottes et la nuit","Ébloui à midi",D(Drive.Night,Drive.Dark),new(){Night=.6f,Sense=-.5f}){Parts=S("oeilnuit")},
        new("echo","Écholocalisation",Branch.Ombre,"Un cri révèle créatures et ressources, même à travers les murs","Le cri attire les prédateurs",D(Drive.Dark),new(){Sense=1.5f}){Recessive=true,Parts=S("oreille"),Power="echo"},
        new("camouflage","Camouflage",Branch.Ombre,"Immobile ou lent, tu disparais","Inutile en pleine course",D(Drive.Hunted),new(){Stealth=.5f}){Bars=S("lumiere","carapace")},
        new("lumiere","Bioluminescence",Branch.Ombre,"Éclaire sans torche, plaît aux autres","Visible de très loin",D(Drive.Dark,Drive.Fungus),new(){Night=.35f,Social=1,Stealth=-.35f}){Bars=S("camouflage"),Parts=S("lanterne")},
        new("flair","Flair",Branch.Ombre,"Repère les ressources et l’odeur du sang","Les odeurs fortes désorientent en marais",D(Drive.Hunger,Drive.Meat),new(){Sense=2}){Parts=S("antenne","felin")},

        new("branchies","Branchies adultes",Branch.Eau,"Respire sous l’eau sans limite","Se dessèche dans le désert",D(Drive.Water),new(){Swim=.2f,Heat=-6}){Bars=S("poumons"),Parts=S("ouies","nageoire","caudale")},
        new("poumons","Grands poumons",Branch.Eau,"Endurance et longue apnée","Ne respirera jamais sous l’eau",D(Drive.Run,Drive.Climb),new(){Stamina=.4f}){Bars=S("branchies")},
        new("hydro","Corps fuselé",Branch.Eau,"Nage très vite","Plus maladroit à terre",D(Drive.Water),new(){Swim=.45f,Speed=-.08f}){Needs=S("branchies"),Parts=S("voile")},
        new("electro","Organe électrique",Branch.Eau,"Décharge qui paralyse autour de toi","Coûte beaucoup d’énergie",D(Drive.Water,Drive.Fight),new(){Hunger=.1f}){Needs=S("branchies"),Hidden=true,Power="choc"},

        new("coureur","Tendons longs",Branch.Mouvement,"Course plus rapide","Os plus exposés aux chutes",D(Drive.Run,Drive.Hunted),new(){Speed=.16f,Stamina=.1f,Hunger=.07f}){Parts=S("echasse")},
        new("bondisseur","Pattes à ressort",Branch.Mouvement,"Saute par-dessus les obstacles","Moins stable au combat",D(Drive.Run,Drive.Climb),new(){Jump=2.4f,Armor=-.4f}){Parts=S("sauteuse")},
        new("grimpeur","Griffes d’accroche",Branch.Mouvement,"Grimpe les falaises","Griffes gênantes pour l’artisanat",D(Drive.Climb),new(){Craft=-.3f,Damage=.08f}){Parts=S("griffe")},
        new("fouisseur","Griffes fouisseuses",Branch.Mouvement,"Creuse des galeries et descend sous terre","Marche plus lente",D(Drive.Dig,Drive.Dark),new(){Dig=2,Speed=-.05f}){Parts=S("pelle")},
        new("planeur","Membranes",Branch.Mouvement,"Plane et ne craint plus les chutes","Corps plus fragile",D(Drive.Climb,Drive.Run),new(){Armor=-.8f,Life=-.08f}){Bars=S("carapace","geant"),Parts=S("aile")},
        new("vol","Vol battu",Branch.Mouvement,"S’envole tant que l’endurance tient","Faim accrue, corps léger obligatoire",D(Drive.Climb),new(){Hunger=.2f,Life=-.1f}){Needs=S("planeur"),Bars=S("graisse","geant"),Recessive=true,Parts=S("voilure")},
        new("geant","Gigantisme",Branch.Mouvement,"Taille, force et vie en hausse","Appétit énorme, impossible à cacher",D(Drive.Meat,Drive.Plant),new(){Size=.32f,Life=.4f,Damage=.2f,Hunger=.4f,Stealth=-.3f,Carry=2}){Bars=S("nain","planeur","vol")},
        new("nain","Petite taille",Branch.Mouvement,"Mange peu, se faufile, échappe aux regards","Moins de vie et de force",D(Drive.Hunger,Drive.Hunted),new(){Size=-.24f,Life=-.2f,Damage=-.12f,Hunger=-.32f,Stealth=.25f}){Bars=S("geant")},

        new("doigts","Doigts opposables",Branch.Esprit,"Fabrique des outils complets","Mains fragiles au combat",D(Drive.Craft),new(){Craft=1,Damage=-.04f}){Parts=S("main")},
        new("dexterite","Dextérité",Branch.Esprit,"Travaille le métal, objets de meilleure qualité","Demande un corps reposé",D(Drive.Craft),new(){Craft=1.2f}){Needs=S("doigts"),Parts=S("mainhabile")},
        new("cerveau","Cortex développé",Branch.Esprit,"Devine des recettes, prépare la tribu","Cerveau gourmand",D(Drive.Craft,Drive.Social),new(){Craft=.4f,Hunger=.14f,Pack=1}),
        new("transmission","Transmission",Branch.Esprit,"Les petits héritent de la maîtrise des parents","Enfance plus longue",D(Drive.Social),new(){Social=.6f}){Needs=S("cerveau")},
        new("chant","Chant envoûtant",Branch.Esprit,"Apprivoise plus facilement","S’entend de loin",D(Drive.Social),new(){Social=2.5f,Stealth=-.1f}){Bars=S("peautoxique","solitaire"),Parts=S("plume","crete")},
        new("alpha","Phéromones d’alpha",Branch.Esprit,"Meute plus grande et plus loyale","Défie les grands prédateurs",D(Drive.Fight,Drive.Social),new(){Pack=3,Social=1}){Bars=S("solitaire")},
        new("solitaire","Instinct solitaire",Branch.Esprit,"Seul, frappe plus fort et passe inaperçu","Un seul compagnon possible",D(Drive.Fight,Drive.Hunted),new(){Damage=.3f,Stealth=.25f,Pack=-9}){Bars=S("alpha","chant")},

        new("regen","Régénération",Branch.Metabolisme,"Les blessures se referment seules","Faim accrue",D(Drive.Wound),new(){Regen=1,Hunger=.22f}){Recessive=true,Hidden=true},
        new("immunite","Immunité forte",Branch.Metabolisme,"Résiste aux maladies et infections","Fièvres plus fatigantes",D(Drive.Toxic,Drive.Wound),new(){Immune=.7f}),
        new("hibernation","Sommeil profond",Branch.Metabolisme,"Dort sans avoir faim et guérit deux fois plus vite","Réveil lent en cas d’attaque",D(Drive.Cold,Drive.Hunger),new(){Hunger=-.06f,Cold=4}),
        new("fertile","Ponte abondante",Branch.Metabolisme,"Deux œufs par ponte","Vie plus courte",D(Drive.Social,Drive.Plant),new(){Fertility=1,Life=-.06f}),
        new("carnassier","Carnassier",Branch.Metabolisme,"La viande nourrit mieux, morsure plus forte","Les plantes ne nourrissent presque plus",D(Drive.Meat,Drive.Fight),new(){Damage=.25f}){Bars=S("ruminant","photosynthese"),Parts=S("crocs")},
        new("ruminant","Panse de ruminant",Branch.Metabolisme,"Digère feuilles, fibres et bois","La viande rend malade",D(Drive.Plant),new(){Life=.1f}){Bars=S("carnassier")},
        new("photosynthese","Photosynthèse",Branch.Metabolisme,"Le soleil nourrit","Affaibli dans le noir",D(Drive.Plant,Drive.Heat),new(){Hunger=-.1f}){Needs=S("ruminant"),Bars=S("fourrure","carnassier"),Recessive=true,Hidden=true,Parts=S("feuilles")},
        new("soie","Glande à soie",Branch.Metabolisme,"Produit de la fibre en permanence","Un peu plus de faim",D(Drive.Craft,Drive.Plant),new(){Hunger=.06f}),

        new("osfragiles","Os fragiles",Branch.Defaut,"","Chutes et coups cassent les os",D(),new(){Armor=-1.2f}){Recessive=true},
        new("albinos","Albinisme",Branch.Defaut,"","Le soleil brûle, visible de loin",D(),new(){Heat=-8,Stealth=-.2f}){Recessive=true},
        new("goinfre","Appétit sans fin",Branch.Defaut,"","Faim bien plus rapide",D(),new(){Hunger=.28f}){Recessive=true},
        new("sterile","Stérilité",Branch.Defaut,"","Aucune descendance possible",D(),new(){Fertility=-9}){Recessive=true},
        new("immunodef","Défenses faibles",Branch.Defaut,"","Tombe souvent malade",D(),new(){Immune=-.6f}){Recessive=true},
        new("myope","Myopie",Branch.Defaut,"","Perçoit mal ce qui l’entoure",D(),new(){Sense=-2}){Recessive=true}
    };
    public static readonly Synergy[] Synergies={
        new("feu","lithophage","Forge vivante","Le métal fondu dans le ventre donne des objets de meilleure qualité",new(){Craft=.8f}),
        new("venin","epineux","Herse venimeuse","Les épines injectent le venin",new(){Spikes=.8f}),
        new("camouflage","nocturne","Spectre","Une attaque surprise de nuit fait très mal",new(){Damage=.1f,Stealth=.15f}),
        new("echo","fouisseur","Maître des galeries","Creuse plus vite et sent le minerai",new(){Dig=1.2f}),
        new("fourrure","graisse","Banquise","Le blizzard ne fait plus peur",new(){Cold=12}),
        new("hydro","branchies","Torpille","Ruée dévastatrice sous l’eau",new(){Swim=.2f}),
        new("alpha","chant","Grande voix","Une meute entière répond à l’appel",new(){Pack=2}),
        new("carnassier","coureur","Chasse à courre","La poursuite ne fatigue presque plus",new(){Stamina=.25f}),
        new("mycophage","lumiere","Lueur fongique","Les champignons redonnent de l’énergie",new(){Hunger=-.1f}),
        new("ruminant","geant","Colosse paisible","Les prédateurs hésitent",new(){Armor=1.2f}),
        new("carapace","epineux","Forteresse","Presque impossible à mordre",new(){Armor=1.2f,Spikes=.4f}),
        new("regen","hibernation","Renaissance","Une nuit efface toutes les blessures",new(){Regen=.8f}),
        new("cerveau","dexterite","Ingénieur","Les outils s’usent deux fois moins vite",new(){Craft=.6f}),
        new("planeur","solitaire","Rapace","Une attaque en piqué frappe double",new(){Damage=.12f})
    };
    static readonly Dictionary<string,Trait> byId=All.ToDictionary(t=>t.Id);
    public static Trait Get(string id)=>byId[id];
    public static bool Is(string id)=>byId.ContainsKey(id);
    // Toute adaptation a son équivalent sans elle : aucune lignée n’est condamnée faute du bon gène.
    static readonly Dictionary<string,string> without=new(){
        ["sangchaud"]="un feu et des repas chauds",["sangfroid"]="des réserves au coffre",["fourrure"]="un manteau, un feu, ou suivre les troupeaux",["graisse"]="un coffre plein avant l’hiver",["sudation"]="une tunique, l’eau, voyager la nuit",["ignifuge"]="une cuirasse d’obsidienne",["feu"]="un feu de camp et une torche",["braise"]="un fourneau",
        ["foie"]="des antidotes",["venin"]="une lance venimeuse",["mycophage"]="trier les champignons",["spores"]="des pièges",["peautoxique"]="une palissade",
        ["broyeur"]="une pioche de pierre",["lithophage"]="cuisiner davantage",["carapace"]="une armure d’os",["epineux"]="des pièges autour du camp",["cristallin"]="une cuirasse",
        ["nocturne"]="une torche",["echo"]="une lampe et une carte",["camouflage"]="marcher lentement, cape de feuilles",["lumiere"]="une torche",["flair"]="des éclaireurs dans la meute",
        ["branchies"]="remonter respirer",["poumons"]="s’arrêter pour souffler",["hydro"]="longer la rive",["electro"]="chasser à plusieurs",
        ["coureur"]="se cacher plutôt que fuir",["bondisseur"]="contourner",["grimpeur"]="chercher un col",["fouisseur"]="une pioche et une grotte",["planeur"]="descendre sans sauter",["vol"]="marcher, longtemps",["geant"]="une meute nombreuse",["nain"]="une lance",
        ["doigts"]="la pince, pour les outils simples",["dexterite"]="échanger, ou se passer du métal",["cerveau"]="tâtonner pour trouver les recettes",["transmission"]="pratiquer de nouveau à chaque vie",["chant"]="offrir à manger",["alpha"]="nourrir souvent sa meute",["solitaire"]="s’entourer",
        ["regen"]="onguents et sommeil",["immunite"]="antidotes et masque",["hibernation"]="un abri",["fertile"]="pondre plus souvent",["carnassier"]="cuire la viande",["ruminant"]="varier les repas",["photosynthese"]="un potager",["soie"]="couper des roseaux" };
    public static string Without(string id)=>without.GetValueOrDefault(id,"");
    // Ce que le choix d’une mutation ferme pour toute la lignée : ses contraires, puis ce qui dépendait d’eux.
    public static HashSet<string> Shuts(string id)
    {
        var gone=All.Where(t=>t.Id!=id && (Get(id).Bars.Contains(t.Id)||t.Bars.Contains(id))).Select(t=>t.Id).ToHashSet();
        for(bool more=true;more;) { more=false; foreach(var t in All) if(!gone.Contains(t.Id) && t.Needs.Any(gone.Contains)) { gone.Add(t.Id); more=true; } }
        return gone;
    }
    public static IEnumerable<Trait> Opens(string id)=>All.Where(t=>t.Needs.Contains(id));
    // Pièce de l’éditeur → mutation qui la donne.
    public static readonly Dictionary<string,string> PartSource=All.SelectMany(t=>t.Parts.Select(p=>(p,t.Id))).ToDictionary(x=>x.p,x=>x.Id);
}

// Génome diploïde : deux copies de chaque gène, une par parent.
public sealed class Genes
{
    public static readonly string[] Loci={"Taille","Vigueur","Force","Vitesse","Appétit","Longévité","Instinct"};
    // Bit 1 : copie du premier parent. Bit 2 : copie du second.
    public Dictionary<string,int> Copies { get; set; }=new();
    public Dictionary<string,float> Mastery { get; set; }=new();
    public float[] Body { get; set; }=new float[14];
    public int Id { get; set; }
    public int[] Parents { get; set; }=new int[2];
    public int Generation { get; set; }=1;

    public Genes Clone()=>new(){Copies=new(Copies),Mastery=new(Mastery),Body=Body.ToArray(),Id=Id,Parents=Parents.ToArray(),Generation=Generation};
    public float Locus(int i)=>(Body[2*i]+Body[2*i+1])*.5f;
    public int Level(string id)
    {
        int mask=Copies.GetValueOrDefault(id);
        if(mask==0) return 0;
        var t=Tree.Get(id);
        if(t.Recessive && mask!=3) return 0;
        return Math.Min(3,(mask==3?2:1)+(Mastery.GetValueOrDefault(id)>=1?1:0));
    }
    public bool Has(string id)=>Level(id)>0;
    public bool Carries(string id)=>Copies.GetValueOrDefault(id)!=0 && Level(id)==0;
    public IEnumerable<string> Expressed=>Copies.Keys.Where(Has);
    public static float Weight(int level)=>level switch { 0=>0,1=>.7f,2=>1,_=>1.35f };
    public Mods Effect()
    {
        Mods m=default;
        foreach(var id in Expressed)
        {
            var t=Tree.Get(id); int level=Level(id);
            m+=t.M*(t.Flaw?1:Weight(level));
        }
        foreach(var s in Synergies) m+=s.M;
        m.Size+=Locus(0)*.12f; m.Life+=Locus(1)*.15f; m.Damage+=Locus(2)*.14f; m.Speed+=Locus(3)*.08f; m.Hunger+=Locus(4)*.12f; m.Sense+=Locus(6)*.8f;
        return m;
    }
    public IEnumerable<Synergy> Synergies=>Tree.Synergies.Where(s=>Has(s.A)&&Has(s.B));

    // Une mutation acquise s’inscrit dans la lignée. Un gène récessif doit être porté en double pour s’exprimer.
    public void Acquire(string id) { Copies[id]=Tree.Get(id).Recessive?3:Copies.GetValueOrDefault(id)==0?1:3; }
    public bool Practice(string id,float amount)
    {
        if(!Has(id)) return false;
        float before=Mastery.GetValueOrDefault(id);
        Mastery[id]=Math.Min(1,before+amount);
        return before<1 && Mastery[id]>=1;
    }
    public string Obstacle(Trait t)
    {
        foreach(var n in t.Needs) if(!Has(n)) return "Demande "+Tree.Get(n).Name;
        foreach(var b in t.Bars) if(Has(b)) return "Incompatible avec "+Tree.Get(b).Name;
        foreach(var id in Expressed) if(Tree.Get(id).Bars.Contains(t.Id)) return "Incompatible avec "+Tree.Get(id).Name;
        return "";
    }
    // Pour un cœur de titan : seules les incompatibilités comptent, les prérequis sont accordés avec la mutation.
    public string Bars(Trait t) { foreach(var id in t.Needs.Append(t.Id)) { var x=Tree.Get(id); foreach(var b in x.Bars) if(Has(b)) return b; foreach(var e in Expressed) if(Tree.Get(e).Bars.Contains(id)) return e; } return ""; }
    public static Genes Founder(Random r,int id,float spread=.6f)
    {
        var g=new Genes{Id=id};
        for(int i=0;i<14;i++) g.Body[i]=(r.NextSingle()*2-1)*spread;
        var flaws=Tree.All.Where(t=>t.Flaw).ToArray();
        if(r.Next(3)==0) g.Copies[flaws[r.Next(flaws.Length)].Id]=1;
        return g;
    }
    public static bool Kin(Genes a,Genes b)=>a.Id==b.Id || a.Parents.Contains(b.Id) || b.Parents.Contains(a.Id) || a.Parents.Any(p=>p!=0 && b.Parents.Contains(p));

    // Durée d’une vie avant que la vigueur ne décline, en secondes.
    public float Span(Mods m)=>2700*(1+Locus(5)*.25f)*(1+m.Life*.3f);
    // Le mode de vie d’un parent peut favoriser un caractère chez le petit, sans jamais le garantir. Le pelage sert de premier essai.
    static float Lean(string id,float[] lived)=>id=="fourrure"?Math.Min(.35f,Tree.Get(id).From.Average(d=>lived[(int)d])*.02f):0;

    // L’adresse acquise reste à celui qui a pratiqué. Seule la Transmission en lègue une part.
    void Teach(Genes a,Genes? b) { if(!(a.Has("transmission")||b?.Has("transmission")==true)) return; foreach(var id in Copies.Keys) { float m=Math.Max(a.Mastery.GetValueOrDefault(id),b?.Mastery.GetValueOrDefault(id)??0)*.6f; if(m>0) Mastery[id]=m; } }
    void Settle(Random r)
    {
        for(int i=0;i<14;i++) Body[i]=Math.Clamp(Body[i],-1.6f,1.6f);
        // Deux gènes incompatibles ne s’expriment pas ensemble : l’un des deux disparaît.
        foreach(var x in Expressed.ToArray()) foreach(var y in Tree.Get(x).Bars) if(Has(x)&&Has(y)) Copies.Remove(r.Next(2)==0?x:y);
        foreach(var x in Expressed.ToArray()) if(Tree.Get(x).Needs.Any(n=>!Copies.ContainsKey(n))) Copies.Remove(x);
    }
    // Ponte à deux : chaque parent donne une copie sur deux.
    public static Genes Cross(Genes a,Genes b,Random r,int id,float[] lived)
    {
        var child=new Genes{Id=id,Parents=new[]{a.Id,b.Id},Generation=Math.Max(a.Generation,b.Generation)+1};
        foreach(var t in Tree.All)
        {
            int Gamete(Genes g,float lean) { int m=g.Copies.GetValueOrDefault(t.Id); return m==3?1:m==0?0:r.NextSingle()<.5f+lean?1:0; }
            int mask=Gamete(a,Lean(t.Id,lived))|Gamete(b,0)<<1;
            if(mask!=0) child.Copies[t.Id]=mask;
        }
        child.Teach(a,b);
        for(int i=0;i<7;i++) { child.Body[2*i]=a.Body[2*i+r.Next(2)]+(r.NextSingle()-.5f)*.3f; child.Body[2*i+1]=b.Body[2*i+r.Next(2)]+(r.NextSingle()-.5f)*.3f; }
        // Mutation spontanée, orientée par le vécu du parent.
        if(r.NextSingle()<.3f)
        {
            var pool=Tree.All.Where(t=>!t.Flaw && !child.Copies.ContainsKey(t.Id)).ToArray();
            var pick=Weighted(pool,t=>.4f+t.From.Sum(d=>lived[(int)d])*.05f,r);
            if(pick!=null) child.Copies[pick.Id]=1;
        }
        // La consanguinité réveille les défauts récessifs.
        bool kin=Kin(a,b);
        if(r.NextSingle()<(kin?.5f:.07f)) { var f=Tree.All.Where(t=>t.Flaw).ToArray(); child.Copies[f[r.Next(f.Length)].Id]=kin?3:1; }
        child.Settle(r); return child;
    }
    // Ponte solitaire : le petit est une copie, défauts compris, et aucun sang neuf ne vient les masquer.
    public static Genes Alone(Genes a,Random r,int id,bool safe=false)
    {
        var child=a.Clone(); child.Id=id; child.Parents=new[]{a.Id,0}; child.Generation=a.Generation+1; child.Mastery.Clear(); child.Teach(a,null);
        for(int i=0;i<14;i++) child.Body[i]+=(r.NextSingle()-.5f)*.35f;
        if(!safe) foreach(var f in Tree.All.Where(t=>t.Flaw)) { int m=child.Copies.GetValueOrDefault(f.Id); if(m is 1 or 2 && r.Next(3)==0) child.Copies[f.Id]=3; else if(m==0 && r.NextSingle()<.035f) child.Copies[f.Id]=1; }
        child.Settle(r); return child;
    }
    public static T? Weighted<T>(IReadOnlyList<T> list,Func<T,float> weight,Random r) where T:class
    {
        float total=list.Sum(weight); if(total<=0 || list.Count==0) return null;
        float roll=r.NextSingle()*total;
        foreach(var x in list) { roll-=weight(x); if(roll<=0) return x; }
        return list[^1];
    }

    public bool Valid()=>Copies!=null && Mastery!=null && Body is {Length:14} && Parents is {Length:2} && Copies.Keys.All(Tree.Is) && Mastery.Keys.All(Tree.Is) && Copies.Values.All(v=>v is >=0 and <=3) && Body.All(float.IsFinite);
}
