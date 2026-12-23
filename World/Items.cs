using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

public enum ItemKind { Food, Raw, Made, Tool, Wear, Bag, Build, Relic }
public enum Diet { None, Plant, Meat, Fungus, Mineral, Wood }
public enum Bench { None, Table, Fire, Furnace, Mortar }

// Ce qu’un objet apporte quand on le mange, et ce qu’il fait quand on l’équipe.
public sealed record Item(string Id,string Name,ItemKind Kind,string Color,string Text)
{
    public Diet Diet; public float Food,Tox,Heal,Warm,Calm; public Drive? Drive;
    public int Stack=8; public float Wear,Damage,Reach,Cold,Heat,Armor,Filter,Light; public int Axe,Pick,Slots; public string Place="";
    public bool Edible=>Diet!=Diet.None;
}
public sealed record Recipe(string Out,int Count,(string Id,int N)[] In,Bench At,int Hands,string Hint);

public sealed class Stack
{
    public string Id { get; set; }="";
    public int N { get; set; }=1;
    public int Q { get; set; }=1;     // 1 brut, 2 correct, 3 fin, 4 chef-d’œuvre
    public float Wear { get; set; }=1;
    public Stack Copy()=>new(){Id=Id,N=N,Q=Q,Wear=Wear};
}

public static class Goods
{
    static Item Food(string id,string name,Diet diet,float food,string color,string text)=>new(id,name,ItemKind.Food,color,text){Diet=diet,Food=food};
    static Item Raw(string id,string name,string color,string text)=>new(id,name,ItemKind.Raw,color,text);
    static Item Made(string id,string name,string color,string text)=>new(id,name,ItemKind.Made,color,text);
    static Item Tool(string id,string name,float wear,string color,string text)=>new(id,name,ItemKind.Tool,color,text){Stack=1,Wear=wear};
    static Item Cloth(string id,string name,float wear,string color,string text)=>new(id,name,ItemKind.Wear,color,text){Stack=1,Wear=wear};
    static Item Build(string id,string name,string color,string text)=>new(id,name,ItemKind.Build,color,text){Stack=3,Place=id};
    public static readonly string[] Quality={"","brut","correct","fin","chef-d’œuvre"};
    public static readonly string[] Benches={"À la main","Établi","Feu","Fourneau","Mortier"};

