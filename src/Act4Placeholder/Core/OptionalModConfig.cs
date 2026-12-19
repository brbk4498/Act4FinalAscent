using System;
using System.Linq;
using System.Reflection;

namespace Act4Placeholder;

// Implements ModConfig's public reflection contract without referencing its DLL.
internal static class OptionalModConfig
{
    private const string ModId="Act4FinalAscent";
    private const string Key="classicArtwork";
    private static string Original="Original STS1 art";
    private static string Ai="AI art";
    private static string Backgrounds="AI background (Kiln District)";
    private static Type? _api;
    private static bool _registered;
    private static bool _syncing;

    internal static void TryRegister()
    {
        if(_registered)return;
        foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var api=assembly.GetType("ModConfig.ModConfigApi",false);
            if(api==null)continue;
            if(RegisterWith(api,assembly.GetType("ModConfig.ConfigEntry",false),assembly.GetType("ModConfig.ConfigType",false)))
                Act4Logger.Info("Optional ModConfig artwork settings registered.");
            break;
        }
    }

    internal static bool RegisterWith(Type? api,Type? entryType,Type? enumType)
    {
        if(_registered)return true;
        if(api==null || entryType==null || enumType==null)return false;
        try
        {
            Original=ModLoc.T("Original STS1 art","初代原版美术");
            Ai=ModLoc.T("AI art","AI美术");
            Backgrounds=ModLoc.T("AI background (Kiln District)","AI背景（窑炉区）");
            var register=api.GetMethod("Register",BindingFlags.Public|BindingFlags.Static,null,
                new[]{typeof(string),typeof(string),entryType.MakeArrayType()},null);
            var setter=api.GetMethod("SetValue",BindingFlags.Public|BindingFlags.Static,null,
                new[]{typeof(string),typeof(string),typeof(object)},null);
            if(register==null || setter==null)return false;
            var entry=Activator.CreateInstance(entryType)!;
            void Set(string name,object value)=>(entryType.GetProperty(name)
                ?? throw new MissingMemberException(entryType.FullName,name)).SetValue(entry,value);
            Set("Key",Key);
            Set("Label",ModLoc.T("Classic boss & arena artwork","经典首领与场景美术"));
            Set("Type",Enum.Parse(enumType,"Dropdown"));
            Set("Options",Act4ArtSettings.AiAvailable?new[]{Original,Backgrounds,Ai}:Act4ArtSettings.AiBackgroundsAvailable?new[]{Original,Backgrounds}:new[]{Original});
            Set("DefaultValue",Current);
            Set("Description",Act4ArtSettings.AiAvailable || Act4ArtSettings.AiBackgroundsAvailable
                ?ModLoc.T("Cosmetic only, saved on this device. Applies to the next encounter.","仅影响外观，保存在本设备上。下次遭遇时生效。")
                :ModLoc.T("Original art is active. AI art requires the approved, finished animation pack.","当前使用原版美术。AI美术需要完整的动画资源包。"));
            Set("OnChanged",new Action<object>(value=>{
                if(_syncing)return;
                string? selected=value as string;
                if(selected==Original)Act4ArtSettings.TrySetMode(0);
                else if(selected==Backgrounds)Act4ArtSettings.TrySetMode(1);
                else if(selected==Ai)Act4ArtSettings.TrySetMode(2);
                // Restore the displayed value when an unavailable selection or save fails.
                Sync();
            }));
            var entries=Array.CreateInstance(entryType,1);entries.SetValue(entry,0);
            // Our local preference is authoritative, including when ModConfig is removed.
            _syncing=true;
            register.Invoke(null,new object[]{ModId,"Act 4: Final Ascent",entries});
            _api=api;_registered=true;
            Sync();
            return true;
        }
        catch(Exception){_api=null;_registered=false;return false;}
        finally{_syncing=false;}
    }

    private static string Current=>Act4ArtSettings.Mode switch{2=>Ai,1=>Backgrounds,_=>Original};
    internal static void Sync()
    {
        if(_api==null)return;
        bool previous=_syncing;_syncing=true;
        try{_api.GetMethod("SetValue",new[]{typeof(string),typeof(string),typeof(object)})!
            .Invoke(null,new object[]{ModId,Key,Current});}
        catch(Exception){/* Optional UI cannot prevent saving through the built-in menu. */}
        finally{_syncing=previous;}
    }
}
