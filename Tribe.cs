using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Project = Campaign.Project;
using Cell = Origins.Cell;

internal sealed class Tribe
{
    public enum Phase { Outward, Working, Returning, Collecting }
    public const int Auto=-1, Rest=4;
    public static readonly string[] Places={"Cultures","Mine","Forge","École","Grenier"};
    public static readonly string[] Goods={"vivres","minerais","métaux","savoirs"};

    public sealed class Resident
    {
        public int Id,Preference=Auto,Fatigue,Deliveries,Mentor,Lessons;
        public int[] Practice=new int[4];
        public int Skill(int job)=>Math.Min(5,Practice[job]/4);
        public string Name=>Names[(Id-1)%Names.Length];
        static readonly string[] Names={"Sali","Néa","Ilio","Oru","Sève","Nami","Tao","Kiri","Milo","Awa","Iris","Éko","Aïko","Umi","Ona","Lio","Nori"};
    }

    // Le lot quitte le stock au départ et ne redevient disponible qu’à la livraison.
    public sealed class Trip
    {
        public int Worker,Job,Quantity,Resource,Elapsed,Duration,Pickup;
        public Phase Stage;
        public Vector2 From,To;
        public Vector2 Position(float fraction)=>From.Lerp(To,Math.Clamp((Elapsed+fraction)/Duration,0,1));
        public void Leg(Phase phase,Vector2 from,Vector2 to,int time)
        {
            Stage=phase;
            From=from; To=to;
            Elapsed=0; Duration=time;
        }
    }

    public sealed class Crate
    {
        public int Id,Resource,Quantity;
        public Vector2 Point;
    }

    public List<Resident> People=new();
    public List<Trip> Trips=new();
    public List<Crate> Stranded=new();
    public int NextCrate,Recovered,EmergencyTrips;
    public bool Emergency;
    public int[] Delivered=new int[4];
    public static Vector2 Site(int job,int homeland)=>job switch
    {
        0=>new(homeland==1 ? 159:105,92),
        1=>new(homeland==4 ? 459:540,83),
        2=>new(496,310),
        3=>new(116,315),
        _=>new(310,202)
    };

    public Resident? Find(int id)=>People.Find(p=>p.Id==id);
    public Trip? TaskOf(int id)=>Trips.Find(t=>t.Worker==id);
    public int Active(int job)=>Trips.Count(t=>t.Job==job && t.Pickup==0);
    public static bool Personal(Origins world,int id)=>!world.Delegated && world.Controlled==id;

    public bool Valid()
    {
        if(People==null || Trips==null || Stranded==null || Delivered?.Length!=4 ||
           People.Any(p=>p==null || p.Id<=0 || p.Preference is <Auto or >Rest || p.Fatigue is <0 or >100 ||
               p.Practice?.Length!=4 || p.Practice.Any(n=>n<0 || n>20))) return false;
        return People.Select(p=>p.Id).Distinct().Count()==People.Count &&
            Trips.All(t=>t!=null && Find(t.Worker)!=null && (uint)t.Job<4 && (uint)t.Resource<4 &&
               Enum.IsDefined(t.Stage) && t.Duration>0 && t.Elapsed>=0 && t.Elapsed<t.Duration && t.Quantity>=0) &&
            Trips.Select(t=>t.Worker).Distinct().Count()==Trips.Count &&
            Stranded.All(b=>b!=null && b.Id>0 && (uint)b.Resource<4 && b.Quantity>0);
    }

    public void Sync(Origins world)
    {
        if(!world.Society.Settled) return;
        foreach(var c in world.Cells)
            if(c.Kind==Origins.Species.Lineage && c.Alive && Find(c.Id)==null)
            {
                var member=new Resident { Id=c.Id };
                // L’apprentissage familial facilite les premiers gestes sans copier toute l’expérience.
                if(Find(c.Parent) is {} parent)
                    for(int i=0;i<4;i++) member.Practice[i]=parent.Practice[i]/3;
                People.Add(member);
            }
        for(int i=People.Count-1;i>=0;i--)
        {
            var p=People[i];
            bool dead=!world.Cells.Exists(c=>c.Id==p.Id && c.Alive && c.Kind==Origins.Species.Lineage);
            if(!dead && !Personal(world,p.Id)) continue;
            if(TaskOf(p.Id) is {} t)
            {
                if(t.Quantity>0)
                    Stranded.Add(new Crate { Id=++NextCrate,Resource=t.Resource,Quantity=t.Quantity,Point=t.Position(0) });
                Trips.Remove(t);
            }
            if(dead) People.RemoveAt(i);
        }
    }

    public static int Travel(Cell c,Vector2 start,Vector2 end)=>
        Math.Max(1,(int)Math.Ceiling(start.DistanceTo(end)/(c.Speed*.64f)));

    public bool Available(Campaign city,int job)=>job switch
    {
        0 or 1=>true,
        2=>city.Has(Project.Forge) && city.Ore>=2,
        3=>city.Has(Project.School),
        _=>false
    };

