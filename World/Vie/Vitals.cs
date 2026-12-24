using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// Le corps du héros : besoins, maladies, génome, sac et pouvoirs.
internal sealed partial class Hero
{
    public Genes Gene;
    public Mods M;
    public readonly float[] Lived=new float[20];
    public float Food=100,Warm,Tox,Fatigue,Breath=1,Bleed,Fracture,Burning,Stunned,Age;
    public string Sick=""; public float SickTime;
    public bool Asleep;
    // Lignée : ce que cette vie prépare pour la suivante.
    public string Name="";
    public float Stir=.35f;                     // maturité vers le prochain éveil
    public int Awake; public bool Rare;         // éveils en réserve, et don d’un cœur de titan
    public readonly HashSet<string> Ripe=new(); // mutations que le vécu a rendues possibles
    public readonly Dictionary<string,string> Closed=new(); // voies fermées pour toujours, et par quel choix
    public Design? Project; public string Aim=""; // corps et mutation visés
    public int HeirId,Fed; public Site? Lair; public Folk? Talk;
    public string Death="";
    public Kit Bag=Kit.Of(4); public int Slot;
    public Stack? cloth,pouch,light;
    readonly OmniLight3D lamp;
    float refresh,nag,shine,silk,hungerPain;
    public float PowerRest; public int PowerIndex;
    public float Reveal;
    public string? Menu; public bool Stick; // bandeau d’ordres ouvert
    public int Choice;
    public Item? Garb=>cloth==null?null:Goods.Get(cloth.Id);
    public float Cover=>Garb==null?0:Garb.Armor*(.8f+.2f*cloth!.Q);
    public bool Dozy=>Fatigue>82;
    public float Light=>light==null?(Gene.Has("lumiere")?7+3*Gene.Level("lumiere"):0):Goods.Get(light.Id).Light*(.9f+.1f*light.Q);
    public bool Torchlit=>light?.Id=="torche";
    public int Hands=>Plan.Hands;
    public float Lifespan=>Gene.Span(M);
    // Passé son temps, la santé possible baisse jusqu’à la fin. Aucun repos ne la rend.
    public float Vigor=>Age<=Lifespan?1:Math.Max(0,1-(Age-Lifespan)/(Lifespan*.3f));
    public float Elder=>Mathf.SmoothStep(.72f,1.2f,Age/Lifespan); int warned;
    public float HeatLimit=>30+M.Heat+(Garb?.Heat??0)+(Body.Cold<0?3:0);
    public float ColdLimit=>9-M.Cold-Body.Cold-(Garb?.Cold??0)-(Torchlit?5:0);
    public string[] Powers=>Gene.Expressed.Select(id=>Tree.Get(id).Power).Where(p=>p!="").Distinct().ToArray();
    public string Power { get { var p=Powers; return p.Length==0?"":p[PowerIndex%p.Length]; } }
    public static readonly Dictionary<string,string> PowerNames=new(){["feu"]="Souffle de feu",["venin"]="Crachat venimeux",["spores"]="Nuage de spores",["choc"]="Décharge",["echo"]="Cri d’écho"};

    // Ce qu’un corps donné vaudra à l’âge adulte. Sert à comparer un petit à son parent.
    public sealed record Trend(string Name,float Value,bool More,float Step,Func<float,string> Show);
    public static Trend[] Forecast(Design d,Mods m)
    {
        var s=d.Totals; string Deg(float v)=>$"{v:0}°"; string One(float v)=>$"{v:0.0}"; string Pct(float v)=>$"{v*100:0} %"; float mass=Math.Max(.5f,d.Mass);
        return new Trend[]{ new("Froid supporté",9-m.Cold-s.Cold,false,1,Deg),new("Chaleur supportée",30+m.Heat+(s.Cold<0?3:0),true,1,Deg),new("Appétit",Math.Max(.35f,1+m.Hunger),false,.02f,Pct),new("Vie",(1+(mass-1)*.25f)*Math.Max(.4f,1+m.Life),true,.02f,Pct),
            new("Marche",d.HasLegs?(2.7f+.62f*MathF.Min(s.Walk,8))*(1+m.Speed)/MathF.Pow(mass,.15f):0,true,.08f,One),new("Nage",(2.9f+.62f*MathF.Min(s.Swim,9))*(1+m.Swim)/MathF.Pow(mass,.18f),true,.08f,One),new("Force",(6+3*s.Attack)*(1+m.Damage),true,.3f,One),new("Protection",s.Guard*.13f+m.Armor*.17f,true,.02f,Pct),
            new("Perception",s.Sense+m.Sense,true,.2f,One),new("Discrétion",m.Stealth,true,.04f,Pct),new("Vision de nuit",m.Night+s.Night*.35f,true,.04f,Pct),new("Travail",s.Work+m.Craft*2,true,.2f,One),new("Lien",s.Charm+m.Social,true,.2f,One) };
    }

