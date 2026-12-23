using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

internal sealed partial class Origins
{
    public enum Species { Lineage, Grazer, Hunter }
    public sealed class Cell
    {
        public int Id, Parent, Generation = 1;
        public Species Kind;
        public Vector2 P, V, Facing = Vector2.Right;
        public float Energy = 55, Health = 100, Age, Bite, Recovery, Dash, Reload;
        public Genome Genes = new();
        public Mind Brain=new();
        Anatomy? body;
        public Anatomy Body => body!=null && body.Genes==Genes && body.Kind==Kind ? body : body=new Anatomy(Genes,Kind);
        public float Radius => Body.Radius;
        public float Speed => Body.Speed;
        public float Contact(Cell other)
        {
            var direction=P.DirectionTo(other.P);
            return Body.Reach(Facing,direction)+other.Body.Reach(other.Facing,-direction);
        }
        public bool Alive => Health > 0;
    }

    public sealed record Sample(int Grazers,int Hunters,int Family,int[] Copies,int[]? Carriers=null)
    {
        public float? Frequency(Species species,int trait)
        {
            int size=species switch { Species.Grazer=>Grazers,Species.Hunter=>Hunters,_=>Family };
            if(size==0 || Carriers==null) return null;
            return (float)Carriers[(int)species*Genome.Count+trait]/size;
        }
    }
    public List<Sample> History=new();
    public Ecology Sea=new();
    public float Tide=>Ecology.Flow(Tick,Seed);
    public Campaign Society = new();
    public bool Delegated;
    public static int Habitat(Vector2 p)=>1<<Ecology.Zone(p);
    public static string Region(Vector2 p)=>Ecology.Names[Ecology.Zone(p)];
    public int Version = 8, Seed, NextId, Controlled, Births, Deaths, Mutations, Predation;
    public uint State;
    public long Tick;
    public double Remainder;
    public List<Cell> Cells = new();
    public List<Vector2> Food = new();
    public string Observation = "Absorbe le plancton vert pour accumuler de l’énergie.";
    public Cell? Player => Cells.Find(a => a.Id == Controlled);
    public bool Extinct => Controlled == 0;
    public int Count(Species kind) => Cells.Count(a => a.Kind == kind);

    // L'état du générateur fait partie de la sauvegarde.
    float Random01()
    {
        State ^= State << 13;
        State ^= State >> 17;
        State ^= State << 5;
        return (State >> 8) / 16777216f;
    }
    Vector2 Point() => new(35+1210*Random01(),108+525*Random01());
    static Vector2 Bound(Vector2 p) => p.Clamp(new Vector2(28,104),new(1252,643));

    public static Origins Create(int seed)
    {
        var o = new Origins { Seed=seed, State=seed==0 ? 1u : (uint)seed, Controlled=1 };
        o.Society.Configure(seed);
        o.Society.Biomes=2;
        o.Cells.Add(new Cell { Id=++o.NextId, P=new(480,360) });
        for(int i=0;i<16;i++)
        {
            var p=o.Point();
            if(i>=13) p.X=950+250*o.Random01();
            o.Cells.Add(new Cell { Id=++o.NextId, Kind=i<13 ? Species.Grazer : Species.Hunter, P=p });
        }
        for(int i=0;i<66;i++) o.Grow();
        return o;
    }

    internal void Germinate(int zone)
    {
        float left=Ecology.Edges[zone]+8;
        float right=Ecology.Edges[zone+1]-8;
        Food.Add(new(left+Random01()*(right-left),120+Random01()*505));
    }

    void Grow()
    {
        var p=Point();
        if(Random01()<.55f) p.X*=.55f;
        Food.Add(p);
    }

    public void Switch()
    {
        if(Count(Species.Lineage)<2) { Observation="Aucun autre membre vivant de ta lignée."; return; }
        Controlled=(Cells.Find(a=>a.Id>Controlled && a.Kind==Species.Lineage)
                    ?? Cells.First(a=>a.Kind==Species.Lineage)).Id;
        Society.Village.Sync(this);
        Observation=$"Contrôle transféré au spécimen {Controlled}.";
    }

    public void Rush(Vector2 direction)
    {
        if(Player is not {} a || a.Reload>0 || a.Energy<6) return;
        if(direction!=Vector2.Zero) a.Facing=direction.Normalized();
        a.Dash=.18f;
        a.Reload=a.Genes.Cooldown;
        a.Energy-=6;
    }

