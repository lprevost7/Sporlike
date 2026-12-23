using System;
using System.Collections.Generic;
using System.Linq;
using Project = Campaign.Project;

internal sealed class Workshop
{
    internal const int Width=9,Height=6,Size=Width*Height;
    internal const int Mine=9,Smelter=12,Press=15,Depot=17;
    public const int Ore=1,Metal=2,Tools=3;
    public enum Tile { Empty, Belt, Loader, Furnace, Press, Depot, Storage, Splitter, Drill, Turbine, MetalLoader }
    public enum State { Idle, Moving, Missing, Blocked, Gap, Power, Disabled, Wrong, Full, Closed }
    public static readonly string[] Names={"Retirer","Tapis","Minerai","Fonderie","Presse","Sortie","Entrepôt","Aiguilleur","Foreuse","Turbine","Métal"};
    public static readonly string[] Goods={"Vide","4 minerais","2 métaux","1 outil"};
    public static readonly string[] Hints={
        "Restitue les matériaux et les lots.",
        "Avance d’une case par cycle.",
        "Prélève 4 minerais du grenier.",
        "4 minerais → 2 métaux · 1 énergie",
        "2 métaux → 1 outil · 2 énergies",
        "Livre les lots au stock commun.",
        "Stocke 5 lots en ordre d’arrivée.",
        "Alterne tout droit et à droite.",
        "Extrait 4 minerais · 3 énergies",
        "Ajoute 3 énergies par cycle.",
        "Prélève 2 métaux du grenier."
    };
    public static readonly string[] Reasons={
        "En attente","En service","Stock insuffisant","Case suivante occupée",
        "Trajet interrompu","Puissance insuffisante","Réseau coupé",
        "Entrée incompatible","Entrepôt saturé","Machine arrêtée"
    };
    static readonly int[] Costs={0,0,3,6,6,2,4,3,10,12,3};
    public int[] Paths=new int[Size], Lots=new int[Size];
    public Tile[] Tiles=new Tile[Size];
    public List<int>[] Queues=Enumerable.Range(0,Size).Select(_=>new List<int>()).ToArray();
    public bool[] Alternate=new bool[Size];
    public State[] Status=new State[Size];
    public int Delivered,Smelted,Pressed,Drilled,OreTaken,MetalTaken,EnergySpent,LastLoad,LastDemand;
    public int[] Recent=new int[30];
    public int Clock;
    public bool Feeding=true,Drilling=true;
    public int Pending=>Lots.Count(x=>x!=0)+Queues.Sum(q=>q.Count);
    public int Count(Tile t)=>Tiles.Count(x=>x==t);
    public int Blocked=>Status.Count(s=>s is State.Blocked or State.Gap or State.Wrong or State.Full or State.Power);
    public Workshop()=>Starter();

    void Starter()
    {
        Array.Clear(Tiles);
        for(int i=Mine;i<=Depot;i++) Tiles[i]=Tile.Belt;
        Tiles[Mine]=Tile.Loader; Tiles[Smelter]=Tile.Furnace; Tiles[Press]=Tile.Press; Tiles[Depot]=Tile.Depot;
        Restore();
    }

    public bool UpgradeAndValidate(int version)
    {
        if(Paths==null || Lots==null) return false;
        if(version<=5 && Paths.Length==27 && Lots.Length==27)
        {
            // Les 27 anciennes cases gardaient toutes un tapis quand elles étaient libres.
            StarterLayoutForMigration();
            Array.Resize(ref Paths,Size);
            Array.Resize(ref Lots,Size);
        }
        if(Paths.Length!=Size || Lots.Length!=Size || Tiles?.Length!=Size || Queues?.Length!=Size ||
           Alternate?.Length!=Size || Status?.Length!=Size || Recent?.Length!=30 || (uint)Clock>=30) return false;
        for(int i=0;i<Size;i++)
            if((uint)Paths[i]>3 || (uint)Lots[i]>Tools || !Enum.IsDefined(Tiles[i]) || !Enum.IsDefined(Status[i]) ||
               Queues[i]==null || Queues[i].Count>4 || Queues[i].Any(n=>n<Ore || n>Tools) ||
               (Queues[i].Count>0 && (Tiles[i]!=Tile.Storage || Lots[i]==0)) ||
               (Lots[i]!=0 && Tiles[i] is Tile.Empty or Tile.Turbine)) return false;
        return true;
    }

