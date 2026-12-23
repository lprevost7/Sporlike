using Godot;
using System;
using Project=Campaign.Project;

public partial class Bassin
{
    bool spaceView;
    static Rect2 RoutesBox=>new(257,207,138,36);
    static Rect2 DestinationTab(int i)=>new(47+i*231,106,223,43);
    static Rect2 RouteSwitch=>new(1017,120,186,38);
    static readonly int[][] Options={new[]{0,12,24,36},new[]{0,1,2,4},new[]{6,18,36},new[]{1,4,8,12},new[]{0,1,2}};
    static readonly string[] Settings={"Cible de vivres","Cible d’outils","Réserve au sol","Départ minimum","Retour"};
    static Rect2 SettingBox(int row,int col)
    {
        float width=408f/Options[row].Length;
        return new(798+width*col,309+row*49,width-7,38);
    }
    void OpenSpace()
    {
        factoryView=villageView=councilView=false;
        chapter=2;
        spaceView=pool.Society.Has(Project.Survey);
        if(!spaceView) pool.Society.Report="Lance une sonde dans Orbites pour cartographier les routes.";
    }
    void SpaceInput(Key key,bool click,Vector2 p)
    {
        var c=pool.Society;
        if(key is Key.O or Key.Escape || click && ReturnAtlas.HasPoint(p)) { spaceView=false; return; }
        if(key==Key.V) { LeaveAtlas(); return; }
        if(key==Key.L) { spaceView=false; OpenCouncil(); return; }
        if(key==Key.J || click && FactoryBox.HasPoint(p)) { spaceView=false; OpenFactory(); return; }
        if(key==Key.K || click && VillageBox.HasPoint(p)) { spaceView=false; OpenVillage(); return; }
        if(key==Key.Tab) { c.Selected=1-c.Selected; return; }
        if(!click) return;
        for(int i=0;i<2;i++)
            if(DestinationTab(i).HasPoint(p)) { c.Selected=i; return; }
        var w=c.Worlds[c.Selected];
        if(RouteSwitch.HasPoint(p)) { w.Enabled=!w.Enabled; return; }
        for(int i=0;i<Options.Length;i++)
            for(int j=0;j<Options[i].Length;j++)
            {
                if(!SettingBox(i,j).HasPoint(p)) continue;
                int value=Options[i][j];
                switch(i)
                {
                    case 0:w.FoodTarget=value;break;
                    case 1:w.ToolTarget=value;break;
                    case 2:w.Reserve=value;break;
                    case 3:w.Minimum=value;break;
                    case 4:w.Mode=(Outpost.ReturnMode)value;break;
                }
                return;
            }
    }