    public void Divide()
    {
        if(Player is not {} a) return;
        if(a.Energy<80) Observation="Division impossible. Il faut 80 unités d’énergie.";
        else if(a.Recovery>0) Observation="Division en récupération.";
        else if(Sea.Zones[Ecology.Zone(a.P)].Oxygen<a.Body.DivisionThreshold) Observation="Oxygène insuffisant · déplace-toi avant de te diviser.";
        else if(Count(a.Kind)>=12) Observation="Capacité du bassin atteinte pour cette lignée.";
        else Birth(a);
    }

    void Birth(Cell a)
    {
        var genes=a.Genes;
        string change="génome inchangé";
        if(Random01()<.65f)
        {
            int index=(int)(Random01()*Genome.Count);
            int delta=genes.Traits[index]==0 ? 1 :
                      genes.Traits[index]>=3 || Random01()<.3f ? -1 : 1;
            genes=genes.Vary(index,delta);
            change=Genome.Names[index]+(delta>0 ? " +1" : " −1");
            Mutations++;
        }
        if(a.Kind==Species.Lineage) Society.HighestGeneration=Math.Max(Society.HighestGeneration,a.Generation+1);
        var child=new Cell { Id=++NextId, Parent=a.Id, Generation=a.Generation+1,
            Kind=a.Kind, Genes=genes, Energy=40, Recovery=9,
            P=Bound(a.P+Vector2.FromAngle(Random01()*Mathf.Tau)*44) };
        Cells.Add(child);
        if(a.Kind==Species.Lineage) Society.Village.Sync(this);
        Teach(child,a);
        if(a.Kind==Species.Lineage) Bond(a,child,45);
        a.Energy-=45;
        a.Recovery=10;
        Births++;
        if(a.Id==Controlled)
            Observation=$"Naissance du spécimen {child.Id} · {change} · Tab pour changer de corps.";
    }

    public void Advance(double delta,Vector2 input)
    {
        if(Extinct) return;
        Remainder+=Math.Min(.25,delta);
        while(Remainder+1e-12>=BasinSimulation.Step && !Extinct)
        {
            Remainder-=BasinSimulation.Step;
            Step(input);
        }
    }

    static bool Prey(Cell a,Cell b) => b.Alive && (a.Kind==Species.Hunter
        ? b.Kind!=Species.Hunter && (b.Kind==Species.Lineage ? Habitat(b.P)!=1 : b.P.X>100) : a.Kind==Species.Lineage && b.Kind==Species.Grazer);

