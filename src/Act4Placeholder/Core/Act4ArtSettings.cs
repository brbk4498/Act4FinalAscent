using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using MegaCrit.Sts2.Core.Modding;

namespace Act4Placeholder;
internal static class Act4ArtSettings
{
    private static readonly string Root=Path.GetDirectoryName(typeof(Act4ArtSettings).Assembly.Location)!;
    private static readonly string LegacyPrefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"SlayTheSpire2","Act4FinalAscent","art-settings.json");
    private static bool _loaded;
    private static bool _preferAi;
    private static bool _preferAiBackgrounds = true;
    internal static readonly string[] RequiredAiAssets={
        "champ/Idle.png","champ/Attack.png","champ/Hit.png","champ/clips.json",
        "collector/idle.png","collector/clips.json","automaton/idle.png","automaton/clips.json",
        "torchHead/idle.png","torchHead/halberd_slam.png","torchHead/clips.json","bronzeOrb/orb.png",
        "classicArenas/city.png","classicArenas/city-glow.png","classicArenas/collector.png","classicArenas/collector-glow.png"};
    internal static bool ParsePreference(string json)
    {
        try {using var doc=JsonDocument.Parse(json);return doc.RootElement.ValueKind==JsonValueKind.Object && doc.RootElement.TryGetProperty("art_style",out var style) && style.ValueKind==JsonValueKind.String && style.GetString()=="AI";}
        catch(JsonException){return false;}
    }
    private static void Load()
    {
        if(_loaded)return;_loaded=true;
        try
        {
            var storage=ModStorage.For("Act4FinalAscent");
            string? json=storage.Exists("art-settings.json") ? storage.ReadText("art-settings.json") : null;
            if(json==null && File.Exists(LegacyPrefs))
            {
                json=File.ReadAllText(LegacyPrefs);
                storage.WriteText("art-settings.json",json);
            }
            if(json!=null){_preferAi=ParsePreference(json);_preferAiBackgrounds=InitialBackgroundPreference(json);}
        }
        catch(IOException){_preferAi=false;}catch(UnauthorizedAccessException){_preferAi=false;}
    }
    internal static bool HasCompletePack(string root)=>RequiredAiAssets.All(file=>PackedArt.Exists(Path.Combine(root,file)));
    internal static string AiRoot(string root) => HasCompletePack(Path.Combine(root,"assets","ai-art")) ? Path.Combine(root,"assets","ai-art") : Path.Combine(root,"ai-art");
    internal static bool AiAvailable=>HasCompletePack(AiRoot(Root));
    internal static bool PreferAi {get{Load();return _preferAi;}}
    internal static bool ParseBackgroundPreference(string json)
    {
        try{using var doc=JsonDocument.Parse(json);return doc.RootElement.ValueKind==JsonValueKind.Object && doc.RootElement.TryGetProperty("background_style",out var style) && style.ValueKind==JsonValueKind.String && style.GetString()=="AI";}
        catch(JsonException){return false;}
    }
    internal static bool InitialBackgroundPreference(string? json)
    {
        if (json == null) return true;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return true;
            if (doc.RootElement.TryGetProperty("background_style", out var background) && background.ValueKind == JsonValueKind.String)
                return background.GetString() != "OriginalST1";
            // Older settings used only art_style; retain an explicit original choice.
            if (doc.RootElement.TryGetProperty("art_style", out var art) && art.ValueKind == JsonValueKind.String)
                return art.GetString() != "OriginalST1";
        }
        catch (JsonException) { }
        return true;
    }
    // Each asset can be shipped in either format. Preserve the path for
    // metadata, old PNG packs and files with embedded color profiles.
    internal static string ArtPath(string path)
    {
        if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return path;
        string compressed = Path.ChangeExtension(path, ".webp");
        return PackedArt.Exists(compressed) ? compressed : path;
    }

    internal static bool HasBackgroundPack(string root) =>
        PackedArt.Exists(ArtPath(Path.Combine(root,"kiln-district.png"))) &&
        PackedArt.Exists(ArtPath(Path.Combine(root,"collector-throne.png")));
    internal static string KilnRoot(string root) => HasBackgroundPack(Path.Combine(root,"assets","arenas","kiln")) ? Path.Combine(root,"assets","arenas","kiln") : Path.Combine(root,"ai-art","classicArenas");
    internal static bool AiBackgroundsAvailable=>HasBackgroundPack(KilnRoot(Root));
    internal static bool UseAiBackgrounds {get{Load();return _preferAiBackgrounds && AiBackgroundsAvailable;}}
    internal static int Mode=>PreferAi && AiAvailable?2:UseAiBackgrounds?1:0;
    internal static string BackgroundPathFor(string root,string file,bool preferAi)
    {
        string kiln = KilnRoot(root);
        if (preferAi && HasBackgroundPack(kiln))
            return ArtPath(Path.Combine(kiln, file == "collector-throne.png" ? file : "kiln-district.png"));
        string grouped = ArtPath(Path.Combine(root, "assets", "arenas", "original", file));
        return PackedArt.Exists(grouped) ? grouped : Path.Combine(root, "classicArenas", file);
    }
    internal static string BackgroundPath(string file)=>BackgroundPathFor(Root,file,UseAiBackgrounds);
    internal static string ResolveFor(string root,string folder,string file,bool preferAi)
    {
        string ai=AiRoot(root);
        if(preferAi && HasCompletePack(ai) && PackedArt.Exists(Path.Combine(ai,folder,file))) return Path.Combine(ai,folder,file);
        string grouped=ArtPath(Path.Combine(root,"assets","models",folder,file));
        return PackedArt.Exists(grouped) ? grouped : Path.Combine(root,folder,file);
    }
    internal static string AssetPath(string folder,string file)=>ResolveFor(Root,folder,file,PreferAi);
    internal static bool TrySet(bool ai)
    {
        Load();return TrySave(ai,_preferAiBackgrounds);
    }
    internal static bool TrySetMode(int mode)
    {
        if(mode<0 || mode>2 || (mode==1 && !AiBackgroundsAvailable))return false;
        return TrySave(mode==2,mode!=0);
    }
    private static bool TrySave(bool ai,bool backgrounds)
    {
        Load();if(ai && !AiAvailable)return false;
        try
        {
            string json=JsonSerializer.Serialize(new{art_style=ai?"AI":"OriginalST1",background_style=backgrounds?"AI":"OriginalST1"});
            if(!ModStorage.For("Act4FinalAscent").WriteText("art-settings.json",json))return false;
            _preferAi=ai;_preferAiBackgrounds=backgrounds;OptionalModConfig.Sync();return true;
        }
        catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
}
