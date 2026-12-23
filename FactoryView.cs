using Godot;
using System;
using System.Linq;
using Tile=Workshop.Tile;
using State=Workshop.State;
using Project=Campaign.Project;

public partial class Bassin
{
    bool factoryView,resetPending;
    int tool=-1,direction;
    string factoryNote="";
    float noteUntil;
    static readonly string[] Arrows={"→","↓","←","↑"};
    static readonly int[] ToolOrder={-1,1,2,10,3,4,6,5,7,8,9,0};
    static readonly string[] ToggleNames={"Réseau","Entrées","Presses","Foreuses","Robots"};
    static Rect2 FloorBox(int i)=>new(46+i%9*81,143+i/9*68,77,64);
    static Rect2 ToolBox(int i)=>new(816+i%2*207,144+i/2*43,199,38);
    static Rect2 FactoryToggle(int i)=>new(46+i*147,579,140,43);
    static Rect2 RestoreBox=>new(835,655,216,39);
    static Rect2 FactoryBox=>new(395,655,150,39);
    static Rect2 WorkshopSummary=>new(66,265,515,45);

    void OpenFactory()
    {
        villageView=false;
        if(!pool.Society.Has(Project.Belt))
        {
            chapter=1;
            pool.Society.Report="Débloque Convoyeur dans Industrie pour ouvrir l’atelier.";
            return;
        }
        factoryView=true;
        tool=-1; direction=0; resetPending=false;
        noteUntil=0;
    }
    void FactoryNote(string message)
    {
        factoryNote=message;
        noteUntil=clock+2.5f;
    }

    void FactoryInput(Key key,bool click,Vector2 mouse,bool right=false)
    {
        var c=pool.Society;
        var line=c.Line;
        if(key is Key.J or Key.Escape || click && ReturnAtlas.HasPoint(mouse))
        { factoryView=false; chapter=1; return; }
        if(key==Key.K || click && VillageBox.HasPoint(mouse))
        { factoryView=false; OpenVillage(); return; }
        if(key==Key.V) { LeaveAtlas(); return; }
        if(key==Key.R) { direction=(direction+1)%4; return; }
        if(!click && !right) return;
        if(click && RestoreBox.HasPoint(mouse))
        {
            if(resetPending)
            {
                line.Reclaim(c);
                FactoryNote("Ligne initiale réinstallée. Lots et métal restitués.");
            }
            else FactoryNote("Confirme pour démonter les installations et restituer tous les lots.");
            resetPending=!resetPending;
            return;
        }
        resetPending=false;
        for(int i=0;i<Workshop.Size;i++)
        {
            if(!FloorBox(i).HasPoint(mouse)) continue;
            if(right || tool<0) line.Turn(i);
            else
            {
                string reason=line.Place(c,i,(Tile)tool,direction);
                if(reason!="") FactoryNote(reason);
                else noteUntil=0;
            }
            return;
        }
        if(right) return;
        for(int i=0;i<ToolOrder.Length;i++)
            if(ToolBox(i).HasPoint(mouse)) { tool=ToolOrder[i]; noteUntil=0; return; }
        for(int i=0;i<ToggleNames.Length;i++)
            if(FactoryToggle(i).HasPoint(mouse))
            {
                if(i>=3 && !c.Has(Project.Robots)) { FactoryNote("Débloque la robotique dans l’Atlas."); return; }
                switch(i)
                {
                    case 0:c.Grid=!c.Grid;break;
                    case 1:line.Feeding=!line.Feeding;break;
                    case 2:c.Press=!c.Press;break;
                    case 3:line.Drilling=!line.Drilling;break;
                    case 4:c.RobotsEnabled=!c.RobotsEnabled;break;
                }
            }
    }

    static Color LotColor(int lot)=>lot switch {Workshop.Ore=>Gold,Workshop.Metal=>Blue,_=>Mint};
    static Color UnitColor(Tile type)=>type switch
    {
        Tile.Loader or Tile.Drill=>Gold,Tile.Turbine=>new Color("ffe67a"),
        Tile.Furnace=>Coral,Tile.Storage or Tile.Splitter=>new Color("bea0ff"),
        Tile.Press or Tile.Depot=>Mint,_=>Blue
    };

