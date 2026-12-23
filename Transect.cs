using Godot;
using System;
using Species = Origins.Species;

public partial class Bassin
{
    bool transect;
    int observed=1;
    static readonly string[] Groups={"Lignée","Brouteurs","Chasseurs"};
    static readonly Color[] Waters={new("6ee4bc"),new("76cef7"),new("b49cff")};
    static Rect2 GroupBox(int i)=>new(480+i*145,424,136,35);
    static Rect2 BackBox=>new(927,586,201,45);

    void InspectWater(Key key,bool click,Vector2 mouse)
    {
        if(key is Key.E or Key.Escape or Key.P or Key.Enter || click && BackBox.HasPoint(mouse))
            transect=false;
        if(key==Key.Left) observed=(observed+2)%3;
        if(key is Key.Right or Key.Tab) observed=(observed+1)%3;
        if(click) for(int i=0;i<3;i++) if(GroupBox(i).HasPoint(mouse)) observed=i;
    }

    void WaterReadings()
    {
        DrawRect(new Rect2(0,0,1280,720),Fade(Ink,.74f));
        Panel(new(105,56,1070,606),new("081e30"),new("2e5166"));
        LabelAt(150,101,"CARNET DE TERRAIN     /     ÉCOLOGIE",15,Mint);
        LabelAt(150,144,"Coupe du bassin",32,Ice);
        LabelAt(727,104,"MARÉE    /    90 s",14,Muted);
        for(int i=1;i<=180;i++)
        {
            Vector2 Point(int x)=>new(874+x*1.36f,109-19*Ecology.Flow(pool.Tick+(x-90)*30,pool.Seed));
            Line(Point(i-1),Point(i),i<=90 ? Mint : Muted,1.5f);
            if(i==90) Dot(Point(i),4,Ice);
        }
        LabelAt(730,149,pool.Tide>0 ? "Floraison favorisée dans l’herbier" : "Floraison favorisée dans le courant",15,Ice);
        for(int i=0;i<3;i++)
        {
            float x=150+i*332;
            bool home=Ecology.Zone(pool.Player!.P)==i;
            var z=pool.Sea.Zones[i];
            var col=Waters[i];
            int food=0,herd=0,hunters=0;
            foreach(var p in pool.Food) if(Ecology.Zone(p)==i) food++;
            foreach(var a in pool.Cells)
            {
                if(Ecology.Zone(a.P)!=i) continue;
                if(a.Kind==Species.Grazer) herd++;
                if(a.Kind==Species.Hunter) hunters++;
            }
            Panel(new(x,174,314,226),home?new("103348"):new("0c2739"),home?col:new("204355"));
            LabelAt(x+18,207,Ecology.Names[i],22,col);
            if(home) LabelAt(x+202,206,"Ta position",15,Mint);
            LabelAt(x+18,235,$"{Ecology.Temperature(i,pool.Tide):0.0} °C     ·     Dérive {Ecology.Current(i,pool.Tide):+0;-0;0} px/s",15,Ice);
            LabelAt(x+18,268,$"Oxygène   {z.Oxygen:0} %",15,z.Oxygen<pool.Player!.Body.DivisionThreshold?Coral:Muted);
            Bar(x+152,257,142,8,z.Oxygen/100,z.Oxygen<pool.Player!.Body.DivisionThreshold?Coral:col);
            LabelAt(x+18,297,$"Nutriments   {z.Nutrients:0.0}",15,Muted);
            Bar(x+152,287,142,8,z.Nutrients/30,col);
            LabelAt(x+18,330,$"Plancton   {food}      ·      Recyclage   {z.Detritus:0.0}",15,Ice);
            LabelAt(x+18,358,$"Brouteurs   {herd}      ·      Chasseurs   {hunters}",15,Ice);
            LabelAt(x+18,383,$"{z.Produced} pousses    /    {z.Consumed} ingérées",14,Muted);
        }
        LabelAt(151,448,"PORTEURS   /   3 DERNIÈRES MIN",15,Blue);
        for(int i=0;i<3;i++) Chip(GroupBox(i),Groups[i],i==observed);
        int n=0,gen=0;
        Span<int> carriers=stackalloc int[Genome.Count];
        carriers.Clear();
        foreach(var a in pool.Cells)
        {
            if((int)a.Kind!=observed) continue;
            n++;
            gen=Math.Max(gen,a.Generation);
            for(int i=0;i<Genome.Count;i++) if(a.Genes.Traits[i]>0) carriers[i]++;
        }
        LabelAt(939,447,n==0?"Extinction":$"{n} en vie   ·   Gén. {gen}",15,Muted);
        for(int i=0;i<Genome.Count;i++)
        {
            float x=152+i*142;
            LabelAt(x,484,Genome.Names[i],15,Ice);
            float ratio=n==0?0:(float)carriers[i]/n;
            var species=(Species)observed;
            DrawRect(new Rect2(x,495,121,32),Ink);
            for(int j=1;j<pool.History.Count;j++)
            {
                if(pool.History[j-1].Frequency(species,i) is not float start ||
                   pool.History[j].Frequency(species,i) is not float finish) continue;
                float px=x+(60-pool.History.Count+j)*121f/59;
                Line(new(px-121f/59,525-start*28),new(px,525-finish*28),Blue,1.8f);
            }
            if(n>0) Dot(new(x+121,525-ratio*28),3,Mint);
            LabelAt(x,553,n==0?"—":$"{carriers[i]} sur {n}   ·   {ratio:P0}",14,Muted);
        }
        LabelAt(152,598,$"Ton spécimen a besoin de {pool.Player!.Body.DivisionThreshold:0.0} % d’oxygène pour se diviser.",16,Ice);
        LabelAt(152,626,"Les nageoires réduisent la dérive. La carapace limite le coût du froid.",15,Muted);
        Chip(BackBox,"E    Reprendre",true);
    }
}
