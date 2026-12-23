using Godot;
using static Godot.Mathf;

public partial class Bassin
{
    static readonly Color Ink=new("061827"), Mint=new("62f5c2"), Coral=new("ff716d"),
        Gold=new("ffcf78"), Ice=new("e8fcff"), Muted=new("9bbecd"), Blue=new("65cdff");
    static readonly Color[] Palette={Mint,Coral,Gold,Blue,new("da9aff")};
    static Color Fade(Color c,float alpha)=>new(c,Clamp(alpha,0,1));
    void Dot(Vector2 p,float r,Color c)=>DrawCircle(p,r,c,true,-1,true);
    void Ring(Vector2 p,float r,Color c,float width=2)=>DrawArc(p,r,0,Tau,60,c,width,true);
    void Line(Vector2 p,Vector2 q,Color c,float width=2)=>DrawLine(p,q,c,width,true);
    void Tri(Vector2 p,Vector2 q,Vector2 r,Color c)=>DrawColoredPolygon(new[]{p,q,r},c);
    void Glow(Vector2 p,float r,Color c)
    {
        for(int i=1;i<=4;i++) Dot(p,r*i*.25f,Fade(c,.055f));
    }

    void Water()
    {
        DrawRect(new Rect2(0,0,1280,720),new Color("061a2c"));
        for(int i=12;i>0;i--) Dot(new(565,290),i*68,new Color(.03f,.42f,.47f,.055f));
        for(int i=0;i<165;i++)
        {
            var p=new Vector2((i*631.3f+Sin(i+clock*.4f)*10+20)%1280,(i*313.7f+720-clock*(3+i%5)%720)%720);
            Dot(p,1+i%3*.45f,Fade(Blue,.12f+.09f*Sin(i+clock)));
            if(i%11==0) Ring(p,5+i%6,Fade(Mint,.15f),1);
        }
        for(int i=0;i<44;i++)
        {
            float x=i*347%1280;
            Vector2 root=new(x,i%2==0?690:70);
            var col=i%3==0?new Color("164766"):new Color("10535c");
            for(int j=-1;j<=1;j++)
            {
                var tip=root+new Vector2(18*j+5*Sin(clock+i), (i%2==0?-1:1)*(16+i%7*6-j*4));
                Tri(root+new Vector2(-9,0),tip,root+new Vector2(9,0),col);
                Dot(tip,2,Fade(Mint,.38f));
            }
            Dot(root,19+i%6,new Color("0a3147"));
        }
    }