    public static readonly Item[] All={
        // Aliments bruts
        Food("baie","Baies",Diet.Plant,9,"ff4f6d","Sucrées et sûres"),
        Food("graine","Graines",Diet.Plant,5,"e2c275","Se gardent bien, se plantent"),
        Food("algue","Algues",Diet.Plant,7,"4fbf6b","Salées, nourrissent les nageurs")with{Drive=Drive.Water},
        Food("racine","Racines",Diet.Plant,11,"c98d5a","À déterrer"),
        Food("noix","Noix de palme",Diet.Plant,14,"8a5a33","Coque dure : il faut des mâchoires ou une pierre"),
        Food("cactus","Figue de cactus",Diet.Plant,8,"e0568f","Rafraîchit")with{Warm=-22,Drive=Drive.Heat},
        Food("givre","Baie de givre",Diet.Plant,8,"8fd8ff","Glacée")with{Warm=-16,Drive=Drive.Cold},
        Food("piment","Piment de lave",Diet.Plant,6,"ff5a1f","Brûle la gorge et réchauffe")with{Warm=30,Tox=4,Drive=Drive.Heat},
        Food("belladone","Belladone",Diet.Plant,6,"7a3fa8","Toxique, base des remèdes")with{Tox=34,Drive=Drive.Toxic},
        Food("viande","Viande crue",Diet.Meat,17,"d8483e","Peut rendre malade")with{Tox=7},
        Food("oeuf","Œuf",Diet.Meat,16,"fff0d0","Son propriétaire n’est jamais loin"),
        Food("champignon","Champignon des bois",Diet.Fungus,9,"d9b48a","Doux et nourrissant"),
        Food("amanite","Amanite",Diet.Fungus,8,"e23b3b","Très toxique")with{Tox=42,Drive=Drive.Toxic},
        Food("lumichampi","Lumichampi",Diet.Fungus,10,"67f5e0","Pousse dans le noir")with{Calm=8,Drive=Drive.Dark},
        // Matériaux
        Raw("bois","Bois","9a6b3f","Structure de base")with{Diet=Diet.Wood,Food=4,Tox=12},
        Raw("fibre","Fibres","a8c46a","Se tressent en corde")with{Diet=Diet.Wood,Food=5,Tox=6},
        Raw("pierre","Pierre","9b958d","Lourde et utile")with{Diet=Diet.Mineral,Food=7,Tox=16},
        Raw("silex","Silex","5d6470","Éclats tranchants")with{Diet=Diet.Mineral,Food=6,Tox=18},
        Raw("cuivre","Minerai de cuivre","d9803a","Fond au fourneau")with{Diet=Diet.Mineral,Food=13,Tox=24},
        Raw("fer","Minerai de fer","8f5a4a","Rare en surface")with{Diet=Diet.Mineral,Food=18,Tox=30},
        Raw("cristal","Cristal","a07bff","Vibre au toucher")with{Diet=Diet.Mineral,Food=16,Tox=26,Drive=Drive.Crystal},
        Raw("obsidienne","Obsidienne","2c2438","Née de la lave, coupe tout")with{Diet=Diet.Mineral,Food=15,Tox=30,Drive=Drive.Heat},
        Raw("soufre","Soufre","efe04a","Prend feu facilement")with{Diet=Diet.Mineral,Food=6,Tox=38,Drive=Drive.Heat},
        Raw("os","Os","efe6cf","Solide et léger")with{Diet=Diet.Mineral,Food=6,Tox=9},
        Raw("coquillage","Coquillage","ffc9b5","Nacre dure")with{Diet=Diet.Mineral,Food=6,Tox=9},
        Raw("cuir","Peau brute","b57a4c","À travailler"),
        Raw("fourrure","Fourrure","e9e2d6","Chaude"),
        Raw("venin","Poche de venin","8de04a","À manier avec prudence")with{Diet=Diet.Meat,Food=2,Tox=60,Drive=Drive.Toxic},
        Raw("ambre","Ambre","ffae2b","Résine fossile de la jungle"),
        Raw("ferceleste","Fer céleste","9fe8ff","Tombé du ciel"),
        // Produits
        Made("corde","Corde","c9b070","Lie tout le reste"),
        Made("cuirtanne","Cuir tanné","8f5530","Souple et résistant"),
        Made("charbon","Charbon","2b2b30","Brûle longtemps")with{Diet=Diet.Mineral,Food=3,Tox=-22},
        Made("lingot","Lingot de cuivre","f0a35a","Prêt à forger"),
        Made("acier","Lingot de fer","c9d3dd","Le meilleur des outils"),
        // Repas et remèdes
        Food("grillade","Grillade",Diet.Meat,30,"a5522d","Sûre et nourrissante")with{Heal=5},
        Food("brochette","Brochette forestière",Diet.Fungus,26,"c98148","Champignons et racines")with{Heal=4},
        Food("ration","Ration séchée",Diet.Plant,24,"c79b55","Idéale en voyage"),
        Food("ragout","Ragoût",Diet.Meat,48,"b5532f","Rassasie et réchauffe")with{Heal=14,Warm=24,Calm=20,Stack=4},
        Food("antidote","Antidote",Diet.Plant,2,"7ff0a8","Purge les toxines")with{Tox=-70},
        Food("onguent","Onguent",Diet.Plant,0,"f4d6e6","Referme les plaies, soigne les fractures")with{Heal=40},
        Food("tonique","Tonique boréal",Diet.Plant,4,"9fd6ff","Isole du froid un moment")with{Warm=60,Calm=14},
        // Outils
        Tool("hache","Hache de pierre",90,"9b958d","Coupe le bois trois fois plus vite")with{Axe=2,Damage=6},
        Tool("pioche","Pioche de pierre",90,"9b958d","Entame le cuivre")with{Pick=2,Damage=5},
        Tool("lance","Lance de silex",70,"5d6470","Frappe loin")with{Damage=14,Reach=1.1f},
        Tool("haches","Hache d’obsidienne",150,"2c2438","Tranche tout")with{Axe=3,Damage=13},
        Tool("piochec","Pioche de cuivre",190,"f0a35a","Entame le fer et le cristal")with{Pick=3,Axe=1,Damage=8},
        Tool("piochef","Pioche d’acier",420,"c9d3dd","Rien ne lui résiste")with{Pick=4,Axe=2,Damage=11},
        Tool("lancec","Lance d’acier",320,"c9d3dd","Arme de chasseur de titans")with{Damage=30,Reach=1.4f},
        Tool("lancev","Lance venimeuse",90,"8de04a","Empoisonne la cible")with{Damage=17,Reach=1.1f},
        Tool("torche","Torche",160,"ffb04a","Éclaire, réchauffe et fait peur")with{Light=11,Damage=4,Cold=5},
        Tool("lampe","Lampe de cristal",600,"b79bff","Lumière froide et durable")with{Light=17,Damage=3},
        // Vêtements
        Cloth("cape","Cape de feuilles",140,"6fae4a","Ombre et discrétion")with{Heat=9,Armor=.4f},
        Cloth("manteau","Manteau de fourrure",260,"e9e2d6","Indispensable en montagne")with{Cold=24,Heat=-8,Armor=.8f},
        Cloth("armureos","Armure d’os",220,"efe6cf","Arrête les crocs")with{Armor=3.2f,Cold=2},
        Cloth("tunique","Tunique du désert",240,"e8cf9a","Garde le corps frais")with{Heat=20,Armor=.6f},
        Cloth("cuirasse","Cuirasse d’obsidienne",420,"3b2f4d","Résiste à la lave")with{Armor=5,Heat=16},
        Cloth("masque","Masque filtrant",200,"9fc9b0","Filtre les gaz du marais")with{Filter=.8f,Armor=.3f},
        // Sacs
        new("sacoche","Sacoche",ItemKind.Bag,"b57a4c","+3 emplacements"){Stack=1,Slots=3},
        new("sac","Sac de cuir",ItemKind.Bag,"8f5530","+7 emplacements"){Stack=1,Slots=7},
        new("hotte","Hotte renforcée",ItemKind.Bag,"c9d3dd","+12 emplacements"){Stack=1,Slots=12},
        // Constructions
        Build("feu","Feu de camp","ff9b3d","Chauffe, cuit et éloigne les bêtes"),
        Build("table","Établi","b07a45","Première vraie table de fabrication"),
        Build("four","Fourneau","8a8078","Fond les minerais"),
        Build("mortier","Mortier","b9b2a8","Remèdes et poisons"),
        Build("abri","Abri","9fae5a","Protège du temps, permet de bien dormir"),
        Build("nid","Nid","c9a86a","Pour pondre et couver"),
        Build("coffre","Coffre","9a6b3f","Douze emplacements communs"),
        Build("mur","Palissade","8a6238","Bloque les bêtes"),
        Build("piege","Piège à pointes","7a7f88","Blesse ce qui marche dessus"),
        Build("semis","Potager","7fb544","Trois graines, une récolte par jour"),
        new("totem","Totem tribal",ItemKind.Build,"ffcf5a","Fonde la tribu"){Stack=1,Place="totem"},
        // Trophées
        new("coeur","Cœur de titan",ItemKind.Relic,"ff3f6e","Bat encore. Rend une mutation enfouie possible"){Stack=5},
    };
    static readonly Dictionary<string,Item> byId=All.ToDictionary(i=>i.Id);
    public static Item Get(string id)=>byId[id];
    public static bool Is(string id)=>byId.ContainsKey(id);