    public PropKind? Chop; public float Chopped=-99; // dernière ressource frappée : ceux qui te suivent t’imitent
    public float Meal;
    public void Refresh() { M=Gene.Effect(); if(Bag!=null) Fit(); }
    public int Room=>Math.Clamp(2+(Hands>0?2:0)+(Hands>1?1:0)+(int)M.Carry+(pouch==null?0:Goods.Get(pouch.Id).Slots),2,20);
    void Fit() { foreach(var s in Bag.Resize(Room)) G.Spill(s,P); Slot=Math.Min(Slot,Math.Min(Handling.Bar,Bag.Slots.Count)-1); }

    // Le vécu s’efface lentement : c’est le mode de vie récent qui oriente la suite.
    public void Live(Drive d,float amount) { Lived[(int)d]=Math.Min(60,Lived[(int)d]+amount); }
    public void Master(string id) { var t=Tree.Get(id); G.Announce($"{t.Name} maîtrisé","Cette capacité atteint son meilleur niveau. Elle te restera, sans passer aux petits."); Refresh(); }

    void Survive(float dt)
    {
        Age+=dt; refresh-=dt; PowerRest-=dt; Reveal-=dt;
        if(Grown<1) { Grown=Math.Min(1,Grown+dt/170); }
        if(refresh<=0) { refresh=1; M=Gene.Effect(); for(int i=0;i<Lived.Length;i++) Lived[i]*=.9972f; }
        var biome=G.Land.Where(P); foreach(var d in Biomes.Of(biome).Lived) Live(d,dt*.10f);
        bool dark=Terrain.Below(P)||G.Daylight<.2f; if(dark) Live(Terrain.Below(P)?Drive.Dark:Drive.Night,dt*.11f);
        if(Swimming) Live(Drive.Water,dt*.14f);
        bool sleeping=Asleep; float calm=sleeping?(Gene.Has("hibernation")?0:.45f):1;

        // Faim
        float burn=(.20f+.055f*Size)*Math.Max(.35f,1+M.Hunger)*calm*(Pad.Held(Act.Dash)?1.35f:1)*(Math.Abs(Warm)>50?1.25f:1)*(Sick=="vers"?1.7f:1)*G.Hardship;
        if(Gene.Has("photosynthese") && G.Daylight>.5f && !Terrain.Below(P) && !Swimming) burn-=.13f+.07f*Gene.Level("photosynthese")+(Plan.Has("feuilles")?.08f:0);
        Food=Mathf.Clamp(Food-burn*dt,0,100);
        if(Food<25) Live(Drive.Hunger,dt*.35f);
        if(Food<=0) { Hp-=dt*.011f; cause="Mort de faim"; hungerPain-=dt; if(hungerPain<=0) { hungerPain=9; Say("Tu meurs de faim.",3); G.Sound.Play("bad",.7f,-4); } }

        // Température : l’air, la saison, l’altitude, l’eau, le feu et l’équipement se combinent.
        float t=G.Ambient(P,this),wide=t<ColdLimit?t-ColdLimit:t>HeatLimit?t-HeatLimit:0;
        if(G.FireNear(P,8)) { wide=Math.Max(wide,0); if(Warm<0) Warm=Math.Min(0,Warm+dt*16); }
        if(wide!=0) { Warm=Mathf.Clamp(Warm+Math.Clamp(wide,-34,34)*.062f*dt,-100,100); Live(wide<0?Drive.Cold:Drive.Heat,dt*Math.Min(1.2f,Math.Abs(wide)*.05f)); if(wide<0) { Gene.Practice("fourrure",dt*.0025f); Gene.Practice("graisse",dt*.0025f); } else { Gene.Practice("sudation",dt*.0025f); Gene.Practice("ignifuge",dt*.0025f); } }
        else Warm=Mathf.MoveToward(Warm,0,dt*5);
        if(Math.Abs(Warm)>=97) { Hp-=dt*.021f; cause=Warm<0?"Mort de froid":"Coup de chaleur"; }
        nag-=dt; if(nag<=0 && Math.Abs(Warm)>55) { nag=14; Say(Warm<0?"Tu gèles. Cherche un feu, un abri ou une fourrure.":"Tu surchauffes. Cherche l’eau, l’ombre ou la nuit.",3.5f); }

        // Poison
        if(biome==Biome.Swamp && !Terrain.Below(P)) { float gas=(G.Weather=="brume"?1.5f:.55f)*(1-(Garb?.Filter??0)); if(!Gene.Has("peautoxique")) Tox=Math.Min(100,Tox+gas*dt*(1-Math.Min(.8f,M.Tox))); Live(Drive.Toxic,dt*.05f); }
        Tox=Math.Max(0,Tox-dt*(.55f+M.Tox*1.3f)); if(Tox>20) Gene.Practice("foie",dt*.004f);
        if(Tox>55) { Hp-=dt*(Tox-50)*.00055f; cause="Empoisonnement"; }
        // Plaies, feu, os
        if(Bleed>0) { Bleed-=dt; Hp-=dt*.009f; cause="Hémorragie"; if(G.R.Next(20)==0) G.Fx.Burst(P,new("c0302a"),2,Size*.05f,Size*.5f,.6f,-6); if(M.Regen>0) Bleed-=dt*2; }
        if(Burning>0) { Burning-=dt*(Swimming?9:1); Hp-=dt*.045f; cause="Brûlé vif"; if(G.R.Next(4)==0) G.Fx.Burst(P,new("ff9b3d"),2,Size*.1f,Size,.5f,2); Live(Drive.Heat,dt); }
        Fracture=Math.Max(0,Fracture-dt*(1+M.Regen*3+(sleeping?2:0)));
        if(G.Land.Lava(P) && Aloft<.6f) { bool tough=Gene.Has("ignifuge"); Hp-=dt*(tough?.03f:.2f)/(Garb?.Id=="cuirasse"?2.5f:1); cause="Englouti par la lave"; if(!tough) Burning=Math.Max(Burning,2.5f); Live(Drive.Heat,dt*3); G.Fx.Burst(P,new("ff8a3d"),2,Size*.12f,Size*2,.6f,1); }
        // Souffle
        bool submerged=Swimming && P.Y<Terrain.Sea(P)-Size*.45f;
        if(submerged && !Gene.Has("branchies")) { Breath-=dt/(26*(Gene.Has("poumons")?2.3f:1)*(Plan.Has("ouies")?3:1)); if(Breath<=0) { Breath=0; Hp-=dt*.09f; cause="Noyade"; if(nag<11) { nag=14; Say("Tu te noies. Remonte !",2); } } } else Breath=Math.Min(1,Breath+dt*.55f);
        if(submerged) { Gene.Practice("branchies",dt*.004f); Gene.Practice("hydro",dt*.004f); }
        // Fatigue
        Fatigue=Mathf.Clamp(Fatigue+dt*(sleeping?0:.165f*(Sick!=""?1.3f:1)),0,100);
        if(Fatigue>=99 && nag<4) { nag=20; Say("Épuisé. Dors dans un nid ou un abri.",3); }
        // Maladies
        if(Sick!="") { SickTime-=dt*(1+Math.Max(-.5f,M.Immune)*1.4f+(sleeping?1:0)); if(Sick=="infection") { Hp-=dt*.0045f; cause="Infection"; } if(SickTime<=0) { Say("Tu es guéri.",3); if(G.R.Next(3)==0) Live(Drive.Toxic,6); Sick=""; } }
        // Récupération : seulement nourri, au calme et sans mal en cours
        if(Food>35 && LastHurt>5 && Bleed<=0 && Tox<45 && Math.Abs(Warm)<80 && Sick!="infection") Hp=Math.Min(1,Hp+dt*(.0045f+M.Regen*.012f+(sleeping?.028f*(Gene.Has("hibernation")?2:1):0))); else if(M.Regen>0 && Food>10) Hp=Math.Min(1,Hp+dt*M.Regen*.006f);
        Stamina=Math.Min(1,Stamina+dt*.2f*(1+M.Stamina)*(Food<15?.5f:1)*(Dozy?.6f:1));
        float turn=Age/Lifespan; int stage=turn>1.12f?3:turn>1?2:turn>.75f?1:0;
        if(stage>warned) { warned=stage; G.Notify(stage==1?"Les premiers poils gris":stage==2?"Ta vigueur décline":"La fin approche",stage==1?$"Il te reste environ {(Lifespan-Age)/60:0} min avant de décliner. Pense à ta relève.":stage==2?"Ta santé maximale baisse, le repos n’y peut rien. Transmets au nid.":"Passe le relais maintenant.","nid",new("ffb27a"),this,9); G.Sound.Play("bad",.7f,-4); }
        if(Hp>Vigor) { Hp=Vigor; if(Vigor<=.02f) { Hp=0; cause="Mort de vieillesse"; } }
        // Lumière
        if(light!=null) { light.Wear-=dt/Math.Max(20,Goods.Get(light.Id).Wear*(1+.25f*(light.Q-1))); if(Swimming && light.Id=="torche" || light.Wear<=0) { Say(light.Wear<=0?"Ta lumière s’éteint.":"L’eau éteint ta torche.",2.5f); light=null; } }
        if(Gene.Has("soie")) { silk+=dt; if(silk>26) { silk=0; Give("fibre",1,1,true); } }
        if(G.Phase<5) Stir=Math.Min(1,Stir+dt/250);
        if(Hp<=0) G.Perish(this,cause);
    }
    public void Fall(string ill,float time)
    {
        if(Sick!="" || G.R.NextSingle()<Math.Max(0,M.Immune)) return;
        Sick=ill; SickTime=time*(1-Math.Min(.6f,M.Immune*.5f)); Gene.Practice("immunite",.1f);
        Say(ill switch { "fievre"=>"Fièvre des marais : force et vitesse réduites.","vers"=>"Des vers : ta faim s’emballe.",_=>"La plaie s’infecte. Il faut un onguent." },4); G.Sound.Play("bad",.6f);
    }
    void Glimmer(float dt)
    {
        float want=Light; if(G.Phase<2) want=Plan.Has("lanterne")?Size*7:0;
        shine=Mathf.Lerp(shine,want,Math.Min(1,dt*5));
        lamp.Visible=shine>.3f; lamp.OmniRange=Math.Max(.5f,shine); lamp.LightColor=light?.Id=="torche"?new("ffb066"):light!=null?new("cdb8ff"):new("9ffbe6");
        lamp.OmniAttenuation=.8f; lamp.LightEnergy=light?.Id=="torche"?3.4f+.25f*Mathf.Sin(G.Time*13)+.15f*Mathf.Sin(G.Time*29):2.8f; lamp.Position=P+Vector3.Up*(Size*1.1f+.9f)+Front*Size*.6f;
        if(Torchlit && G.R.Next(5)==0) G.Fx.Burst(held.Visible?held.GlobalPosition+held.Basis.Y*.72f:lamp.Position,new("ff9b3d"),1,.07f,.35f,.45f,1);
    }
    void Doze(float dt)
    {
        Fig.Sleep=1; Noise=.05f; V=Vector3.Zero; Fig.Animate(dt,0,false); Pose(dt);
        Fatigue=Math.Max(0,Fatigue-dt*(G.Sheltered(P)?4.6f:2.9f)); Prompt=$"{Pad.Name(Act.Use)}  Se réveiller";
        if(G.R.Next(50)==0) G.Float(P+Vector3.Up*Size,"z",new("cfe6ff"));
        if(Pad.Hit(Act.Use) || Pad.Move.Length()>.6f || Fatigue<=0 && Hp>.95f && G.IsDay) { Asleep=false; Say(Fatigue<15?"Bien reposé.":"Réveil.",2); }
    }
    public void Sleep()
    {
        if(LastHurt<4 || G.Threat(this)!=null) { Say("Trop dangereux pour dormir.",2.5f); return; }
        Asleep=true; if(!G.Sheltered(P)) Say("Sans abri, le sommeil est léger et risqué.",3);
    }

