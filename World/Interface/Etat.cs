using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Continuum;

// L’état du corps pendant l’action : besoins, chaud et froid, lignée, avis, barre rapide.
public partial class Hud
{
    static readonly Color Warmth=new("ff8a4d"),Hunger=new("ffb27a");
    static readonly (float At,Color C)[] thermal={(-40,new("3d6bff")),(-10,new("5fc3ff")),(8,new("9fe8f0")),(20,new("7ff0b8")),(32,new("ffd76a")),(45,new("ff8a3d")),(60,new("ff3b2a"))};
    static Color Thermal(float t) { for(int i=1;i<thermal.Length;i++) if(t<=thermal[i].At) return thermal[i-1].C.Lerp(thermal[i].C,Mathf.Clamp((t-thermal[i-1].At)/(thermal[i].At-thermal[i-1].At),0,1)); return thermal[^1].C; }

    void Condition(Hero h,float x,float y,bool split)
    {
        const float w=250; bool blink=G.Time%.5f<.25f; Panel(new(x,y,w,128),Fade(Ink,.68f),18);
        DrawCircle(new(x+30,y+28),21,Fade(new Color(h.Plan.Skin),.22f),true,-1,true); DrawTextureRect(Portrait(h.Plan),new(x+4,y+4,54,46),false); Say(new(x+60,y+25),Cut(h.Name,17,w-70),17,Ice,0,true); string age=h.Grown<1?$"jeune, {h.Grown*100:0} %":h.Vigor<1?"en déclin":h.Elder>.05f?"vieillissant":"adulte"; Say(new(x+60,y+42),$"Génération {h.Gene.Generation}, {age}",12,h.Vigor<1?Coral:h.Elder>.05f?new("ffb27a"):Soft);
        void Row(int i,string icon,float v,Color c,bool alarm,float cap=1) { float ry=y+60+i*16; DrawTextureRect(Icon(icon),new(x+11,ry-9,19,19),false); var r=new Rect2(x+38,ry-5,w-52,10); Bar(r,v,alarm&&blink?Ice:c); if(cap<.995f) { float cx=r.Position.X+r.Size.X*cap; Panel(new(cx,r.Position.Y,r.End.X-cx,r.Size.Y),new("4a2b30"),4); for(float q=cx+3;q<r.End.X-2;q+=6) DrawLine(new(q,r.End.Y-1),new(q+5,r.Position.Y+1),Fade(Coral,.6f),1); } }
        Row(0,"coeur",h.Hp,Coral,h.Hp<.3f,h.Vigor); Row(1,"grillade",h.Food/100,Hunger,h.Food<20); Row(2,"*poumons",h.Stamina,Gold,false); Row(3,"nid",1-h.Fatigue/100,new("8fb4ff"),h.Fatigue>85);
        float cy=Thermometer(h,x,y+134,w)+6; if(G.Phase<5) cy=Awakening(h,x,cy,w)+6;
        var chips=new List<(string,Color)>(); if(h.Tox>12) chips.Add(($"Poison {h.Tox:0}",new("a6f04a"))); if(h.Breath<.98f) chips.Add(($"Air {h.Breath*100:0} %",h.Breath<.3f?Coral:Sky)); if(h.Bleed>0) chips.Add(("Saigne",Coral)); if(h.Fracture>0) chips.Add(($"Fracture {h.Fracture:0} s",Coral)); if(h.Dozy) chips.Add(("Épuisé",new("8fb4ff")));
        if(h.Burning>0) chips.Add(("Brûle",Warmth)); if(h.Sick!="") chips.Add((h.Sick switch { "fievre"=>"Fièvre","vers"=>"Vers",_=>"Infection" },new("c8e05a"))); if(h.Visible<.4f) chips.Add(("Caché",Violet));
        float cx0=x; foreach(var (text,c) in chips) { float cw=Wide(text,13,true)+18; if(cx0+cw>x+w+8) { cx0=x; cy+=26; } Panel(new(cx0,cy,cw,22),Fade(Ink,.75f),11,Fade(c,.8f),1); Say(new(cx0+cw/2,cy+16),text,13,c,1,true); cx0+=cw+5; }
    }

