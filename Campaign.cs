using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class Campaign
{
    public enum Project { Village, Forge, School, Turbine, Machinery, Belt, Robots, Treaty, Observatory, Rocket, Survey, Colony, Cargo, Climate, Federation, Ring }
    public sealed record Plan(Project Id,string Name,string Effect,int Food=0,int Metal=0,int Tools=0,int Science=0,int Power=0,int Crystal=0,Project[]? Requires=null)
    {
        public string Price => string.Join("   ",new[]{(Food,"vivres"),(Metal,"métal"),(Tools,"outils"),
            (Science,"savoir"),(Power,"énergie"),(Crystal,"cristaux")}.Where(x=>x.Item1>0).Select(x=>$"{x.Item1} {x.Item2}"));
    }
    public static readonly Plan[] Plans={
        new(Project.Village,"Fonder le village","Les membres vivants de la lignée rejoignent le village"),
        new(Project.Forge,"Forge","Les artisans transforment le minerai en métal",Food:10,Requires:new[]{Project.Village}),
        new(Project.School,"Maison des récits","Les chercheurs produisent du savoir",Food:12,Requires:new[]{Project.Village}),
        new(Project.Turbine,"Hydraulique","Alimente la ville en énergie",Metal:5,Science:6,Requires:new[]{Project.Forge,Project.School}),
        new(Project.Machinery,"Mécanisation","Presse initiale jusqu’à l’ouverture de l’atelier",Metal:8,Science:10,Power:5,Requires:new[]{Project.Turbine}),
        new(Project.Belt,"Convoyeur","Ouvre l’atelier modulable avec J",Tools:4,Science:6,Power:6,Requires:new[]{Project.Machinery}),
        new(Project.Robots,"Robotique","Récolte et extraction automatiques, accès aux foreuses",Tools:6,Science:14,Power:10,Requires:new[]{Project.Belt}),
        new(Project.Treaty,"Pacte des deltas","Ouvre le conseil du delta (L) et importe du métal",Food:20,Science:8,Requires:new[]{Project.School}),
        new(Project.Observatory,"Observatoire","Double le rendement scientifique",Tools:4,Science:10,Power:6,Requires:new[]{Project.Machinery}),
        new(Project.Rocket,"Chantier orbital","Ouvre les routes interplanétaires",Metal:10,Tools:8,Science:18,Power:12,Requires:new[]{Project.Observatory}),
        new(Project.Survey,"Sonde de prospection","Révèle les ressources de deux mondes",Tools:3,Science:10,Power:10,Requires:new[]{Project.Rocket}),
        new(Project.Colony,"Établir une colonie","Extrait des cristaux en consommant des vivres",Food:24,Tools:8,Power:15,Requires:new[]{Project.Survey}),
        new(Project.Cargo,"Cargos","Configure les routes et leurs cargaisons avec O",Metal:8,Tools:5,Power:12,Requires:new[]{Project.Colony}),
        new(Project.Climate,"Terraformation","Stabilise chaque monde au fil des cycles de production",Science:25,Power:20,Crystal:6,Requires:new[]{Project.Cargo}),
        new(Project.Federation,"Fédération stellaire","Relie les deux colonies et les peuples du delta",Tools:14,Science:30,Crystal:12,Requires:new[]{Project.Climate,Project.Treaty}),
        new(Project.Ring,"Anneau solaire","Fournit de l’énergie à tout le réseau",Metal:28,Tools:24,Science:60,Power:40,Crystal:32,Requires:new[]{Project.Federation,Project.Robots})
    };
    public Outpost[] Worlds={new(){Name="Nérée",Ocean=true,Yield=1,Distance=3},new(){Name="Iona",Yield=2,Distance=6}};
    public Workshop Line=new();
    public int Generation,RobotLoad,CargoLoad,StarterLoad;
    public int FactoryLimit=>(Complete ? 32 : Homeland==4 ? 12 : 8)+3*Line.Count(Workshop.Tile.Turbine);
    public int Consumption=>RobotLoad+CargoLoad+StarterLoad+Line.LastLoad;
    public bool RobotsEnabled=true;
    public Tribe Village=new();
    public int Selected, SeasonOffset, MineralPeriod=5, DryLength=9, Homeland=2;
    public bool Dry=>(Cycle+SeasonOffset)%48>=48-DryLength;
    public string Settlement=>Homeland==1 ? "Herbier" : Homeland==4 ? "Courant" : "Lagon";
    public Diplomacy Council=new();
    public int Exports;
    public List<Project> Built=new();
    public int Food=18,Ore,Metal,Tools,Science,Power,Crystal,Cycle,Shortage;
    public int[] Jobs={2,2,1,1};
    public int Biomes,HighestGeneration=1;
    public bool Pack,Grid=true,Trade=true,Freight=true,Press=true;
    public string Report="Explore deux habitats et réunis deux membres de ta lignée.";
    public bool Has(Project p)=>Built.Contains(p);
    public bool Settled=>Has(Project.Village);
    public bool Complete=>Has(Project.Ring);
    public bool Explored=>(Biomes & (Biomes-1))!=0;
    public bool CanFound(int living)=>Explored && living>=2;
    public string Era=>Complete ? "Anneau solaire" : Has(Project.Federation) ? "Galactique" :
        Has(Project.Rocket) ? "Spatiale" : Has(Project.Turbine) ? "Civilisation" :
        Settled ? "Tribale" : HighestGeneration>=2 ? "Créature" : Explored ? "Aquatique" : "Cellulaire";
    public void Configure(int seed)
    {
        var random=new Random(seed);
        SeasonOffset=random.Next(48);
        MineralPeriod=random.Next(3,9);
        DryLength=random.Next(6,16);
        Worlds[0].Distance=random.Next(2,5);
        Worlds[1].Distance=random.Next(5,9);
        Worlds[1].Yield=random.Next(2,4);
        foreach(var city in Council.Cities) city.People=random.Next(6,10);
    }

    public void Assign(int job,int change)
    {
        if(!Settled || (uint)job>=4 || Math.Abs(change)!=1) return;
        Jobs[job]=Math.Clamp(Jobs[job]+change,0,6);
        Report="Priorités de 0 à 6 · les affectations personnelles passent avant la répartition automatique.";
    }

    public string Block(Plan plan,int living)
    {
        if(plan.Id==Project.Colony && Worlds[Selected].Settled) return "Ce monde est déjà colonisé.";
        if(plan.Id!=Project.Colony && Has(plan.Id)) return "Projet achevé.";
        if(plan.Id==Project.Village && !CanFound(living)) return "Explore deux habitats et réunis deux membres de ta lignée.";
        if(plan.Requires!=null)
            foreach(var p in plan.Requires)
                if(!Has(p)) return "Prérequis · "+Plans[(int)p].Name;
        if(plan.Id==Project.Federation && Council.BestTrust<32) return "Obtiens 32 de confiance auprès d’une cité du delta (L).";
        if(plan.Id==Project.Federation && Worlds.Any(w=>!w.Settled)) return "Colonise les deux mondes.";
        if(Food<plan.Food || Metal<plan.Metal || Tools<plan.Tools || Power<plan.Power || Science<plan.Science || Crystal<plan.Crystal)
            return "Stocks insuffisants · "+plan.Price;
        return "";
    }

    public bool Build(Project project,int living)
    {
        var plan=Plans[(int)project];
        var reason=Block(plan,living);
        if(reason!="") { Report=reason; return false; }
        Food-=plan.Food; Metal-=plan.Metal; Tools-=plan.Tools;
        Science-=plan.Science; Power-=plan.Power; Crystal-=plan.Crystal;
        if(!Has(project)) Built.Add(project);
        if(project==Project.Village) Metal+=Math.Max(0,8-MineralPeriod);
        if(project==Project.Treaty) Council.Set(this,0,Diplomacy.Agreement.Goods);
        if(project==Project.Colony)
        {
            Worlds[Selected].Settled=true;
            Worlds[Selected].Food=12;
        }
        Report=Complete ? "Anneau opérationnel. La campagne continue en mode libre." : plan.Name+" · "+plan.Effect;
        return true;
    }

    public void Produce(Origins world)
    {
        if(!Settled) return;
        Cycle++;
        Village.Cycle(world);
        Council.Step(this);
        Generation=RobotLoad=CargoLoad=StarterLoad=0;
        if(Grid && Has(Project.Turbine))
        {
            Generation=FactoryLimit;
            Power+=Generation;
            if(Has(Project.Robots) && RobotsEnabled && Power>=2)
            { RobotLoad=2; Power-=2; Ore+=3; Food+=3; }
            if(!Has(Project.Belt) && Has(Project.Machinery) && Press && Metal>=2 && Power>=2 && (Cycle%3==0 || Metal>=35))
            { StarterLoad=2; Metal-=2; Power-=2; Tools++; }
        }
        Line.Run(this);
        foreach(var worldPort in Worlds) worldPort.Advance(this);
        // Alterner la priorité des routes en cas de ressources limitées.
        int first=(Cycle/6)%2;
        Worlds[first].Dispatch(this);
        Worlds[1-first].Dispatch(this);
    }
}