    static (string,int)[] L(params (string,int)[] x)=>x;
    // Mains : 0 gueule seule, 1 pince ou griffes, 2 main, 3 main habile.
    public static readonly Recipe[] Recipes={
        new("corde",1,L(("fibre",3)),Bench.None,1,"Trois fibres se tressent"),
        new("table",1,L(("bois",6),("pierre",3)),Bench.None,1,"Du bois, de la pierre et des bras"),
        new("feu",1,L(("bois",4),("silex",1)),Bench.None,1,"Le silex fait des étincelles"),
        new("torche",1,L(("bois",1),("fibre",2)),Bench.None,1,"Du bois et des fibres"),
        new("nid",1,L(("fibre",5),("bois",2)),Bench.None,0,"Même sans mains, on tresse un nid"),
        new("hache",1,L(("bois",2),("silex",2),("corde",1)),Bench.Table,1,"Un éclat, un manche, une corde"),
        new("pioche",1,L(("bois",2),("pierre",4),("corde",1)),Bench.Table,1,"Pour entamer le cuivre"),
        new("lance",1,L(("bois",3),("silex",2),("corde",1)),Bench.Table,1,"Garder les crocs à distance"),
        new("sacoche",1,L(("cuir",2),("corde",2)),Bench.Table,1,"Deux peaux cousues"),
        new("cape",1,L(("fibre",8),("corde",1)),Bench.Table,1,"Des feuilles contre le soleil"),
        new("abri",1,L(("bois",8),("fibre",6),("corde",2)),Bench.Table,1,"Quatre murs changent la nuit"),
        new("coffre",1,L(("bois",8),("corde",1)),Bench.Table,1,"Stocker, c’est survivre"),
        new("mur",2,L(("bois",4)),Bench.Table,1,"Du bois planté serré"),
        new("piege",1,L(("bois",2),("os",2),("corde",1)),Bench.Table,1,"Des pointes d’os"),
        new("semis",1,L(("graine",3),("bois",4)),Bench.Table,1,"Trois graines dans un cadre"),
        new("mortier",1,L(("pierre",5),("coquillage",1)),Bench.Table,2,"Un bol de pierre"),
        new("four",1,L(("pierre",10),("silex",2)),Bench.Table,2,"De la pierre autour du feu"),
        new("grillade",1,L(("viande",1)),Bench.Fire,0,"La viande au feu"),
        new("brochette",1,L(("champignon",1),("racine",1)),Bench.Fire,0,"Champignon et racine au feu"),
        new("ration",1,L(("baie",2),("graine",1)),Bench.Fire,1,"Des baies séchées"),
        new("ragout",1,L(("viande",1),("racine",1),("champignon",1)),Bench.Fire,2,"Tout dans le même pot"),
        new("charbon",2,L(("bois",3)),Bench.Fire,1,"Du bois étouffé"),
        new("cuirtanne",1,L(("cuir",2),("coquillage",1)),Bench.Mortar,2,"La nacre assouplit la peau"),
        new("antidote",1,L(("belladone",1),("charbon",1)),Bench.Mortar,1,"Le poison soigne le poison"),
        new("onguent",1,L(("lumichampi",1),("fibre",1)),Bench.Mortar,1,"Un baume qui brille"),
        new("tonique",1,L(("givre",2),("piment",1)),Bench.Mortar,1,"Le chaud et le froid"),
        new("lingot",1,L(("cuivre",2),("charbon",1)),Bench.Furnace,2,"Le cuivre fond"),
        new("acier",1,L(("fer",2),("charbon",2)),Bench.Furnace,3,"Il faut beaucoup de chaleur"),
        new("manteau",1,L(("fourrure",4),("corde",2)),Bench.Table,2,"La peau des autres tient chaud"),
        new("armureos",1,L(("os",8),("corde",3)),Bench.Table,2,"Des côtes sur les côtes"),
        new("tunique",1,L(("cuirtanne",1),("fibre",6),("cactus",1)),Bench.Table,2,"Du cuir souple et des fibres"),
        new("masque",1,L(("cuirtanne",1),("charbon",2),("corde",1)),Bench.Table,2,"Le charbon filtre"),
        new("sac",1,L(("cuirtanne",3),("corde",3)),Bench.Table,2,"Du cuir tanné, beaucoup de corde"),
        new("lancev",1,L(("lance",1),("venin",1)),Bench.Mortar,2,"Une pointe trempée"),
        new("haches",1,L(("bois",2),("obsidienne",3),("corde",2)),Bench.Table,2,"La lave refroidie coupe"),
        new("piochec",1,L(("bois",2),("lingot",3),("corde",1)),Bench.Table,2,"Le métal remplace la pierre"),
        new("cuirasse",1,L(("obsidienne",6),("cuirtanne",2),("lingot",2)),Bench.Table,3,"Armure noire"),
        new("lampe",1,L(("cristal",2),("lingot",1)),Bench.Table,3,"Un cristal ne s’éteint pas"),
        new("piochef",1,L(("bois",2),("acier",3),("cuirtanne",1)),Bench.Table,3,"L’outil des profondeurs"),
        new("lancec",1,L(("bois",2),("acier",2),("coeur",1)),Bench.Table,3,"Un titan aide à en tuer un autre"),
        new("hotte",1,L(("cuirtanne",3),("acier",2),("corde",4)),Bench.Table,3,"Porter un camp entier"),
        new("totem",1,L(("bois",12),("os",4),("ambre",1),("corde",4)),Bench.Table,2,"Un mât, des ancêtres, une goutte d’ambre"),
    };
}

