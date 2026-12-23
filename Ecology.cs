using System;
using Godot;
using Species = Origins.Species;

// Unités de jeu. Une unité de nutriments suffit à faire pousser une particule.
internal sealed class Ecology
{
    public sealed class Water
    {
        public float Nutrients=14, Detritus, Growth, Oxygen=85;
        public int Produced, Consumed, Deaths;
    }
    public Water[] Zones={new(),new(),new()};
    public static readonly string[] Names={"Herbier","Lagon","Courant"};
    public static readonly int[] Edges={28,390,850,1252};
    static readonly float[] Productivity={1.65f,1.42f,.96f};
    static readonly float[] Exchange={1.24f,1.12f,.88f};
    static readonly int[] LightLimit={38,32,23};
    public static int Zone(Vector2 p)=>p.X<Edges[1]?0:p.X<Edges[2]?1:2;
    public static float Flow(long tick,int seed)=>Mathf.Sin(Mathf.Tau*((tick%5400)/5400f+(seed&255)/256f));
    public static float Temperature(int zone,float tide)=>zone switch {0=>22+3*tide,1=>19+tide,_=>15-2*tide};
    public static float Current(int zone,float tide)=>zone switch {0=>0,1=>7*tide,_=>56*tide};
    public static float Bloom(int zone,float tide)=>Productivity[zone]*(1+tide*(zone==0?.58f:zone==1?-.12f:-.74f));

    public void Recycle(Vector2 position,float mass)
    {
        Zones[Zone(position)].Detritus+=mass;
    }

    public void Update(Origins world)
    {
        // Quatre mises à jour par seconde. La demande biologique dépend des habitants locaux.
        const float dt=.25f;
        float tide=Flow(world.Tick,world.Seed);
        Span<int> plankton=stackalloc int[3];
        Span<float> respiration=stackalloc float[3];
        plankton.Clear();
        respiration.Clear();
        foreach(var p in world.Food) plankton[Zone(p)]++;
        foreach(var c in world.Cells)
            respiration[Zone(c.P)]+=c.Body.Demand(c.V.Length());
        for(int i=0;i<3;i++)
        {
            var z=Zones[i];
            float decayed=z.Detritus*.035f*dt;
            z.Detritus-=decayed;
            z.Nutrients=Math.Min(30,z.Nutrients+decayed+dt*Exchange[i]);
            float renewal=(100-z.Oxygen)*(.065f+.025f*i);
            float oxygenChange=renewal+.085f*plankton[i]-.16f*respiration[i]-decayed*1.6f/dt;
            z.Oxygen=Math.Clamp(z.Oxygen+dt*oxygenChange,10,100);
            if(plankton[i]>=LightLimit[i] || z.Nutrients<1) continue;
            z.Growth+=dt*Bloom(i,tide)*Math.Min(1,z.Nutrients/4);
            if(z.Growth<1) continue;
            z.Growth--;
            z.Nutrients--;
            z.Produced++;
            world.Germinate(i);
        }
    }

    public float Stress(int zone,Genome genes,float tide,Species kind)
    {
        float cold=Math.Max(0,18-Temperature(zone,tide))*.075f/(1+genes.Traits[2]);
        float drag=zone==2 ? (kind==Species.Hunter?.1f:1.55f)*Math.Abs(tide)/(1+genes.Traits[4]) : 0;
        return cold+drag;
    }

    public bool Fertile(Origins.Cell cell,int grazers,int hunters)
    {
        if(Zones[Zone(cell.P)].Oxygen<cell.Body.DivisionThreshold) return false;
        // La compétition pour les proies limite la reproduction des chasseurs.
        return cell.Kind!=Species.Hunter || grazers>=hunters*5;
    }
}
