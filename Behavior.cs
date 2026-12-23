using Godot;
using System;
using System.Collections.Generic;

internal sealed partial class Origins
{
    public enum Order { Follow, Hunt, Guard }
    public enum Intent { Manual, Explore, Eat, Recall, Escape, Pursue, Patrol, Follow, Intercept, Guard, Home, Evacuate }
    public readonly record struct Trace(Vector2 P,long When,int Witness)
    {
        public bool Fresh(long now,int seconds)=>Witness>0 && When<=now && now-When<seconds*60L;
    }
    public sealed class Mind
    {
        public Trace Meal,Alarm;
        public int Received,Donated,Rescues,Injuries;
        public long LastHit=-3600,CheckedMeal=-1;
        public Intent Action=Intent.Explore;
        public Vector2 Goal;
        public int Target;
        public Dictionary<int,int> Trust=new();
        public int Bond(int id)=>Trust.GetValueOrDefault(id);
        public void Learn(int id,int amount)=>Trust[id]=Math.Min(100,Bond(id)+amount);
    }
    public Order Directive;
    public int Marked;
    public static bool Juvenile(Cell c)=>c.Parent!=0 && c.Age<18;
    public static float Vision(Cell c)=>(c.Kind==Species.Hunter ? 675 : 310)+c.Genes.Traits[5]*45;

    public void TogglePack()
    {
        if(!Society.Pack) { SetOrder(Directive); return; }
        Society.Pack=false;
        Marked=0;
        Observation="Dispersion · recherche autonome de nourriture.";
    }

    public void NextOrder()=>SetOrder(Society.Pack ? (Order)(((int)Directive+1)%3) : Order.Hunt);

    public void SetOrder(Order next)
    {
        Directive=next;
        Society.Pack=true;
        Marked=0;
        Observation=Directive switch
        {
            Order.Hunt=>"Chasse · les adultes interceptent une proie proche.",
            Order.Guard=>"Protection · les adultes couvrent les jeunes.",
            _=>"Rassemblement · la meute suit ton spécimen."
        };
    }

    static Vector2 Aim(Cell a,Intent action,Vector2 point,int target=0)
    {
        a.Brain.Action=action;
        a.Brain.Goal=point;
        a.Brain.Target=target;
        return a.P.DirectionTo(point);
    }

    void SeeThreat(Cell a,Cell hunter,bool hit)
    {
        a.Brain.Alarm=new(hunter.P,Tick,a.Id);
        if(hit)
        {
            a.Brain.LastHit=Tick;
            a.Brain.Injuries++;
        }
    }

    // Une alerte transmise garde la date et le témoin de la détection initiale.
    void Teach(Cell pupil,Cell tutor)
    {
        bool received=false;
        if(tutor.Brain.Alarm.Fresh(Tick,12) && (pupil.Brain.Alarm.Witness==0 || tutor.Brain.Alarm.When>pupil.Brain.Alarm.When))
        {
            pupil.Brain.Alarm=tutor.Brain.Alarm;
            received=true;
        }
        if(tutor.Brain.Meal.Fresh(Tick,28) && tutor.Brain.Meal.When>tutor.Brain.CheckedMeal &&
           (pupil.Brain.Meal.Witness==0 || tutor.Brain.Meal.When>pupil.Brain.Meal.When))
        {
            pupil.Brain.Meal=tutor.Brain.Meal;
            received=true;
        }
        if(received) pupil.Brain.Received++;
    }

    static void Bond(Cell a,Cell b,int strength)
    {
        a.Brain.Learn(b.Id,strength);
        b.Brain.Learn(a.Id,strength);
    }

    void Socialize()
    {
        for(int i=0;i<Cells.Count;i++)
        {
            var a=Cells[i];
            if(!a.Alive || a.Kind!=Species.Lineage) continue;
            for(int j=i+1;j<Cells.Count;j++)
            {
                var b=Cells[j];
                if(!b.Alive || b.Kind!=a.Kind) continue;
                float d=a.P.DistanceSquaredTo(b.P);
                if(d>180*180) continue;
                if(d<95*95 && Tick%60==0) Bond(a,b,2);
                if(!Society.Pack && a.Brain.Bond(b.Id)<25) continue;
                Teach(a,b);
                Teach(b,a);
                if(d>72*72 || Tick%60!=0) continue;
                var giver=a.Energy>b.Energy ? a : b;
                var other=giver==a ? b : a;
                if(giver.Energy>=65 && other.Energy<25 && (giver.Id!=Controlled || Delegated))
                {
                    giver.Energy-=12;
                    other.Energy+=12;
                    giver.Brain.Donated+=12;
                    Bond(a,b,10);
                }
            }
        }
    }