    readonly ImageTexture?[] planetTextures=new ImageTexture?[2];
    int surfaceSeed;
    ImageTexture PlanetSurface(int index)
    {
        if(surfaceSeed!=pool.Seed) { Array.Clear(planetTextures); surfaceSeed=pool.Seed; }
        if(planetTextures[index] is {} cached) return cached;
        const int size=256;
        using var img=Image.CreateEmpty(size,size,false,Image.Format.Rgba8);
        using var noise=new FastNoiseLite { Seed=pool.Seed^index, Frequency=.024f, FractalOctaves=5 };
        bool ocean=index==0;
        Color deep=new(ocean?"08427a":"63263b"),light=new(ocean?"26c4d2":"e96438"),
              land=new(ocean?"95cd79":"ffb65c"),edge=ocean?Blue:Gold;
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            float u=(x-127.5f)/127.5f,v=(y-127.5f)/127.5f,r=u*u+v*v;
            if(r>1) continue;
            float z=Mathf.Sqrt(1-r);
            float h=noise.GetNoise3D(x,y,z*128);
            float cloud=noise.GetNoise3D(x*.6f+300,y*1.6f,z*80);
            var col=deep.Lerp(light,Mathf.Clamp(.65f+h,0,1));
            if(h>.15f) col=land.Lerp(Ice,Mathf.Clamp((h-.15f)*.9f,0,1));
            col=col.Lerp(Ice,Mathf.Clamp((cloud-.15f)*1.8f,0,.85f));
            float sun=Mathf.Clamp(.51f*z-.66f*u-.57f*v,0,1);
            col=new Color("07162f").Lerp(col,.08f+.92f*sun);
            img.SetPixel(x,y,col.Lerp(edge,Mathf.Pow(1-z,3)*.95f));
        }
        return planetTextures[index]=ImageTexture.CreateFromImage(img);
    }

    void DrawSpace()
    {
        var c=pool.Society;
        var w=c.Worlds[c.Selected];
        Color accent=w.Ocean?Blue:Gold;
        DrawRect(new Rect2(0,0,1280,720),new Color("071727"));
        LabelAt(46,39,"S P O R L I K E    /    ESPACE",15,Mint);
        LabelAt(46,78,"Routes orbitales",30,Ice);
        string[] labels={"Vivres","Outils","Métal","Cristaux","Énergie","Cycle"};
        int[] values={c.Food,c.Tools,c.Metal,c.Crystal,c.Power,c.Cycle};
        for(int i=0;i<6;i++)
        {
            LabelAt(453+133*i,39,labels[i],15,Muted);
            LabelAt(453+133*i,76,values[i].ToString(),24,i==5?Gold:Ice);
        }
        for(int i=0;i<2;i++) Chip(DestinationTab(i),c.Worlds[i].Name+"    ·    "+c.Worlds[i].Distance+" cycles",c.Selected==i);
        Panel(new(47,163,454,464),new("091d31"),new("20465c"));
        for(int i=0;i<120;i++) Dot(new(61+i*89%426,178+i*47%222),.5f+i%3*.38f,Fade(Ice,.22f+i%5*.1f));
        Vector2 center=new(274,289);
        Glow(center,122,accent);
        Ring(center,113,Fade(accent,.24f),1);
        DrawTextureRect(PlanetSurface(c.Selected),new Rect2(178,193,192,192),false);
        if(w.Settled)
        {
            var ship=center+Vector2.FromAngle(pool.Tick*.004f)*113;
            Glow(ship,10,Mint); Dot(ship,4,Ice);
        }
        LabelAt(274,429,w.Ocean?"Nérée   /   Serres océaniques":"Iona   /   Fonderies volcaniques",21,accent,442);
        LabelAt(274,461,!w.Settled?"Sélectionne Établir une colonie dans Orbites":w.Idle?"Production arrêtée   ·   famine":
            $"+{w.Yield+(w.Tools>0?1:0)} {(w.Yield==1 && w.Tools==0?"cristal":"cristaux")} par cycle   ·   "+
            (w.Ocean?(w.Autonomous?"1 vivre net par cycle":"1 récolte tous les 2 cycles"):(w.Tools>0?"2 métaux":"1 métal")+" tous les 3 cycles"),15,w.Idle?Coral:Ice,430);
        LabelAt(70,499,$"Vivres   {w.Food}      ·      Outils   {w.Tools}      ·      Métal   {w.Metal}",16,Ice);
        LabelAt(70,531,$"Cristaux   {w.Crystal}      ·      Livraisons   {w.Trips}",16,Ice);
        LabelAt(70,571,"TERRAFORMATION",15,Muted);
        LabelAt(281,571,w.Autonomous?"Autonomie acquise":!c.Has(Project.Climate)?"À débloquer":$"{w.Progress} / {w.Goal} étapes",16,Mint);
        Line(new(71,597),new(476,597),new Color("234357"),7);
        if(w.Progress>0) Line(new(71,597),new(71+405f*w.Progress/w.Goal,597),Mint,7);
        Panel(new(523,106,702,521),new("0b2638"),new("20465c"));
        Chip(RouteSwitch,w.Enabled?"Route active":"Route suspendue",w.Enabled);
        LabelAt(547,146,w.State(c),19,w.Transit>0?Mint:Ice);
        bool flight=w.Transit>0;
        var load=flight?new Outpost.Load(w.Outbound,w.ToolCargo,w.Inbound,w.LocalCargo):w.Plan(c);
        LabelAt(547,188,flight?"EN VOL":"ESTIMATION",14,accent);
        LabelAt(701,188,$"Vers {w.Name}    ·    {load.Food} vivres    +    {load.Tools} outils",16,Ice);
        LabelAt(701,220,$"Vers le sol    ·    {load.Crystal} cristaux    +    {load.Local} {(w.Ocean?"vivres":load.Local>1?"métaux":"métal")}",16,Ice);
        Vector2 a=new(552,260),b=new(1192,260);
        Line(a,b,Muted,1); Dot(a,6,Mint); Dot(b,8,accent);
        for(int i=1;i<w.Distance;i++) Dot(a.Lerp(b,(float)i/w.Distance),3,Muted);
        if(flight)
        {
            float t=1f-(float)w.Transit/w.Distance;
            for(int i=0;i<2;i++)
            {
                if(i==0?load.Food+load.Tools==0:load.Crystal+load.Local==0) continue;
                var p=a.Lerp(b,i==0?t:1-t)+new Vector2(0,i==0?-9:9);
                var dir=Vector2.Right*(i==0?1:-1);
                Tri(p+dir*11,p-dir*8+Vector2.Up*6,p-dir*8+Vector2.Down*6,Ice);
                Line(p-dir*11,p-dir*25,accent,3);
            }
        }
        string[] hints={"Après stabilisation, les envois de vivres cessent.","Un outil soutient six cycles de travail et accélère la terraformation.",
            "Vivres à laisser au sol après le chargement de cette route.","Quantité minimale à transporter, aller et retour cumulés.",
            w.Ocean?"Nérée exporte ses vivres au-delà de 12 après stabilisation.":"Iona fournit du métal tous les trois cycles de travail."};
        string hint="Un départ tous les 6 cycles au plus   ·   3 énergies   ·   16 unités par sens";
        int[] current={w.FoodTarget,w.ToolTarget,w.Reserve,w.Minimum,(int)w.Mode};
        string[] modes={"Cristaux","Mixte",w.Ocean?"Vivres":"Métal"};
        for(int i=0;i<Options.Length;i++)
        {
            LabelAt(547,334+i*49,Settings[i],17,Ice);
            for(int j=0;j<Options[i].Length;j++)
            {
                var rect=SettingBox(i,j);
                Chip(rect,i==4?modes[j]:Options[i][j].ToString(),current[i]==Options[i][j]);
                if(rect.HasPoint(GetLocalMousePosition())) hint=hints[i];
            }
        }
        LabelAt(547,598,hint,15,Muted);
        Chip(ReturnAtlas,"O    Orbites",false);
        Chip(VillageBox,"K    Village",c.Settled);
        Chip(FactoryBox,"J    Atelier",c.Has(Project.Belt));
        LabelAt(565,680,"Tab    Monde suivant     ·     P    Pause     ·     F5    Sauver",15,Muted);
        Chip(SpeedBox,rate==0?"En pause":$"Temps    ×{rate}",rate>0);
    }
}
