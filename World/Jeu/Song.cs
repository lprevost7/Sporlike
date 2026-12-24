using Godot;
using System;
using System.Collections.Generic;

namespace Continuum;

internal sealed partial class Song
{
    // Duo d’imitation : l’autre chante une suite, le joueur la rejoue avec les directions.
    public static readonly string[] Arrows={"↑","→","↓","←"};
    static readonly float[] Pitch={1.5f,1.25f,1,.75f};
    readonly Action<bool> done;
    public readonly string With;
    public readonly List<int> Notes=new();
    public int Round,Rounds,At,Slips;
    public bool Listening=true;
    public float Time,Limit,Glow;
    public int Lit=-1,Wrong=-1;
    readonly Game G;
    readonly int first;
    readonly float charm;
    public Vector3 Partner;
    Vector2 last;
    public Song(Game g,string with,Vector3 partner,int start,int rounds,float charm,Action<bool> end)
    {
        G=g; With=with; Partner=partner; first=start; Rounds=rounds; this.charm=charm; done=end;
        Slips=1+(int)(charm/4);
        Next();
    }
    void Next()
    {
        Notes.Clear();
        for(int i=0;i<first+Round;i++) Notes.Add(G.R.Next(4));
        Listening=true; At=0; Time=.7f; Lit=-1;
    }
    public void Step(float dt,Hero h)
    {
        Time-=dt; Glow-=dt; if(Glow<=0) { Lit=-1; Wrong=-1; }
        var to=Partner-h.P;
        h.Heading=Mathf.LerpAngle(h.Heading,Mathf.Atan2(-to.X,-to.Z),Math.Min(1,dt*6));
        if(h.Pad.Hit(Act.Evolve) || h.Pad.Hit(Act.Dash)) { h.Song=null; return; }
        if(Listening)
        {
            if(Time>0) return;
            if(At>=Notes.Count) { Listening=false; At=0; Limit=Time=3.2f+charm*.15f; last=Vector2.One; return; }
            Lit=Notes[At++]; Glow=.36f; Time=.52f;
            G.Sound.Play("note",Pitch[Lit]);
            return;
        }
        if(Time<=0) { Finish(h,false); return; }
        var m=h.Pad.Move;
        int key=-1;
        if(m.Length()>.6f && last.Length()<.4f) key=Math.Abs(m.X)>Math.Abs(m.Y) ? (m.X>0?1:3) : (m.Y<0?0:2);
        last=m;
        if(key<0) return;
        G.Sound.Play("note",Pitch[key]*2,2);
        if(key!=Notes[At])
        {
            Wrong=key; Glow=.4f; G.Sound.Play("bad");
            if(--Slips<0) Finish(h,false);
            return;
        }
        Lit=key; Glow=.25f; Time=Limit; At++;
        h.Fig.Reach=1;
        G.Fx.Burst(h.P+Vector3.Up*h.Size,new("ffe27a"),5,h.Size*.05f,h.Size*1.5f,.6f,1);
        if(At<Notes.Count) return;
        if(++Round>=Rounds) Finish(h,true);
        else { G.Sound.Play("found",1,-4); Next(); }
    }
    void Finish(Hero h,bool win) { h.Song=null; h.Pad.Swallow(); G.Sound.Play(win?"found":"bad"); done(win); }
}