// Emplacements limités : le corps d’abord, le sac ensuite.
public sealed class Kit
{
    public List<Stack?> Slots { get; set; }=new();
    public static Kit Of(int n) { var k=new Kit(); k.Resize(n); return k; }
    public List<Stack> Resize(int n)
    {
        var spill=new List<Stack>();
        while(Slots.Count<n) Slots.Add(null);
        while(Slots.Count>n) { var s=Slots[^1]; Slots.RemoveAt(Slots.Count-1); if(s!=null) { int left=Put(s); if(left>0) { s.N=left; spill.Add(s); } } }
        return spill;
    }
    public int Count(string id)=>Slots.Where(s=>s?.Id==id).Sum(s=>s!.N);
    public bool Empty=>Slots.All(s=>s==null);
    public int Put(Stack x)
    {
        int left=x.N,max=Goods.Get(x.Id).Stack;
        foreach(var s in Slots) if(left>0 && s!=null && s.Id==x.Id && s.Q==x.Q && s.N<max && max>1) { int k=Math.Min(left,max-s.N); s.N+=k; left-=k; }
        for(int i=0;i<Slots.Count && left>0;i++) if(Slots[i]==null) { int k=Math.Min(left,max); Slots[i]=new(){Id=x.Id,N=k,Q=x.Q,Wear=x.Wear}; left-=k; }
        return left;
    }
    public int Put(string id,int n=1,int q=1)=>Put(new Stack{Id=id,N=n,Q=q});
    public int Take(string id,int n)
    {
        for(int i=Slots.Count-1;i>=0 && n>0;i--) if(Slots[i]?.Id==id) { int k=Math.Min(n,Slots[i]!.N); Slots[i]!.N-=k; n-=k; if(Slots[i]!.N<=0) Slots[i]=null; }
        return n;
    }
    public Stack? One(int i) { if((uint)i>=Slots.Count || Slots[i] is not {} s) return null; var one=s.Copy(); one.N=1; if(--s.N<=0) Slots[i]=null; return one; }
    public bool Valid()=>Slots!=null && Slots.Count<=60 && Slots.All(s=>s==null || Goods.Is(s.Id) && s.N is >0 and <=99 && s.Q is >=1 and <=4);
}