    void StarterLayoutForMigration()
    {
        Tiles=new Tile[Size];
        Array.Fill(Tiles,Tile.Belt,0,27);
        Tiles[Mine]=Tile.Loader; Tiles[Smelter]=Tile.Furnace; Tiles[Press]=Tile.Press; Tiles[Depot]=Tile.Depot;
    }

    public void Restore()
    {
        Array.Clear(Paths);
        Array.Clear(Alternate);
        Array.Clear(Status);
    }
    public void Turn(int i)
    {
        if((uint)i>=Size || Tiles[i] is Tile.Empty or Tile.Depot or Tile.Turbine) return;
        Paths[i]=(Paths[i]+1)%4;
        Status[i]=State.Idle;
    }
    public int Price(Tile type)=>type is Tile.Loader or Tile.Furnace or Tile.Press or Tile.Depot && Count(type)==0
        ? 0 : Costs[(int)type];
    int Refund(Tile type)=>type is Tile.Loader or Tile.Furnace or Tile.Press or Tile.Depot && Count(type)==1
        ? 0 : Costs[(int)type];

    static void Return(Campaign city,int lot)
    {
        if(lot==Ore) city.Ore+=4;
        else if(lot==Metal) city.Metal+=2;
        else if(lot==Tools) city.Tools++;
    }
    void Unload(Campaign city,int i)
    {
        Return(city,Lots[i]);
        Lots[i]=0;
        foreach(int lot in Queues[i]) Return(city,lot);
        Queues[i].Clear();
    }

    public string Place(Campaign city,int i,Tile type,int direction)
    {
        if(!city.Has(Project.Belt) || (uint)i>=Size || (uint)direction>3 || !Enum.IsDefined(type)) return "Placement indisponible.";
        if(type==Tile.Drill && !city.Has(Project.Robots)) return "La foreuse nécessite la robotique.";
        if(Tiles[i]==type)
        {
            Paths[i]=direction;
            Status[i]=State.Idle;
            return "";
        }
        if(type!=Tile.Empty && Tiles[i]!=Tile.Empty) return "Retire la pièce en place avant de reconstruire.";
        int price=Price(type);
        if(city.Metal<price) return "Métal insuffisant.";
        if(type==Tile.Empty)
        {
            city.Metal+=Refund(Tiles[i]);
            Unload(city,i);
        }
        city.Metal-=price;
        Tiles[i]=type;
        Paths[i]=direction;
        Alternate[i]=false;
        Status[i]=State.Idle;
        return "";
    }

    public void Reclaim(Campaign city)
    {
        for(int i=0;i<Size;i++)
        {
            city.Metal+=Refund(Tiles[i]);
            Unload(city,i);
            Tiles[i]=Tile.Empty;
        }
        Starter();
    }

    internal static int Destination(int i,int dir)=>dir switch
    {
        0 when i%Width<Width-1=>i+1, 1 when i<Size-Width=>i+Width,
        2 when i%Width>0=>i-1, 3 when i>=Width=>i-Width, _=>-1
    };

    bool Spend(Campaign city,int i,int amount)
    {
        LastDemand+=amount;
        if(city.Power<amount || LastLoad+amount>city.FactoryLimit)
        {
            Status[i]=State.Power;
            return false;
        }
        city.Power-=amount;
        LastLoad+=amount;
        EnergySpent+=amount;
        return true;
    }