    void Coordinate()
    {
        Marked=0;
        if(Delegated || !Society.Pack || Directive!=Order.Hunt || Player is not {} leader) return;
        float best=Vision(leader)*Vision(leader);
        foreach(var b in Cells)
        {
            if(!Prey(leader,b)) continue;
            float distance=b.P.DistanceSquaredTo(leader.P);
            if(distance<best) { best=distance; Marked=b.Id; }
        }
    }

    Cell? YoungNear(Cell a)
    {
        Cell? choice=null;
        float best=float.MaxValue;
        foreach(var b in Cells)
        {
            if(!b.Alive || b.Kind!=Species.Lineage || b==a || !Juvenile(b)) continue;
            float d=b.P.DistanceSquaredTo(a.P);
            if(d>320*320) continue;
            float score=d/(1+.02f*a.Brain.Bond(b.Id));
            if(b.Parent==a.Id) score*=.4f;
            if(score<best) { best=score; choice=b; }
        }
        return choice;
    }

    bool PackSteering(Cell a,out Vector2 direction)
    {
        direction=Vector2.Zero;
        if(Delegated || !Society.Pack || a.Kind!=Species.Lineage || a.Energy<27 || Player is not {} leader) return false;
        if(!Juvenile(a) && Directive==Order.Guard && YoungNear(a) is {} child)
        {
            var warning=child.Brain.Alarm;
            Vector2 toward=warning.Fresh(Tick,4) ? child.P.DirectionTo(warning.P) : child.P.DirectionTo(leader.P);
            var position=Bound(child.P+toward*32);
            direction=Aim(a,Intent.Guard,position,child.Id)*Math.Min(1,a.P.DistanceTo(position)/30);
            return true;
        }
        if(Juvenile(a) && Marked!=0 && Directive==Order.Hunt)
        {
            var rear=Bound(leader.P-leader.Facing*72);
            direction=Aim(a,Intent.Follow,rear,leader.Id)*Math.Min(1,a.P.DistanceTo(rear)/38);
            return true;
        }
        if(!Juvenile(a) && Marked!=0 && Directive==Order.Hunt && a.P.DistanceTo(leader.P)<450)
        {
            var prey=Cells.Find(b=>b.Id==Marked && b.Alive);
            if(prey!=null)
            {
                var course=leader.P.DirectionTo(prey.P);
                int side=1;
                foreach(var mate in Cells)
                {
                    if(mate==a) break;
                    if(mate.Kind==Species.Lineage && mate!=leader && !Juvenile(mate)) side=-side;
                }
                float range=a.P.DistanceTo(prey.P);
                var flank=course.Orthogonal()*side*Math.Clamp(range-35,0,44);
                var spot=Bound(prey.P+prey.V*Math.Min(.25f,range/a.Speed*.5f)+flank);
                direction=Aim(a,Intent.Intercept,spot,prey.Id);
                return true;
            }
        }
        if(a.P.DistanceTo(leader.P)>82)
        {
            direction=Aim(a,Intent.Follow,leader.P,leader.Id);
            return true;
        }
        return false;
    }

    float Cover(Cell child,float damage)
    {
        if(!Juvenile(child) || child.Kind!=Species.Lineage || !Society.Pack || Delegated || Directive!=Order.Guard) return damage;
        Cell? guard=null;
        foreach(var adult in Cells)
        {
            if(adult.Kind!=Species.Lineage || Juvenile(adult) || adult.Health<35 || adult.P.DistanceSquaredTo(child.P)>72*72) continue;
            if(guard==null || adult.Brain.Bond(child.Id)>guard.Brain.Bond(child.Id)) guard=adult;
        }
        if(guard==null) return damage;
        guard.Health-=damage*.5f;
        guard.Brain.Rescues++;
        Bond(guard,child,8);
        return damage*.5f;
    }

    Vector2 Search(Cell a)
    {
        var memory=a.Brain.Meal;
        // Une visite infructueuse empêche les allers-retours sur un site épuisé.
        if(memory.Fresh(Tick,28) && a.P.DistanceTo(memory.P)<=45) a.Brain.CheckedMeal=memory.When;
        if(memory.Fresh(Tick,28) && memory.When>a.Brain.CheckedMeal &&
           (!a.Brain.Alarm.Fresh(Tick,12) || memory.P.DistanceTo(a.Brain.Alarm.P)>115))
            return Aim(a,Intent.Recall,memory.P);
        // Une trajectoire propre à l'individu, sans consommer le hasard des mutations.
        float angle=a.Id*2.4f+(Tick/270)*1.75f+(Seed%97)*.05f;
        return Aim(a,Intent.Explore,new(640+550*Mathf.Cos(angle),365+245*Mathf.Sin(angle)));
    }
}
