using Godot;
using System;
using System.Collections.Generic;

namespace Continuum;

// Tous les sons sont synthétisés au lancement.
public partial class Sound : Node
{
    const int Rate=22050;
    readonly Dictionary<string,AudioStreamWav> bank=new();
    readonly List<AudioStreamPlayer> voices=new();
    AudioStreamPlayer sea=null!,wind=null!;
    int next;
    float music;
    public int Mood;
    public float Under;
    readonly Random random=new(5);

    static AudioStreamWav Make(float seconds,Func<float,float> wave,bool loop=false)
    {
        int n=(int)(seconds*Rate);
        var data=new byte[n*2];
        for(int i=0;i<n;i++)
        {
            short v=(short)(Math.Clamp(wave(i/(float)Rate),-1,1)*30000);
            data[2*i]=(byte)v; data[2*i+1]=(byte)(v>>8);
        }
        var s=new AudioStreamWav{Data=data,Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=Rate};
        if(loop) { s.LoopMode=AudioStreamWav.LoopModeEnum.Forward; s.LoopEnd=n; }
        return s;
    }
    public override void _Ready()
    {
        var r=new Random(3);
        float Sin(float f,float t)=>MathF.Sin(MathF.Tau*f*t);
        float low=0; float Noise(float k) { low+=(r.NextSingle()*2-1-low)*k; return low; }
        bank["eat"]=Make(.16f,t=>Sin(300+t*2600,t)*MathF.Exp(-t*26)*.6f+Noise(.5f)*MathF.Exp(-t*60)*.5f);
        bank["hit"]=Make(.22f,t=>Sin(150-t*320,t)*MathF.Exp(-t*18)*.8f+Noise(.35f)*MathF.Exp(-t*32));
        bank["swing"]=Make(.2f,t=>Noise(.12f+t)*MathF.Sin(MathF.PI*t/.2f)*1.3f);
        bank["dash"]=Make(.35f,t=>Noise(.08f+.5f*t)*MathF.Sin(MathF.PI*t/.35f)*1.8f);
        bank["chop"]=Make(.18f,t=>(Sin(420,t)*.5f+Sin(183,t)*.6f)*MathF.Exp(-t*38)+Noise(.7f)*MathF.Exp(-t*90)*.7f);
        bank["note"]=Make(.6f,t=>(Sin(440,t)+.4f*Sin(880,t)+.15f*Sin(1320,t))*MathF.Exp(-t*6)*Math.Min(1,t*90)*.45f);
        bank["pad"]=Make(3.4f,t=>(Sin(220,t)+.5f*Sin(221.4f,t)+.35f*Sin(440.8f,t)+.12f*Sin(660,t))*MathF.Exp(-t*1.1f)*Math.Min(1,t*7)*.3f);
        bank["grow"]=Make(1.6f,t=>(Sin(160+t*190,t)+.5f*Sin(240+t*285,t)+.4f*Sin(320+t*380,t))*MathF.Sin(MathF.PI*t/1.6f)*.42f);
        bank["found"]=Make(.9f,t=>(t<.13f?Sin(523,t):t<.26f?Sin(659,t):Sin(784,t)+.4f*Sin(1568,t))*MathF.Exp(-Math.Max(0,t-.26f)*5)*.45f);
        bank["bad"]=Make(.35f,t=>(Sin(196-t*120,t)+.5f*Sin(98,t))*MathF.Exp(-t*8)*.5f);
        bank["boom"]=Make(1.1f,t=>Noise(.06f)*MathF.Exp(-t*4)*3f+Sin(70-t*30,t)*MathF.Exp(-t*5));
        bank["laser"]=Make(.18f,t=>Sin(1300-t*5200,t)*MathF.Exp(-t*20)*.4f);
        bank["click"]=Make(.05f,t=>Sin(900,t)*MathF.Exp(-t*90)*.5f);
        for(int i=0;i<14;i++) { var p=new AudioStreamPlayer(); AddChild(p); voices.Add(p); }
        low=0; float slow=0;
        AudioStreamWav Bed(float k,float gain)=>Make(4,t=>{ slow+=(r.NextSingle()*2-1-slow)*k; return slow*gain*(1+.35f*Sin(.25f,t)); },true);
        sea=new(){Stream=Bed(.018f,2.6f),VolumeDb=-80}; wind=new(){Stream=Bed(.09f,.7f),VolumeDb=-80};
        AddChild(sea); AddChild(wind); sea.Play(); wind.Play();
    }
    public void Play(string name,float pitch=1,float volume=0)
    {
        if(!bank.TryGetValue(name,out var stream)) return;
        var p=voices[next++%voices.Count];
        p.Stream=stream; p.PitchScale=Math.Clamp(pitch*(name is "note" or "pad" or "found" or "grow"?1:.94f+random.NextSingle()*.12f),.2f,4); p.VolumeDb=volume-6; p.Play();
    }
    static readonly int[][] Scales={new[]{0,3,7,10,14},new[]{0,2,7,9,14},new[]{0,4,7,9,12},new[]{0,2,5,7,12},new[]{0,4,7,11,14},new[]{0,5,7,10,15}};
    public override void _Process(double delta)
    {
        float dt=(float)delta;
        float k=Math.Min(1,dt*2);
        sea.VolumeDb=Mathf.Lerp(sea.VolumeDb,Mood==5?-60:Mathf.Lerp(-26,-9,Under),k);
        wind.VolumeDb=Mathf.Lerp(wind.VolumeDb,Mood==5?-60:Mathf.Lerp(-20,-60,Under),k);
        music-=dt;
        if(music>0) return;
        music=1.3f+random.NextSingle()*2.6f;
        var scale=Scales[Math.Clamp(Mood,0,5)];
        float note=scale[random.Next(scale.Length)]+(random.Next(3)==0?12:0)-(Mood is 0 or 5?5:0);
        Play("pad",MathF.Pow(2,note/12f),-13);
        if(random.Next(3)==0) Play("pad",MathF.Pow(2,(scale[0]-12)/12f),-12);
    }
}