    // Chaud et froid : où en est l’air, ce que ce corps supporte, ce qui l’attend et dans combien de temps.
    readonly List<(string Cause,float Degrees)> causes=new();
    float Thermometer(Hero h,float x,float y,float w)
    {
        causes.Clear(); float t=G.Ambient(h.P,h,causes),cold=h.ColdLimit,hot=h.HeatLimit,gap=t<cold?t-cold:t>hot?t-hot:0; bool fire=G.FireNear(h.P,8); if(fire) gap=Math.Max(gap,0); float rate=Math.Clamp(gap,-34,34)*.062f; bool trouble=gap!=0||Math.Abs(h.Warm)>22; bool blink=G.Time%.6f<.3f;
        float tall=trouble?98:52; Panel(new(x,y,w,tall),Fade(Ink,.68f),16,Math.Abs(h.Warm)>55&&blink?(h.Warm<0?Sky:Warmth):null);
        const float low=-40,high=60; float X(float d)=>x+16+(w-32)*Mathf.Clamp((d-low)/(high-low),0,1); float by=y+30; for(int i=0;i<40;i++) { float d=low+(high-low)*i/40; DrawRect(new(X(d),by,(w-32)/40+.6f,8),Fade(Thermal(d+1.2f),.95f)); }
        // Zone supportée par ce corps, tenue comprise ; hors d’elle, la jauge s’assombrit.
        DrawRect(new(X(low),by,X(cold)-X(low),8),Fade(Ink,.62f)); DrawRect(new(X(hot),by,X(high)-X(hot),8),Fade(Ink,.62f)); Panel(new(X(cold)-2,by-3,X(hot)-X(cold)+4,14),new(0,0,0,0),5,Ice,2);
        var p=new Vector2(X(t),by+10); DrawColoredPolygon(new[]{p,p+new Vector2(-6,9),p+new Vector2(6,9)},Thermal(t)); Say(new(x+16,y+20),$"{t:0}°",17,Thermal(t),0,true); Say(new(x+w-14,y+19),gap==0?fire&&t<cold?"Le feu te protège":"Ton corps est bien":gap<0?$"{-gap:0}° de trop froid":$"{gap:0}° de trop chaud",13,gap==0?Mint:gap<0?Sky:Warmth,2,true);
        if(!trouble) return y+tall;
        // Réserve de chaleur : elle se vide vers le gel, ou déborde vers le coup de chaleur.
        bool chill=h.Warm<0||h.Warm==0&&gap<0; var tone=chill?Sky:Warmth; float ry=y+64; DrawTextureRect(Icon(chill?"givre":"piment"),new(x+10,ry-10,20,20),false); Bar(new(x+36,ry-4,w-52,9),Math.Abs(h.Warm)/100,tone); DrawRect(new(x+36+(w-52)*.7f,ry-7,2,15),Fade(Ice,.7f));
        string next; if(rate!=0 && Math.Sign(rate)==(chill?-1:1)) { float left=Math.Abs(h.Warm)<70?(70-Math.Abs(h.Warm))/Math.Abs(rate):(97-Math.Abs(h.Warm))/Math.Abs(rate); string when=left>90?$"{left/60:0.#} min":$"{Math.Max(0,left):0} s"; next=Math.Abs(h.Warm)>=97?(chill?"Tu gèles : la vie baisse":"Tu suffoques : la vie baisse"):Math.Abs(h.Warm)>=70?$"Ralenti. Blessures dans {when}":$"Jambes lourdes dans {when}"; } else next=chill?"Tu te réchauffes":"Tu te rafraîchis";
        Say(new(x+14,y+88),next,13,Math.Abs(h.Warm)>=70?blink?Ice:tone:Ice,0,true); var worst=causes.Where(c=>chill?c.Degrees<-1:c.Degrees>1).OrderByDescending(c=>Math.Abs(c.Degrees)).Select(c=>c.Cause.ToLowerInvariant()).FirstOrDefault(); if(worst!=null && Wide(next,13,true)+Wide(worst,12)<w-44) Say(new(x+w-14,y+88),worst,12,Soft,2);
        return y+tall;
    }
    // Ce que cette vie prépare pour la suivante : éveils en réserve, mutation visée.
    float Awakening(Hero h,float x,float y,float w)
    {
        var aim=h.Aim!=""&&!h.Gene.Has(h.Aim)?Tree.Get(h.Aim):null; float tall=aim!=null?52:30; Panel(new(x,y,w,tall),Fade(Ink,.68f),15); for(int i=0;i<3;i++) { var p=new Vector2(x+20+i*20,y+17); Drop(p,i<h.Awake?Violet:Fade(Ice,.16f),6.5f); if(i==h.Awake) DrawArc(p+new Vector2(0,1.6f),9.5f,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*h.Stir,24,Violet,2,true); } if(h.Rare) Drop(new(x+82,y+17),new("ff6f91"),7);
        Say(new(x+w-14,y+20),h.Rare?"don du titan":h.Awake>0?$"{h.Awake} éveil{(h.Awake>1?"s":"")} pour l’œuf":"éveil en cours",12,h.Awake>0||h.Rare?Violet:Soft,2,true);
        if(aim!=null) { bool ripe=h.Ripe.Contains(aim.Id); Badge(new(x+20,y+38),aim.Id,9,ripe?Mint:Sky); Say(new(x+34,y+42),Cut(aim.Name,12,120),12,Ice); if(ripe) Say(new(x+w-14,y+42),"possible",12,Mint,2,true); else Bar(new(x+w-84,y+34,70,7),Game.Ripeness(h,aim),Sky); }
        return y+tall;
    }

