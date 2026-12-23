using Godot;
using System;
using System.Linq;
using Project=Campaign.Project;

public partial class Bassin
{
    bool villageView;
    int villagerId;
    static Rect2 VillageBox=>new(233,655,150,39);
    static Rect2 VillagerBox(int i)=>new(693+i%2*274,131+i/2*40,265,36);
    static Rect2 ProfessionBox(int i)=>new(695+i%3*182,505+i/3*45,174,39);
    static Rect2 ReturnAtlas=>new(45,655,165,39);
    static Rect2 TakeControl=>new(951,386,266,37);
    static readonly Vector2 CampOrigin=new(41,104);
    static readonly Color[] TradeColors={Mint,Gold,Coral,Blue,Ice};
    static readonly string[] JobOptions={"Auto","Culture","Extraction","Artisanat","Recherche","Repos"};

    void OpenVillage()
    {
        if(!pool.Society.Settled)
        {
            pool.Society.Report="Fonde le village depuis l’onglet Rivage.";
            chapter=0;
            return;
        }
        pool.Society.Village.Sync(pool);
        villageView=true;
        if(pool.Society.Village.Find(villagerId)==null) villagerId=pool.Controlled;
    }

    Vector2 Courier(Tribe.Trip t)
    {
        Vector2 point=CampOrigin+t.Position((pool.Tick%60)/60f);
        if(t.Stage==Tribe.Phase.Working) point+=Vector2.FromAngle(t.Worker*2.4f)*31;
        else
        {
            var trips=pool.Society.Village.Trips;
            int same=0,rank=0;
            foreach(var route in trips)
                if(route.From==t.From && route.To==t.To && route.Elapsed==t.Elapsed && route.Duration==t.Duration)
                {
                    if(route.Worker<t.Worker) rank++;
                    same++;
                }
            point+=(t.To-t.From).Normalized().Orthogonal()*((rank-(same-1)*.5f)*19);
        }
        return point;
    }

    void VillageInput(Key key,bool click,Vector2 mouse)
    {
        if(key is Key.K or Key.Escape || click && ReturnAtlas.HasPoint(mouse)) { villageView=false; return; }
        if(key==Key.V) { LeaveAtlas(); return; }
        var village=pool.Society.Village;
        var list=village.People;
        if(list.Count==0) return;
        if(key is Key.Tab or Key.Right or Key.Left)
        {
            int index=list.FindIndex(p=>p.Id==villagerId);
            villagerId=list[(index+list.Count+(key==Key.Left?-1:1))%list.Count].Id;
        }
        if(!click) return;
        for(int i=0;i<list.Count;i++)
            if(VillagerBox(i).HasPoint(mouse)) { villagerId=list[i].Id; return; }
        foreach(var t in village.Trips)
            if(Courier(t).DistanceTo(mouse)<17) { villagerId=t.Worker; return; }
        if(village.Find(villagerId) is not {} selected) return;
        if(TakeControl.HasPoint(mouse))
        {
            pool.Controlled=selected.Id;
            LeaveAtlas();
            pool.Observation=$"{selected.Name} · contrôle individuel. K pour revenir au village.";
            return;
        }
        for(int i=0;i<JobOptions.Length;i++)
            if(ProfessionBox(i).HasPoint(mouse)) selected.Preference=i-1;
    }

