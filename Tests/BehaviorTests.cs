using Godot;
using System;
using System.Linq;
using Cell = Origins.Cell;
using Species = Origins.Species;
using Order = Origins.Order;
using Intent = Origins.Intent;

internal static class BehaviorTests
{
    static Origins Arena()
    {
        var world=Origins.Create(51);
        world.Food.Clear();
        world.Cells.RemoveAll(a=>a.Id!=world.Controlled);
        return world;
    }

    static Cell Add(Origins world,Species kind,float x,float y)
    {
        var cell=new Cell { Id=++world.NextId,Kind=kind,P=new Vector2(x,y) };
        world.Cells.Add(cell);
        return cell;
    }

    // Après un premier repas, déplacer le brouteur à distance égale du même site.
    // Les deux bras du test ne diffèrent que par la conservation du souvenir.
    static int ReturnTime(int seed,bool remember)
    {
        var w=Origins.Create(seed);
        w.Cells.Clear();
        w.Controlled=0;
        var grazer=Add(w,Species.Grazer,200,320);
        var point=grazer.P;
        w.Food.Clear();
        w.Food.Add(point);
        w.Step(Vector2.Zero);
        if(grazer.Brain.Meal.Witness!=grazer.Id) throw new Exception("Premier repas absent");
        if(!remember) grazer.Brain.Meal=default;
        grazer.P=new Vector2(730,320);
        grazer.V=Vector2.Zero;
        for(int i=1;i<=1200;i++)
        {
            w.Food.Clear();
            w.Food.Add(point);
            w.Step(Vector2.Zero);
            if(grazer.Brain.Meal.When>1) return i;
        }
        return 1201;
    }

    internal static void Run(Action<bool,string> check)
    {
        int informed=0,naive=0;
        for(int seed=1;seed<=10;seed++)
        {
            informed+=ReturnTime(seed,true);
            naive+=ReturnTime(seed,false);
        }
        check(informed<naive && informed<=6000,$"Retour au repas, moyenne plafonnee a 20 s : {informed/600f:F1} s avec memoire / {naive/600f:F1} s sans");
        var dry=Arena();
        var seeker=Add(dry,Species.Grazer,220,300);
        seeker.Brain.Meal=new(seeker.P,0,seeker.Id);
        dry.Steer(seeker);
        seeker.P=new Vector2(740,310);
        dry.Steer(seeker);
        check(seeker.Brain.Action==Intent.Explore,"Abandon du site epuise");
        var w=Arena();
        var a=w.Player!;
        var g=Add(w,Species.Grazer,800,400);
        w.Food.Add(new Vector2(860,400));
        w.Food.Add(new Vector2(720,400));
        w.Steer(g);
        check(g.Brain.Goal==w.Food[0],"Collecte la plus proche");
        g.Brain.Alarm=new(w.Food[0],w.Tick,17);
        w.Steer(g);
        check(g.Brain.Goal==w.Food[1],"Contournement d'un danger retenu");
        w.Tick+=720;
        w.Steer(g);
        check(g.Brain.Goal==w.Food[0],"Expiration du danger");

        w=Arena();
        a=w.Player!;
        a.Energy=90;
        w.Tick=80;
        a.Brain.Meal=new(new Vector2(198,180),64,a.Id);
        w.Divide();
        var young=w.Cells[^1];
        check(young.Brain.Meal==a.Brain.Meal && young.Brain.Bond(a.Id)==45,"Transmission parentale");
        var peer=Add(w,Species.Lineage,480,300);
        var far=Add(w,Species.Lineage,1100,300);
        w.SetOrder(Order.Follow);
        w.Tick=89;
        w.Step(Vector2.Zero);
        check(peer.Brain.Meal==a.Brain.Meal && far.Brain.Received==0,"Partage a portee, sans fuite a distance");
        young.P=new Vector2(525,360);
        young.Energy=80;
        peer.P=new Vector2(1000,600);
        a.Energy=10;
        w.Tick=119;
        w.Step(Vector2.Zero);
        check(young.Brain.Donated==12 && a.Energy>21 && young.Energy<69,"Transfert de reserves");
        w.Switch();
        check(w.Player==young && young.Brain.Meal.When==64 && a.Brain.Bond(young.Id)>=55,"Identite conservee apres transfert");
        var legacy=System.Text.Json.Nodes.JsonNode.Parse(w.Save())!;
        legacy["Version"]=3;
        legacy.AsObject().Remove("Directive");
        legacy.AsObject().Remove("Marked");
        foreach(var c in legacy["Cells"]!.AsArray()) c!.AsObject().Remove("Brain");
        var migrated=Origins.Load(legacy.ToJsonString());
        check(migrated.Version==8 && migrated.Player!.Brain.Bond(a.Id)==45 &&
              migrated.Cells[0].Brain.Bond(young.Id)==45 && migrated.Player.Brain.Meal.Witness==0,
              "Migration des liens parentaux depuis la version 1.2");
        var restored=Origins.Load(w.Save());
        for(int i=0;i<180;i++) { w.Step(Vector2.Left); restored.Step(Vector2.Left); }
        check(w.Save()==restored.Save(),"Reprise des souvenirs et des liens sociaux");

        w=Arena();
        var left=Add(w,Species.Lineage,450,360);
        var right=Add(w,Species.Lineage,450,400);
        var prey=Add(w,Species.Grazer,650,360);
        w.SetOrder(Order.Hunt);
        w.Step(Vector2.Zero);
        check(w.Marked==prey.Id && left.Brain.Target==prey.Id && right.Brain.Target==prey.Id &&
              left.Brain.Action==Intent.Intercept && right.Brain.Action==Intent.Intercept &&
              (left.Brain.Goal.Y-360)*(right.Brain.Goal.Y-360)<0,"Interception sur deux flancs");
        w.TogglePack();
        w.Step(Vector2.Zero);
        check(w.Marked==0 && left.Brain.Action!=Intent.Intercept,"Dispersion reelle");

        w=Arena();
        a=w.Player!;
        young=Add(w,Species.Lineage,542,360);
        young.Parent=a.Id;
        var hunter=Add(w,Species.Hunter,557,360);
        hunter.Energy=20;
        w.SetOrder(Order.Guard);
        w.Step(Vector2.Zero);
        check(a.Brain.Rescues==1 && young.Brain.Injuries==1 &&
              Math.Abs(a.Health-young.Health)<.01f && young.Health>80 && young.Health<90,"Protection du jeune et partage des degats");
        hunter.P=young.P+new Vector2(125,0);
        w.TogglePack();
        w.Steer(young);
        check(young.Brain.Action==Intent.Escape,"Fuite plus precoce apres blessure");
        w=Arena();
        a=w.Player!;
        var weak=Add(w,Species.Lineage,400,320);
        var close=Add(w,Species.Lineage,560,380);
        a.Brain.Learn(close.Id,90);
        a.Health=0;
        w.Step(Vector2.Zero);
        check(w.Player==close && weak.Alive,"Succession par affinite en absence de descendant");
    }
}
