using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using Project=Campaign.Project;
using Mode=Outpost.ReturnMode;

internal static class SpaceTests
{
    internal static void Run(Action<bool,string> check)
    {
        static void Tick(Outpost port,Campaign city)
        {
            port.Advance(city);
            port.Dispatch(city);
        }
        var world=Origins.Create(51);
        var c=world.Society;
        c.Built.AddRange(new[]{Project.Village,Project.Survey,Project.Colony,Project.Cargo});
        c.Food=26; c.Tools=4; c.Power=10;
        var ion=c.Worlds[1];
        ion.Settled=true; ion.Distance=5; ion.Food=0; ion.Crystal=15; ion.Metal=11;
        ion.Mode=Mode.Mixed; ion.Reserve=18; ion.ToolTarget=4;
        c.Cycle=6;
        Tick(ion,c);
        check(ion.Idle && ion.Transit==5 && c.Food==18 && c.Tools==0 && ion.Outbound==8 && ion.ToolCargo==4,
            "Iona affamee et reserve de depart respectee");
        check(c.Power==7 && c.CargoLoad==3 && ion.Inbound==8 && ion.LocalCargo==8 &&
              ion.Crystal==7 && ion.Metal==3 && c.Metal==0 && c.Crystal==0,"Fret mixte et debit unique au lancement");
        ion.Mode=Mode.Crystals; ion.Enabled=false; ion.FoodTarget=0; c.Grid=false;
        for(int i=7;i<=10;i++) { c.Cycle=i; Tick(ion,c); }
        check(ion.Transit==1 && ion.Food==0 && ion.Tools==0 && c.Crystal==0 && c.Metal==0,
            "Cargaison indisponible pendant le vol");
        var copy=Origins.Load(world.Save()).Society;
        var dest=copy.Worlds[1];
        check(dest.Transit==1 && dest.LocalCargo==8 && dest.ToolCargo==4 && dest.Reserve==18 &&
              !dest.Enabled && dest.Mode==Mode.Crystals,"Sauvegarde du manifeste independant des nouveaux reglages");
        copy.Cycle=11; Tick(dest,copy);
        check(dest.Transit==0 && dest.Food==8 && dest.Tools==4 && copy.Crystal==8 && copy.Metal==8 &&
              dest.Trips==1 && dest.ToolCargo+dest.Outbound+dest.Inbound+dest.LocalCargo==0,
              "Livraison des deux flux en panne sans changement de contenu");
        for(int i=12;i<=17;i++) { copy.Cycle=i; Tick(dest,copy); }
        check(dest.Tools==3 && dest.Wear==0 && dest.Metal==7 && dest.Food==2 && dest.Crystal==7+6*(dest.Yield+1) &&
              copy.Power==7 && copy.Metal==8 && dest.Trips==1,"Usure et production locale sans double livraison");
        copy.Cycle=18; dest.Enabled=true; Tick(dest,copy);
        check(dest.Transit==0 && copy.Power==7,"Reseau coupe sans nouveau depart");
        copy.Grid=true; dest.Enabled=false; copy.Cycle=24; Tick(dest,copy);
        check(dest.Transit==0 && copy.Power==7,"Suspension locale de la route");

        var n=c.Worlds[0];
        n.Settled=true; n.Distance=3; n.Food=1; n.Minimum=12; n.FoodTarget=0;
        c.Grid=true; c.Cycle=12; Tick(n,c);
        check(n.Crystal==1 && n.Food==1 && n.Transit==0 && c.Power==7,"Seuil non atteint et ration des serres");
        n.FoodTarget=12; n.Reserve=6; n.Minimum=1;
        c.Built.Add(Project.Climate);
        n.Food=0; c.Cycle=18;
        // Stabilisation au cours d’un vol de ravitaillement.
        n.Progress=6;
        Tick(n,c);
        check(n.Progress==7 && n.Outbound==12 && c.Food==6 && n.Transit==3,"Vivres en vol avant stabilisation");
        c.Cycle=19; Tick(n,c);
        check(n.Idle && n.Progress==7,"Aucune progression sans ration");
        c.Cycle=20; Tick(n,c);
        check(n.Autonomous && n.Transit==1 && n.Plan(c).Food==0,"Stabilisation progressive et fin des demandes");
        c.Cycle=21; Tick(n,c);
        check(n.Food==13 && n.Trips==1 && c.Crystal==2,"Aucune perte du ravitaillement apres stabilisation");
        n.Mode=Mode.Local; c.Cycle=24; Tick(n,c);
        check(n.LocalCargo==2 && n.Food==12 && n.Inbound==0,"Export du surplus agricole uniquement");
        c.Freight=false;
        for(int i=25;i<=27;i++) { c.Cycle=i; Tick(n,c); }
        check(c.Food==8 && n.Food==15 && n.Trips==2 && c.Power==1,"Arrivee des vivres apres arret du fret");

        var test=new Campaign { Power=2,Food=120,Tools=10 };
        test.Built.AddRange(new[]{Project.Village,Project.Cargo,Project.Climate});
        var rock=test.Worlds[1];
        rock.Settled=true; rock.Food=12; rock.Tools=1;
        for(int i=1;i<=6;i++) { test.Cycle=i; Tick(rock,test); }
        check(rock.Autonomous && rock.Tools==0 && rock.Food==6 && rock.Transit==0 && test.Power==2,
            "Terraformer Iona en six cycles equipes sans energie de lancement");
        test.Power=3; test.Cycle=12; rock.Mode=Mode.Local; Tick(rock,test);
        check(rock.LocalCargo==4 && rock.Inbound==0 && rock.Outbound==0 && test.Power==0,
              "Retour metallurgique seul et autonomie alimentaire");
        var relay=Origins.Create(41);
        var hub=relay.Society;
        hub.Built.AddRange(new[]{Project.Village,Project.Cargo});
        hub.Food=6; hub.Power=3; hub.Cycle=5;
        var source=hub.Worlds[0]; var target=hub.Worlds[1];
        source.Settled=target.Settled=true;
        source.Enabled=false; source.Transit=1; source.LocalCargo=10;
        hub.Produce(relay);
        check(source.Trips==1 && target.Outbound==10 && hub.Food==6 && hub.CargoLoad==3,
              "Arrivees au sol avant tous les departs du cycle");
        var old=JsonNode.Parse(world.Save())!;
        old["Version"]=7;
        old["Society"]!["Worlds"]![1]=JsonNode.Parse(
            """{"Name":"Iona","Settled":true,"Yield":2,"Distance":7,"Transit":2,"Outbound":9,"Inbound":13,"Food":3,"Crystal":2}""");
        var legacy=Origins.Load(old.ToJsonString()).Society;
        var port=legacy.Worlds[1];
        check(port.Autonomous && port.Transit==2 && port.Outbound==9 && port.Inbound==13 &&
              port.Enabled && port.Minimum==1 && port.FoodTarget==24,"Migration v7 en vol avec ancienne autonomie");
        legacy.Grid=false;
        int balance=legacy.Crystal;
        Tick(port,legacy); Tick(port,legacy);
        check(legacy.Crystal==balance+13 && port.Food==12 && port.Trips==1,"Livraison unique apres migration");
        ion.Inbound=16;
        bool invalid=false;
        try { Origins.Load(world.Save()); } catch(JsonException) { invalid=true; }
        check(invalid,"Rejet du fret hors capacite");
    }
}