    internal Vector2 Steer(Cell a)
    {
        if(a.Kind==Species.Lineage && !Delegated)
            foreach(var hunter in Cells)
                if(hunter.Kind==Species.Hunter && hunter.Alive && a.P.DistanceSquaredTo(hunter.P)<155*155)
                { SeeThreat(a,hunter,false); break; }
        if(PackSteering(a,out Vector2 intent)) return intent;
        if(Society.Settled && a.Kind==Species.Lineage && Society.Food>6 && (Delegated || a.Id!=Controlled))
        {
            float angle=a.Id*2.4f+Tick*.002f;
            Vector2 home=new(160+95*Mathf.Cos(angle),357+147*Mathf.Sin(angle));
            if(!Delegated && Society.Pack && Player is {} guide) home=guide.P+Vector2.FromAngle(angle)*62;
            Aim(a,Intent.Home,home);
            return (home-a.P).LimitLength(90)/90;
        }
        if(Delegated && a.Kind==Species.Lineage && a.P.X>320) return Aim(a,Intent.Evacuate,new Vector2(225,365));
        Vector2 target=a.P;
        float best=float.MaxValue;
        float sight=Vision(a);
        int targetId=0;
        if(a.Kind==Species.Hunter && a.Energy>=54)
            return Aim(a,Intent.Patrol,new Vector2(1020+160*Mathf.Cos(Tick*.01f+a.Id),350+185*Mathf.Sin(Tick*.01f+a.Id)));
        if(a.Kind!=Species.Hunter)
        {
            float danger=Tick-a.Brain.LastHit<900 ? 138 : 110;
            foreach(var b in Cells)
                if(!(Delegated && a.Kind==Species.Lineage) && b.Kind==Species.Hunter && b.Alive && a.P.DistanceSquaredTo(b.P)<danger*danger)
                {
                    SeeThreat(a,b,false);
                    return Aim(a,Intent.Escape,a.P+(a.P-b.P),b.Id);
                }
            foreach(var p in Food)
            {
                if(Delegated && a.Kind==Species.Lineage && p.X>350) continue;
                float d=a.P.DistanceSquaredTo(p);
                if(d>sight*sight) continue;
                if(a.Brain.Alarm.Fresh(Tick,12) && a.Energy>18 && a.Brain.Alarm.P.DistanceSquaredTo(p)<115*115)
                    d+=22000;
                float deficit=Math.Max(0,55-Sea.Zones[Ecology.Zone(p)].Oxygen);
                d+=deficit*900;
                if(d<best) { best=d; target=p; }
            }
        }
        else foreach(var b in Cells)
        {
            if(!Prey(a,b)) continue;
            float d=a.P.DistanceSquaredTo(b.P);
            if(d>sight*sight) continue;
            if(b.Kind==Species.Lineage) d*=4;
            // Une cible lente ou blessée demande moins de poursuite.
            d*=Math.Clamp(b.Speed/a.Speed,.45f,1.4f)*(.5f+b.Health*.005f);
            if(d<best)
            {
                best=d;
                float lead=Math.Min(.38f,a.P.DistanceTo(b.P)/a.Speed*.55f);
                targetId=b.Id;
                target=Bound(b.P+b.V*lead);
            }
        }
        if(best==float.MaxValue) return Search(a);
        return Aim(a,a.Kind==Species.Hunter ? Intent.Pursue : Intent.Eat,target,targetId);
    }