    void FactoryGlyph(Vector2 p,Tile type,Color color)
    {
        Vector2 x=Vector2.Right,y=Vector2.Down;
        switch(type)
        {
            case Tile.Loader: case Tile.MetalLoader:
                Tri(p-x*16-y*10,p+x*16-y*10,p+y*10,color);
                DrawRect(new Rect2(p-x*5+y*4,new Vector2(10,9)),color);
                Line(p-x*8-y*6,p+x*8-y*6,Ink,2);
                break;
            case Tile.Furnace:
                DrawRect(new(p.X-14,p.Y-6,28,18),color);
                DrawRect(new(p.X+3,p.Y-14,8,10),color);
                Dot(p+y*6,6,Ink);
                Tri(p-x*4+y*10,p-y,p+x*4+y*10,Gold);
                break;
            case Tile.Press:
                for(int s=-1;s<=1;s+=2) Line(p+x*13*s-y*12,p+x*13*s+y*11,color,3);
                Line(p-14*x-11*y,p+14*x-11*y,color,4);
                Line(p-9*y,p,Ice,6);
                Line(p-8*x,p+8*x,Ice,4);
                Line(p-14*x+10*y,p+14*x+10*y,color,4);
                break;
            case Tile.Depot: case Tile.Storage:
                DrawRect(new(p.X-14,p.Y-7,28,19),color);
                Tri(p-x*17-y*6,p-y*15,p+x*17-y*6,color);
                if(type==Tile.Depot) DrawRect(new(p.X-6,p.Y+1,12,11),Ink);
                else for(int i=-1;i<=1;i++) Line(p-10*x+4*y*i,p+10*x+4*y*i,Ink,2);
                break;
            case Tile.Turbine:
                for(int i=0;i<3;i++)
                {
                    Vector2 arm=Vector2.FromAngle(i*Mathf.Tau/3+pool.Tick*.025f);
                    Tri(p,p+arm*15,p+arm*10+arm.Orthogonal()*7,color);
                }
                Dot(p,4,Ice);
                break;
            case Tile.Drill:
                Tri(p-x*12-y*10,p+x*12-y*10,p+y*14,color);
                Line(p-x*11-y*2,p+x*10-y*6,Ink,2);
                Line(p-x*8+y*5,p+x*7+y,Ink,2);
                break;
        }
    }

    void DrawFloorCell(Campaign c,int i,Vector2 mouse)
    {
        var line=c.Line;
        var box=FloorBox(i);
        var p=box.GetCenter();
        var tile=line.Tiles[i];
        var color=UnitColor(tile);
        bool blocked=line.Status[i] is State.Power or State.Gap or State.Wrong or State.Full or State.Blocked;
        bool hover=box.HasPoint(mouse);
        DrawRect(box,hover?new Color("21465a"):tile==Tile.Empty?new Color("0a2234"):new Color("103147"));
        DrawRect(box,hover?Ice:blocked?Coral:tile==Tile.Empty?new("133247"):Fade(color,.55f),false,hover?2:1);
        if(tile==Tile.Empty)
        {
            if(hover && tool>0) LabelAt(p.X,p.Y+7,Arrows[direction],23,Mint,66);
            else Dot(p,1.5f,new("335062"));
            return;
        }
        int dir=line.Paths[i];
        if(tile is Tile.Belt or Tile.Splitter)
        {
            var axis=Vector2.FromAngle(dir*Mathf.Pi/2);
            for(int j=-1;j<=1;j+=2) Line(p-axis*24+axis.Orthogonal()*11*j,p+axis*24+axis.Orthogonal()*11*j,Fade(color,.45f),2);
            for(int j=0;j<3;j++)
            {
                float offset=(c.Grid ? (pool.Tick%60)/60f : 0);
                var tip=p+axis*((j+offset)*15-18);
                Line(tip-axis*6+axis.Orthogonal()*6,tip,color,2);
                Line(tip-axis*6-axis.Orthogonal()*6,tip,color,2);
            }
            if(tile==Tile.Splitter) LabelAt(p.X,p.Y+26,"Y  "+Arrows[(dir+1)%4],13,color,60);
        }
        else
        {
            FactoryGlyph(p-new Vector2(0,7),tile,color);
            LabelAt(p.X,p.Y+23,Workshop.Names[(int)tile],12,Ice,75);
        }
        if(tile is not (Tile.Depot or Tile.Turbine)) LabelAt(p.X+24,p.Y-11,Arrows[dir],15,Ice,25);
        if(line.Lots[i]>0)
        {
            var lot=LotColor(line.Lots[i]);
            DrawRect(new(box.Position+new Vector2(5,6),new Vector2(11,11)),lot);
            if(tile==Tile.Storage) LabelAt(p.X+21,p.Y+6,(1+line.Queues[i].Count).ToString(),13,Mint);
        }
        if(blocked) LabelAt(box.Position.X+6,p.Y+9,"!",16,Coral);
    }

