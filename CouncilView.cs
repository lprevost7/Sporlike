using Godot;
using System;
using Project=Campaign.Project;
using Agreement=Diplomacy.Agreement;

public partial class Bassin
{
    bool councilView;
    string councilMessage="";
    float councilUntil;
    static Rect2 DealBox(int i,int j)=>new(65+i*601+j*177,400,168,41);
    static Rect2 AidBox(int i)=>new(65+i*601,517,172,38);
    static Rect2 BufferBox(int j)=>new(245+64*j,580,59,39);
    static readonly int[] Buffers={6,18,36};
    static readonly string[] Outcomes={"En attente","Livraison reçue","Réserve insuffisante chez nous","Stock protégé chez eux","Échanges coupés","Aide reçue"};
    void OpenCouncil()
    {
        villageView=factoryView=false;
        councilView=true;
        chapter=0;
        councilUntil=0;
    }
    void CouncilInput(Key key,bool click,Vector2 p)
    {
        if(key is Key.L or Key.Escape || click && ReturnAtlas.HasPoint(p)) { councilView=false; return; }
        if(key==Key.V) { LeaveAtlas(); return; }
        if(key==Key.K || click && VillageBox.HasPoint(p)) { councilView=false; OpenVillage(); return; }
        if(key==Key.J || click && FactoryBox.HasPoint(p)) { councilView=false; OpenFactory(); return; }
        if(!click) return;
        var c=pool.Society;
        var d=c.Council;
        for(int j=0;j<3;j++)
            if(BufferBox(j).HasPoint(p)) { d.Reserve=Buffers[j]; return; }
        if(!c.Has(Project.Treaty)) return;
        for(int i=0;i<2;i++)
        {
            for(int j=0;j<3;j++)
                if(DealBox(i,j).HasPoint(p))
                {
                    d.Set(c,i,(Agreement)j);
                    return;
                }
            if(AidBox(i).HasPoint(p))
            {
                councilMessage=d.Help(c,i) ? "Aide livrée   ·   +2 de confiance" : "Aide impossible   ·   besoin absent ou réserves insuffisantes";
                councilUntil=clock+3;
                return;
            }
        }
    }

    void Skyline(float x,bool farms,Color accent)
    {
        Vector2 P(float u,float v)=>new(x+u,111+v);
        DrawRect(new(P(0,0),new Vector2(557,102)),new Color(farms?"103842":"182f45"));
        Dot(P(459,34),21,farms?Gold:Coral);
        for(int i=0;i<6;i++)
        {
            float u=i*81;
            Tri(P(u,78),P(u+55,12+i*37%47),P(u+145,78),new Color(farms?"205754":"324a61"));
        }
        for(int i=0;i<16;i++)
        {
            float u=14+i*33,h=12+i*17%27;
            Color wall=new(i%2==0?"0a1e32":"0c293a");
            DrawRect(new(P(u,78-h),new Vector2(28,h)),wall);
            Tri(P(u-3,79-h),P(u+14,67-h),P(u+31,79-h),wall);
            for(int j=0;j<3;j++) Dot(P(u+6+j*7,84-h),1.6f,accent);
            if(i%5!=2) continue;
            if(farms)
            {
                Line(P(u,77),P(u,30),Ice,3);
                for(int k=0;k<4;k++)
                {
                    var arm=Vector2.FromAngle(pool.Tick*.008f+k*Mathf.Pi/2);
                    Tri(P(u,30),P(u,30)+arm*19,P(u,30)+arm*16+arm.Orthogonal()*5,Ice);
                }
            }
            else
            {
                DrawRect(new(P(u,28),new Vector2(10,50)),wall);
                Line(P(u,28),P(u+10,28),accent,3);
                for(int k=0;k<4;k++) Dot(P(u+5+k*4,24-k*6),3+k,Fade(Muted,.35f-k*.06f));
            }
        }
        DrawRect(new(P(0,78),new Vector2(557,24)),new Color("103650"));
        for(int j=0;j<38;j++)
        {
            float u=(j*73+pool.Tick/5)%529;
            Line(P(u,81+j*7%19),P(u+17,81+j*7%19),Fade(accent,.36f),1);
        }
    }