    internal void Step(Vector2 input)
    {
        const float dt=1f/60;
        Tick++;
        if(Tick%15==0) Sea.Update(this);
        if(Tick%30==0) Socialize();
        Coordinate();
        float tide=Tide;
        int n=Cells.Count;
        for(int i=0;i<n;i++)
        {
            var a=Cells[i];
            if(!a.Alive) continue;
            a.Age+=dt;
            // Une longévité décalée évite la disparition simultanée de la première cohorte.
            if(a.Kind!=Species.Lineage && a.Age>(a.Kind==Species.Hunter ? 170 : 108)+a.Id*37%83)
            {
                a.Health=0;
                continue;
            }
            a.Recovery-=dt;
            a.Bite-=dt;
            a.Dash-=dt;
            a.Reload-=dt;
            bool manual=a.Id==Controlled && !Delegated;
            if(manual)
            {
                Aim(a,Intent.Manual,a.P+input*80);
                foreach(var threat in Cells)
                    if(threat.Kind==Species.Hunter && threat.Alive && a.P.DistanceSquaredTo(threat.P)<155*155)
                    { SeeThreat(a,threat,false); break; }
            }
            var intent=manual ? input : Steer(a);
            var body=a.Body;
            if(a.Dash>0) a.V=a.Facing*body.DashSpeed;
            else
            {
                if(intent!=Vector2.Zero) a.Facing=intent;
                a.V=a.V.Lerp(intent*body.Speed,body.Response);
            }
            // Des congénères en quête du même repas restent discernables.
            if(a.Id!=Controlled)
            {
                foreach(var b in Cells)
                {
                    if(a==b || a.Kind!=b.Kind) continue;
                    if(a.P.DistanceSquaredTo(b.P)>4*(a.Radius+b.Radius)*(a.Radius+b.Radius)) continue;
                    float gap=a.Contact(b)-a.P.DistanceTo(b.P);
                    if(gap>0) a.P+=b.P.DirectionTo(a.P)*gap*.15f;
                }
            }
            int zone=Ecology.Zone(a.P);
            float drift=Ecology.Current(zone,tide)/(1+a.Genes.Traits[4]);
            a.P=Bound(a.P+(a.V+new Vector2(0,drift))*dt);
            if(a.Id==Controlled)
            {
                Society.Biomes|=Habitat(a.P);
                if(!Society.Settled && !Delegated) Society.Homeland=Habitat(a.P);
            }
            float cost=body.Cost(Sea,Ecology.Zone(a.P),tide,a.V.Length()).Total;
            a.Energy=Math.Max(0,a.Energy-cost*dt);
            if(a.Kind==Species.Lineage && Society.Settled && Society.Food>6 && a.Energy<15)
            { Society.Food-=2; a.Energy+=24; }
            if(a.Energy<=0) a.Health-=6*dt;
            else if(a.Energy>45) a.Health=Math.Min(100,a.Health+dt*2);
            if(!a.Alive) continue;
            bool provisioned=Society.Settled && a.Kind==Species.Lineage && (Delegated || a.Id!=Controlled) && Society.Food>6;
            if(provisioned && a.Energy<62) { Society.Food-=2; a.Energy+=24; }
            if(!provisioned && a.Kind!=Species.Hunter && a.Energy<99)
            {
                float reach=a.Radius+6+9*a.Genes.Traits[5];
                for(int j=Food.Count-1;j>=0;j--)
                    if(a.P.DistanceSquaredTo(Food[j])<reach*reach)
                    {
                        Sea.Zones[Ecology.Zone(Food[j])].Consumed++;
                        Sea.Recycle(a.P,.26f);
                        a.Brain.Meal=new(Food[j],Tick,a.Id);
                        Food.RemoveAt(j);
                        a.Energy=Math.Min(100,a.Energy+12);
                        break;
                    }
            }
            if((!provisioned || Society.Pack && !Delegated) && a.Kind!=Species.Grazer && a.Bite<=0 && (a.Kind!=Species.Hunter || a.Energy<54))
            {
                foreach(var b in Cells)
                {
                    if(a.Brain.Action==Intent.Intercept && b.Id!=a.Brain.Target) continue;
                    if(!Prey(a,b) || a.P.DistanceTo(b.P)>a.Contact(b)+5+6*a.Genes.Traits[0]) continue;

                    a.Bite=.62f;
                    float damage=(a.Kind==Species.Hunter ? 35 : 36)+a.Genes.Traits[1]*9;
                    if(a.Kind==Species.Lineage && Marked==b.Id && Cells.Exists(c=>c!=a && c.Alive && c.Kind==Species.Lineage && c.P.DistanceTo(b.P)<100))
                        damage*=1.5f;
                    if(a.Kind==Species.Hunter) SeeThreat(b,a,true);
                    b.Health-=Cover(b,damage*(a.Dash>0 ? 2 : 1)*(1-.16f*b.Genes.Traits[2]));
                    a.Health-=b.Genes.Traits[3]*6;
                    if(!b.Alive) { if(a.Kind==Species.Hunter) a.Brain.Meal=new(b.P,Tick,a.Id); a.Energy=Math.Min(100,a.Energy+(a.Kind==Species.Hunter ? 65 : 42)); Predation++; }
                    break;
                }
            }
            if(a.Alive && a.Id!=Controlled && a.Energy>=(a.Kind==Species.Hunter ? 78 : 85) && (!provisioned || Count(Species.Lineage)<6) && a.Recovery<=0 &&
               (a.Kind!=Species.Lineage || Count(a.Kind)<12) &&
               Sea.Fertile(a,Count(Species.Grazer),Count(Species.Hunter)))
                Birth(a);
        }
        if(Tick%60==0 && Player!=null) Society.Produce(this);
        var current=Player;
        foreach(var dead in Cells)
            if(!dead.Alive)
            {
                if(dead.Kind==Species.Lineage)
                    foreach(var survivor in Cells) survivor.Brain.Trust.Remove(dead.Id);
                Sea.Recycle(dead.P,1.8f);
                Sea.Zones[Ecology.Zone(dead.P)].Deaths++;
            }
        int removed=Cells.RemoveAll(a=>!a.Alive);
        Deaths+=removed;
        if(removed>0) Society.Village.Sync(this);
        if(Tick%180==0)
        {
            int[] copies=new int[Genome.Count];
            int[] carriers=new int[3*Genome.Count];
            foreach(var cell in Cells)
                for(int i=0;i<Genome.Count;i++)
                {
                    if(cell.Kind==Species.Lineage) copies[i]+=cell.Genes.Traits[i];
                    if(cell.Genes.Traits[i]>0) carriers[(int)cell.Kind*Genome.Count+i]++;
                }
            History.Add(new Sample(Count(Species.Grazer),Count(Species.Hunter),Count(Species.Lineage),copies,carriers));
            if(History.Count>60) History.RemoveAt(0);
        }
        if(current is { Alive:false })
        {
            Cell? heir=null;
            int highest=-1;
            foreach(var member in Cells)
            {
                if(member.Kind!=Species.Lineage) continue;
                int priority=(member.Parent==Controlled ? 101 : 0)+current.Brain.Bond(member.Id);
                if(priority>highest) { heir=member; highest=priority; }
            }
            Controlled=heir?.Id ?? 0;
            Society.Village.Sync(this);
            Observation=Extinct ? "Extinction de la lignée." : $"Succession · tu incarnes le spécimen {Controlled}.";
        }
    }

