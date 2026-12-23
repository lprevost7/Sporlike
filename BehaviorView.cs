using Godot;
using System;
using Species = Origins.Species;
using Intent = Origins.Intent;
using Order = Origins.Order;

public partial class Bassin
{
    bool observing;
    static readonly string[] Orders={"Suivre","Chasser","Protéger"};
    static Rect2 OrderBox(int index)=>new(144+index*154,531,145,39);
    static Rect2 DisperseBox=>new(606,531,147,39);
    static Vector2 Pin(Vector2 p)=>new Vector2(151,168)+(p-new Vector2(28,104))*new Vector2(589f/1224,260f/539);
    string PackStatus=>pool.Society.Pack ? Orders[(int)pool.Directive] : "Solitaire";

    void InspectMind(Key key,bool click,Vector2 mouse)
    {
        if(key is Key.I or Key.Escape or Key.Enter || click && ReturnBody.HasPoint(mouse))
        {
            observing=false;
            return;
        }
        if(key==Key.B) { observing=false; inspecting=true; return; }
        if(key==Key.T) pool.NextOrder();
        if(key==Key.M) pool.TogglePack();
        if(key==Key.Left || click && PreviousBody.HasPoint(mouse))
            specimen=(specimen+pool.Cells.Count-1)%pool.Cells.Count;
        if(key is Key.Right or Key.Tab || click && NextBody.HasPoint(mouse))
            specimen=(specimen+1)%pool.Cells.Count;
        if(!click) return;
        if(DisperseBox.HasPoint(mouse) && pool.Society.Pack) pool.TogglePack();
        for(int i=0;i<Orders.Length;i++)
            if(OrderBox(i).HasPoint(mouse)) pool.SetOrder((Order)i);
        float nearest=16*16;
        for(int i=0;i<pool.Cells.Count;i++)
        {
            float d=Pin(pool.Cells[i].P).DistanceSquaredTo(mouse);
            if(d<nearest) { nearest=d; specimen=i; }
        }
    }

    static string BehaviorName(Origins.Cell a)=>a.Brain.Action switch
    {
        Intent.Manual=>"Contrôle direct",Intent.Eat=>"Collecte de plancton",
        Intent.Recall=>"Retour au dernier repas",Intent.Escape=>"Fuite",Intent.Pursue=>"Poursuite",
        Intent.Patrol=>"Patrouille",Intent.Follow=>"Suit le groupe",Intent.Intercept=>"Interception",
        Intent.Guard=>"Protection",Intent.Home=>"Ravitaillement",Intent.Evacuate=>"Retour à l’herbier",
        _=>"Exploration"
    };

    void MemoryLabel(Origins.Cell a,Origins.Trace trace,int life,string title,float y,Color color)
    {
        bool valid=trace.Fresh(pool.Tick,life);
        LabelAt(806,y,title,16,valid ? color : Muted);
        if(!valid) { LabelAt(806,y+24,"Aucun signal récent",14,Muted); return; }
        string origin=trace.Witness==a.Id?"Vu sur place":$"Témoin {trace.Witness:D3}";
        LabelAt(806,y+24,$"{Origins.Region(trace.P)}    ·    {origin}    ·    {(pool.Tick-trace.When)/60} s",14,Ice);
        var spot=Pin(trace.P);
        Ring(spot,11,color,2);
        Line(spot+new Vector2(-4,0),spot+new Vector2(4,0),color);
        Line(spot+new Vector2(0,-4),spot+new Vector2(0,4),color);
    }