    int Choose(Campaign city,Resident p)
    {
        if(p.Preference==Rest) return Rest;
        if(Emergency && Active(0)<Math.Max(1,(People.Count+1)/2)) return 0;
        if(p.Preference!=Auto) return p.Preference;
        int choice=Rest;
        float best=0;
        for(int job=0;job<4;job++)
        {
            if(city.Jobs[job]==0 || !Available(city,job)) continue;
            float demand=job switch
            {
                0=>city.Food<32 ? 3f : city.Food<70 ? 1.4f : .45f,
                1=>city.Ore<14 ? 2f : city.Ore<40 ? .95f : .28f,
                2=>city.Metal<36 ? 2.8f : .7f,
                _=>city.Science<45 ? 2.5f : 1f
            };
            float score=demand*city.Jobs[job]*(1+.06f*p.Skill(job))/(1+Active(job)*2);
            if(score>best) { best=score; choice=job; }
        }
        return choice;
    }

    void Send(Campaign city,Resident p,Cell c)
    {
        int job=Choose(city,p);
        if(job==Rest) return;
        var home=Site(4,city.Homeland);
        var crate=Stranded.Find(b=>(!Emergency || b.Resource==0) && !Trips.Exists(t=>t.Pickup==b.Id));
        if(crate!=null)
        {
            var pickup=new Trip { Worker=p.Id,Job=crate.Resource,Pickup=crate.Id };
            pickup.Leg(Phase.Collecting,home,crate.Point,Travel(c,home,crate.Point));
            Trips.Add(pickup);
            return;
        }
        if(!Available(city,job)) return;
        var site=Site(job,city.Homeland);
        var trip=new Trip { Worker=p.Id,Job=job,Resource=job };
        if(job==2)
        {
            trip.Resource=1;
            trip.Quantity=Math.Min(city.Ore/2,5+p.Skill(2))*2;
            city.Ore-=trip.Quantity;
        }
        if(Emergency && job==0) EmergencyTrips++;
        trip.Leg(Phase.Outward,home,site,Travel(c,home,site));
        Trips.Add(trip);
    }

    void Advance(Campaign city,Resident p,Cell c,Trip t)
    {
        if(++t.Elapsed<t.Duration) return;
        Vector2 home=Site(4,city.Homeland);
        if(t.Stage==Phase.Outward)
        {
            t.Leg(Phase.Working,t.To,t.To,p.Skill(t.Job)>=3 ? 1 : 2);
            return;
        }
        if(t.Stage==Phase.Working)
        {
            int skill=p.Skill(t.Job);
            t.Quantity=t.Job switch
            {
                0=>(city.Dry ? 10 : 20)+2*skill+c.Genes.Traits[5]+(city.Homeland==1 ? 3:0),
                1=>14+2*skill+(city.Cycle%city.MineralPeriod==0 ? 4:0),
                2=>t.Quantity/2,
                _=>(7+skill+(city.Homeland==2 ? 2:0))*(city.Has(Project.Observatory)?2:1)
            };
            t.Resource=t.Job;
            int progress=1;
            if(Teacher(p,c,t.Job) is {} mentor)
            {
                p.Mentor=mentor.Id;
                p.Lessons++;
                progress++;
            }
            p.Practice[t.Job]=Math.Min(20,p.Practice[t.Job]+progress);
        }
        else if(t.Stage==Phase.Collecting)
        {
            var crate=Stranded.Find(b=>b.Id==t.Pickup);
            if(crate==null) { Trips.Remove(t); return; }
            t.Resource=crate.Resource;
            t.Quantity=crate.Quantity;
            Stranded.Remove(crate);
        }
        else
        {
            switch(t.Resource)
            {
                case 0:city.Food+=t.Quantity;break;
                case 1:city.Ore+=t.Quantity;break;
                case 2:city.Metal+=t.Quantity;break;
                case 3:city.Science+=t.Quantity;break;
            }
            Delivered[t.Resource]+=t.Quantity;
            if(t.Pickup!=0) Recovered++;
            p.Deliveries++;
            Trips.Remove(t);
            return;
        }
        t.Leg(Phase.Returning,t.To,home,Travel(c,t.To,home));
    }

    public Resident? Teacher(Resident learner,Cell cell,int job)
    {
        Resident? best=null;
        foreach(var p in People)
        {
            if(p==learner || cell.Brain.Bond(p.Id)<25 || p.Skill(job)<=learner.Skill(job)) continue;
            if(TaskOf(p.Id) is not { Pickup:0 } task || task.Job!=job) continue;
            if(best==null || p.Skill(job)>best.Skill(job)) best=p;
        }
        return best;
    }

    public void Cycle(Origins world)
    {
        var city=world.Society;
        Sync(world);
        if(city.Food<10) Emergency=true;
        if(city.Food>=25) Emergency=false;
        if(city.Food==0) city.Shortage++;
        foreach(var p in People)
        {
            var c=world.Cells.Find(a=>a.Id==p.Id)!;
            if(Personal(world,p.Id)) continue;
            // Une sortie avec la meute suspend les tournées. Les lots restent en transit.
            if(!world.Delegated && city.Pack) continue;
            if(TaskOf(p.Id) is {} t)
            {
                c.Energy=Math.Max(0,c.Energy-(t.Quantity>0 ? .8f : .45f));
                p.Fatigue=Math.Min(100,p.Fatigue+3);
                Advance(city,p,c,t);
                continue;
            }
            if(p.Fatigue>=75 || p.Preference==Rest || c.Health<35 || c.Energy<15)
            {
                p.Fatigue=Math.Max(0,p.Fatigue-28);
                continue;
            }
            Send(city,p,c);
            if(TaskOf(p.Id)==null) p.Fatigue=Math.Max(0,p.Fatigue-10);
        }
    }
}