    void DrawFactory()
    {
        var c=pool.Society;
        var line=c.Line;
        var mouse=GetLocalMousePosition();
        DrawRect(new Rect2(0,0,1280,720),new Color("071727"));
        LabelAt(46,39,"S P O R L I K E    /    INDUSTRIE",15,Mint);
        LabelAt(46,79,"Atelier du rivage",29,Ice);
        string[] labels={"Minerai","Métal","Outils","Énergie","En transit","Lots livrés"};
        int[] values={c.Ore,c.Metal,c.Tools,c.Power,line.Pending,line.Delivered};
        for(int i=0;i<labels.Length;i++)
        {
            LabelAt(369+147*i,39,labels[i],15,Muted);
            LabelAt(369+147*i,76,values[i].ToString(),23,i<3?LotColor(i+1):Ice);
        }
        LabelAt(46,120,$"IMPLANTATION    /    CYCLE {c.Cycle}",15,Blue);
        LabelAt(415,120,"■   Minerai",14,Gold);
        LabelAt(535,120,"■   Métal",14,Blue);
        LabelAt(652,120,"■   Outil",14,Mint);
        string info=tool<0?"Clique pour tourner une pièce. Choisis un élément à droite pour construire.":Workshop.Hints[tool];
        for(int i=0;i<Workshop.Size;i++)
        {
            DrawFloorCell(c,i,mouse);
            if(!FloorBox(i).HasPoint(mouse) || line.Tiles[i]==Tile.Empty) continue;
            string held=Workshop.Goods[line.Lots[i]];
            if(line.Tiles[i]==Tile.Storage && line.Lots[i]!=0) held+=$"   ({1+line.Queues[i].Count}/5)";
            info=$"{Workshop.Names[(int)line.Tiles[i]]}    /    {held}    ·    {(c.Grid?Workshop.Reasons[(int)line.Status[i]]:"Réseau coupé")}";
        }
        bool[] switches={c.Grid,line.Feeding,c.Press,line.Drilling,c.RobotsEnabled};
        for(int i=0;i<5;i++)
        {
            bool enabled=switches[i] && (i<3 || c.Has(Project.Robots));
            Chip(FactoryToggle(i),ToggleNames[i]+(enabled?"   •":"   ×"),enabled);
        }
        LabelAt(818,120,"CONSTRUCTION    /    COÛT EN MÉTAL",15,Blue);
        for(int i=0;i<ToolOrder.Length;i++)
        {
            int id=ToolOrder[i];
            string text=id<0?"Tourner":Workshop.Names[id]+(line.Price((Tile)id)>0?$"    {line.Price((Tile)id)}":"");
            if(id==(int)Tile.Drill && !c.Has(Project.Robots)) text="Foreuse · verrouillée";
            Chip(ToolBox(i),text,tool==id);
            if(ToolBox(i).HasPoint(mouse) && clock>=noteUntil)
                info=id<0?"Tourne la sortie d’un quart de tour.":Workshop.Hints[id];
        }
        LabelAt(46,567,clock<noteUntil?factoryNote:info,16,clock<noteUntil?Gold:Ice);
        Panel(new(816,413,406,215),new("0c2739"),new("20475d"));
        LabelAt(834,440,c.Grid?"RÉSEAU   /   DERNIER CYCLE":"RÉSEAU COUPÉ",15,c.Grid?Mint:Coral);
        LabelAt(834,468,$"Production   +{c.Generation}     ·     Consommation   −{c.Consumption}",16,Ice);
        LabelAt(834,496,$"Atelier   {line.LastLoad} / {line.LastDemand} demandés     ·     Limite   {c.FactoryLimit}",15,Muted);
        LabelAt(834,524,$"Robots   {c.RobotLoad}     ·     Fret   {c.CargoLoad}     ·     Blocages   {line.Blocked}",15,line.Blocked>0?Coral:Muted);
        int peak=Math.Max(1,line.Recent.Max());
        for(int i=0;i<30;i++)
        {
            int n=line.Recent[(line.Clock+1+i)%30];
            float height=2+31f*n/peak;
            DrawRect(new Rect2(835+i*12,577-height,9,height),n==0?new("315169"):Mint);
        }
        LabelAt(834,606,$"{line.Recent.Sum()} lots livrés en 30 cycles",15,Ice);
        Chip(ReturnAtlas,"J   Atlas",false);
        Chip(VillageBox,"K   Village",false);
        LabelAt(410,679,$"R   Sens {Arrows[direction]}     ·     Clic droit   Tourner     ·     P   Pause",15,Muted);
        Chip(RestoreBox,resetPending?"Confirmer le retrait":"Plan initial",resetPending);
        Chip(SpeedBox,rate==0?"En pause":$"Temps    ×{rate}",rate>0);
    }
}