    void Hamlet(Vector2 p,int job,bool open)
    {
        var col=open ? TradeColors[job] : Muted.Darkened(.38f);
        Dot(p,40,Fade(col,.09f));
        Ring(p,40,Fade(col,.35f),1);
        if(job==0)
        {
            for(int j=-2;j<=2;j++)
            {
                var basePoint=p+new Vector2(11*j,18);
                Line(basePoint,basePoint+new Vector2(0,-35),new("45896b"),3);
                for(int k=0;k<3;k++)
                {
                    var q=basePoint+new Vector2(0,-k*10);
                    Tri(q,q+new Vector2(-7,-8),q+new Vector2(0,-5),Mint);
                    Tri(q,q+new Vector2(7,-8),q+new Vector2(0,-5),Gold);
                }
            }
        }
        else if(job==1)
        {
            Tri(p+new Vector2(-32,15),p+new Vector2(-8,-27),p+new Vector2(21,15),col.Darkened(.45f));
            Tri(p+new Vector2(-5,15),p+new Vector2(14,-19),p+new Vector2(32,15),col.Darkened(.17f));
            Dot(p+new Vector2(-5,9),9,Ink);
            Line(p+new Vector2(-13,-1),p+new Vector2(3,-1),col,3);
        }
        else
        {
            if(job==2) DrawRect(new(p.X+11,p.Y-31,9,25),col.Darkened(.32f));
            DrawRect(new(p.X-22,p.Y-7,44,28),col.Darkened(.42f));
            Tri(p+new Vector2(-30,-5),p+new Vector2(0,-29),p+new Vector2(30,-5),col);
            DrawRect(new(p.X-6,p.Y+4,12,17),Ink);
            for(int j=-1;j<=1;j+=2) Dot(p+new Vector2(14*j,4),3,open?Gold:Ink);
        }
        LabelAt(p.X,p.Y+58,Tribe.Places[job]+(open?"":" · fermé"),15,col,148);
    }

    void VillageMap(Campaign city)
    {
        var v=city.Village;
        Panel(new(41,104,622,395),new("0c2b36"),new("295562"));
        var home=CampOrigin+Tribe.Site(4,city.Homeland);
        for(int i=0;i<65;i++)
        {
            var point=CampOrigin+new Vector2(19+i*137%581,16+i*83%360);
            Dot(point,3+i%6,Fade(Mint,.04f));
            Line(point,point+new Vector2(3,-7),Fade(Mint,.1f),1);
        }
        for(int job=0;job<4;job++)
        {
            var target=CampOrigin+Tribe.Site(job,city.Homeland);
            var col=TradeColors[job];
            Line(home,target,Fade(col,.09f),12);
            for(int j=1;j<16;j++) Dot(home.Lerp(target,j/16f),2,Fade(col,.56f));
        }
        for(int j=0;j<=4;j++)
            Hamlet(CampOrigin+Tribe.Site(j,city.Homeland),j,j==2?city.Has(Project.Forge):j!=3||city.Has(Project.School));
        foreach(var crate in v.Stranded)
        {
            var p=CampOrigin+crate.Point;
            DrawRect(new(p.X-6,p.Y-6,12,12),TradeColors[crate.Resource]);
            Ring(p,12,Coral,2);
        }
        foreach(var t in v.Trips.OrderBy(t=>t.Worker==villagerId))
        {
            Vector2 pos=Courier(t);

            bool selected=t.Worker==villagerId;
            if(selected) Ring(pos,16,Ice,2);
            Dot(pos,11,Ink);
            Dot(pos,7,TradeColors[t.Job]);
            if(t.Quantity>0) DrawRect(new(pos.X+6,pos.Y-11,9,9),TradeColors[t.Resource]);
        }
    }

    string CurrentTask(Tribe.Resident member,Origins.Cell c)
    {
        var v=pool.Society.Village;
        if(v.TaskOf(member.Id) is {} t)
            return t.Stage switch
            {
                Tribe.Phase.Collecting=>"Récupération",
                Tribe.Phase.Returning=>$"Retour · {t.Quantity} {Tribe.Goods[t.Resource]}",
                Tribe.Phase.Working=>Roles[t.Job],
                _=>"Vers "+Tribe.Places[t.Job]
            };
        if(c.Energy<15) return "Affamé";
        if(member.Preference==Tribe.Rest || member.Fatigue>=75 || c.Health<35) return "Repos";
        if(member.Preference>=0 && !v.Available(pool.Society,member.Preference))
            return member.Preference==2 && pool.Society.Has(Project.Forge) ? "Attend le minerai" : "Site fermé";
        return "Au grenier";
    }