    static readonly JsonSerializerOptions Options=new() { IncludeFields=true, IgnoreReadOnlyProperties=true };
    public string Save() => JsonSerializer.Serialize(this,Options);
    public static Origins Load(string data)
    {
        var o=JsonSerializer.Deserialize<Origins>(data,Options);
        if(o==null || !Enum.IsDefined(o.Directive) || o.Version is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8) || o.Sea?.Zones?.Length!=3 || o.Sea.Zones.Any(z=>z==null) || o.History==null || o.History.Any(s=>s==null || s.Copies==null || s.Copies.Length is not (6 or Genome.Count) || (s.Carriers!=null && s.Carriers.Length!=3*s.Copies.Length)) || o.Society==null || o.Society.Village?.Valid()!=true || o.Society.Line?.UpgradeAndValidate(o.Version)!=true ||
           o.Society.Jobs?.Length!=4 || o.Society.Worlds?.Length!=2 || (uint)o.Society.Selected>1 || o.Society.Built==null || o.Society.Worlds.Any(w=>w==null) || o.State==0 || o.Cells==null || o.Food==null ||
           o.Cells.Any(a=>a==null || a.Brain?.Trust==null || !Enum.IsDefined(a.Brain.Action) || a.Genes==null || !Enum.IsDefined(a.Kind)) || o.Player?.Kind!=Species.Lineage)
            throw new JsonException("Sauvegarde incompatible");
        if(o.Version==1)
        {
            o.Society.Configure(o.Seed);
            o.Society.Biomes=Habitat(o.Player!.P);
            o.Society.HighestGeneration=o.Cells.Where(c=>c.Kind==Species.Lineage).Max(c=>c.Generation);
        }
        // Les anciens relevés contiennent six colonnes par espèce.
        for(int i=0;i<o.History.Count;i++)
        {
            var entry=o.History[i];
            if(entry.Copies.Length==Genome.Count) continue;
            var copies=new int[Genome.Count];
            entry.Copies.CopyTo(copies,0);
            int[]? carriers=null;
            if(entry.Carriers!=null)
            {
                carriers=new int[3*Genome.Count];
                for(int s=0;s<3;s++) Array.Copy(entry.Carriers,s*6,carriers,s*Genome.Count,6);
            }
            o.History[i]=new Sample(entry.Grazers,entry.Hunters,entry.Family,copies,carriers);
        }
        if(o.Version<4)
        {
            foreach(var c in o.Cells)
            {
                if(c.Id==o.Controlled && !o.Delegated) c.Brain.Action=Intent.Manual;
                if(c.Kind!=Species.Lineage || c.Parent==0) continue;
                var parent=o.Cells.Find(p=>p.Id==c.Parent && p.Kind==c.Kind);
                if(parent!=null) Bond(parent,c,45);
            }
        }
        o.Society.Village.Sync(o);
        if(o.Version<7)
        {
            using var legacy=JsonDocument.Parse(data);
            o.Society.Council=new Diplomacy();
            if(legacy.RootElement.TryGetProperty("Society",out var society))
                o.Society.Council.Migrate(society,o.Society.Has(Campaign.Project.Treaty));
        }
        if(o.Society.Council?.Valid()!=true) throw new JsonException("Conseil invalide");
        for(int i=0;i<2;i++)
            if(!o.Society.Worlds[i].Restore(i,o.Version,o.Society.Has(Campaign.Project.Climate)))
                throw new JsonException("Route spatiale invalide");
        o.Version=8;
        return o;
    }
}




