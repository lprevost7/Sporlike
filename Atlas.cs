using Godot;
using System;
using System.Linq;
using Project = Campaign.Project;
using Species = Origins.Species;

public partial class Bassin
{
    int chapter,rate=1;
    static readonly int[][] Chapters={ new[]{0,1,2,7},new[]{3,4,5,6,8},new[]{9,10,11,12,13},new[]{14,15} };
    static readonly string[] Sections={"Rivage","Industrie","Orbites","Fédération"};
    static readonly string[] Roles={"Culture","Extraction","Artisanat","Recherche"};
    static Rect2 SectionBox(int i)=>new(661+i*143,105,135,39);
    static Rect2 Blueprint(int i)=>new(661,157+i*89,564,81);
    static Rect2 Assignment(int i,int sign)=>new(405+sign*104,368+40*i,41,31);
    static Rect2 Relay(int i)=>new(47+i*142,556,134,40);
    static Rect2 PlanetBox(int i)=>new(60+i*275,251,264,68);
    static Rect2 SpeedBox=>new(1072,655,153,39);
    static Rect2 DiveBox=>new(47,655,170,39);

    void LeaveAtlas()
    {
        spaceView=false; councilView=false; factoryView=false; villageView=false;
        pool.Delegated=false;
        pool.Society.Village.Sync(pool);
        if(pool.Society.Settled && pool.Society.Pack)
            pool.Observation="Meute en sortie · M pour reprendre les tournées du village.";
        rate=1;
    }

    void AtlasInput(Key key,bool click,Vector2 mouse)
    {
        var c=pool.Society;
        if(key is Key.P or Key.Space) { rate=rate==0 ? 1 : 0; return; }
        if(click && SpeedBox.HasPoint(mouse)) { rate=rate switch { 0=>1,1=>3, _=>0 }; return; }
        if(spaceView) { SpaceInput(key,click,mouse); return; }
        if(key==Key.O) { OpenSpace(); return; }
        if(councilView) { CouncilInput(key,click,mouse); return; }
        if(key==Key.L) { OpenCouncil(); return; }
        if(factoryView) { FactoryInput(key,click,mouse); return; }
        if(key==Key.J || !villageView && click && FactoryBox.HasPoint(mouse)) { OpenFactory(); return; }
        if(villageView) { VillageInput(key,click,mouse); return; }
        if(key==Key.K || click && VillageBox.HasPoint(mouse)) { OpenVillage(); return; }
        if(key is Key.V or Key.Escape || click && DiveBox.HasPoint(mouse)) { LeaveAtlas(); return; }
        if(!click) return;
        for(int i=0;i<4;i++)
        {
            if(SectionBox(i).HasPoint(mouse)) { chapter=i; return; }
            for(int j=0;j<2;j++)
                if(Assignment(i,j).HasPoint(mouse)) { c.Assign(i,2*j-1); return; }
            if(Relay(i).HasPoint(mouse))
            {
                switch(i)
                {
                    case 0:c.Grid=!c.Grid;break;
                    case 1:c.Press=!c.Press;break;
                    case 2:c.Trade=!c.Trade;break;
                    case 3:c.Freight=!c.Freight;break;
                }
                return;
            }
        }
        if(chapter==1 && c.Has(Project.Belt))
        {
            if(WorkshopSummary.HasPoint(mouse)) { OpenFactory(); return; }
        }
        if(chapter==0 && new Rect2(661,529,564,60).HasPoint(mouse)) { OpenCouncil(); return; }
        if(chapter>=2 && c.Has(Project.Survey) && RoutesBox.HasPoint(mouse)) { OpenSpace(); return; }
        if(chapter>=2 && c.Has(Project.Survey))
            for(int i=0;i<2;i++) if(PlanetBox(i).HasPoint(mouse)) { c.Selected=i; return; }
        var entries=Chapters[chapter];
        for(int i=0;i<entries.Length;i++)
            if(Blueprint(i).HasPoint(mouse) && c.Build((Project)entries[i],pool.Count(Species.Lineage)) &&
               entries[i]==(int)Project.Village)
            {
                c.Village.Sync(pool);
                OpenVillage();
            }
    }

    void Chip(Rect2 box,string label,bool active)
    {
        bool hover=box.HasPoint(GetLocalMousePosition());
        Panel(box,hover ? new("275369") : active ? new("174d50") : new("0c293e"),active ? Mint : new("245069"));
        LabelAt(box.GetCenter().X,box.GetCenter().Y+6,label,15,active ? Mint : Ice,box.Size.X);
    }