    void DrawCouncil()
    {
        var c=pool.Society;
        var d=c.Council;
        bool signed=c.Has(Project.Treaty);
        DrawRect(new Rect2(0,0,1280,720),new Color("071727"));
        LabelAt(46,39,"S P O R L I K E    /    CIVILISATIONS",15,Mint);
        LabelAt(46,78,"Conseil du delta",30,Ice);
        string[] labels={"Vivres","Métal","Outils","Savoir","Cycle"};
        int[] values={c.Food,c.Metal,c.Tools,c.Science,c.Cycle};
        for(int j=0;j<5;j++)
        {
            LabelAt(476+153*j,39,labels[j],15,Muted);
            LabelAt(476+153*j,76,values[j].ToString(),24,j==4?Gold:Ice);
        }
        for(int i=0;i<2;i++)
        {
            bool farms=i==1;
            var t=d.Cities[i];
            float x=65+i*601;
            Color accent=farms?Mint:Gold;
            Panel(new(x-19,103,573,465),new("0b2638"),new("20465c"));
            Skyline(x-11,farms,accent);
            LabelAt(x,246,farms?"Roseaux":"Basalte",24,accent);
            LabelAt(x+155,245,$"{t.People} habitants",16,Ice);
            LabelAt(x+365,244,$"Confiance   {t.Trust} / 100",16,accent);
            Line(new(x+365,255),new(x+520,255),Muted,3);
            if(t.Trust>0) Line(new(x+365,255),new(x+365+1.55f*t.Trust,255),accent,3);
            string work=t.Rationing?"Rationnement":farms?t.Tools==0?"Culture manuelle":"Culture outillée":"Extraction";
            LabelAt(x,280,work+"     /     "+(c.Dry?"Saison sèche":"Saison fertile"),16,t.Rationing?Coral:Muted);
            LabelAt(x,314,$"Vivres   {t.Food}      ·      Métal   {t.Metal}      ·      Outils   {t.Tools}      ·      Savoir   {t.Science}",16,Ice);
            Line(new(x,335),new(x+520,335),new Color("25516a"),1);
            LabelAt(x,372,farms?"CÉDER  1 OUTIL":"CÉDER  6 VIVRES",15,accent);
            int delay=Diplomacy.Due(c.Cycle,i);
            string due=!signed?"Pacte requis":t.Contract==Agreement.None?"Aucun contrat":!c.Trade?"Échanges coupés":$"Échéance dans {delay} cycle{(delay>1?"s":"")}";
            LabelAt(x+300,372,due,15,Muted);
            string[] names={"Sans accord",farms?"+ 10 vivres":"+ 3 métaux",farms?"+ 6 savoirs":"+ 4 savoirs"};
            for(int j=0;j<3;j++) Chip(DealBox(i,j),names[j],(int)t.Contract==j);
            LabelAt(x,470,$"Livraisons   {t.Deals}     ·     Interruptions   {t.Failures}",15,Muted);
            LabelAt(x,497,(t.LastCycle>0?$"Cycle {t.LastCycle}   /   ":"")+Outcomes[(int)t.Last],16,
                t.Last is Diplomacy.Result.Success or Diplomacy.Result.Relief ? Mint : t.LastCycle>0?Coral:Muted);
            bool need=farms?t.Tools==0:t.Food<12;
            Chip(AidBox(i),farms?"Donner 1 outil":"Donner 6 vivres",signed && need);
            LabelAt(x+192,542,need?"Aide demandée   ·   +2 confiance":"Aucun besoin urgent",15,need?Gold:Muted);
        }
        LabelAt(46,605,"Plancher de vivres",16,Ice);
        for(int j=0;j<3;j++) Chip(BufferBox(j),Buffers[j].ToString(),d.Reserve==Buffers[j]);
        string msg=!signed?"Signe le pacte des deltas dans Rivage pour négocier.":clock<councilUntil?councilMessage:
            !c.Trade?"Réactive les échanges dans l’Atlas pour tenir tes engagements.":"Livraison réussie   +4     /     Défaut de ta cité   −2     /     Fédération   32";
        var mouse=GetLocalMousePosition();
        for(int j=0;j<3;j++)
        {
            if(BufferBox(j).HasPoint(mouse))
                msg=$"Bloque les envois de vivres au delta sous le seuil de {Buffers[j]} vivres restants.";
            if(!signed) continue;
            for(int i=0;i<2;i++)
            {
                if(!DealBox(i,j).HasPoint(mouse)) continue;
                msg=j==0 ? "Arrête ce contrat sans pénalité. Les autres accords restent actifs." :
                    $"Tous les 4 cycles, livre {(i==0?"6 vivres":"1 outil")} contre {(j==2?(i==0?"4 savoirs":"6 savoirs"):i==0?"3 métaux":"10 vivres")}.";
            }
        }
        LabelAt(480,605,msg,16,!signed||!c.Trade?Gold:Ice);
        Chip(ReturnAtlas,"L    Atlas",false);
        Chip(VillageBox,"K    Village",c.Settled);
        Chip(FactoryBox,"J    Atelier",c.Has(Project.Belt));
        LabelAt(569,680,"P   Pause     ·     F5   Sauvegarder     ·     F9   Charger",15,Muted);
        Chip(SpeedBox,rate==0?"En pause":$"Temps    ×{rate}",rate>0);
    }
}
