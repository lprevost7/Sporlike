using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Continuum;

// Temps de calcul par image, sans le rendu : camp animé, forêt, cité. Repère les régressions d’une version à l’autre.
public partial class Probe
{
    async Task Measure()
    {
        async Task Sample(string name,int frames=600)
        {
            await Wait(120); var logic=new double[frames]; long before=GC.GetAllocatedBytesForCurrentThread(); int gen0=GC.CollectionCount(0); for(int i=0;i<frames;i++) { var w=Stopwatch.StartNew(); G.Tick(1/60f); logic[i]=w.Elapsed.TotalMilliseconds; if(i%60==0) await Wait(1); }
            Array.Sort(logic); GD.Print($"mesure {name,-18} médiane {logic[frames/2]:0.00} ms   95e {logic[frames*95/100]:0.00} ms   max {logic[^1]:0.0} ms   {(GC.GetAllocatedBytesForCurrentThread()-before)/frames/1024.0:0} ko/image   {GC.CollectionCount(0)-gen0} ramassages   {G.Beasts.Count} bêtes");
        }
        G.Blind=true; handling=true; G.Begin(1); G.Safe=true; await Sample("goutte"); G.Cross(1); G.labs.Clear(); await Sample("lagon"); await Land(Biome.Forest); await Sample("forêt");
        var c=Me.P; for(int i=0;i<6;i++) G.Raise(new[]{"feu","table","abri","nid","coffre","four"}[i],c+new Vector3(Mathf.Cos(i*1.05f),0,Mathf.Sin(i*1.05f))*5.6f,0); foreach(var k in G.Kinds.Where(k=>k.Land&&!k.Titan).Take(8)) { var b=new Beast(G,k,k.Base,c+new Vector3(G.F(-4,4),1,G.F(-4,4))); G.Beasts.Add(b); G.Welcome(b,Me); b.Order=Order.Harvest; } await Sample("camp et meute");
        G.Begin(1); await Camp(3); await Sample("cité");
    }
}