    // ---- Sac et objets ----------------------------------------------------
    public bool Give(string id,int n=1,int q=1,bool quiet=false)
    {
        int left=Bag.Put(id,n,q); G.Found(id);
        if(n-left>0 && !quiet) G.Float(P+Vector3.Up*Size*1.1f,$"+{n-left} {Goods.Get(id).Name.ToLowerInvariant()}",new Color(Goods.Get(id).Color).Lightened(.25f));
        if(left>0) { G.Spill(new(){Id=id,N=left,Q=q},P+Front*Size*.6f); if(!quiet) Say("Sac plein.",2); }
        return left==0;
    }
    public Stack? Selected=>(uint)Slot<Bag.Slots.Count?Bag.Slots[Slot]:null;
    // Meilleure arme et meilleur outil du sac : le bon geste sans jongler.
    Stack? Arm()=>Hands==0||G.Phase<2?null:Bag.Slots.Where(s=>s!=null && Goods.Get(s.Id).Kind==ItemKind.Tool && Goods.Get(s.Id).Damage>5).OrderByDescending(s=>Goods.Get(s!.Id).Damage*(.8f+.2f*s.Q)).FirstOrDefault();
    public (Stack? Tool,int Tier) Best(bool pick)
    {
        var best=Hands==0?null:Bag.Slots.Where(s=>s!=null && (pick?Goods.Get(s.Id).Pick:Goods.Get(s.Id).Axe)>0).OrderByDescending(s=>pick?Goods.Get(s!.Id).Pick:Goods.Get(s!.Id).Axe).FirstOrDefault();
        int tool=best==null?0:pick?Goods.Get(best.Id).Pick:Goods.Get(best.Id).Axe;
        // Le corps remplace l’outil : mâchoire broyeuse, griffes, massue.
        int flesh=pick?(Gene.Has("broyeur")||Plan.Has("broyeur")?1:0)+(Gene.Has("lithophage")?1:0)+(Plan.Has("pelle")||Gene.Has("fouisseur")?1:0)+(Plan.Has("massue")?1:0):Hands>0||Plan.Has("broyeur")?1:0;
        if(pick) flesh=Math.Min(flesh,3);
        return tool>=flesh&&best!=null?(best,tool):(null,flesh);
    }
    public void Spend(Stack s,float amount)
    {
        var it=Goods.Get(s.Id); if(it.Wear<=0) return;
        Show(s.Id); s.Wear-=amount/(it.Wear*(1+.35f*(s.Q-1))*(Gene.Has("cerveau")&&Gene.Has("dexterite")?2:1));
        if(s.Wear<=0) { int i=Bag.Slots.IndexOf(s); if(i>=0) Bag.Slots[i]=null; Say($"{it.Name} se brise.",3); G.Sound.Play("chop",.6f); }
    }
    void Wear(ref Stack? s,float amount) { if(s==null) return; s.Wear-=amount/(Goods.Get(s.Id).Wear*(1+.35f*(s.Q-1))); if(s.Wear<=0) { Say($"{Goods.Get(s.Id).Name} tombe en lambeaux.",3); s=null; } }