    void Dial(Hero h,Rect2 r)
    {
        float x=r.End.X-236,y=14; Panel(new(x,y,220,84),Fade(Ink,.68f),18); var c=new Vector2(x+38,y+42);
        // Cadran : la course du soleil au centre, l’année en anneau.
        DrawCircle(c,22,G.IsDay?new("2f7fb0"):new Color("16203f"),true,-1,true); float a=G.DayTurn*Mathf.Tau; DrawCircle(c+new Vector2(-Mathf.Cos(a),-Mathf.Sin(a))*14,5.5f,G.RedMoon?Coral:G.IsDay?Gold:Ice,true,-1,true); DrawLine(c+new Vector2(-21,0),c+new Vector2(21,0),Fade(Ice,.35f),1.5f,true);
        Color[] tones={new("8fe07a"),new("ffd76a"),new("f29a4a"),new("a8dcff")}; for(int i=0;i<4;i++) DrawArc(c,29,-Mathf.Pi/2+i*Mathf.Pi/2+.06f,-Mathf.Pi/2+(i+1)*Mathf.Pi/2-.06f,12,Fade(tones[i],i==G.Season?1:.28f),i==G.Season?5:3,true); float year=-Mathf.Pi/2+G.YearTurn*Mathf.Tau; DrawCircle(c+new Vector2(Mathf.Cos(year),Mathf.Sin(year))*29,4,Ice,true,-1,true);
        var b=Biomes.Of(G.Land.Where(h.P)); Say(new(x+78,y+26),b.Name,16,Ice,0,true); Say(new(x+78,y+45),$"Jour {G.Day}, {Game.SeasonNames[G.Season].ToLowerInvariant()}",13,tones[G.Season]);
        string sky=G.Event switch { "lune"=>"Lune rouge","eruption"=>"Éruption","meteores"=>"Pluie d’étoiles","secheresse"=>"Sécheresse",_=>Game.Skies.GetValueOrDefault(G.Weather,"") }; float left=G.UntilWinter/Game.DayLength; Say(new(x+78,y+65),sky!=""?sky:G.Season==3?$"Dégel dans {G.YearLeft/60:0} min":left<3?$"Hiver dans {left:0.0} jour{(left>=2?"s":"")}":"Ciel clair",13,sky!=""?Gold:left<1.2f&&G.Season!=3?Sky:Soft,0,sky!="");
    }
    // Avis de lignée : ils glissent sur le côté et n’interrompent jamais l’action.
    void Toasts(Hero h,Rect2 r,bool split)
    {
        if(h.Craft!=null) return; float w=split?Math.Min(260,r.Size.X-20):290,y=split?r.Position.Y+76:G.Home!=null?244:108; foreach(var n in G.Notes) { if(n.For!=null && n.For!=h || n.For==null && h.Index!=0) continue; float a=Math.Min(1,Math.Min((n.Full-n.Time)*3.5f,n.Time*1.8f)),slide=(1-Math.Min(1,(n.Full-n.Time)*3.5f))*40; var lines=Wrap(n.Text,13,w-66); float tall=40+Math.Min(3,lines.Count)*17,x=r.End.X-w-16+slide;
            Panel(new(x,y,w,tall),Fade(new("0c2a36"),.92f*a),15,Fade(n.Tint,a*.7f),1); DrawCircle(new(x+28,y+tall/2),19,Fade(n.Tint,.16f*a),true,-1,true); var tex=emblems.ContainsKey(n.Icon)?Emblem(n.Icon):Icon(n.Icon); DrawTextureRect(tex,new(x+10,y+tall/2-18,36,36),false,new(1,1,1,a)); Say(new(x+56,y+23),Cut(n.Title,Wide(n.Title,14,true)>w-64?12:14,w-64),Wide(n.Title,14,true)>w-64?12:14,Fade(n.Tint,a),0,true); for(int i=0;i<Math.Min(3,lines.Count);i++) Say(new(x+56,y+41+i*17),lines[i],13,Fade(Ice,a*.9f)); y+=tall+8; }
    }
    float Hotbar(Hero h,Rect2 r)
    {
        int n=Math.Min(Handling.Bar,h.Bag.Slots.Count),more=h.Bag.Slots.Skip(Handling.Bar).Count(s=>s!=null); bool split=G.Heroes.Count>1; float s=split?Math.Min(42,(r.Size.X-70)/9-4):52,g=4,x=r.GetCenter().X-(n*(s+g)-g)/2,y=r.End.Y-s-14; Panel(new(x-6,y-6,n*(s+g)-g+12,s+12),Fade(Ink,.55f),14);
        for(int i=0;i<n;i++) { var box=new Rect2(x+i*(s+g),y,s,s); if(i==h.Slot) Panel(box.Grow(3),Fade(Mint,.22f),12,Mint,2); Item(box,h.Bag.Slots[i],false); if(!split&&h.Index==0) Say(box.Position+new Vector2(6,13),(i+1).ToString(),11,Fade(Ice,.55f)); }
        if(more>0) Say(new(x+n*(s+g)+10,y+s/2+5),$"+{more}",14,Soft,0,true,true); if(h.Selected is {} sel && h.Prompt=="" && h.Hint=="" && h.Menu==null) Say(new(r.GetCenter().X,y-14),Goods.Get(sel.Id).Name+(sel.Q>1?$" ({Goods.Quality[sel.Q]})":""),14,Ice,1,true,true);
        return s+20;
    }
    // Bandeau de choix : les ordres de la meute et les actions du nid.
    void Strip(Hero h,Rect2 r,float bottom)
    {
        var list=G.Choices(h); int n=list.Count; bool nest=h.Menu=="nid",narrow=r.Size.X<900; float w=Math.Min(nest?236:128,(r.Size.X-16)/n),tall=nest?84:62,x=r.GetCenter().X-w*n/2,y=bottom-tall-44;
        string use=h.Pad.Name(Act.Use); Say(new(r.GetCenter().X,y-12),nest?$"Au nid     {use} valider     {h.Pad.Name(Act.Dash)} fermer":h.Menu=="metier"?$"Quel métier pour {h.Talk?.Name} ?":$"Ordre pour {(G.Heroes.Count>1?"tes compagnons":"la meute")}, {G.Pack.Count}/{G.PackLimit} membres",15,Ice,1,true,true);
        for(int i=0;i<n;i++) { var (label,note,ok,_)=list[i]; var b=new Rect2(x+i*w+3,y,w-6,tall); bool on=i==h.Choice; Panel(b,on?new("15505a"):Fade(Ink,.88f),12,on?ok?Mint:Coral:null); if(!narrow) Say(b.Position+new Vector2(9,17),(i+1).ToString(),12,Soft); int size=narrow?nest?12:10:nest?16:14; var lines=Wrap(label,size,w-16,true); int k=Math.Min(2,lines.Count); for(int q=0;q<k;q++) Say(new(b.GetCenter().X,y+(nest?30:k>1?30:38)+q*17),lines[q],size,!ok?Soft:on?Mint:Ice,1,true); if(note!="") { var sub=Wrap(note,12,w-18); for(int q=0;q<Math.Min(2,sub.Count);q++) Say(new(b.GetCenter().X,y+tall-(sub.Count>1?24:14)+q*14),sub[q],12,ok?Soft:new("ffb3a4"),1); } }
    }
    // Frise : les étapes de la lignée tant que l’on vit en animal, les échelles du monde ensuite.
    void Ribbon()
    {
        if(G.Phase==2 && !G.Tribal)
        {
            var steps=G.LineSteps(); float w=20+steps.Sum(q=>Wide(q.Text,13,true)+38),x0=Size.X/2-w/2,sx=x0+4; Panel(new(x0,8,w,34),Fade(Ink,.62f),17); for(int i=0;i<3;i++) { var (text,done)=steps[i]; bool now=!done&&(i==0||steps[i-1].Done||i==G.LineStage); var p=new Vector2(sx+16,25); sx+=Wide(text,13,true)+38; DrawCircle(p,7,done?Mint:now?Fade(Gold,.35f):Fade(Ice,.14f),true,-1,true); if(now) DrawArc(p,7,0,Mathf.Tau,20,Gold,2,true); if(done) Say(p+new Vector2(0,4),"✓",11,Ink,1,true); Say(new(p.X+13,30),text,13,done?Mint:now?Ice:Soft,0,now); } return;
        }
        int n=Game.Stages.Length; float wide=Math.Min(G.Phase>=2?300:430,Size.X*.36f),x=Size.X/2-wide/2,y=26; Panel(new(x-26,8,wide+52,54),Fade(Ink,.62f),27); float At(float t)=>x+wide*t/(n-1);
        DrawLine(new(x,y),new(x+wide,y),Fade(Ice,.2f),4,true); float at=G.Phase+(G.Phase<5?Mathf.Clamp(Progress(),0,1)*.96f:0); DrawLine(new(x,y),new(At(at),y),Mint,4,true);
        for(int i=0;i<n;i++) { bool done=i<=G.Phase; DrawCircle(new(At(i),y),i==G.Phase?8:5.5f,done?Mint:new Color("35525c"),true,-1,true); if(i==G.Phase) DrawCircle(new(At(i),y),3.4f,Ink,true,-1,true); }
        var s=Game.Stages[G.Phase]; Say(new(Size.X/2,53),G.Phase>=2?s.Name:$"{s.Name}, échelle {s.Scale}",14,Ice,1,true);
    }

