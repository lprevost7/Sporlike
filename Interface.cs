using Phase = BasinSimulation.Phase;
using Godot;
using static Godot.Mathf;

public partial class Bassin
{
    void LabelAt(float x,float y,string value,int size,Color color,float width=0)
    {
        DrawString(ThemeDB.FallbackFont,new(x-width/2,y),value,
            width>0?HorizontalAlignment.Center:HorizontalAlignment.Left,width>0?width:-1,size,color);
    }
    void Center(float y,string value,int size,Color color)=>LabelAt(640,y,value,size,color,1240);
    void Panel(Rect2 rect,Color fill,Color edge)
    {
        var box=new StyleBoxFlat { BgColor=fill, BorderColor=edge };
        box.SetCornerRadiusAll(18);
        box.SetBorderWidthAll(2);
        DrawStyleBox(box,rect);
        box.Dispose();
    }
    void Bar(float x,float y,float width,float height,float ratio,Color color)
    {
        DrawRect(new Rect2(x,y,width,height),new Color("234256"));
        DrawRect(new Rect2(x,y,width*Clamp(ratio,0,1),height),color);
    }
    void Hud()
    {
        DrawRect(new Rect2(0,0,1280,78),Ink);
        LabelAt(30,31,world.g.Species,22,Palette[world.g.Family]);
        LabelAt(30,57,$"Stade {world.g.Rank} / 8    ·    {world.kills} proies",15,Muted);
        LabelAt(320,33,$"Vie   {CeilToInt(world.hp)} / {world.MaxLife}",17,Ice);
        Bar(320,46,210,8,world.hp/world.MaxLife,Coral);
        if(world.guardian==null)
        {
            LabelAt(580,33,$"Biomasse   {world.xp} / {world.Need}",17,Ice);
            Bar(580,46,350,8,(float)world.xp/world.Need,Mint);
        }
        else
        {
            LabelAt(580,33,"Gardien des abysses",17,Coral);
            Bar(580,46,350,8,world.guardian.Hp/world.guardian.Max,Coral);
        }
        LabelAt(983,33,world.reload>0?"Ruée en recharge":"Ruée prête",17,Ice);
        Bar(983,46,172,8,1-world.reload/world.g.Cooldown,Blue);
        LabelAt(1184,43,"P  Ⅱ",18,Muted);
        DrawRect(new Rect2(0,676,1280,44),Ink);
        Center(704,world.guardian!=null?"Évite la charge rouge et terrasse le gardien !":
            $"Agressivité {world.g.Hunt}     /     Défense {world.g.Shell}     /     Mobilité {world.g.Swim}                   ZQSD ou flèches    ·    Espace ou clic pour foncer    ·    Morsure auto",16,Ice);
    }

    void Choices()
    {
        Center(86,$"MUTATION    {world.g.Rank+1}  /  8",16,Mint);
        Center(140,"Comment veux-tu évoluer ?",38,Ice);
        string[] paths={"PRÉDATION","DÉFENSE","MOBILITÉ"};
        for(int i=0;i<3;i++)
        {
            var rect=Card(i);
            float x=rect.GetCenter().X;
            var col=Palette[i+1];
            int t=world.options[i];
            var next=world.g.Evolve(t);
            bool hover=rect.HasPoint(GetLocalMousePosition());
            Panel(rect,hover?new Color("174156"):new Color("0b273b"),Fade(col,hover?1:.5f));
            LabelAt(x,230,$"{i+1}    /    {paths[i]}",16,col,340);
            Creature(new(x,307),-.15f,39,Palette[next.Family],next);
            LabelAt(x,396,$"{Genome.Names[t]}  {next.Traits[t]}",26,Ice,340);
            LabelAt(x,431,Genome.Effects[t],15,Muted,340);
            Line(new(x-130,457),new(x+130,457),Fade(col,.32f),1);
            LabelAt(x,504,next.Species,21,Palette[next.Family],340);
        }
        Center(595,$"Agressivité  {world.g.Hunt} / 4    ·    À 4 griffes ou crocs cumulés, tu deviens Dévoreur écarlate et mords plus vite.",17,Gold);
        Center(638,"Clique sur une mutation ou utilise les touches 1, 2, 3.",16,Muted);
    }

    void Menu()
    {
        bool intro=world.phase==Phase.Intro, pause=world.phase==Phase.Pause;
        Panel(new Rect2(208,68,864,584),Fade(new Color("092338"),.97f),new Color("225369"));
        Center(116,"S P O R L I K E     /     L E   B A S S I N",16,Mint);
        Center(179,world.phase switch {Phase.Intro=>"La première marée",Phase.Pause=>"En pause",
            Phase.Won=>"Le bassin est à toi !",_=>"Fin de la lignée"},44,Ice);
        if(intro)
        {
            for(int i=0;i<3;i++)
            {
                var demo=new Genome().Evolve(i*2).Evolve(i*2+1).Evolve(i*2);
                Creature(new(465+i*175,273),-.2f,48,Palette[i+1],demo);
            }
            Center(375,"Absorbe le plancton vert et chasse les proies dorées. Méfie-toi des prédateurs rouges.",18,Ice);
            Center(409,"Huit mutations puis le gardien. ?chap pour revenir ? Origines.",18,Ice);
        }
        else
        {
            Creature(new(640,271),-.2f,49,Palette[world.g.Family],world.g);
            Center(371,$"{world.g.Species}    ·    Stade {world.g.Rank}    ·    {world.kills} proies    ·    {(int)world.elapsed} s",22,Ice);
            Center(410,pause?$"Agressivité {world.g.Hunt}    ·    Défense {world.g.Shell}    ·    Mobilité {world.g.Swim}":
                $"Héritage gagné  +{4*world.earned} PV    ·    Prochaine créature  {90+memory*4} PV",17,Mint);
        }
        Center(464,"ZQSD / flèches pour nager    ·    Espace ou clic pour foncer    ·    Morsure automatique",17,Muted);
        Panel(Button,Button.HasPoint(GetLocalMousePosition())?Ice:Mint,Mint);
        Center(549,pause?"Reprendre":intro?"Plonger   ↵":"Nouvelle vie   ↵",22,Ink);
        Center(615,$"Record   {best} / 8      ·      Héritage   +{memory*4} PV      ·      +4 PV tous les 3 stades, jusqu’à +40",15,Muted);
    }

    public override void _Draw()
    {
        if(!Diving) Water();
        if(!classic) { OriginView(); return; }
        World();
        if(world.phase==Phase.Play) Hud();
        else
        {
            DrawRect(new Rect2(0,0,1280,720),Fade(Ink,.78f));
            if(world.phase==Phase.Choice) Choices();
            else Menu();
        }
    }
}
