using Godot;
using System;
using System.Collections.Generic;

namespace Continuum;

public enum Biome { Lagoon, Ocean, Shore, Forest, Jungle, Swamp, Desert, Volcano, Snow, Crystal, Cave, Deep }

public sealed record BiomeInfo(string Name,float Temp,string Ground,string Rock,string Hazard,Drive[] Lived);

public static class Biomes
{
    public static readonly BiomeInfo[] All={
        new("Lagon",19,"cbb988","8f8a80","Peu de dangers près du bord",new[]{Drive.Water}),
        new("Océan",13,"b9a67c","77736c","Courants froids et géants",new[]{Drive.Water}),
        new("Rivage",21,"d9bf86","948b80","Marées et charognards",Array.Empty<Drive>()),
        new("Forêt",17,"5f8c3a","7d756c","Meutes de chasseurs la nuit",new[]{Drive.Plant}),
        new("Jungle",29,"2f7a38","5f665a","Humide, bruyante, pleine d’embuscades",new[]{Drive.Plant,Drive.Hunted,Drive.Climb}),
        new("Marais",21,"5b6b3d","4f5146","Gaz toxiques et fièvres",new[]{Drive.Toxic,Drive.Fungus}),
        new("Désert",38,"d3b27c","b08a62","Brûlant le jour, glacial la nuit",new[]{Drive.Heat,Drive.Hunger}),
        new("Volcan",46,"4a3f42","2f2a30","Lave, cendres et éruptions",new[]{Drive.Heat,Drive.Mineral}),
        new("Neiges",-14,"cfdbe6","8f9aa8","Le froid tue en quelques minutes",new[]{Drive.Cold}),
        new("Terres cristallines",7,"8f8aa6","6b6488","Foudre et gardiens de verre",new[]{Drive.Crystal,Drive.Mineral}),
        new("Grottes",9,"5a5560","443f4a","Noir complet",new[]{Drive.Dark}),
        new("Profondeurs",35,"4b3436","2f2226","Lave, vapeurs, choses anciennes",new[]{Drive.Dark,Drive.Heat,Drive.Mineral})
    };
    public static BiomeInfo Of(Biome b)=>All[(int)b];
}

public enum PropKind { Kelp, Coral, Fan, Pebble, Boulder, Tree, Palm, Pine, Bush, Grass, Ore, Micro,
    Kapok, Mangrove, Reed, Nightshade, Cactus, DeadTree, FrostBush, Pepper, Obsidian, Vent, Shard, Shroom, Amanita, Glowcap, Iron, Stalagmite, Bones, Shells, Flint, Root }

// Ce que donne chaque élément du décor, et l’outil qu’il exige.
public sealed record Yield((string Id,int Min,int Max,float Chance)[] Drops,int Hits,int Axe=0,int Pick=0,float Regrow=170,bool Solid=false);
public static class Harvests
{
    static (string,int,int,float)[] L(params (string,int,int,float)[] x)=>x;
    static readonly Dictionary<PropKind,Yield> table=new(){
        [PropKind.Kelp]=new(L(("algue",1,2,1),("fibre",0,1,.4f)),2),
        [PropKind.Coral]=new(L(("coquillage",1,2,1),("pierre",0,1,.3f)),3),
        [PropKind.Pebble]=new(L(("pierre",1,1,1),("silex",0,1,.3f)),1),
        [PropKind.Boulder]=new(L(("pierre",2,4,1),("silex",0,2,.45f)),6,0,1,300,true),
        [PropKind.Tree]=new(L(("bois",2,4,1),("fibre",0,2,.6f),("graine",0,1,.3f)),6,1,0,300,true),
        [PropKind.Palm]=new(L(("bois",1,2,1),("noix",1,2,.85f),("fibre",1,2,.6f)),5,1,0,260,true),
        [PropKind.Pine]=new(L(("bois",3,5,1),("graine",0,2,.4f)),7,1,0,320,true),
        [PropKind.Bush]=new(L(("baie",2,4,1),("graine",0,1,.3f)),1,0,0,210),
        [PropKind.Reed]=new(L(("fibre",2,3,1)),1,0,0,150),
        [PropKind.Ore]=new(L(("cuivre",1,3,1),("pierre",1,2,.6f)),6,0,2,420,true),
        [PropKind.Kapok]=new(L(("bois",4,6,1),("fibre",1,3,.8f),("ambre",1,1,.22f)),9,1,0,420,true),
        [PropKind.Mangrove]=new(L(("bois",2,3,1),("racine",0,1,.5f)),6,1,0,300,true),
        [PropKind.Nightshade]=new(L(("belladone",1,2,1)),1,0,0,240),
        [PropKind.Cactus]=new(L(("cactus",1,2,1),("fibre",1,2,.6f)),3,0,0,260,true),
        [PropKind.DeadTree]=new(L(("bois",2,3,1)),4,0,0,320,true),
        [PropKind.FrostBush]=new(L(("givre",1,3,1)),1,0,0,240),
        [PropKind.Pepper]=new(L(("piment",1,2,1)),1,0,0,240),
        [PropKind.Obsidian]=new(L(("obsidienne",1,2,1)),7,0,2,460,true),
        [PropKind.Vent]=new(L(("soufre",1,2,1)),3,0,1,300),
        [PropKind.Shard]=new(L(("cristal",1,2,1)),7,0,3,460,true),
        [PropKind.Shroom]=new(L(("champignon",1,2,1)),1,0,0,200),
        [PropKind.Amanita]=new(L(("amanite",1,2,1)),1,0,0,220),
        [PropKind.Glowcap]=new(L(("lumichampi",1,3,1)),2,0,0,240),
        [PropKind.Iron]=new(L(("fer",1,3,1),("pierre",1,2,.6f)),7,0,3,500,true),
        [PropKind.Stalagmite]=new(L(("pierre",2,4,1),("silex",0,1,.4f)),5,0,1,360,true),
        [PropKind.Bones]=new(L(("os",1,3,1)),2,0,0,300),
        [PropKind.Shells]=new(L(("coquillage",1,3,1)),1,0,0,220),
        [PropKind.Flint]=new(L(("silex",1,3,1)),2,0,0,260),
        [PropKind.Root]=new(L(("racine",1,2,1)),2,0,0,220),
    };
    public static Yield? Of(PropKind k)=>table.GetValueOrDefault(k);
}