    // ---- Le froid et la chaleur au bord de l’écran -----------------------------------------------
    ImageTexture? rime,haze;
    static ImageTexture Edge(bool ice)
    {
        const int w=320,h=180; var img=Image.CreateEmpty(w,h,false,Image.Format.Rgba8); var r=new Random(7); var seeds=Enumerable.Range(0,210).Select(_=>new Vector2(r.NextSingle()*w,r.NextSingle()*h)).ToArray();
        for(int y=0;y<h;y++) for(int x=0;x<w;x++)
        {
            float u=Math.Abs(x/(w-1f)*2-1),v=Math.Abs(y/(h-1f)*2-1),d=Mathf.Pow(Mathf.Pow(u,4.2f)+Mathf.Pow(v,4.2f),1/4.2f); if(!ice) { float a=Mathf.SmoothStep(.62f,1.12f,d); img.SetPixel(x,y,new(1,.42f-.18f*a,.12f,a*.75f)); continue; }
            float n1=1e9f,n2=1e9f; foreach(var q in seeds) { float e=q.DistanceSquaredTo(new(x,y)); if(e<n1) { n2=n1; n1=e; } else if(e<n2) n2=e; } float ridge=1-Mathf.Clamp((Mathf.Sqrt(n2)-Mathf.Sqrt(n1))/3.2f,0,1),k=Mathf.SmoothStep(.58f,1.08f,d+ridge*.10f); img.SetPixel(x,y,new(.80f+.2f*ridge,.92f+.08f*ridge,1,k*(.5f+.5f*ridge)));
        }
        return ImageTexture.CreateFromImage(img);
    }
    void Weather(Hero h,Rect2 r)
    {
        if(G.Phase<2 || h.Craft!=null || h.Gone) return; float cold=Mathf.Clamp((-h.Warm-18)/60,0,1),hot=Mathf.Clamp((h.Warm-18)/60,0,1);
        if(cold>0) DrawTextureRect(rime??=Edge(true),r,false,new(1,1,1,cold*(.85f+.15f*Mathf.Sin(G.Time*1.4f)))); if(hot>0) DrawTextureRect(haze??=Edge(false),r,false,new(1,1,1,hot*(.75f+.25f*Mathf.Sin(G.Time*2.6f))));
    }
}