    public void UseSlot(int i)
    {
        if((uint)i>=Bag.Slots.Count || Bag.Slots[i] is not {} s) return;
        var it=Goods.Get(s.Id);
        switch(it.Kind)
        {
            case ItemKind.Tool when it.Light>0: if(Hands==0) { Say("Il faut des bras pour la tenir.",2.5f); return; } if(light!=null) { var old=light; light=null; Bag.Put(old); G.Sound.Play("click"); return; } light=Bag.One(i); G.Sound.Play("grow",1.6f,-6); break;
            case ItemKind.Tool: Show(s.Id); Say($"{it.Name} : utilisée d’elle-même quand elle est utile.",2.5f); break;
            case ItemKind.Wear: { if(Hands==0) { Say("Il faut des bras pour s’habiller.",2.5f); return; } var old=cloth; cloth=Bag.One(i); if(old!=null) Bag.Put(old); G.Sound.Play("swing",.8f); Say($"{it.Name} enfilé.",2); break; }
            case ItemKind.Bag: { var old=pouch; pouch=Bag.One(i); Fit(); if(old!=null) Bag.Put(old); G.Sound.Play("swing",.7f); break; }
            case ItemKind.Build: Placing=i; G.Sound.Play("click"); break;
            case ItemKind.Relic: if(G.Phase<2) return; Bag.One(i); Rare=true; Hp=Math.Min(1,Hp+.5f); Fig.Bloom=0; G.Sound.Play("grow",.7f,4); G.Notify("Le cœur réveille un gène enfoui","Ta prochaine ponte pourra porter une mutation cachée ou récessive, sans l’avoir vécue.","coeur",new("ff6f91"),this,9); break;
            default: if(it.Edible) Eat(i); else Say($"{it.Name} : {it.Text}.",3); break;
        }
    }
    public void DropSlot(int i,bool all=true) { if((uint)i>=Bag.Slots.Count || Bag.Slots[i] is not {} s) return; if(all) { Bag.Slots[i]=null; G.Spill(s,P+Front*Size*.9f,Front*2.5f,2.5f); } else G.Spill(Bag.One(i)!,P+Front*Size*.9f,Front*2.5f,2.5f); }
    // Barre rapide : les neuf premières cases.
    public void Turn(int d) { int n=Math.Min(Handling.Bar,Bag.Slots.Count); Slot=(Math.Min(Slot,n-1)+n+d)%n; G.Sound.Play("click",1.2f,-6); }
    public void Stow() { Placing=-1; G.EndGhost(this); }

