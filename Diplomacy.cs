using System;
using System.Linq;
using System.Text.Json;
using Project=Campaign.Project;

internal sealed class Diplomacy
{
    public enum Agreement { None, Goods, Knowledge }
    public enum Result { Waiting, Success, Shortage, Protected, Embargo, Relief }
    public sealed class City
    {
        public int People,Food,Metal,Tools,Science,Trust=20,Deals,Failures,Hunger;
        public Agreement Contract;
        public Result Last;
        public int LastCycle;
        public bool Rationing;
        public bool Valid()=>People is >=2 and <=12 && Food>=0 && Metal>=0 && Tools>=0 && Science>=0 &&
            Trust is >=0 and <=100 && Deals>=0 && Failures>=0 && Hunger is >=0 and <4 &&
            Enum.IsDefined(Contract) && Enum.IsDefined(Last);
    }

    public City[] Cities={new(){People=7,Food=22,Metal=24,Science=10},new(){People=8,Food=40,Tools=4,Science=12}};
    public int Reserve=6;
    public int BestTrust=>Cities.Max(x=>x.Trust);
    public bool Valid()=>Cities?.Length==2 && Cities.All(x=>x?.Valid()==true) && Reserve is 6 or 18 or 36;
    public static int Due(int cycle,int index)=>4-(cycle+index*2)%4;

    public void Migrate(JsonElement old,bool signed)
    {
        if(old.TryGetProperty("ExchangeKnowledge",out var e) && e.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new JsonException("Ancien pacte invalide");
        var b=Cities[0];
        if(old.TryGetProperty("Trust",out var trust)) b.Trust=trust.ValueKind==JsonValueKind.Number && trust.TryGetInt32(out int value)?value:-1;
        if(old.TryGetProperty("DeltaReserve",out var stock)) b.Metal=stock.ValueKind==JsonValueKind.Number && stock.TryGetInt32(out int metal)?metal:-1;
        if(signed) b.Contract=e.ValueKind==JsonValueKind.True
            ? Agreement.Knowledge : Agreement.Goods;
    }

    // Chaque ville se nourrit et réaffecte ses habitants avant les échanges.
    static void Produce(City town,bool farms,int cycle,bool dry)
    {
        int meals=(town.People+2)/3;
        town.Rationing=town.Food<meals*3;
        if(town.Rationing) town.Food+=meals+(dry ? (town.People>4 ? -1 : 0) : 1);
        else
        {
            if(farms)
            {
                bool equipped=town.Tools>0;
                if(equipped && cycle%4==0) town.Tools--;
                town.Food+=meals+(equipped?4:1)-(dry?2:0);
                if(cycle%12==0 && !equipped && town.Tools==0) town.Tools++;
            }
            else
            {
                town.Food+=meals-(dry || town.People>=10 ? 2 : 1);
                town.Metal+=town.People>=8 || cycle%3!=0 ? 1 : 0;
            }
            town.Science+=town.People>=9 ? 2 : 1;
        }
        town.Food=Math.Min(town.Food,96);
        town.Metal=Math.Min(town.Metal,72);
        town.Science=Math.Min(town.Science,80);
        if(town.Food<meals)
        {
            if(++town.Hunger==4) { town.People=Math.Max(2,town.People-1); town.Hunger=0; }
        }
        else town.Hunger=0;
        town.Food=Math.Max(0,town.Food-meals);
        if(cycle%16==0 && town.Food>=24 && town.People<12)
        { town.People++; town.Food-=8; }
    }

    public bool Set(Campaign c,int i,Agreement accord)
    {
        if(!c.Has(Project.Treaty) || (uint)i>=2 || !Enum.IsDefined(accord)) return false;
        Cities[i].Contract=accord;
        return true;
    }

    public bool Help(Campaign c,int i)
    {
        if(!c.Has(Project.Treaty) || (uint)i>=2) return false;
        var town=Cities[i];
        if(i==0)
        {
            if(c.Food<Reserve+6 || town.Food>=12) return false;
            c.Food-=6; c.Exports+=6; town.Food+=6;
        }
        else
        {
            if(c.Tools<1 || town.Tools>0) return false;
            c.Tools--; town.Tools++;
        }
        town.Trust=Math.Min(100,town.Trust+2);
        town.Last=Result.Relief;
        town.LastCycle=c.Cycle;
        return true;
    }

    public void Step(Campaign c)
    {
        for(int i=0;i<2;i++)
        {
            var town=Cities[i];
            Produce(town,i==1,c.Cycle,c.Dry);
            if(!c.Has(Project.Treaty) || town.Contract==Agreement.None || Due(c.Cycle,i)!=4) continue;
            bool knowledge=town.Contract==Agreement.Knowledge;
            int quantity=i==0 ? 4 : 6;
            town.LastCycle=c.Cycle;
            // Une livraison est indivisible. Aucune ressource ne part à vide.
            if(!c.Trade) town.Last=Result.Embargo;
            else if(i==0 ? c.Food<Reserve+6 : c.Tools<1) town.Last=Result.Shortage;
            else if((knowledge ? town.Science<quantity : i==0 ? town.Metal<3 : town.Food<10+town.People) ||
                    (i==0 ? town.Food>90 : town.Tools>=12))
                town.Last=Result.Protected;
            else
            {
                if(i==0) { c.Food-=6; c.Exports+=6; town.Food+=6; }
                else { c.Tools--; town.Tools++; }
                if(knowledge) { town.Science-=quantity; c.Science+=quantity; }
                else if(i==0) { town.Metal-=3; c.Metal+=3; }
                else { town.Food-=10; c.Food+=10; }
                town.Last=Result.Success;
                town.Trust=Math.Min(100,town.Trust+4);
                town.Deals++;
                continue;
            }
            town.Failures++;
            // Une ville ne reproche pas au joueur sa propre rupture de stock.
            if(town.Last!=Result.Protected) town.Trust=Math.Max(0,town.Trust-2);
        }
    }
}
