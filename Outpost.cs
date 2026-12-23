using System;
using Project=Campaign.Project;

internal sealed class Outpost
{
    public enum ReturnMode { Crystals, Mixed, Local }
    public string Name="";
    // Noms historiques conservés pour les vols déjà lancés avant la version 1.7.
    public int Yield,Distance,Food,Crystal,Transit,Outbound,Inbound;
    public bool Settled;
    public int Metal,Tools,Work,Progress,Trips,ToolCargo,LocalCargo;
    public bool Enabled=true,Idle;
    public int FoodTarget=24,ToolTarget,Reserve=6,Minimum=1;
    public ReturnMode Mode;
    public const int Capacity=16;
    public bool Ocean;
    public int Goal=>Ocean?8:12;
    public bool Autonomous=>Progress==Goal;
    public int LocalStock=>Ocean?Math.Max(0,Food-12):Metal;

    public bool Restore(int index,int version,bool climate)
    {
        Ocean=index==0;
        if(version<8 && Settled && climate) Progress=Goal;
        return !string.IsNullOrEmpty(Name) && Distance is >=1 and <=8 && Yield is >=1 and <=3 &&
            Transit>=0 && Transit<=Distance && Food>=0 && Crystal>=0 && Metal>=0 && Tools>=0 &&
            Wear is >=0 and <6 && Work>=0 && Trips>=0 && Progress>=0 && Progress<=Goal && (climate || Progress==0) &&
            FoodTarget is 0 or 12 or 24 or 36 && ToolTarget is 0 or 1 or 2 or 4 &&
            Reserve is 6 or 18 or 36 && Minimum is 1 or 4 or 8 or 12 && Enum.IsDefined(Mode) &&
            Outbound is >=0 and <=12 && ToolCargo is >=0 and <=4 &&
            Inbound>=0 && Inbound<=Capacity && LocalCargo>=0 && LocalCargo<=Capacity-Inbound &&
            (Transit==0 || Settled) && (Transit>0)==(Outbound+ToolCargo+Inbound+LocalCargo>0);
    }

    void Produce(Campaign c)
    {
        // Les serres de Nérée fournissent une ration tous les deux cycles avant stabilisation.
        if(Autonomous) Food+=Ocean?2:1;
        else if(Ocean && c.Cycle%2==0) Food++;
        Idle=Food==0;
        if(Idle) return;
        Food--;
        Work++;
        bool equipped=Tools>0;
        Crystal+=Yield+(equipped?1:0);
        if(!Ocean && Work%3==0) Metal+=equipped?2:1;
        if(c.Has(Project.Climate) && !Autonomous) Progress=Math.Min(Goal,Progress+(equipped?2:1));
        if(equipped && ++Wear==6) { Tools--; Wear=0; }
    }

    public int Wear;
    public readonly record struct Load(int Food,int Tools,int Crystal,int Local)
    {
        public int Total=>Food+Tools+Crystal+Local;
    }
    public Load Plan(Campaign c)
    {
        int food=Autonomous ? 0 : Math.Min(12,Math.Min(Math.Max(0,FoodTarget-Food),Math.Max(0,c.Food-Reserve)));
        int tools=Math.Min(c.Tools,Math.Max(0,ToolTarget-Tools));
        int available=Ocean && !Autonomous ? 0 : LocalStock;
        int local=Mode switch
        {
            ReturnMode.Local=>Math.Min(Capacity,available),
            ReturnMode.Mixed=>Math.Min(available,Math.Max(8,Capacity-Crystal)),
            _=>0
        };
        int crystals=Mode==ReturnMode.Local?0:Math.Min(Capacity-local,Crystal);
        return new(food,tools,crystals,local);
    }

    public string State(Campaign c)
    {
        if(!Settled) return "À coloniser dans l’Atlas";
        if(Transit>0) return $"En vol   ·   arrivée dans {Transit} cycle{(Transit==1?"":"s")}";
        if(!c.Has(Project.Cargo)) return "Débloque Cargos";
        if(!Enabled) return "Route suspendue";
        if(!c.Freight) return "Fret suspendu";
        if(!c.Grid) return "Réseau coupé";
        if(c.Power<3) return "Énergie insuffisante";
        var load=Plan(c);
        if(load.Total<Minimum) return $"Chargement insuffisant   ·   {load.Total} / {Minimum}";
        return $"Prochain créneau   ·   cycle {c.Cycle+6-c.Cycle%6}";
    }

    public void Advance(Campaign c)
    {
        if(!Settled) return;
        Produce(c);
        // Le manifeste est figé au départ. Les deux flux arrivent ensemble, même en panne.
        if(Transit>0 && --Transit==0)
        {
            Food+=Outbound; Tools+=ToolCargo; c.Crystal+=Inbound;
            if(Ocean) c.Food+=LocalCargo; else c.Metal+=LocalCargo;
            Outbound=ToolCargo=Inbound=LocalCargo=0;
            Trips++;
        }
    }

    public void Dispatch(Campaign c)
    {
        if(!Settled || Transit!=0 || !Enabled || !c.Grid || !c.Freight || !c.Has(Project.Cargo) ||
           c.Power<3 || c.Cycle%6!=0) return;
        var load=Plan(c);
        if(load.Total<Minimum) return;
        Outbound=load.Food; ToolCargo=load.Tools; Inbound=load.Crystal; LocalCargo=load.Local;
        c.Food-=Outbound; c.Tools-=ToolCargo; Crystal-=Inbound;
        if(Ocean) Food-=LocalCargo; else Metal-=LocalCargo;
        c.CargoLoad+=3; c.Power-=3;
        Transit=Distance;
    }
}