    // Local coordinates point to the right. Every preview uses the same anatomy as the swimmer.
    void Creature(Vector2 p,float angle,float r,Color c,Genome? genes=null,int kind=0,bool flash=false,Anatomy? body=null)
    {
        int claws=genes?.Traits[0]??kind, teeth=genes?.Traits[1]??kind,
            armor=genes?.Traits[2]??0, spikes=genes?.Traits[3]??(kind==2?5:0),
            fins=genes?.Traits[4]??0, feelers=genes?.Traits[5]??0;
        float wave=Sin(clock*5+p.Y*.02f);
        if(flash) c=Ice;
        var dark=c.Darkened(.54f);
        Glow(p,r*1.9f,c);
        var scale=body==null ? Vector2.One*(r/32) :
            new Vector2(body.Length/1.12f,body.Width/.89f)*(r/body.Radius/31);
        DrawSetTransform(p,angle,scale);
        for(int side=-1;side<=1;side+=2)
        {
            float tail=side*16+wave*6;
            Tri(new(-16,0),new(-54-fins*3,tail),new(-40,wave*5),c.Darkened(.23f));
            for(int i=0;i<=fins;i++)
            {
                float x=8-i*8;
                var tip=new Vector2(x-23,(34+fins*2+wave*3-i)*side);
                Tri(new(x,side*16),tip,new(x-23,side*13),c.Darkened(.32f));
                Line(new(x,side*16),tip,c,2);
            }
            for(int i=0;i<feelers;i++)
            {
                float y=side*(25+6*i+wave*4);
                Vector2 end=new(45-i*5,y);
                Line(new(12,side*14),end,c,2);
                Dot(end,4,Mint);
                Dot(end,2,Ice);
            }
            for(int i=0;i<claws;i++)
            {
                float y=side*(24+5*i+2*wave);
                Vector2 elbow=new(24-i*5,y);
                Line(new(6,side*15),elbow,dark,7);
                Tri(elbow+new Vector2(-5,side*4),elbow-new Vector2(0,side*6),new(46-i*2,y-side*9),Gold);
            }
        }
        for(int i=0;i<spikes*3;i++)
        {
            float a=1.1f+i*4.08f/(spikes*3-1);
            Tri(Vector2.FromAngle(a-.2f)*24,Vector2.FromAngle(a)*42,Vector2.FromAngle(a+.2f)*24,Ice);
        }
        float wide=genes?.Hunt>=4?1.18f:1;
        DrawSetTransform(p,angle,body==null ? new Vector2(1.12f,wide*.89f)*(r/32) :
            new Vector2(body.Length,body.Width)*(r/body.Radius/31));
        Dot(new(0,2),31,Ink);
        Dot(Vector2.Zero,29,c);
        Dot(new(-3,0),25,dark);
        Dot(new(1,0),22,c.Darkened(.26f));
        for(int i=0;i<armor;i++) DrawArc(new(4-i*4,0),22,1.98f,4.3f,24,Gold,4,true);
        for(int i=-1;i<=1;i++) Dot(new(-10-Abs(i)*4,i*10),3,Fade(Ice,.38f));
        for(int side=-1;side<=1;side+=2)
        {
            if(body!=null)
                for(int j=0;j<body.Genes.Traits[6];j++)
                {
                    float x=3-j*5;
                    Line(new(x,side*9),new(x-3,side*(23+wave)),Ink,4);
                    Line(new(x,side*9),new(x-3,side*(23+wave)),new Color("ff9aba"),2.5f);
                }
            Vector2 eye=new(14,side*11);
            Dot(eye,8,Ink);
            Dot(eye,6.6f,Ice);
            Dot(eye+new Vector2(2,0),4.6f,Ink);
            Dot(eye+new Vector2(3,-1),1.6f,Ice);
            if(kind>0 || genes?.Hunt>=4) Line(new(7,side*6),new(19,side*3),Ink,3);
            for(int i=0;i<teeth;i++)
            {
                float y=side*(4+i*3);
                Tri(new(24,y-2.5f),new(36+teeth-i,y*.67f),new(24,y+2.5f),Ice);
            }
        }
        DrawSetTransform(Vector2.Zero);
    }

    void World()
    {
        foreach(var p in world.food)
        {
            Glow(p,17,Mint);
            Dot(p,5,Mint);
            Dot(p-new Vector2(1,1),2,Ice);
        }
        foreach(var a in world.animals)
        {
            if(a.Kind==2 && a.Timer<.85f && a.Timer>0)
            {
                Line(a.P,a.P+a.Aim*385,Fade(Coral,.22f),110);
                Line(a.P,a.P+a.Aim*385,Coral,3);
            }
            Creature(a.P,a.V==Vector2.Zero?a.Aim.Angle():a.V.Angle(),a.Size,
                a.Kind==0?Gold:Coral,null,a.Kind,a.Flash>0);
            if(a.Hp<a.Max && a.Kind!=2) Bar(a.P.X-18,a.P.Y-a.Size-9,36,4,a.Hp/a.Max,Coral);
        }
        foreach(var s in sparks) Dot(s.P,1+s.Time*6,Fade(s.Tint,s.Time*3));
        var col=Palette[world.g.Family];
        if(world.bite>.2f) Ring(world.pos,world.g.Radius+13+world.g.Traits[0]*10,Fade(Gold,.65f));
        Ring(world.pos,world.g.Radius+7,Fade(Ice,world.dash>0?1:.48f),1.5f);
        Creature(world.pos,world.dir.Angle(),world.g.Radius,col,world.g,0,world.hurt>0 && Sin(clock*36)>0);
        Tri(world.pos+new Vector2(-5,-world.g.Radius-22),world.pos+new Vector2(5,-world.g.Radius-22),world.pos+new Vector2(0,-world.g.Radius-15),Ice);
    }
}
