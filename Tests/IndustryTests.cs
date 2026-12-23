using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Project=Campaign.Project;
using Tile=Workshop.Tile;

internal static class IndustryTests
{
    internal static void Run(Action<bool,string> check)
    {
        var w=Origins.Create(51);
        var c=w.Society;
        var l=c.Line;
        c.Built.AddRange(new[]{Project.Village,Project.Turbine,Project.Belt});
        w.Delegated=true;
        c.Village.Sync(w);
        c.Village.People[0].Preference=1;
        c.Food=200;
        for(int i=0;i<48;i++) c.Produce(w);
        int stock=c.Ore+2*c.Metal+4*c.Tools+4*l.Pending;
        check(stock==c.Village.Delivered[1] && c.Tools>0 && c.Tools==l.Delivered,"Village vers atelier sans pertes");
        check(c.Power==48*c.Generation-l.EnergySpent,"Bilan electrique des 48 cycles");
        l.Reclaim(c);
        c.Metal=0;
        check(l.Place(c,0,Tile.Furnace,0)!="" && l.Tiles[0]==Tile.Empty,"Refus sans metal");
        l.Place(c,12,Tile.Empty,0);
        check(l.Place(c,0,Tile.Furnace,1)=="" && c.Metal==0,"Deplacement gratuit de la machine initiale");
        c.Metal=40;
        check(l.Place(c,12,Tile.Furnace,0)=="" && c.Metal==34 && l.Place(c,12,Tile.Belt,0)!="","Cout et protection des machines");
        l.Reclaim(c);
        check(c.Metal==40 && l.Count(Tile.Furnace)==1,"Retour au plan initial sans duplication");
        check(l.Place(c,1,Tile.Drill,0)!="","Foreuse verrouillee avant robotique");
        c.Built.Add(Project.Robots);
        int limit=c.FactoryLimit;
        l.Place(c,1,Tile.Drill,0);
        l.Place(c,2,Tile.Turbine,0);
        l.Feeding=false;
        for(int i=0;i<3;i++) c.Produce(w);
        check(l.Drilled==1 && c.Generation==limit+3 && c.RobotLoad==2 && c.Consumption==5,"Turbine, robots et forage");
        c.RobotsEnabled=l.Drilling=false;
        c.Produce(w);
        check(c.Consumption==0 && l.Lots[1]==1 && l.Status[1]==Workshop.State.Wrong,"Destination incompatible et arret des robots");
        l.Reclaim(c);

        l.Place(c,0,Tile.Belt,0);
        l.Place(c,1,Tile.Storage,0);
        foreach(int n in new[]{1,2,3,1,2,3}) { l.Lots[0]=n; l.Run(c); }
        check(l.Pending==6 && l.Status[0]==Workshop.State.Full,"Entrepot sature avec blocage en amont");
        c.Grid=false;
        l.Place(c,2,Tile.Belt,0);
        l.Run(c);
        var saved=Origins.Load(w.Save()).Society;
        check(saved.Line.Queues[1].SequenceEqual(new[]{2,3,1,2}) && saved.Line.Pending==6 && !saved.Grid,"Panne et file sauvegardee");
        saved.Grid=true;
        foreach(int n in new[]{1,2,3,1,2,3})
        {
            saved.Line.Run(saved);
            if(saved.Line.Lots[2]!=n) throw new Exception("FIFO");
            saved.Line.Lots[2]=0;
        }
        check(saved.Line.Pending==0,"Reprise dans l'ordre des arrivees");
        int ore=c.Ore,metal=c.Metal,tools=c.Tools;
        l.Reclaim(c);
        check(c.Ore==ore+8 && c.Metal==metal+8 && c.Tools==tools+2,"Recuperation des lots et du cout de l'entrepot");
        c.Grid=true;
        l.Place(c,0,Tile.Splitter,0);
        l.Place(c,1,Tile.Belt,0);
        l.Place(c,9,Tile.Empty,0);
        l.Place(c,9,Tile.Belt,0);
        l.Lots[0]=1; l.Run(c);
        l.Lots[0]=2; l.Run(c);
        check(l.Lots[1]==1 && l.Lots[9]==2,"Alternance des branches");
        l.Lots[0]=3; l.Run(c);
        check(l.Lots[9]==3 && l.Lots[10]==2 && l.Lots[11]==0,"Detour et limite d'une case par cycle");
        l.Reclaim(c);
        l.Lots[12]=1; c.Power=0;
        l.Turn(12); l.Run(c);
        check(l.Lots[12]==1 && l.LastDemand==1 && l.LastLoad==0,"Manque de puissance sans perte");
        c.Power=4; l.Run(c); l.Run(c);
        check(c.Power==3 && l.Lots[12]==2,"Transformation facturee une seule fois");
        l.Place(c,21,Tile.Belt,0); l.Run(c);
        check(l.Lots[21]==2 && c.Power==3,"Reparation du trajet en charge");

        var busy=new Campaign { Power=100 };
        busy.Built.Add(Project.Belt);
        for(int i=0;i<8;i++)
        {
            busy.Line.Tiles[i]=Tile.Press;
            busy.Line.Lots[i]=Workshop.Metal;
        }
        busy.Line.Run(busy);
        check(busy.Line.LastDemand==16 && busy.Line.LastLoad==busy.FactoryLimit &&
              busy.Line.Status.Contains(Workshop.State.Power),"Limite de puissance malgre une reserve pleine");

        var old=JsonNode.Parse(w.Save())!;
        old["Version"]=5;
        old["Society"]!["Line"]=JsonSerializer.SerializeToNode(new {Paths=l.Paths.Take(27).ToArray(),Lots=l.Lots.Take(27).ToArray()});
        var migrated=Origins.Load(old.ToJsonString()).Society.Line;
        check(migrated.Paths[12]==1 && migrated.Lots[21]==2 && migrated.Tiles[21]==Tile.Belt && migrated.Tiles[27]==Tile.Empty,"Migration des 27 cases v5");
    }
}
