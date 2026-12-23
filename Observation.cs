using Godot;
using System;
using System.IO;
using System.Text.Json;
using Species = Origins.Species;

public partial class Bassin
{
    Origins pool=null!;
    bool classic, cover=true, paused, graph;
    string notice="";
    float noticeTime;
    static string Snapshot => ProjectSettings.GlobalizePath("user://origines-v8.json");

    void NewPool()
    {
        pool=Origins.Create(WorldSeed==0 ? Random.Shared.Next() : WorldSeed);
        cover=paused=false;
        chapter=0; spaceView=false; councilView=false; factoryView=false; villageView=false; villagerId=0; rate=1; dive=false; graph=false; transect=false; inspecting=false; observing=false;
        noticeTime=0;
    }

    void Archive(bool load)
    {
        try
        {
            if(load)
            {
                string path=Snapshot;
                for(int v=7;v>=1 && !File.Exists(path);v--)
                    path=ProjectSettings.GlobalizePath($"user://origines-v{v}.json");
                pool=Origins.Load(File.ReadAllText(path));
                cover=paused=false;
                chapter=0; spaceView=false; councilView=false; factoryView=false; villageView=false; villagerId=0; rate=1; dive=false; graph=false; transect=false; inspecting=false; observing=false;
                notice="Bassin restauré";
            }
            else
            {
                File.WriteAllText(Snapshot+".tmp",pool.Save());
                File.Move(Snapshot+".tmp",Snapshot,true);
                notice="Bassin sauvegardé";
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException)
        {
            notice=load ? "Sauvegarde absente ou illisible" : "Échec de la sauvegarde";
        }
        noticeTime=3;
    }

    void OriginInput(Key key,bool click,Vector2 mouse)
    {
        if(key==Key.F9) { Archive(true); return; }
        if(cover || pool.Extinct)
        {
            if(key==Key.C) { classic=true; return; }
            if(key==Key.N) { GetTree().ChangeSceneToFile("res://Monde.tscn"); return; }
            if(key==Key.Enter || click && Button.HasPoint(mouse)) NewPool();
            return;
        }
        if(key==Key.F5) { Archive(false); return; }
        if(pool.Delegated) { AtlasInput(key,click,mouse); return; }
        if(observing) { InspectMind(key,click,mouse); return; }
        if(key==Key.I && !paused && !transect)
        {
            if(!inspecting) specimen=pool.Cells.IndexOf(pool.Player!);
            inspecting=false;
            observing=true;
            return;
        }
        if(inspecting) { InspectBody(key,click,mouse); return; }
        if(key==Key.B && !transect && !paused)
        {
            inspecting=true;
            specimen=pool.Cells.IndexOf(pool.Player!);
            return;
        }
        if(transect) { InspectWater(key,click,mouse); return; }
        if(!paused && key==Key.E) { transect=true; return; }
        if(!paused && key==Key.O) { pool.Delegated=true; rate=1; OpenSpace(); return; }
        if(!paused && key==Key.L) { pool.Delegated=true; rate=1; OpenCouncil(); return; }
        if(!paused && key==Key.J)
        {
            pool.Delegated=true; rate=1; OpenFactory(); return;
        }
        if(!paused && key==Key.K)
        {
            if(!pool.Society.Settled) { pool.Observation="V   Fonde un village dans l’Atlas avant de gérer les métiers."; return; }
            pool.Delegated=true; rate=1; OpenVillage(); return;
        }
        if(!paused && key==Key.V) { pool.Delegated=true; rate=1; return; }
        if(!paused && key==Key.G) { dive=!dive; return; }
        if(!paused && key==Key.M)
        {
            pool.TogglePack();
            if(pool.Society.Settled) pool.Observation=pool.Society.Pack ?
                "Meute en sortie · M pour reprendre les tournées du village." : "Les habitants reprennent leurs missions.";
            return;
        }
        if(!paused && key==Key.T) { pool.NextOrder(); return; }
        if(key==Key.H) { graph=!graph; paused=true; return; }
        if(key is Key.P or Key.Escape) { graph=false; paused=!paused; return; }
        if(paused)
        {
            if(key==Key.Enter || click && Button.HasPoint(mouse)) { paused=false; graph=false; }
            return;
        }
        if(key==Key.R) pool.Divide();
        if(key==Key.Tab) pool.Switch();
        if(key==Key.Space || click) pool.Rush(click ? pool.Player!.P.DirectionTo(mouse) : MoveInput());
    }

    void OriginView()
    {
        if(pool.Delegated && !pool.Extinct) Atlas();
        else
        {
        if(!Diving)
        {
        DrawRect(new Rect2(0,78,390,591),Fade(Mint,.065f));
        // Les herbes denses à l’ouest abritent aussi les brouteurs.
        for(int i=0;i<48;i++)
        {
            Vector2 root=new(9+i*31%85,147+i*53%516);
            float sway=6*Mathf.Sin(pool.Tick*.025f+i);
            for(int j=-1;j<=1;j++)
                Tri(root-new Vector2(4,0),root+new Vector2(4,0),
                    root+new Vector2(sway+j*12,-21-i%17),Fade(Mint,.13f));
        }
        DrawRect(new Rect2(850,78,430,591),Fade(Blue,.10f));
        for(int i=0;i<32;i++)
        {
            float travel=-100*Mathf.Cos(Mathf.Tau*((pool.Tick%5400)/5400f+(pool.Seed&255)/256f));
            var p=new Vector2(868+(i*113)%402,112+(i*47+travel+530)%530);
            var end=p+new Vector2(0,18*pool.Tide);
            Line(p,end,Fade(Blue,.38f),1);
            Dot(end,1.9f,Fade(Blue,.54f));
        }
        foreach(var p in pool.Food)
        {
            Glow(p,14,Mint);
            Dot(p,4,Mint);
            Dot(p-new Vector2(1,1),1.6f,Ice);
        }
        foreach(var a in pool.Cells)
        {
            bool main=a.Id==pool.Controlled;
            var col=a.Kind switch { Species.Grazer=>Gold, Species.Hunter=>Coral, _=>main ? Mint : Blue };
            if(a.Id==pool.Marked && pool.Society.Pack)
            {
                Ring(a.P,a.Radius+8,Gold,1.3f);
                Tri(a.P+new Vector2(-5,-28),a.P+new Vector2(5,-28),a.P+new Vector2(0,-21),Gold);
            }
            if(a.Brain.Action==Origins.Intent.Guard && pool.Society.Pack) Ring(a.P,a.Radius+5,Blue,1);
            Creature(a.P,a.Facing.Angle(),a.Radius,col,a.Genes,a.Kind==Species.Hunter ? 1 : 0,body:a.Body);
            if(main)
            {
                Ring(a.P,a.Radius+9,Fade(Ice,.82f),1.4f);
                if(a.Reload>0) DrawArc(a.P,a.Radius+13,0,Mathf.Tau*a.Reload/a.Genes.Cooldown,40,Blue,2,true);
            }
            if(a.Health<98) Bar(a.P.X-15,a.P.Y+a.Radius+11,30,3,a.Health/100,Coral);
        }
        }
        if(observing) BehaviorView();
        else if(inspecting) AnatomyView();
        else if(transect) WaterReadings();
        else if(cover || paused || pool.Extinct) FieldNotes();
        else if(pool.Player is {} a)
        {
            DrawRect(new Rect2(0,0,1280,78),Ink);
            LabelAt(30,31,$"Spécimen  {a.Id:D3}",21,Ice);
            LabelAt(30,56,$"Génération {a.Generation}    /    {(int)a.Age} s",15,Muted);
            LabelAt(246,32,$"Vie   {Math.Ceiling(a.Health)}",16,Ice);
            Bar(246,46,164,7,a.Health/100,Coral);
            LabelAt(450,32,$"Énergie   {(int)a.Energy}",16,Ice);
            Bar(450,46,207,7,a.Energy/100,Mint);
            Line(new(616,42),new(616,57),Ice,1);
            LabelAt(692,43,a.Recovery>0 ? $"Division   {Math.Ceiling(a.Recovery)} s" :
                pool.Sea.Zones[Ecology.Zone(a.P)].Oxygen<a.Body.DivisionThreshold ? "O₂ insuffisant" : a.Energy>=80 ? "R    Diviser" : "Division à 80",17,a.Energy>=80 ? Mint : Muted);
            LabelAt(885,32,$"Lignée   {pool.Count(Species.Lineage)}",16,Blue);
            LabelAt(885,56,$"Brouteurs   {pool.Count(Species.Grazer)}",15,Gold);
            LabelAt(1075,32,$"Chasseurs   {pool.Count(Species.Hunter)}",16,Coral);
            LabelAt(1075,56,$"Plancton   {pool.Food.Count}",15,Mint);
            DrawRect(new Rect2(0,669,1280,51),Ink);
            LabelAt(20,700,a.Energy<15 ? "Réserves critiques · cherche du plancton vert !" : pool.Observation,15,Ice);
            LabelAt(624,700,"R Division   Tab Transfert   I Groupe   B Anatomie   M Meute   T Ordre   G 3D   V Atlas   P Pause",14,Muted);
            DrawRect(new Rect2(0,78,1280,27),Fade(Ink,.76f));
            string goal=pool.Society.Settled ? pool.Society.Pack ? "M   Relancer les tournées    /    K   Village" : "K   Village    /    J   Atelier    /    V   Atlas" :
                !pool.Society.Explored ? "Explore un autre habitat" : pool.Count(Species.Lineage)<2 ? "R   Fonde une lignée à 80 d’énergie" : "V   Fonde le village dans l’Atlas";
            int zone=Ecology.Zone(a.P);
            string habitat=zone==0 ? "Herbier · refuge" : Origins.Region(a.P);
            LabelAt(30,97,$"{pool.Society.Era}    /    {habitat}    ·    {PackStatus}",14,Mint);
            float oxygen=pool.Sea.Zones[zone].Oxygen;
            LabelAt(440,97,$"E   Écologie     /     {Ecology.Temperature(zone,pool.Tide):0.0} °C     ·     O₂ {oxygen:0} %",14,oxygen<a.Body.DivisionThreshold?Coral:Ice);
            LabelAt(853,97,goal,14,Gold);
        }
        }
        if(noticeTime>0)
        {
            Panel(new(433,12,414,45),Ink,Mint);
            Center(42,notice,17,Ice);
        }
    }

    void PopulationChart()
    {
        var samples=pool.History;
        LabelAt(306,224,"Brouteurs",16,Gold);
        LabelAt(472,224,"Chasseurs",16,Coral);
        LabelAt(627,224,"Lignée",16,Mint);
        LabelAt(763,224,"1 mesure / 3 secondes",16,Muted);
        int scale=8;
        foreach(var point in samples) scale=Math.Max(scale,(Math.Max(point.Grazers,point.Hunters)+3)/4);
        for(int i=0;i<=4;i++)
        {
            LabelAt(264,400-i*39,(i*scale).ToString(),14,Muted);
            Line(new(300,395-i*39),new(978,395-i*39),Fade(Muted,.2f),1);
        }
        Vector2 At(int i,int value)=>new(300+i*678f/59,395-value*39f/scale);
        for(int i=1;i<samples.Count;i++)
        {
            var a=samples[i-1]; var b=samples[i];
            Line(At(i-1,a.Grazers),At(i,b.Grazers),Gold);
            Line(At(i-1,a.Hunters),At(i,b.Hunters),Coral);
            Line(At(i-1,a.Family),At(i,b.Family),Mint);
        }
        if(samples.Count<2) Center(333,"Première courbe après six secondes de simulation",16,Ice);
        if(samples.Count==0) return;
        var last=samples[^1];
        Center(432,"Copies de chaque trait dans ta lignée au dernier relevé",15,Muted);
        string[] labels=new string[Genome.Count];
        for(int i=0;i<Genome.Count;i++) labels[i]=$"{Genome.Names[i]}  {last.Copies[i]}";
        Center(463,string.Join("     ",labels),15,Ice);
    }

    void FieldNotes()
    {
        DrawRect(new Rect2(0,0,1280,720),Fade(Ink,.66f));
        Panel(new(195,63,890,590),Fade(new Color("092338"),.97f),new("225369"));
        Center(115,"S P O R L I K E     /     D U   B A S S I N   A U X   É T O I L E S     •     1.7",15,Mint);
        Center(178,cover ? "Origines" : paused ? "Journal du bassin" : "Extinction de la lignée",44,Ice);
        if(graph && paused) PopulationChart();
        else if(cover)
        {
            Creature(new(420,263),.1f,30,Gold);
            Creature(new(640,263),-.12f,41,Mint);
            Creature(new(860,263),3,37,Coral,new Genome().Evolve(1));
            LabelAt(420,332,"Brouteur",16,Gold,180);
            LabelAt(640,332,"Ta lignée",16,Mint,180);
            LabelAt(860,332,"Chasseur",16,Coral,180);
            Center(382,"Absorbe le plancton vert ou chasse les brouteurs au contact. Évite les chasseurs.",18,Ice);
            Center(417,"À 80 d’énergie, appuie sur R pour te diviser. Les mutations apparaissent au hasard.",17,Ice);
            Center(464,"ZQSD   Nager     •     Espace   Ruée     •     G   Vue 3D     •     V   Atlas et civilisation",16,Muted);
        }
        else
        {
            Center(238,$"Graine {pool.Seed}     /     Temps simulé {pool.Tick/60} s     /     {pool.Cells.Count} organismes",17,Muted);
            Center(288,$"Bassin entier    ·    {pool.Births} naissances    ·    {pool.Mutations} mutations    ·    {pool.Deaths} morts",20,Mint);
            if(pool.Player is {} a)
            {
                Center(342,$"Spécimen {a.Id}    /    Parent {a.Parent}    /    Génération {a.Generation}",18,Ice);
                string[] traits=new string[Genome.Count];
                for(int i=0;i<Genome.Count;i++) traits[i]=$"{Genome.Names[i]}  {a.Genes.Traits[i]}";
                Center(384,string.Join("     ",traits),16,Blue);
                Center(434,"B   Anatomie      ·      I   Comportements      ·      T   Ordre de meute",16,Muted);
            }
            else Center(398,"Aucun membre de ton espèce n’a survécu.",20,Ice);
        }
        Panel(Button,Button.HasPoint(GetLocalMousePosition())?Ice:Mint,Mint);
        Center(549,paused?"Reprendre   ↵":"Nouvelle lignée   ↵",22,Ink);
        Center(612,paused ? "H   Populations     /     F5   Sauvegarder     /     F9   Recharger     /     P   Reprendre" :
               "F9   Charger une sauvegarde     /     C   Bassin classique     /     N   Monde continu 2.0",16,Muted);
    }
}
