using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Continuum;

// Ce qui survit à la mort : une encyclopédie commune à toutes les parties.
internal sealed class Codex
{
    public HashSet<string> Traits { get; set; }=new();
    public HashSet<string> Recipes { get; set; }=new();
    public HashSet<string> Items { get; set; }=new();
    public HashSet<string> Synergies { get; set; }=new();
    public HashSet<string> Biomes { get; set; }=new();
    public HashSet<string> Titans { get; set; }=new();
    public int Runs { get; set; }
    public int Tribes { get; set; }
    public int BestAge { get; set; }
    public int BestGeneration { get; set; }
    public List<string> Graves { get; set; }=new();
    static string Path=>ProjectSettings.GlobalizePath(OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--probe"))?"user://encyclopedie-essai.json":"user://encyclopedie.json");
    public static Codex Load()
    {
        try { return File.Exists(Path)?JsonSerializer.Deserialize<Codex>(File.ReadAllText(Path))??new():new(); }
        catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException) { GD.PushWarning(e.Message); return new(); }
    }
    public void Save()
    {
        try { File.WriteAllText(Path+".tmp",JsonSerializer.Serialize(this)); File.Move(Path+".tmp",Path,true); }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { GD.PushWarning(e.Message); }
    }
    // Points de savoir ancestral : chaque découverte compte, sans jamais remplacer l’adresse.
    public int Lore=>Traits.Count*2+Recipes.Count+Synergies.Count*3+Biomes.Count*2+Titans.Count*6+Tribes*10;
    public static readonly (string Name,int Lore,string Text,string[] Traits,string[] Items)[] Origins={
        ("Germe commun",0,"Rien, sinon la faim.",Array.Empty<string>(),Array.Empty<string>()),
        ("Enfant des marées",25,"Naît avec des branchies adultes.",new[]{"branchies"},Array.Empty<string>()),
        ("Fils de la cendre",55,"Sudation innée, trois piments en poche.",new[]{"sudation"},new[]{"piment","piment","piment"}),
        ("Rejeton des cavernes",90,"Vision nocturne innée.",new[]{"nocturne"},new[]{"lumichampi","lumichampi"}),
        ("Héritier des artisans",130,"Doigts opposables, une corde et du silex.",new[]{"doigts"},new[]{"corde","silex","silex"}),
        ("Sang de titan",190,"Porte en silence la régénération.",Array.Empty<string>(),Array.Empty<string>())
    };
}
