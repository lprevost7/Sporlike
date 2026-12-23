using System;
using System.Text.Json;
using System.Text.Json.Serialization;

[JsonConverter(typeof(GenomeCodec))]

public sealed class Genome
{
    public const int Final = 8;
    public const int Count = 7;
    public static readonly string[] Names = { "Griffes", "Crocs", "Carapace", "Épines", "Nageoires", "Antennes", "Branchies" };
    public static readonly string[] Effects = {
        "+5 dégâts et +10 de portée", "+8 dégâts et +2 vie par proie",
        "+28 PV max et −10 % de dégâts reçus", "+10 de riposte au contact",
        "+32 vitesse et ruée plus fréquente", "+50 en attraction et +1 soin (plancton)", "+29 % de surface respiratoire"
    };
    readonly int[] traits = new int[Count];
    public ReadOnlySpan<int> Traits => traits;
    public int Rank { get; private set; }
    public int Hunt => Traits[0]+Traits[1];
    public int Shell => Traits[2]+Traits[3];
    public int Swim => Traits[4]+Traits[5];
    public int Family => Hunt >= 4 ? 1 :
        Rank == 0 ? 0 : Math.Max(Hunt,Math.Max(Shell,Swim))*2 <= Rank ? 4 :
        Hunt > Shell && Hunt > Swim ? 1 : Shell > Swim ? 2 : 3;
    public string Species => Family switch {
        1 => Hunt >= 4 ? "Dévoreur écarlate" : "Griffelin",
        2 => Shell >= 4 ? "Titan de nacre" : "Cuirassé",
        3 => Swim >= 4 ? "Spectre des marées" : "Voilier",
        4 => "Chimère", _ => "Germe"
    };
    public float Radius => 17 + Rank * 2.7f;
    public int Life => 90 + Rank*6 + Traits[2]*28;
    public float Damage => 12 + 5*Traits[0] + 8*Traits[1];
    public float Speed => 232 + 32*Traits[4];
    public float Cooldown => 1.65f/(1+.24f*Traits[4]);

    public Genome Evolve(int index) => Vary(index,1);
    internal Genome Vary(int index,int delta)
    {
        if(traits[index]+delta<0) throw new ArgumentOutOfRangeException(nameof(delta));
        var next=new Genome { Rank=Rank+delta };
        traits.CopyTo(next.traits,0);
        next.traits[index]+=delta;
        return next;
    }
}

internal sealed class GenomeCodec : JsonConverter<Genome>
{
    public override Genome Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options)
    {
        var values=JsonSerializer.Deserialize<int[]>(ref reader);
        if(values==null || values.Length is not (6 or Genome.Count)) throw new JsonException();
        var genes=new Genome();
        for(int i=0;i<values.Length;i++)
        {
            if(values[i]<0 || values[i]>8) throw new JsonException();
            for(int j=0;j<values[i];j++) genes=genes.Evolve(i);
        }
        return genes;
    }
    public override void Write(Utf8JsonWriter writer,Genome value,JsonSerializerOptions options)
        => JsonSerializer.Serialize(writer,value.Traits.ToArray());
}