    State Space(int dest,int lot)
    {
        if(dest<0 || Tiles[dest]==Tile.Empty) return State.Gap;
        if(Tiles[dest] is Tile.Loader or Tile.MetalLoader or Tile.Drill or Tile.Turbine ||
           (Tiles[dest]==Tile.Furnace && lot!=Ore) || (Tiles[dest]==Tile.Press && lot!=Metal)) return State.Wrong;
        if(Lots[dest]==0) return State.Moving;
        if(Tiles[dest]==Tile.Storage) return Queues[dest].Count<4 ? State.Moving : State.Full;
        return State.Blocked;
    }

    public void Run(Campaign city)
    {
        LastLoad=LastDemand=0;
        Array.Clear(Status);
        Clock=(Clock+1)%Recent.Length;
        Recent[Clock]=0;
        if(!city.Has(Project.Belt)) return;
        if(!city.Grid) { Array.Fill(Status,State.Disabled); return; }
        // Les produits déjà transformés en attente de sortie ne consomment plus de courant.
        for(int k=0;k<Size;k++)
        {
            int i=(k+city.Cycle%Size)%Size;
            int lot=Lots[i];
            if(Tiles[i]==Tile.Depot && lot!=0)
            {
                Return(city,lot); Lots[i]=0;
                Delivered++; Recent[Clock]++; Status[i]=State.Moving;
            }
            if(Tiles[i]==Tile.Furnace && lot==Ore && Spend(city,i,1))
            { Lots[i]=Metal; Smelted++; }
            if(Tiles[i]==Tile.Press && lot==Metal && city.Press && Spend(city,i,2))
            { Lots[i]=Tools; Pressed++; }
            if(Tiles[i]==Tile.Turbine) Status[i]=State.Moving;
        }

        // L'ordre de passage tourne pour éviter de privilégier une branche à une jonction.
        Span<bool> moved=stackalloc bool[Size];
        moved.Clear();
        for(int k=0;k<Size;k++)
        {
            int i=(Size-1-k+city.Cycle%Size)%Size;
            int lot=Lots[i];
            if(lot==0 || moved[i] || Tiles[i]==Tile.Depot || Status[i]==State.Power) continue;
            bool split=Tiles[i]==Tile.Splitter;
            bool right=split && Alternate[i];
            int dest=Destination(i,(Paths[i]+(right?1:0))%4);
            var state=Space(dest,lot);
            if(split && state!=State.Moving)
            {
                right=!right;
                dest=Destination(i,(Paths[i]+(right?1:0))%4);
                state=Space(dest,lot);
            }
            Status[i]=state;
            if(state!=State.Moving) continue;
            if(Lots[dest]!=0) Queues[dest].Add(lot);
            else { Lots[dest]=lot; moved[dest]=true; }
            Lots[i]=0;
            if(Queues[i].Count>0)
            {
                Lots[i]=Queues[i][0];
                Queues[i].RemoveAt(0);
            }
            if(split) Alternate[i]=!right;
        }
        // Alterner aussi les priorités quand les ressources ne suffisent pas à toutes les entrées.
        for(int k=0;k<Size;k++)
        {
            int i=(k+city.Cycle/3%Size)%Size;
            if(Lots[i]!=0 || Tiles[i] is not (Tile.Loader or Tile.MetalLoader or Tile.Drill)) continue;
            if(Tiles[i]==Tile.Drill)
            {
                if(!city.Has(Project.Robots) || !Drilling) { Status[i]=State.Closed; continue; }
                if(city.Cycle%3!=0 || !Spend(city,i,3)) continue;
                Lots[i]=Ore; Drilled++;
            }
            else
            {
                if(!Feeding) { Status[i]=State.Closed; continue; }
                bool ore=Tiles[i]==Tile.Loader;
                if(ore ? city.Ore<4 : city.Metal<2) { Status[i]=State.Missing; continue; }
                if(city.Cycle%2!=0) continue;
                if(ore) { city.Ore-=4; OreTaken+=4; Lots[i]=Ore; }
                else { city.Metal-=2; MetalTaken+=2; Lots[i]=Metal; }
            }
            Status[i]=State.Moving;
        }
    }
}