    void Atlas()
    {
        var c=pool.Society;
        if(spaceView) { DrawSpace(); return; }
        if(councilView) { DrawCouncil(); return; }
        if(factoryView) { DrawFactory(); return; }
        if(villageView) { DrawVillage(); return; }
        DrawRect(new Rect2(0,0,1280,720),new Color("071727"));
        LabelAt(46,39,"S P O R L I K E    /    ATLAS",15,Mint);
        LabelAt(46,76,c.Era,28,Ice);
        string[] stocks={"Vivres","Minerai","Métal","Outils","Savoir","Énergie","Cristaux"};
        int[] values={c.Food,c.Ore,c.Metal,c.Tools,c.Science,c.Power,c.Crystal};
        for(int i=0;i<7;i++)
        {
            LabelAt(316+133*i,39,stocks[i],15,Muted);
            LabelAt(316+133*i,74,values[i].ToString(),24,i==5?Gold:i==6?Blue:Ice);
        }
        Panel(new(47,105,561,225),new("0b2638"),new("1c4458"));
        if(chapter==1 && c.Has(Project.Belt)) BeltView(c);
        else if(chapter>=2 && c.Has(Project.Survey)) OrbitMap(c);
        else ProductionMap(c);
        LabelAt(52,356,$"PRIORITÉS   /   {c.Village.People.Count} habitants",15,Mint);
        LabelAt(335,356,c.Dry ? "Saison sèche" : "Saison fertile",15,Gold);

        for(int i=0;i<4;i++)
        {
            LabelAt(55,390+i*40,Roles[i],17,Ice);
            LabelAt(192,390+i*40,$"En mission   {c.Village.Active(i)}",15,Muted);
            Chip(Assignment(i,0),"−",false);
            LabelAt(477,390+i*40,c.Jobs[i].ToString(),18,Ice,52);
            Chip(Assignment(i,1),"+",false);
        }
        LabelAt(53,543,$"COMMANDES     /     Cycle {c.Cycle}     ·     {c.Shortage} pénuries",15,Mint);
        string[] names={"Réseau","Presse","Échanges","Fret"};
        bool[] on={c.Grid,c.Press,c.Trade,c.Freight};
        for(int i=0;i<4;i++)
        {
            Chip(Relay(i),names[i]+(on[i]?"  •":"  ×"),on[i]);
            Chip(SectionBox(i),Sections[i],chapter==i);
        }
        var entries=Chapters[chapter];
        string detail=c.Report;
        if(!c.Settled && c.CanFound(pool.Count(Species.Lineage)))
            detail=$"Site · {c.Settlement}     /     Herbier + vivres     ·     Lagon + savoir     ·     Courant + énergie     /     V pour changer de site";
        for(int i=0;i<entries.Length;i++)
        {
            var plan=Campaign.Plans[entries[i]];
            var box=Blueprint(i);
            bool hover=box.HasPoint(GetLocalMousePosition());
            string block=c.Block(plan,pool.Count(Species.Lineage));
            bool done=plan.Id==Project.Colony ? c.Worlds[c.Selected].Settled : c.Has(plan.Id);
            var col=done ? Muted : block=="" ? Mint : Gold;
            Panel(box,hover?new("184352"):new("0c273a"),hover?col:new("20475d"));
            float y=box.Position.Y;
            LabelAt(678,y+24,plan.Name,18,col);
            LabelAt(1107,y+24,done?"Acquis":block==""?"Construire":"En attente",14,col);
            LabelAt(678,y+47,plan.Effect,14,Ice);
            LabelAt(678,y+68,done?"Opérationnel":plan.Id==Project.Village?"Deux habitats explorés   ·   deux individus vivants":plan.Price,14,Muted);
            if(hover && !done && block!="") detail=block;
            if(hover && plan.Id==Project.Village && done)
                detail=$"{c.Settlement}   ·   Veine riche tous les {c.MineralPeriod} cycles   ·   Saison sèche de {c.DryLength} cycles sur 48.";
        }
        if(chapter==0)
        {
            Chip(new(661,529,564,60),$"L    Conseil du delta     ·     Basalte   {c.Council.Cities[0].Trust}     ·     Roseaux   {c.Council.Cities[1].Trust}",c.Has(Project.Treaty));
            if(new Rect2(661,529,564,60).HasPoint(GetLocalMousePosition()))
                detail="Consulte les stocks des cités et négocie après la signature du pacte.";
        }
        if(chapter==3)
        {
            for(int i=0;i<115;i++) Dot(new(689+i*83%510,367+i*73%206),1,Fade(Blue,.48f));
            var p=new Vector2(940,473);
            Glow(p,83,Gold); Dot(p,27,Gold);
            for(int i=0;i<3;i++) DrawArc(p,53+i*19,clock*.1f+i,clock*.1f+i+(c.Complete?Mathf.Tau:4.7f),86,c.Complete?Mint:Muted,2,true);
        }
        LabelAt(50,630,detail,17,Ice);
        Chip(DiveBox,"V    Retour au bassin",false);
        Chip(VillageBox,"K    Village",c.Settled);
        Chip(FactoryBox,"J    Atelier",c.Has(Project.Belt));
        LabelAt(569,680,"L   Conseil     ·     P   Pause     ·     F5   Sauver     ·     F9   Charger",15,Muted);
        Chip(SpeedBox,rate==0?"En pause":$"Temps    ×{rate}",rate>0);
    }

