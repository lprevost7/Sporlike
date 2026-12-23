using Godot;
using System;
using System.Linq;
using Project=Campaign.Project;

internal static class TribeTests
{
    static Origins Start()
    {
        var world=Origins.Create(72);
        world.Delegated=true;
        world.Player!.Energy=93;
        world.Divide();
        var city=world.Society;
        city.Biomes=3;
        if(!city.Build(Project.Village,world.Count(Origins.Species.Lineage))) throw new Exception(city.Report);
        city.Village.Sync(world);
        city.Food=100;
        city.Metal=city.Science=0;
        city.Ore=10;
        city.Built.Add(Project.Forge);
        city.Built.Add(Project.School);
        return world;
    }

    internal static void Run(Action<bool,string> check)
    {
        var w=Start();
        var city=w.Society;
        var v=city.Village;
        var smith=v.People[0]; var backup=v.People[1];
        check(v.People.Count==2 && smith.Id==w.Controlled && w.Cells.Last().Id==backup.Id,
            "Deux fondateurs, aucun employe fictif");
        smith.Preference=2;
        backup.Preference=Tribe.Rest;
        city.Produce(w);
        var job=v.Trips.Single();
        check(city.Ore==0 && city.Metal==0 && job.Resource==1 && job.Quantity==10,"Sortie du minerai avant livraison");
        int travel=job.Duration;
        for(int i=0;i<travel+2;i++) city.Produce(w);
        check(job.Stage==Tribe.Phase.Returning && job.Quantity==5 && city.Metal==0,"Forge au terme du trajet aller");
        var copy=Origins.Load(w.Save());
        for(int i=0;i<travel;i++) { city.Produce(w); copy.Society.Produce(copy); }
        check(city.Metal==5 && smith.Deliveries==1 && w.Save()==copy.Save(),"Retour et sauvegarde en transit");
        int quick=Tribe.Travel(w.Player!,new Vector2(0,0),new Vector2(70,0));
        check(quick<Tribe.Travel(w.Player!,new Vector2(0,0),new Vector2(350,0)),"Distance et temps de trajet");
        city.Ore=10;
        city.Produce(w);
        city.Produce(w);
        var lost=v.Trips[0].Position(0);
        w.Player!.Health=0;
        w.Step(Vector2.Zero);
        check(v.People.Count==1 && v.Stranded.Single().Point==lost && v.Stranded[0].Quantity==10 && city.Ore==0,
            "Deces en transit et mise au sol");
        backup.Preference=Tribe.Auto;
        city.Produce(w);
        check(v.Trips.Single().Stage==Tribe.Phase.Collecting,"Reaffectation a la recuperation");
        for(int step=0;step<12 && v.Recovered==0;step++) city.Produce(w);
        check(v.Recovered==1 && city.Ore==10 && city.Metal==5 && v.Stranded.Count==0,"Recuperation sans perte ni duplication");

        w=Start(); city=w.Society; v=city.Village;
        v.People[0].Preference=Tribe.Rest;
        v.People[1].Preference=2;
        city.Produce(w);
        w.Delegated=false;
        w.Switch();
        check(v.Stranded.Count==1 && v.TaskOf(w.Controlled)==null && v.Find(w.Controlled)!.Preference==2,
            "Prise de controle, conservation du metier et liberation du poste");
        city.Produce(w);
        check(v.Trips.Count==0 && v.Stranded.Count==1,"Aucun travail pendant le controle manuel ou le repos");

        w=Start(); city=w.Society; v=city.Village;
        city.Food=0;
        foreach(var p in v.People) p.Preference=3;
        city.Produce(w);
        check(v.Emergency && v.EmergencyTrips==1 && city.Shortage==1 && v.People.All(p=>p.Preference==3),
            "Penurie et culture prioritaire sans ecraser les affectations");
        for(int i=0;i<55;i++) city.Produce(w);
        check(!v.Emergency && city.Food>=25 && city.Science>0 && v.People.All(p=>p.Preference==3),"Reprise apres penurie");
        check(v.People.Max(p=>p.Skill(3))>0,"Apprentissage par la pratique");
        w=Start(); v=w.Society.Village;
        var elder=v.People[0];
        elder.Fatigue=88;
        elder.Practice[0]=16;
        w.Society.Produce(w);
        check(elder.Fatigue<75 && v.TaskOf(elder.Id)==null,"Repos automatique");
        w.Player!.Energy=95;
        w.Player.Recovery=0;
        w.Divide();
        check(v.People.Count==3 && v.People.Last().Practice[0]==5,"Transmission familiale d'une partie du savoir-faire");

        var pair=Start();
        var crew=pair.Society.Village.People;
        foreach(var person in crew) person.Preference=1;
        crew[0].Practice[1]=8;
        for(int i=0;i<5;i++) pair.Society.Produce(pair);
        check(crew[1].Lessons==1 && crew[1].Mentor==crew[0].Id && crew[1].Practice[1]==2,
            "Tutorat entre proches de niveaux differents");
        pair.Delegated=false;
        pair.Society.Pack=true;
        var cargo=pair.Society.Village.TaskOf(crew[1].Id)!;
        int elapsed=cargo.Elapsed;
        pair.Society.Produce(pair);
        check(elapsed==cargo.Elapsed,"Suspension du travail en sortie de meute");
        pair.Society.Pack=false;
        pair.Society.Produce(pair);
        check(elapsed!=cargo.Elapsed,"Reprise du travail apres dispersion");

        var old=System.Text.Json.Nodes.JsonNode.Parse(w.Save())!;
        old["Version"]=4;
        old["Society"]!.AsObject().Remove("Village");
        var upgraded=Origins.Load(old.ToJsonString());
        var u=upgraded.Society;
        check(upgraded.Version==8 && u.Village.People.Count==3 && u.Food==w.Society.Food &&
              u.Jobs.SequenceEqual(w.Society.Jobs) && u.Built.SequenceEqual(w.Society.Built),"Migration du village 1.3");
    }
}