    void DrawVillage()
    {
        var city=pool.Society;
        var v=city.Village;
        DrawRect(new(0,0,1280,720),new Color("071727"));
        LabelAt(46,39,"S P O R L I K E    /    VILLAGE",15,Mint);
        LabelAt(46,77,"Rivage · "+city.Settlement,26,Ice);
        int[] stocks={city.Food,city.Ore,city.Metal,city.Science};
        for(int i=0;i<4;i++)
        {
            float x=452+i*156;
            LabelAt(x,38,Tribe.Goods[i].ToUpperInvariant(),14,Muted);
            LabelAt(x,75,stocks[i].ToString(),24,TradeColors[i]);
        }
        LabelAt(1072,38,$"CYCLE   {city.Cycle}",14,Muted);
        LabelAt(1072,72,city.Dry?"Saison sèche":"Saison fertile",17,city.Dry?Gold:Mint);
        VillageMap(city);
        LabelAt(48,530,v.Emergency?"PÉNURIE    /    CULTURE PRIORITAIRE":"TRANSPORTS    /    RÉSERVES",15,v.Emergency?Coral:Mint);
        LabelAt(48,562,$"Missions   {v.Trips.Count}     ·     Lots au sol   {v.Stranded.Count}     ·     Récupérés   {v.Recovered}",16,Ice);
        LabelAt(48,597,"Le carré indique le chargement. Les réserves augmentent au retour.",15,Muted);
        LabelAt(48,623,"En cas de pénurie, les habitants disponibles récoltent en priorité.",15,Muted);
        LabelAt(695,112,$"HABITANTS    /    {v.People.Count}",15,Mint);
        LabelAt(1000,112,"Tab    Sélection suivante",15,Muted);
        if(v.People.Count==0) return;
        if(v.Find(villagerId)==null) villagerId=v.People[0].Id;
        for(int i=0;i<v.People.Count;i++)
        {
            var person=v.People[i];
            var cell=pool.Cells.First(a=>a.Id==person.Id);
            var box=VillagerBox(i);
            bool active=villagerId==person.Id;
            Panel(box,active?new("174d50"):new("0d283d"),active?Mint:new("224159"));
            LabelAt(box.Position.X+10,box.Position.Y+23,$"{person.Name} {person.Id:D2}",15,active?Mint:Ice);
            LabelAt(box.Position.X+102,box.Position.Y+23,CurrentTask(person,cell),14,Muted);
        }
        var p=v.Find(villagerId)!;
        var selected=pool.Cells.First(a=>a.Id==p.Id);
        if(v.People.Count<=8)
        {
            string parent=selected.Parent==0 ? "Fondateur" : $"Parent {selected.Parent:D2}";
            string teacher=p.Lessons==0 ? "Pas encore de tutorat" : $"Dernier mentor {p.Mentor:D2}    ·    {p.Lessons} leçon{(p.Lessons>1?"s":"")}";
            LabelAt(695,323,$"{parent}     /     {teacher}",15,Blue);
            LabelAt(695,353,"Deux proches du même métier peuvent apprendre ensemble.",15,Muted);
        }
        Line(new(694,378),new(1229,378),new("245069"),1);
        LabelAt(695,411,$"{p.Name}   ·   Gén. {selected.Generation}",21,Ice);
        Chip(TakeControl,"Incarner ce membre",false);
        LabelAt(695,449,$"Énergie   {(int)selected.Energy}    /    Santé   {(int)selected.Health}    /    Fatigue   {p.Fatigue} %    /    Livraisons   {p.Deliveries}",15,Muted);
        LabelAt(695,484,"PROCHAINE MISSION    /    COMPÉTENCE SUR 5",14,Blue);
        for(int i=0;i<JobOptions.Length;i++)
            Chip(ProfessionBox(i),JobOptions[i]+(i is >=1 and <=4?$"  ·  {p.Skill(i-1)}":""),p.Preference==i-1);
        var task=v.TaskOf(p.Id);
        string info=task==null ? CurrentTask(p,selected) :
            $"{CurrentTask(p,selected)}   ·   Étape en cours   {task.Elapsed}/{task.Duration} cycles";
        if(p.Preference is >=0 and <4 && !v.Available(city,p.Preference))
            info=CurrentTask(p,selected)+"   ·   "+(p.Preference==3?"Construis la maison des récits":!city.Has(Project.Forge)?"Construis la forge":"Il faut 2 minerais");
        LabelAt(696,621,info,15,Ice);
        Chip(ReturnAtlas,"K   Atlas",false);
        LabelAt(244,680,"V   Bassin     ·     P   Pause     ·     F5   Sauvegarder     ·     F9   Charger",15,Muted);
        Chip(SpeedBox,rate==0?"En pause":$"Temps    ×{rate}",rate>0);
    }
}
