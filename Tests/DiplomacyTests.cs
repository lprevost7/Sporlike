using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using Project=Campaign.Project;
using Agreement=Diplomacy.Agreement;
using Result=Diplomacy.Result;

internal static class DiplomacyTests
{
    internal static void Run(Action<bool,string> check)
    {
        var world=Origins.Create(51);
        var c=world.Society;
        var d=c.Council;
        var b=d.Cities[0];
        var r=d.Cities[1];
        c.SeasonOffset=0;
        c.Built.Add(Project.Village);
        c.Built.Add(Project.School);
        c.Food=60; c.Science=20;
        check(!d.Set(c,0,Agreement.Goods) && !d.Help(c,1),"Pacte obligatoire");
        int farmers=r.People;
        for(int i=1;i<=16;i++) { c.Cycle=i; d.Step(c); }
        check(r.People>farmers && b.Metal>24 && c.Food==60 && c.Metal==0,"Developpement autonome avant le pacte");
        check(c.Build(Project.Treaty,2) && b.Contract==Agreement.Goods && r.Contract==Agreement.None,"Premier contrat automatique");
        d.Reserve=36;
        c.Cycle=20;
        d.Step(c);
        check(c.Food==40 && c.Metal==0 && b.Last==Result.Shortage && b.Trust==18,"Protection de la reserve locale et perte de confiance");
        d.Reserve=18;
        b.Metal=0;
        c.Cycle=24;
        d.Step(c);
        check(b.Last==Result.Protected && b.Trust==18 && c.Food==40 && c.Metal==0,"Defaut du partenaire sans prelevement ni penalite");
        b.Metal=10; b.Food=20; b.People=7;
        c.Cycle=28;
        d.Step(c);
        check(b.Trust==22 && c.Food==34 && c.Metal==3 && b.Metal==8 && b.Food==25,"Reprise et bilan des deux cites");
        d.Set(c,0,Agreement.Knowledge);
        b.Science=10;
        c.Cycle=32;
        d.Step(c);
        check(c.Science==16 && b.Science==7 && c.Food==28 && b.Deals==2,"Accord culturel de Basalte");
        d.Set(c,1,Agreement.Goods);
        c.Tools=1; r.Tools=0; r.Food=40;
        c.Cycle=34;
        d.Step(c);
        check(c.Tools==0 && c.Food==38 && r.Tools==1 && r.Food==31 && b.Deals==2,"Calendriers distincts et livraison agricole");
        c.Cycle=38;
        d.Step(c);
        check(r.Last==Result.Shortage && r.Trust==22 && c.Food==38,"Pas de vivres sans outils");
        c.Trade=false;
        c.Cycle=40;
        d.Step(c);
        check(b.Last==Result.Embargo && c.Food==38 && b.Trust==24,"Embargo sur contrat actif");
        d.Set(c,0,Agreement.None);
        c.Cycle=44;
        d.Step(c);
        check(b.Trust==24 && b.LastCycle==40,"Fin negociee sans nouvelle penalite");
        b.Food=6;
        check(d.Help(c,0) && !d.Help(c,0) && b.Food==12 && c.Food==32 && b.Trust==26,"Secours cible sans dons repetes");
        r.Tools=0; c.Tools=2;
        check(d.Help(c,1) && c.Tools==1 && r.Tools==1,"Don d'outil a Roseaux");
        c.Trade=true;
        d.Set(c,1,Agreement.Knowledge);
        r.People=9; r.Science=14;
        c.Cycle=50;
        d.Step(c);
        check(c.Tools==0 && c.Science==22 && r.Science==10 && r.Deals==2,"Echange scientifique de Roseaux");
        int people=b.People;
        b.Food=0;
        for(int i=92;i<=95;i++) { c.Cycle=i; d.Step(c); }
        check(b.People==people-1 && b.Rationing,"Disette prolongee et baisse de population");
        c.Built.Add(Project.Climate);
        foreach(var planet in c.Worlds) planet.Settled=true;
        c.Tools=14; c.Science=30; c.Crystal=12;
        check(!c.Build(Project.Federation,2),"Federation sans allie refusee");
        r.Trust=32;
        check(c.Build(Project.Federation,2),"Roseaux peut soutenir la federation");
        var copy=Origins.Load(world.Save()).Society;
        check(copy.Council.Reserve==18 && copy.Council.Cities[1].Contract==Agreement.Knowledge &&
              copy.Council.Cities[0].Failures==3 && copy.Council.Cities[1].Trust==32,"Sauvegarde des relations et engagements");
        var old=JsonNode.Parse(world.Save())!;
        old["Version"]=6;
        var city=old["Society"]!.AsObject();
        city.Remove("Council");
        city["Trust"]=67; city["ExchangeKnowledge"]=true; city["DeltaReserve"]=13;
        var imported=Origins.Load(old.ToJsonString()).Society.Council.Cities[0];
        check(imported.Trust==67 && imported.Metal==13 && imported.Contract==Agreement.Knowledge,"Migration du pacte culturel v6");
        r.Trust=101;
        bool rejected=false;
        try { Origins.Load(world.Save()); } catch(JsonException) { rejected=true; }
        check(rejected,"Rejet des relations invalides");
    }
}