    // Manger est un choix : ce qui passe dépend de la bouche, du foie et des mutations.
    public void Eat(int i)
    {
        var s=Bag.Slots[i]!; var it=Goods.Get(s.Id);
        bool heal=it.Heal>=40 || it.Tox<=-20 || it.Warm>=60;
        if(Food>96 && !heal && it.Warm==0) { Say("Tu n’as plus faim.",1.5f); return; }
        float k=1,tox=it.Tox; string note="";
        switch(it.Diet)
        {
            case Diet.Plant:
                if(Body.Plant<=0 && !heal) { Say("Ta bouche ne prend pas les végétaux.",2.5f); return; }
                if(s.Id=="noix" && !Gene.Has("broyeur") && !Plan.Has("broyeur") && !Plan.Has("bec") && Hands==0) { Say("La coque résiste. Il faut un bec, une mâchoire broyeuse ou des mains.",3); return; }
                k=Gene.Has("carnassier")?.3f:Gene.Has("ruminant")?1.5f:Gene.Has("lithophage")?.7f:1; if(!heal) Live(Drive.Plant,1.6f); break;
            case Diet.Meat:
                if(Body.Meat<=0) { Say("Il te faut des mâchoires pour la viande.",2.5f); return; }
                k=Gene.Has("carnassier")?1.5f:Gene.Has("ruminant")?.4f:Gene.Has("mycophage")?.7f:1; if(Gene.Has("ruminant")) tox+=16;
                Live(Drive.Meat,1.8f); if(s.Id=="viande" && G.R.NextSingle()<(Gene.Has("carnassier")?.03f:.12f)) Fall("vers",150); break;
            case Diet.Fungus: k=Gene.Has("mycophage")?1.5f:1; if(Gene.Has("mycophage")) { tox*=.1f; if(Gene.Has("lumiere")) Stamina=1; } Live(Drive.Fungus,2); break;
            case Diet.Mineral:
                Live(Drive.Mineral,3.2f);
                if(s.Id is "charbon") break;
                if(Gene.Has("lithophage")) { k=1.25f+.25f*Gene.Level("lithophage"); tox*=.08f; if(Gene.Practice("lithophage",.05f)) Master("lithophage"); Hp=Math.Min(1,Hp+.02f); }
                else if(s.Id is "os" or "coquillage" && (Gene.Has("broyeur")||Plan.Has("broyeur"))) tox=0;
                else { k=.15f; Hp-=.035f; cause="Intoxication"; note="Ton ventre refuse la pierre… mais il apprend."; }
                break;
            case Diet.Wood: if(Gene.Has("ruminant")) { k=2.2f; tox=0; Live(Drive.Plant,1.5f); } else { k=.2f; note="Indigeste."; } break;
        }
        if(it.Drive is {} dv) Live(dv,3);
        if(tox>0) { tox*=1-Math.Clamp(M.Tox,0,.85f); if(tox>14) { note=note==""?"Toxique !":note; G.Sound.Play("bad",.8f,-3); } }
        Food=Math.Min(100,Food+it.Food*k*(1+.08f*(s.Q-1))/(.75f+.25f*Size)*1.35f); Tox=Mathf.Clamp(Tox+tox,0,100);
        Warm=Mathf.Clamp(Warm+it.Warm*(Math.Sign(it.Warm)==Math.Sign(Warm)&&Math.Abs(Warm)>30?.5f:1),-100,100);
        if(it.Heal>0) { Hp=Math.Min(1,Hp+it.Heal*.01f); if(it.Heal>=40) { Bleed=0; Fracture=Math.Max(0,Fracture-70); if(Sick=="infection") Sick=""; } }
        if(it.Tox<=-60) Sick=Sick=="fievre"||Sick=="vers"?"":Sick;
        Fatigue=Math.Max(0,Fatigue-it.Calm);
        Bag.One(i); Fig.Nibble=1; Fig.Jaw=1; G.Sound.Play("eat",1.2f-Math.Min(.5f,Size*.2f)); G.Fx.Burst(P+Front*Size*.5f+Vector3.Up*Size*.1f,new(it.Color),7,Size*.045f,Size*1.2f,.6f,-4);
        Stir=Math.Min(1,Stir+.004f);
        if(note!="") Say(note,3);
        if(Hp<=0) G.Perish(this,cause);
    }

