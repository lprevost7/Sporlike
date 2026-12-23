using Godot;
using System;
using Species = Origins.Species;

public partial class Bassin
{
    bool inspecting;
    int specimen;
    static Rect2 PreviousBody=>new(812,74,60,37);
    static Rect2 NextBody=>new(888,74,60,37);
    static Rect2 ReturnBody=>new(968,74,175,37);

    void InspectBody(Key key,bool click,Vector2 mouse)
    {
        if(key is Key.B or Key.Escape or Key.Enter || click && ReturnBody.HasPoint(mouse))
        {
            inspecting=false;
            return;
        }
        if(key==Key.Left || click && PreviousBody.HasPoint(mouse))
            specimen=(specimen+pool.Cells.Count-1)%pool.Cells.Count;
        if(key is Key.Tab or Key.Right || click && NextBody.HasPoint(mouse))
            specimen=(specimen+1)%pool.Cells.Count;
    }

    void AnatomyView()
    {
        var a=pool.Cells[specimen];
        var b=a.Body;
        var zone=Ecology.Zone(a.P);
        float oxygen=pool.Sea.Zones[zone].Oxygen;
        float speed=a.V.Length();
        var cost=b.Cost(pool.Sea,zone,pool.Tide,speed);
        var col=a.Kind switch {Species.Grazer=>Gold,Species.Hunter=>Coral,_=>Mint};
        DrawRect(new Rect2(0,0,1280,720),Fade(Ink,.76f));
        Panel(new(90,40,1100,640),new Color("081e30"),new Color("27516c"));
        LabelAt(136,86,"CARNET DE TERRAIN     /     ANATOMIE",15,Mint);
        string name=a.Kind switch {Species.Grazer=>"Brouteur",Species.Hunter=>"Chasseur",_=>"Lignée"};
        LabelAt(136,131,$"Spécimen {a.Id:D3}    ·    {name}",29,Ice);
        LabelAt(560,103,$"Génération {a.Generation}    /    {Origins.Region(a.P)}",16,Muted);
        Chip(PreviousBody,"←",false);
        Chip(NextBody,"→",false);
        Chip(ReturnBody,"B   Reprendre",true);

        Panel(new(135,155,360,280),new("0c293e"),new("24495e"));
        Vector2 centre=new(320,283);
        for(int i=1;i<=3;i++) Ring(centre,36*i,Fade(Blue,.12f),1);
        Line(centre-new Vector2(157,0),centre+new Vector2(143,0),Fade(Blue,.24f),1);
        Line(centre-new Vector2(0,100),centre+new Vector2(0,100),Fade(Blue,.24f),1);
        float r=Math.Min(66,86*b.Radius/b.Length);
        Creature(centre,0,r,col,a.Genes,a.Kind==Species.Hunter ? 1 : 0,body:b);
        LabelAt(153,183,a.Id==pool.Controlled?"INDIVIDU CONTRÔLÉ":"OBSERVATION",13,col);
        LabelAt(153,415,$"Corps   {2*b.Length:0.0} × {2*b.Width:0.0} px     ·     {b.Speed:0} px/s",16,Ice);

        LabelAt(528,177,"ORGANES",14,Blue);
        LabelAt(685,177,"COÛT / S",14,Blue);
        LabelAt(790,177,"FONCTION",14,Blue);
        for(int i=0;i<Genome.Count;i++)
        {
            int rank=a.Genes.Traits[i];
            float y=211+i*35;
            Color tint=rank>0 ? Mint:Muted;
            LabelAt(528,y,Genome.Names[i],16,rank>0 ? Ice:Muted);
            LabelAt(642,y,rank.ToString(),16,tint);
            LabelAt(686,y,rank==0 ? "—":b.OrganCost(i).ToString("0.00"),15,tint);
            bool dormant=a.Kind==Species.Grazer && i<2 || a.Kind==Species.Hunter && i==5;
            string function=dormant ? "Sans usage pour ce régime alimentaire." : Anatomy.Describe(i).Function;
            LabelAt(790,y,function,14,rank>0 ? Ice:Muted);
        }

        Line(new(136,457),new(1143,457),new("24495e"),1);
        LabelAt(136,491,"PHYSIOLOGIE    /    INDICES RELATIFS",14,Blue);
        LabelAt(136,526,$"Masse   ×{b.Mass:0.00}     ·     Poussée   ×{b.Thrust:0.00}",17,Ice);
        LabelAt(136,561,$"Surface respiratoire   ×{b.Surface:0.00}",17,Ice);
        LabelAt(136,596,$"O₂ local   {oxygen:0.0} %     ·     Division dès {b.DivisionThreshold:0.0} %",16,
            oxygen<b.DivisionThreshold?Coral:Mint);
        LabelAt(136,642,"←  →    Examiner les autres organismes",15,Muted);

        LabelAt(528,491,"DÉPENSE CONTINUE    /    ÉNERGIE PAR SECONDE",14,Blue);
        float[] rates={cost.Basal,cost.Organs,cost.Swim,cost.Habitat,cost.Breath};
        string[] labels={"Repos","Organes","Nage","Milieu","Déficit O₂"};
        Color[] colors={Blue,Mint,Gold,new("bc99ff"),Coral};
        float x=528;
        for(int i=0;i<rates.Length;i++)
        {
            float width=610*rates[i]*cost.Shelter/cost.Total;
            if(width>0) DrawRect(new Rect2(x,513,width,10),colors[i]);
            x+=width;
            LabelAt(528+123*i,553,labels[i],15,colors[i]);
            LabelAt(528+123*i,579,rates[i].ToString("0.00"),17,Ice);
        }
        LabelAt(528,628,$"Total   {cost.Total:0.00} / s",22,Mint);
        LabelAt(773,628,cost.Shelter<1?"Herbier   −22 % sur le total":"Hors coût ponctuel des actions",15,Muted);
    }
}