    void BeltView(Campaign c)
    {
        var line=c.Line;
        LabelAt(66,137,$"ATELIER     /     {line.Delivered} lots livrés",15,Blue);
        LabelAt(66,175,$"En transit   {line.Pending}     ·     Blocages   {line.Blocked}     ·     Outils fabriqués   {line.Pressed}",16,Ice);
        LabelAt(66,210,$"Énergie produite   +{c.Generation}     /     Consommée   −{c.Consumption}",16,c.Grid?Mint:Coral);
        LabelAt(66,242,$"Minerai livré par le village   {c.Village.Delivered[1]}     ·     Prélevé par les entrées   {line.OreTaken}",15,Muted);
        Chip(WorkshopSummary,"J    Ouvrir l’atelier",true);
    }

    void ProductionMap(Campaign c)
    {
        LabelAt(65,136,$"CHAÎNE DE PRODUCTION     /     {c.Settlement}",15,Blue);
        string[] names={"Mine","Forge","Presse","Outils"};
        bool[] active={c.Village.Active(1)>0,c.Has(Project.Forge),c.Has(Project.Machinery)&&c.Grid&&c.Press,c.Tools>0};
        for(int i=0;i<4;i++)
        {
            var p=new Vector2(121+i*136,210);
            if(i<3)
            {
                Line(p,p+new Vector2(136,0),Muted,1);
                if(c.Grid && c.Has(Project.Belt) && active[i]) Dot(p+new Vector2((pool.Tick*2)%136,0),4,Gold);
            }
            Dot(p,29,Ink); Ring(p,28,active[i]?Mint:Muted);
            LabelAt(p.X,217,(i+1).ToString("00"),18,active[i]?Mint:Muted,58);
            LabelAt(p.X,265,names[i],16,Ice,120);
        }
        LabelAt(67,304,c.Settled?"Presse   ·   2 métaux + 2 énergies → 1 outil     /     K   Village":"Construis le village dans Rivage pour commencer.",15,Muted);
    }

    void OrbitMap(Campaign c)
    {
        Chip(RoutesBox,"O    Routes",true);
        var sun=new Vector2(326,173);
        Glow(sun,60,Gold); Dot(sun,19,Gold);
        for(int i=0;i<2;i++)
        {
            var w=c.Worlds[i];
            var p=new Vector2(168+i*323,196-i*48);
            Line(sun,p,Muted,1);
            if(w.Transit>0) Dot(sun.Lerp(p,1f-(float)w.Transit/w.Distance),5,Ice);
            Dot(p,22,i==0?Blue:Coral); Ring(p,29,c.Selected==i ? Mint : Muted,1);
            var rect=PlanetBox(i);
            Panel(rect,Ink,c.Selected==i ? Mint:Muted);
            LabelAt(rect.Position.X+12,277,$"{w.Name}   ·   {w.Distance} cycles   ·   +{w.Yield} / cycle",15,Ice);
            LabelAt(rect.Position.X+12,302,w.Settled?$"Vivres {w.Food}   Cristaux {w.Crystal}   Vol {w.Transit}":"Cliquer pour cibler",14,Muted);
        }
    }
}