    void BehaviorView()
    {
        var a=pool.Cells[specimen];
        var m=a.Brain;
        DrawRect(new Rect2(0,0,1280,720),Fade(Ink,.76f));
        Panel(new(90,40,1100,640),new Color("081e30"),new Color("27516c"));
        LabelAt(138,84,"CARNET DE TERRAIN     /     COMPORTEMENTS",15,Mint);
        string name=a.Kind switch {Species.Grazer=>"Brouteur",Species.Hunter=>"Chasseur",_=>"Lignée"};
        LabelAt(138,128,$"Spécimen {a.Id:D3}    ·    {name}",28,Ice);
        LabelAt(552,104,$"{(Origins.Juvenile(a)?"Jeune":"Adulte")}   /   {(int)a.Age} s",16,Muted);
        Chip(PreviousBody,"←",false);
        Chip(NextBody,"→",false);
        Chip(ReturnBody,"I   Reprendre",true);
        Panel(new(138,155,616,288),new("0c2b40"),new("27516c"));
        DrawRect(new Rect2(141,158,184,282),Fade(Mint,.07f));
        DrawRect(new Rect2(547,158,204,282),Fade(Blue,.10f));
        foreach(var p in pool.Food) Dot(Pin(p),1.9f,Fade(Mint,.67f));
        var pos=Pin(a.P);
        int strongest=0,score=0;
        foreach(var other in pool.Cells)
        {
            if(other==a) continue;
            int bond=m.Bond(other.Id);
            if(bond>score) { strongest=other.Id; score=bond; }
            if(bond>0) Line(pos,Pin(other.P),Fade(Mint,.14f+.55f*bond/100f),1.4f);
        }
        if(m.Action!=Intent.Manual)
        {
            Vector2 goal=Pin(m.Goal.Clamp(new Vector2(28,104),new Vector2(1252,643)));
            Line(pos,goal,Fade(Ice,.82f),1.6f);
            Ring(goal,4,Ice,1.3f);
        }
        foreach(var other in pool.Cells)
        {
            var p=Pin(other.P);
            var col=other.Kind==Species.Hunter ? Coral : other.Kind==Species.Grazer ? Gold : Blue;
            Dot(p,Origins.Juvenile(other)?3.6f:5.2f,col);
            if(other.Id==pool.Controlled) Ring(p,8,Mint,1.3f);
        }
        Ring(pos,14,Ice,2);
        LabelAt(146,471,"Cliquer sur un individu",15,Ice);
        LabelAt(339,471,"Lignée",15,Blue);
        LabelAt(423,471,"Brouteurs",15,Gold);
        LabelAt(533,471,"Chasseurs",15,Coral);
        LabelAt(654,471,"Liens",15,Mint);
        LabelAt(143,512,"ORDRES DE MEUTE     /     ACTIFS À LA REPRISE",14,Muted);
        for(int i=0;i<3;i++) Chip(OrderBox(i),Orders[i],pool.Society.Pack && (int)pool.Directive==i);
        Chip(DisperseBox,"Disperser",!pool.Society.Pack);
        string hint=!pool.Society.Pack ? "Les individus cherchent leur nourriture chacun de leur côté." : pool.Directive switch
        {
            Order.Follow=>"Les alliés rassasiés suivent le spécimen que tu contrôles.",
            Order.Guard=>"Les adultes proches prennent la moitié des dégâts des jeunes.",
            _=>"Les adultes abordent la proie de deux côtés. Les jeunes restent en retrait."
        };
        LabelAt(144,600,hint,15,Ice);
        LabelAt(144,637,"T   Ordre suivant       M   Meute       B   Anatomie       ←  →   Changer de spécimen",15,Muted);

        Panel(new(784,155,360,485),new("0b2537"),new("234960"));
        LabelAt(806,189,"INTENTION    /    DERNIER INSTANT",13,Blue);
        LabelAt(806,221,BehaviorName(a)+(m.Target!=0?$"  ·  {m.Target:D3}":""),19,Ice);
        LabelAt(806,250,$"Perception   {Origins.Vision(a):0} px    ·    Blessures   {m.Injuries}",14,Muted);
        MemoryLabel(a,m.Meal,28,"Dernier repas connu",291,Mint);
        MemoryLabel(a,m.Alarm,12,"Danger signalé",354,Coral);
        Line(new(806,402),new(1120,402),new("265069"),1);
        LabelAt(806,430,"LIENS ET ENTRAIDE",13,Blue);
        LabelAt(806,463,a.Parent==0?"Individu fondateur":$"Parent   {a.Parent:D3}",16,Ice);
        LabelAt(806,493,score>0?$"Proche   {strongest:D3}    ·    Confiance   {score} / 100":"Aucun lien actif",15,Ice);
        LabelAt(806,531,$"Informations reçues    {m.Received}",15,Muted);
        LabelAt(806,561,$"Énergie donnée    {m.Donated}",15,Muted);
        LabelAt(806,591,$"Coups interceptés    {m.Rescues}",15,Muted);
    }
}