    // ---- Pouvoirs -----------------------------------------------------------
    // Le tir se cale sur la cible la plus proche dans l’axe du regard, en compensant la chute.
    Vector3 Sight(float speed)
    {
        ITarget? best=null; float score=17;
        foreach(var t in G.Foes(this)) { var d=t.Where-P; float far=d.Length(); if(far<score && far>.1f && (d/far).Dot(Front)>.72f) { score=far; best=t; } }
        if(best==null) return Front*speed+Vector3.Up*1.6f;
        var to=best.Where-(P+Front*Size*.5f+Vector3.Up*Size*.55f); float time=to.Length()/speed; return to.Normalized()*speed+Vector3.Up*3.5f*time;
    }
    void Unleash()
    {
        var all=Powers; if(all.Length==0) { Say("Aucun pouvoir pour l’instant. Certaines mutations en donnent un.",2.5f); return; }
        if(Pad.Held(Act.Down) && all.Length>1) { PowerIndex=(PowerIndex+1)%all.Length; Say(PowerNames[Power],1.5f); G.Sound.Play("click"); return; }
        if(PowerRest>0) return;
        string p=Power; int level=Math.Max(1,Tree.All.Where(t=>t.Power==p).Max(t=>Gene.Level(t.Id))); var trait=Tree.All.First(t=>t.Power==p).Id;
        void Pay(float food,float wait) { Food=Math.Max(0,Food-food); PowerRest=wait; if(Gene.Practice(trait,.045f)) Master(trait); }
        switch(p)
        {
            case "feu":
                if(Swimming) { Say("Pas sous l’eau.",1.5f); return; }
                Pay(2.6f,1.5f); Fig.Jaw=1; G.Breath(this,level,Plan.Has("glande")); break;
            case "venin": Pay(1.4f,.8f); Fig.Jaw=1; G.Shoot("venin",P+Front*Size*.5f+Vector3.Up*Size*.55f,Sight(17),this,Force*.45f*level*MathF.Pow(Size,1.2f)); break;
            case "spores": Pay(4,11); G.Cloud(this,5+level); break;
            case "choc": Pay(5,8); G.Jolt(this,(Swimming?9:5)+level); break;
            case "echo": Pay(.8f,5); Reveal=6+2*level; G.Ping(this); break;
        }
    }
}
