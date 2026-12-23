using Godot;
using System;
using Species = Origins.Species;

// Coefficients relatifs au corps de base de chaque espèce, en unités de jeu.
internal sealed class Anatomy
{
    internal readonly record struct Organ(float Mass,float Upkeep,string Function);
    static readonly Organ[] Organs={
        new(.065f,.16f,"Étendent la portée de morsure."),
        new(.055f,.18f,"Augmentent les dégâts de morsure."),
        new(.19f,.14f,"Amortit les morsures et isole du froid."),
        new(.065f,.12f,"Blessent le prédateur au contact."),
        new(.055f,.19f,"Augmentent la poussée et réduisent la dérive."),
        new(.035f,.11f,"Élargissent la zone de collecte du plancton."),
        new(.045f,.17f,"Augmentent la surface respiratoire en eau pauvre en oxygène.")
    };
    public readonly float Mass,Surface,Thrust,Length,Width,Upkeep,Speed,BaseCost,Radius;
    public readonly Genome Genes;
    public readonly Species Kind;

    public Anatomy(Genome genes,Species kind)
    {
        Genes=genes;
        Kind=kind;
        var t=genes.Traits;
        Mass=1;
        for(int i=0;i<Genome.Count;i++)
        {
            Mass+=t[i]*Organs[i].Mass;
            Upkeep+=t[i]*Organs[i].Upkeep;
        }
        float scale=MathF.Cbrt(Mass);
        float aspect=1.12f+.046f*t[4]+.026f*t[0]-.048f*t[2]-.018f*t[6];
        float baseline=kind==Species.Grazer ? 10 : kind==Species.Hunter ? 19 : 16;
        Radius=baseline*(scale+.025f*genes.Rank);
        Length=Radius*aspect;
        Width=Radius/aspect;
        Surface=scale*scale*(1+.29f*t[6]);
        Thrust=1+.17f*t[4];
        Speed=(kind==Species.Lineage ? 210 : kind==Species.Hunter ? 144 : 78)*Thrust/MathF.Sqrt(Mass);
        BaseCost=kind==Species.Grazer ? 1.2f : kind==Species.Hunter ? 1.35f : 1.6f;
    }

    public float OrganCost(int index)=>Organs[index].Upkeep*Genes.Traits[index];
    public static Organ Describe(int index)=>Organs[index];
    public float Demand(float speed)=>Mass+.08f*Upkeep+.002f*speed;
    public float Supply(float oxygen,float speed)=>oxygen*Surface/Demand(speed);
    public float DivisionThreshold=>Math.Clamp(38*Mass/Surface,22,80);
    public float Response=>.22f/MathF.Sqrt(Mass);
    public float DashSpeed=>760*MathF.Sqrt(Thrust/Mass);

    // Rayon de l’ellipse suivant le segment qui joint les deux centres.
    public float Reach(Vector2 facing,Vector2 direction)
    {
        float x=facing.Dot(direction)/Length;
        float y=facing.Cross(direction)/Width;
        float squared=x*x+y*y;
        return squared<1e-10f ? Radius : 1/MathF.Sqrt(squared);
    }

    internal readonly record struct Budget(float Basal,float Organs,float Swim,float Habitat,float Breath,float Shelter)
    {
        public float Total=>(Basal+Organs+Swim+Habitat+Breath)*Shelter;
    }
    public Budget Cost(Ecology sea,int zone,float tide,float speed)
    {
        float breathing=Math.Max(0,65-Supply(sea.Zones[zone].Oxygen,speed))*.026f;
        float motion=speed*.005f*MathF.Sqrt(Mass/Thrust);
        float shelter=zone==0 && Kind==Species.Lineage ? .78f : 1;
        return new(BaseCost,Upkeep,motion,sea.Stress(zone,Genes,tide,Kind),breathing,shelter);
    }
}
